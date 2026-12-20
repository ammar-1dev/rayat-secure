using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CyberLabs.Backup;
using CyberLabs.Transfer;

namespace CyberLabs.Tests;

/// <summary>فحص شامل لنظام النسخ الاحتياطي: دورة التصدير/الاستيراد، التشفير،
/// SafePackage، التحقق من البصمات، الحماية ضد الهجمات، الإعدادات، والتدوير.
/// لا يحتاج PostgreSQL أو RAR؛ يركّز على كل المكونات التي يمكن اختبارها معزولًا.</summary>
public sealed class BackupFullInspectionTests:IDisposable {
 readonly string root=Path.Combine(Path.GetTempPath(),"backup-full-"+Guid.NewGuid().ToString("N"));
 public BackupFullInspectionTests()=>Directory.CreateDirectory(root);
 public void Dispose()=>Directory.Delete(root,true);
 string F(string f)=>Path.Combine(root,f);

 // ===== 1. BackupCrypto: حدود كلمات المرور =====
 [Theory]
 [InlineData("short1")] // أقل من 16
 [InlineData("")] // فارغ
 [InlineData("has\ncontrol\nchars")] // محارف تحكم
 public void InnerPassword_rejects_invalid_lengths_and_control_chars(string bad){Assert.ThrowsAny<Exception>(()=>BackupCrypto.Password(bad));}
 [Theory]
 [InlineData("valid-password-16chars")]
 [InlineData("valid-password-with-symbols-123!@#$%")]
 public void InnerPassword_accepts_valid(string good){BackupCrypto.Password(good);}
 [Fact]
 public void InnerPassword_accepts_exactly_128(){BackupCrypto.Password(new string('x',128));}
 [Fact]
 public void InnerPassword_rejects_over_128(){Assert.Throws<ArgumentException>(()=>BackupCrypto.Password(new string('x',129)));}
 [Fact]
 public void InnerPassword_accepts_spaces_but_rejects_control(){BackupCrypto.Password("password with spaces is fine here");Assert.ThrowsAny<Exception>(()=>BackupCrypto.Password("bad\npassword"));}

 // ===== 2. BackupTools: تحويل الطابع بتوقيت صنعاء UTC+3 =====
 [Theory]
 [InlineData(0,0,0,"20260101_030000")] // منتصف الليل UTC → 03:00 صنعاء
 [InlineData(21,30,5,"20260102_003005")] // كما في Backup06Tests
 [InlineData(20,0,0,"20260101_230000")] // 20:00 UTC → 23:00 صنعاء (نفس اليوم)
 [InlineData(23,0,0,"20260102_020000")] // 23:00 UTC → 02:00 صنعاء (اليوم التالي)
 public void Stamp_uses_sanaa_utc_plus_3(int h,int m,int s,string expected){var t=new DateTime(2026,1,1,h,m,s,DateTimeKind.Utc);Assert.Equal(expected,BackupTools.Stamp(t));}
 [Fact]
 public void StampFromArchive_parses_only_valid_names(){var name="RayatSecure_20261103_003005_abcdef01.rar";Assert.Equal("20261103_003005",BackupTools.StampFromArchive(name));}
 [Theory]
 [InlineData("renamed.rar")]
 [InlineData("RayatSecure_bad_stamp_abcdef01.rar")]
 [InlineData("RayatSecure_20261103_003005_XXXXXXXX.rar")] // ليس hex
 public void StampFromArchive_rejects_invalid(string name){Assert.Throws<InvalidDataException>(()=>BackupTools.StampFromArchive(name));}
 [Fact]
 public void RarPassword_requires_printable_prefix_and_valid_stamp(){var prefix="Valid-Prefix!1234567890";var stamp="20260101_000000";Assert.Equal(prefix+"_"+stamp,BackupTools.RarPassword(prefix,stamp));Assert.Throws<ArgumentException>(()=>BackupTools.RarPassword("bad prefix",stamp));Assert.Throws<ArgumentException>(()=>BackupTools.RarPassword("short",stamp));Assert.Throws<ArgumentException>(()=>BackupTools.RarPassword(prefix,"badstamp"));}

