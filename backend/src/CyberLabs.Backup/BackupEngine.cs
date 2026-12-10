using CyberLabs.Transfer;
namespace CyberLabs.Backup;
public sealed class BackupEngine(BackupState state) {
 public async Task<BackupRecord> Create(string connection,string schema,string storage,PortableBackup portable,BackupSettings settings,BackupSecrets secrets,CancellationToken ct=default,Func<Task>? afterSnapshotForTest=null){
  using var heavy=await CyberLabs.Infrastructure.ResourceBudget.Enter(ct);
  BackupCrypto.Password(secrets.InnerPassword);_ = BackupTools.RarPassword(secrets.RarPrefix,"20260101_000000");
  foreach(var p in new[]{settings.RarPath,Path.Combine(settings.PgBin,"pg_dump"+(OperatingSystem.IsWindows()?".exe":""))})if(!Path.IsPathRooted(p)||!File.Exists(p))throw new FileNotFoundException("Configure absolute paths to installed RAR and PostgreSQL tools.");
  if(!Directory.Exists(storage))throw new DirectoryNotFoundException("Storage is missing.");
  var storageFull=Path.GetFullPath(storage).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;foreach(var p in new[]{state.Vault,state.Archives,state.Work})if((p+Path.DirectorySeparatorChar).StartsWith(storageFull,StringComparison.OrdinalIgnoreCase)||storageFull.StartsWith(p+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Backup folders and teaching storage must not overlap.");
  // A cross-process file lock complements the application's one-instance DB lease.
  using var lease=new FileStream(Path.Combine(state.Control,"job.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
  var id=Guid.NewGuid().ToString("N");var work=Path.Combine(state.Work,id);BackupState.PrivateDirectory(work);var job=new BackupRecord(id,DateTime.UtcNow,null,"","Running","بدء الفحص","",0,"","",0,Sequence:state.History().Select(x=>x.Sequence).DefaultIfEmpty().Max()+1,IncludedGroups:settings.EffectiveFiles,Kind:settings.EffectiveFiles.Any?"WithFiles":"Light");state.Record(job);
  void Stage(string stage){job=job with{Phase=stage};state.Record(job);}
  try{
   var available=new DriveInfo(Path.GetPathRoot(work)!).AvailableFreeSpace;
   // Conservative initial floor. Actual writes still fail safely on later exhaustion.
   if(available<512L*1024*1024)throw new IOException("Less than 512MiB free; old backups retained.");
   var result=await LiveSnapshot.Capture(connection,schema,storage,work,portable with{IntervalMinutes=settings.IntervalMinutes},Path.Combine(settings.PgBin,"pg_dump"+(OperatingSystem.IsWindows()?".exe":"")),Stage,ct,afterSnapshotForTest,settings.EffectiveFiles);
   var stamp=BackupTools.Stamp(result.Time);var filename="RayatSecure_"+stamp+"_"+id[..8]+".rar";var innerName=Path.GetFileNameWithoutExtension(filename)+".rayat";var inner=Path.Combine(work,innerName);var archive=Path.Combine(work,filename);
   job=job with{SnapshotAt=result.Time,Stamp=stamp,Archive=filename,Files=result.Files,OmittedFiles=result.OmittedFiles};Stage("تشفير الحزمة الداخلية");await BackupCrypto.Encrypt(Path.Combine(work,"payload.zip"),inner,secrets.InnerPassword,ct);
   Stage("اختبار فك الحماية الداخلية");var verified=Path.Combine(work,"verified.zip");await BackupCrypto.Decrypt(inner,verified,secrets.InnerPassword,ct);if(await BackupTools.Hash(verified,ct)!=await BackupTools.Hash(Path.Combine(work,"payload.zip"),ct))throw new InvalidDataException("Inner round-trip mismatch.");File.Delete(verified);
   Stage("إنشاء RAR المشفر");var password=BackupTools.RarPassword(secrets.RarPrefix,stamp);await BackupTools.RarCreate(settings.RarPath,archive,inner,password,ct);Stage("اختبار RAR ومطابقة الحزمة");await BackupTools.RarTest(settings.RarPath,archive,password,ct);var extracted=Path.Combine(work,"rar-check.rayat");await BackupTools.RarRead(settings.RarPath,archive,password,innerName,extracted,ct);if(await BackupTools.Hash(extracted,ct)!=await BackupTools.Hash(inner,ct))throw new InvalidDataException("RAR member mismatch.");File.Delete(extracted);
   using(var durable=new FileStream(archive,FileMode.Open,FileAccess.ReadWrite,FileShare.Read))durable.Flush(true);var innerHash=await BackupTools.Hash(inner,ct);var hash=await BackupTools.Hash(archive,ct);var bytes=new FileInfo(archive).Length;ct.ThrowIfCancellationRequested();Stage("اعتماد النسخة المكتملة");
   // Archive first: a crash at this point leaves an extra intact orphan, never a lost old backup.
   File.Move(archive,Path.Combine(state.Archives,filename));
   var pendingInner=Path.Combine(state.Vault,id+".partial");File.Move(inner,pendingInner);File.Move(pendingInner,Path.Combine(state.Vault,innerName),false);
   job=job with{Status="Succeeded",Phase=result.OmittedFiles>0?"نسخة جزئية سليمة — تحتاج ملفات مساعدة للاستعادة الكاملة":"مكتملة — اجتازت فحص الطبقتين؛ اختبار استعادة القاعدة إجراء مستقل",Bytes=bytes,Sha256=hash,InnerFile=innerName,InnerSha256=innerHash};state.Record(job);
   try{state.Rotate();}catch{job=job with{Error="النسخة الجديدة سليمة، لكن تعذر تنظيف الأرشيفات القديمة. لم نحذف ملفًا غير مطابق."};state.Record(job);}return job;
  }catch(Exception e){job=job with{Status=ct.IsCancellationRequested?"Interrupted":"Failed",Phase="فشل أثناء: "+job.Phase,Error=e is BackupFaultException fault?fault.Code+": "+fault.Message:"فشلت العملية بأمان ("+e.GetType().Name+"). افحص مساحة القرص والأدوات والصلاحيات. النسخ السابقة محفوظة."};state.Record(job);throw;}
  finally{try{Directory.Delete(work,true);}catch{/* Private incomplete work is retained for operator review; never delete storage. */}}
 }
}