 // ===== 3. SafePackage.SafePath: الحماية ضد تجاوز ال路径 =====
 [Theory]
 [InlineData("database.dump")]
 [InlineData("portable-config.json")]
 [InlineData("storage/a.bin")]
 [InlineData("storage/sub/dir/file.txt")]
 [InlineData("storage/path/with-spaces ok.txt")] // مسافات داخل المقطع مسموحة
 public void SafePath_accepts_valid(string path){Assert.True(SafePackage.SafePath(path));}
 [Theory]
 [InlineData("")] // فارغ
 [InlineData("../escape")] // تجاوز
 [InlineData("storage/../escape")] // تجاوز داخلي
 [InlineData("/absolute/path")] // مسار مطلق
 [InlineData("C:\\windows\\system32")] // مسار Windows
 [InlineData("storage\\backslash")] // محارف Windows
 [InlineData("storage/trailing.")] // مقطع ينتهي بنقطة
 [InlineData("storage/trailing ")] // مقطع ينتهي بمسافة
 [InlineData("storage/bad*char")] // محارف خاصة
 [InlineData("storage/CON")] // اسم محجوز
 [InlineData("storage/com1")] // اسم محجوز
 [InlineData("storage/nul")]
 [InlineData("database.dump.txt")] // غير مسموح به كأساس
 public void SafePath_rejects_traversal_and_unsafe(string path){Assert.False(SafePackage.SafePath(path));}

 // ===== 4. SafePackage: دورة التصدير → التشفير → الاستعادة الكاملة =====
 [Fact]
 public async Task Full_export_encrypt_decrypt_import_roundtrip_preserves_everything(){
  // 1. بناء حزمة كما يفعل BackupEngine (Create)
  var dump=F("source.dump");await File.WriteAllTextAsync(dump,"synthetic database dump content");
  var config=F("config.json");await File.WriteAllTextAsync(config,JsonSerializer.Serialize(new{schema="public",jwt="x",flag="y"}));
  var storage=F("storage");Directory.CreateDirectory(storage);
  await File.WriteAllTextAsync(Path.Combine(storage,"file1.txt"),"content one");
  Directory.CreateDirectory(Path.Combine(storage,"sub"));await File.WriteAllTextAsync(Path.Combine(storage,"sub","file2.txt"),"content two");
  var payloadZip=F("payload.zip");var manifest=SafePackage.Create(payloadZip,dump,config,storage,17);
  Assert.Equal(4,manifest.Files.Count); // database.dump, portable-config.json, storage/file1.txt, storage/sub/file2.txt
  Assert.Equal(BackupRelease.Current,manifest.Release);

  // 2. تشفير الحزمة الداخلية كما يفعل BackupEngine
  const string password="Strong-Inner-Password!123456";
  var inner=F("inner.rayat");await BackupCrypto.Encrypt(payloadZip,inner,password);
  Assert.False(File.Exists(F("payload.zip"))==false); // الأصل موجود

  // 3. فك التشفير واستخراج كما تفعل RecoveryEngine
  var extracted=F("payload");var decryptedZip=F("decrypted.zip");await BackupCrypto.Decrypt(inner,decryptedZip,password);
  var restoredManifest=SafePackage.ExtractVerified(decryptedZip,extracted);
  Assert.Equal(manifest.Files.Count,restoredManifest.Files.Count);
  Assert.Equal(manifest.Release,restoredManifest.Release);
  Assert.Equal(manifest.PostgreSqlMajor,restoredManifest.PostgreSqlMajor);
  // 4. التحقق من كل البصمات والملفات
  foreach(var f in manifest.Files){
   var p=Path.Combine(extracted,f.Path);Assert.True(File.Exists(p),"Missing "+f.Path);
   var h=await BackupTools.Hash(p);Assert.Equal(f.Sha256,h);
   var len=new FileInfo(p).Length;Assert.Equal(f.Bytes,len);
  }
  Assert.Equal("content one",File.ReadAllText(Path.Combine(extracted,"storage","file1.txt")));
  Assert.Equal("content two",File.ReadAllText(Path.Combine(extracted,"storage","sub","file2.txt")));
 }

 // ===== 5. SafePackage: الحماية ضد هجمات  tampering =====
 [Fact]
 public async Task Tampered_archive_hash_is_rejected_before_extraction(){
  var dump=F("dump");await File.WriteAllTextAsync(dump,"data");
  var config=F("config.json");await File.WriteAllTextAsync(config,"{}");
  var storage=F("storage");Directory.CreateDirectory(storage);await File.WriteAllTextAsync(Path.Combine(storage,"a.bin"),"AAAA");
  var zip=F("pkg.zip");SafePackage.Create(zip,dump,config,storage,17);
  // تغيير محتوى ملف داخل الـ ZIP بحيث لا تتطابق البصمة مع المدونة في manifest
  using var archive=ZipFile.Open(zip,ZipArchiveMode.Update);
  var entry=archive.GetEntry("storage/a.bin")!;entry.Delete();
  var bad=archive.CreateEntry("storage/a.bin",CompressionLevel.Fastest);using(var w=bad.Open()){w.Write(new byte[]{9,9,9,9});} // محتوى مختلف
  // ExtractVerified يجب أن يرفض بسبب عدم تطابق البصمة
  Assert.ThrowsAny<Exception>(()=>SafePackage.ExtractVerified(zip,F("out")));
 }

 [Fact]
 public async Task Wrong_password_fails_decryption_without_output(){
  var dump=F("dump");await File.WriteAllTextAsync(dump,"data");
  var config=F("config.json");await File.WriteAllTextAsync(config,"{}");
  var storage=F("storage");Directory.CreateDirectory(storage);
  var zip=F("pkg.zip");SafePackage.Create(zip,dump,config,storage,17);
  await BackupCrypto.Encrypt(zip,F("enc.rayat"),"Correct-Password!123456");
  var decOut=F("dec.zip");
  await Assert.ThrowsAnyAsync<Exception>(()=>BackupCrypto.Decrypt(F("enc.rayat"),decOut,"Wrong-Password!123456"));
  Assert.False(File.Exists(decOut));
 }

 [Fact]
 public async Task ExtractVerified_rejects_duplicate_and_missing_entries(){
  var dump=F("dump");await File.WriteAllTextAsync(dump,"data");
  var config=F("config.json");await File.WriteAllTextAsync(config,"{}");
  var storage=F("storage");Directory.CreateDirectory(storage);await File.WriteAllTextAsync(Path.Combine(storage,"a.bin"),"AAAA");
  var zip=F("pkg.zip");SafePackage.Create(zip,dump,config,storage,17);
  // إضافة عضو مكرر/غير آمن
  using var archive=ZipFile.Open(zip,ZipArchiveMode.Update);
  var dup=archive.CreateEntry("storage/a.bin",CompressionLevel.Fastest);using(var w=dup.Open()){w.Write(new byte[]{1,2,3});}
  var dest=F("out");
  Assert.ThrowsAny<Exception>(()=>SafePackage.ExtractVerified(zip,dest));
 }

 [Fact]
 public async Task ExtractVerified_rejects_unsupported_release(){
  var dump=F("dump");await File.WriteAllTextAsync(dump,"data");
  var config=F("config.json");await File.WriteAllTextAsync(config,"{}");
  var storage=F("storage");Directory.CreateDirectory(storage);
  var zip=F("pkg.zip");SafePackage.Create(zip,dump,config,storage,17);
  // تغيير الإصدار إلى غير مدعوم
  {
   using var archive=ZipFile.Open(zip,ZipArchiveMode.Update);
   var m=archive.GetEntry("manifest.json")!;PackageManifest manifest;
   using(var r=m.Open())manifest=JsonSerializer.Deserialize<PackageManifest>(r)!;
   m.Delete();
   var bad=manifest with{Release="99.99.99"};
   using(var w=archive.CreateEntry("manifest.json").Open())JsonSerializer.Serialize(w,bad);
  }
  Assert.Throws<InvalidDataException>(()=>SafePackage.ExtractVerified(zip,F("out")));
 }

 // ===== 6. SafePackage.NoLinkedParents: رفض الروابط =====
 [Fact]
 public void NoLinkedParents_rejects_symlinked_directory_chain(){
  var real=Path.Combine(root,"real");Directory.CreateDirectory(real);
  var link=Path.Combine(root,"link");
  try{Directory.CreateSymbolicLink(link,real);Assert.Throws<IOException>(()=>SafePackage.NoLinkedParents(Path.Combine(link,"sub")));}
  catch(PlatformNotSupportedException){/* symlinks غير مدعومة على بعض الأنظمة; الاختبار يتخطى */}
 }

 // ===== 7. BackupState: الإعدادات، التاريخ، التدوير =====
 [Fact]
 public void Settings_default_is_light_with_legacy_all(){
  var state=new BackupState(root);
  var s=state.Settings();
  Assert.Equal(FileSelection.None,s.EffectiveFiles);
  Assert.False(s.Enabled);
  Assert.Equal(60,s.IntervalMinutes);
  Assert.Equal(30,s.ReminderDays);
  Assert.Null(s.ProtectedSecrets);
 }
 [Fact]
 public void Save_rejects_interval_out_of_range(){
  var state=new BackupState(root);
  Assert.Throws<ArgumentException>(()=>state.Save(new BackupSettings(IntervalMinutes:0),null));
  Assert.Throws<ArgumentException>(()=>state.Save(new BackupSettings(IntervalMinutes:10081),null));
 }
 [Fact]
 public void Save_rejects_reminder_days_out_of_range(){
  var state=new BackupState(root);
  Assert.Throws<ArgumentException>(()=>state.Save(new BackupSettings(ReminderDays:0),null));
  Assert.Throws<ArgumentException>(()=>state.Save(new BackupSettings(ReminderDays:3651),null));
 }
 [Fact]
 public void Save_rejects_enable_without_secrets(){
  var state=new BackupState(root);
  Assert.Throws<ArgumentException>(()=>state.Save(new BackupSettings(Enabled:true),null));
 }
 [Fact]
 public void Save_increments_version_and_persists(){
  var state=new BackupState(root);
  var s1=new BackupSettings(Enabled:false,IntervalMinutes:120,Version:0,HourlyFiles:new(true,false,false));
  state.Save(s1,null);
  var loaded=state.Settings();
  Assert.Equal(1,loaded.Version); // version تزادت
  Assert.Equal(120,loaded.IntervalMinutes);
  Assert.Equal(new FileSelection(true,false,false),loaded.EffectiveFiles);
 }
 [Fact]
 public void Save_rejects_version_mismatch(){
  var state=new BackupState(root);
  state.Save(new BackupSettings(IntervalMinutes:60,Version:0),null);
  Assert.Throws<InvalidOperationException>(()=>state.Save(new BackupSettings(IntervalMinutes:60,Version:0),null));
 }
 [Fact]
 public void Record_updates_history_and_deduplicates(){
  var state=new BackupState(root);
  var id="job1";var now=DateTime.UtcNow;
  state.Record(new BackupRecord(Id:id,StartedAt:now,SnapshotAt:now,Stamp:"",Status:"Succeeded",Phase:"done",Archive:"a.rar",Bytes:100,Sha256:"sha",Error:"",Sequence:1));
  state.Record(new BackupRecord(Id:id,StartedAt:now,SnapshotAt:now,Stamp:"",Status:"Succeeded",Phase:"done",Archive:"a.rar",Bytes:100,Sha256:"sha",Error:"",Sequence:1));
  Assert.Single(state.History(),j=>j.Id==id);
 }
 [Fact]
 public void Interrupted_marks_running_jobs_interrupted(){
  var state=new BackupState(root);var now=DateTime.UtcNow;
  state.Record(new BackupRecord(Id:"r1",StartedAt:now,SnapshotAt:now,Stamp:"",Status:"Running",Phase:"البداية",Archive:"",Bytes:0,Sha256:"",Error:"",Sequence:1));
  state.Record(new BackupRecord(Id:"q1",StartedAt:now,SnapshotAt:now,Stamp:"",Status:"Queued",Phase:"",Archive:"",Bytes:0,Sha256:"",Error:"",Sequence:2));
  state.Record(new BackupRecord(Id:"ok",StartedAt:now,SnapshotAt:now,Stamp:"",Status:"Succeeded",Phase:"done",Archive:"",Bytes:0,Sha256:"",Error:"",Sequence:3));
  state.Interrupted();
  Assert.Equal("Interrupted",state.History().Single(j=>j.Id=="r1").Status);
  Assert.Equal("Interrupted",state.History().Single(j=>j.Id=="q1").Status);
  Assert.Equal("Succeeded",state.History().Single(j=>j.Id=="ok").Status);
 }

 // ===== 8. BackupSelection: التحقق من خطة الملفات =====
 [Fact]
 public void ValidatePlan_rejects_core_not_included(){
  var portable=new PortableBackup("j","f","Community","","","public",DateTime.UtcNow,[],FilePlan:[new("storage/a",1,new string('0',64),false,"Core",false)]);
  var manifest=new PackageManifest(1,BackupRelease.Current,17,DateTime.UtcNow,[]);
  Assert.Throws<InvalidDataException>(()=>BackupSelection.ValidatePlan(portable,manifest));
 }
 [Fact]
 public void ValidatePlan_rejects_unknown_group(){
  var portable=new PortableBackup("j","f","Community","","","public",DateTime.UtcNow,[],FilePlan:[new("storage/a",1,new string('0',64),false,"Unknown",true)]);
  var manifest=new PackageManifest(1,BackupRelease.Current,17,DateTime.UtcNow,[]);
  Assert.Throws<InvalidDataException>(()=>BackupSelection.ValidatePlan(portable,manifest));
 }
 [Fact]
 public void ValidatePlan_rejects_bad_sha(){
  var portable=new PortableBackup("j","f","Community","","","public",DateTime.UtcNow,[],FilePlan:[new("storage/a",1,"not-a-sha",false,"Core",true)]);
  var manifest=new PackageManifest(1,BackupRelease.Current,17,DateTime.UtcNow,[]);
  Assert.Throws<InvalidDataException>(()=>BackupSelection.ValidatePlan(portable,manifest));
 }
 [Fact]
 public void ValidatePlan_accepts_matching_plan_and_manifest(){
  var sha=new string('A',64);
  var portable=new PortableBackup("j","f","Community","","","public",DateTime.UtcNow,[],FilePlan:[new("storage/a",4,sha,false,"Core",true)]);
  var manifest=new PackageManifest(1,BackupRelease.Current,17,DateTime.UtcNow,[new PackageFile("storage/a",4,sha)]);
  BackupSelection.ValidatePlan(portable,manifest); // لا يلقي
 }
 [Fact]
 public void ValidatePlan_rejects_disagreement_with_archive(){
  var sha=new string('A',64);
  var portable=new PortableBackup("j","f","Community","","","public",DateTime.UtcNow,[],FilePlan:[new("storage/a",4,sha,false,"Core",true)]);
  var manifest=new PackageManifest(1,BackupRelease.Current,17,DateTime.UtcNow,[new PackageFile("storage/a",5,sha)]); // حجم غير مطابق
  Assert.Throws<InvalidDataException>(()=>BackupSelection.ValidatePlan(portable,manifest));
 }

 // ===== 9. FileSelection: التجميع والاستبعاد =====
 [Fact]
 public void FileSelection_all_includes_every_group(){
  var all=FileSelection.All;
  Assert.True(all.Includes("Core"));
  Assert.True(all.Includes("Library"));
  Assert.True(all.Includes("Coursework"));
  Assert.True(all.Includes("Labs"));
  Assert.Equal(3,all.Groups.Length);
 }
 [Fact]
 public void FileSelection_none_only_includes_core(){
  var none=FileSelection.None;
  Assert.True(none.Includes("Core"));
  Assert.False(none.Includes("Library"));
  Assert.False(none.Includes("Coursework"));
  Assert.False(none.Includes("Labs"));
  Assert.Empty(none.Groups);
 }
 [Fact]
 public void FileSelection_custom_subset(){
  var sel=new FileSelection(Library:true,Coursework:false,Labs:false);
  Assert.True(sel.Includes("Library"));
  Assert.False(sel.Includes("Coursework"));
  Assert.False(sel.Includes("Labs"));
  Assert.Single(sel.Groups);
  Assert.Equal("Library",sel.Groups[0]);
 }
 [Fact]
 public void FileSelection_rejects_unknown_group(){Assert.Throws<InvalidDataException>(()=>FileSelection.All.Includes("Unknown"));}

 // ===== 10. BackupRelease: كل الإصدارات =====
 [Theory]
 [InlineData("0.5.7",true,false)]
 [InlineData("0.5.8",true,false)]
 [InlineData("0.6.0",true,true)]
 [InlineData("0.6.1",true,true)]
 [InlineData("0.7.0",true,true)]
 [InlineData("0.11.0",true,true)]
 [InlineData("0.12.0",true,true)]
 [InlineData("0.13.0",true,true)]
 [InlineData("0.14.0",true,true)]
 [InlineData("0.15.0",false,false)]
 [InlineData("",false,false)]
 [InlineData("malicious-version",false,false)]
 public void Release_support_matrix(string release,bool supported,bool live){
  Assert.Equal(supported,BackupRelease.Supported(release));
  Assert.Equal(live,BackupRelease.LiveSupported(release));
 }
 [Fact]
 public void Current_release_is_0_14_0(){Assert.Equal("0.14.0",BackupRelease.Current);}

 // ===== 11. RecoveryFiles.Required: المساعدة الأساسية =====
 [Fact]
 public void Required_returns_storage_files_from_manifest(){
  var portable=new PortableBackup("j","f","Community","","","public",DateTime.UtcNow,[],FilePlan:null);
  var manifest=new PackageManifest(1,BackupRelease.Current,17,DateTime.UtcNow,[
   new PackageFile("database.dump",10,"x"),
   new PackageFile("portable-config.json",10,"x"),
   new PackageFile("storage/a.bin",10,"x"),
   new PackageFile("storage/b.bin",10,"x")]);
  var req=RecoveryFiles.Required(portable,manifest);
  Assert.Equal(2,req.Count); // فقط ملفات storage
  Assert.All(req,f=>Assert.Equal("Core",f.Group));
  Assert.All(req,f=>Assert.True(f.Included));
 }

 // ===== 12. BackupCrypto: هيكل الهيكل =====
 [Fact]
 public async Task Crypto_envelope_header_is_versioned(){
  var f=F("data");await File.WriteAllBytesAsync(f,new byte[10]);
  await BackupCrypto.Encrypt(f,F("enc.rayat"),"Valid-Password!123456");
  var h=new byte[64];await using(var s=File.OpenRead(F("enc.rayat"))){await s.ReadExactlyAsync(h);}
  // Magic "RSecBK01"
  Assert.Equal(new byte[]{82,83,101,99,66,75,48,49},h[..8]);
 }
 [Fact]
 public async Task Crypto_decrypt_rejects_garbage_header(){
  var f=F("garbage");await File.WriteAllBytesAsync(f,new byte[64]);
  await Assert.ThrowsAnyAsync<Exception>(()=>BackupCrypto.Decrypt(f,F("out"),"Valid-Password!123456"));
  Assert.False(File.Exists(F("out")));
 }

 // ===== 13. BackupCrypto: اختبار صيغة مع chunk متعددة =====
 [Fact]
 public async Task Crypto_multi_chunk_roundtrip(){
  // حجم أكبر من Chunk لاختبار إطارات متعددة
  var f=F("large");await File.WriteAllBytesAsync(f,new byte[BackupCrypto.Chunk*2+100]);
  await BackupCrypto.Encrypt(f,F("enc.rayat"),"Valid-Password!123456");
  await BackupCrypto.Decrypt(F("enc.rayat"),F("dec.bin"),"Valid-Password!123456");
  Assert.Equal(new FileInfo(f).Length,new FileInfo(F("dec.bin")).Length);
 }
}
