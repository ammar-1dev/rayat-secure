using System.Data;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CyberLabs.Infrastructure;
using CyberLabs.Transfer;
using Npgsql;
namespace CyberLabs.Backup;
public record PortableBackup(string JwtKey,string FlagKey,string QuestPdfLicense,string SourceOrigin,string SourceConnectionString,string Schema,DateTime SnapshotUtc,Dictionary<string,long> TableCounts,int IntervalMinutes=60,List<PlannedFile>? FilePlan=null);
public record CapturedFile(string Relative,long Bytes,string? Sha256,bool Prefix=false,string Group="Core");
public static class LiveSnapshot {
 static string Q(string x)=>"\""+x.Replace("\"","\"\"")+"\"";
 public static async Task<(DateTime Time,int Major,int Files,long Bytes,int OmittedFiles)> Capture(string connection,string schema,string storage,string work,PortableBackup portable,string pgDump,Action<string> stage,CancellationToken ct,Func<Task>? afterSnapshotForTest=null,FileSelection? selection=null){
  selection??=FileSelection.All;
  if(schema is not ("public" or "cyberlabs"))throw new InvalidDataException("Schema.");
  SafePackage.NoLinkedParents(storage);using var fence=BackupFileFence.Begin();
  var cs=new NpgsqlConnectionStringBuilder(connection){Pooling=false,SearchPath=schema};await using var c=new NpgsqlConnection(cs.ConnectionString);await c.OpenAsync(ct);await using var tx=await c.BeginTransactionAsync(IsolationLevel.RepeatableRead,ct);
  await new NpgsqlCommand("SET TRANSACTION READ ONLY",c,tx).ExecuteNonQueryAsync(ct);
  string snapshot;DateTime time;int major;
  await using(var cmd=new NpgsqlCommand("SELECT pg_export_snapshot(),clock_timestamp(),current_setting('server_version_num')::int/10000",c,tx))await using(var r=await cmd.ExecuteReaderAsync(ct)){await r.ReadAsync(ct);snapshot=r.GetString(0);time=r.GetDateTime(1);major=r.GetInt32(2);}
  if(major is <13 or >18)throw new InvalidDataException("PostgreSQL major unsupported.");
  var files=new List<CapturedFile>();
  async Task Read(string sql,Func<NpgsqlDataReader,CapturedFile> map){await using var cmd=new NpgsqlCommand(sql,c,tx);await using var r=await cmd.ExecuteReaderAsync(ct);while(await r.ReadAsync(ct))files.Add(map(r));}
  stage("فهرسة ملفات نقطة الاستعادة");
  await Read("SELECT \"StorageKey\",\"Bytes\",\"Sha256\",\"Purpose\" FROM \"Assets\" WHERE NOT \"Deleted\"",r=>new(r.GetString(0),r.GetInt64(1),r.GetString(2),false,BackupSelection.AssetGroup(r.GetString(3))));
  await Read("SELECT \"Id\",\"Bytes\" FROM \"CaptchaImages\"",r=>new("captcha/"+r.GetGuid(0)+".webp",r.GetInt64(1),null));
  await Read("SELECT \"Id\",\"Received\",\"Sha256\",\"State\" FROM \"LibraryUploads\" WHERE \"State\"<>'Cancelled' AND \"Received\">0",r=>new("library/"+r.GetGuid(0)+".bin",r.GetInt64(1),r.GetString(3)=="Ready"?r.GetString(2):null,r.GetString(3)=="Uploading","Library"));
  await Read("SELECT u.\"Id\",u.\"Received\",s.\"Sha256\",u.\"State\" FROM \"CourseworkUploads\" u LEFT JOIN \"CourseworkSubmissions\" s ON s.\"UploadId\"=u.\"Id\" WHERE u.\"State\"<>'Cancelled' AND u.\"Received\">0",r=>new("assignments/uploads/"+r.GetGuid(0)+".bin",r.GetInt64(1),r.IsDBNull(2)?null:r.GetString(2),r.GetString(3)=="Uploading","Coursework"));
  await Read("SELECT \"StorageKey\",\"Bytes\",\"Sha256\" FROM \"CourseworkExports\" WHERE \"Status\"='Ready' AND \"StorageKey\"<>''",r=>new("assignments/exports/"+r.GetString(0),r.GetInt64(1),r.GetString(2),false,"Coursework"));
  if(files.Count>99990||files.Sum(f=>f.Bytes)>SafePackage.MaxTotalBytes)throw new InvalidDataException("Backup size/file limit.");
  await using(var sizeCommand=new NpgsqlCommand("SELECT pg_database_size(current_database())",c,tx)){
   var dbBytes=Convert.ToInt64(await sizeCommand.ExecuteScalarAsync(ct));var required=checked(6*(files.Where(f=>selection.Includes(f.Group)).Sum(f=>f.Bytes)+dbBytes)+1024L*1024*1024);
   var free=new DriveInfo(Path.GetPathRoot(work)!).AvailableFreeSpace;if(free<required)throw new BackupFaultException("SPACE_ESTIMATE",$"المساحة الحرة {free/1073741824.0:F1} GiB؛ التقدير الاحترازي للعمل {required/1073741824.0:F1} GiB. حرر مساحة خارج بيانات المنصة أو وفر قرصًا أكبر. لم نحذف نسخًا سليمة لبدء محاولة جديدة.");
  }
  var tables=new List<string>();await using(var cmd=new NpgsqlCommand("SELECT tablename FROM pg_tables WHERE schemaname=@s ORDER BY tablename",c,tx)){cmd.Parameters.AddWithValue("s",schema);await using var r=await cmd.ExecuteReaderAsync(ct);while(await r.ReadAsync(ct))tables.Add(r.GetString(0));}
  var counts=new Dictionary<string,long>();foreach(var t in tables){await using var cmd=new NpgsqlCommand("SELECT count(*) FROM "+Q(schema)+"."+Q(t),c,tx);counts[t]=Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));}
  if(afterSnapshotForTest!=null)await afterSnapshotForTest();
  stage("تصدير قاعدة البيانات أثناء استمرار الاستخدام");
  await BackupTools.Run(pgDump,["--format=custom","--no-owner","--no-privileges","--lock-wait-timeout=10000","--snapshot",snapshot,"--schema="+schema,"--strict-names","--file",Path.Combine(work,"database.dump")],cs,ct:ct);
  await tx.CommitAsync(ct); // Release the MVCC snapshot promptly; pinned immutable files remain protected.
  var cfg=portable with{Schema=schema,SnapshotUtc=time,TableCounts=counts};var plan=new List<PlannedFile>();
  stage("نسخ الملفات المثبتة والتحقق من بصماتها");
  var entries=new List<PackageFile>();var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);long total=0;
  await using(var output=new FileStream(Path.Combine(work,"payload.zip"),FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,true)){
   using var zip=new ZipArchive(output,ZipArchiveMode.Create,true);
   async Task Add(string name,string source,long bytes,string? expected,bool prefix){
    if(!SafePackage.SafePath(name)||!names.Add(name)||bytes<0)throw new InvalidDataException("Invalid source entry.");SafePackage.NoLinkedParents(Path.GetDirectoryName(source)!);if((File.GetAttributes(source)&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked source refused.");
    await using var input=new FileStream(source,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete,81920,true);if(input.Length<bytes||!prefix&&input.Length!=bytes)throw new InvalidDataException("Source size changed.");
    var entry=zip.CreateEntry(name,CompressionLevel.Fastest);await using var dst=entry.Open();using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);var b=new byte[131072];long left=bytes;
    while(left>0){if(left% (32L*1024*1024)<131072)DiskBudget.Ensure(work);var n=await input.ReadAsync(b.AsMemory(0,(int)Math.Min(left,b.Length)),ct);if(n==0)throw new EndOfStreamException();await dst.WriteAsync(b.AsMemory(0,n),ct);hash.AppendData(b,0,n);left-=n;}
    var digest=Convert.ToHexString(hash.GetHashAndReset());if(!string.IsNullOrEmpty(expected)&&!digest.Equals(expected,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Stored file hash mismatch.");entries.Add(new(name,bytes,digest));total=checked(total+bytes);if(total>SafePackage.MaxTotalBytes)throw new InvalidDataException("Payload size limit.");
   }
   foreach(var name in new[]{"database.dump"}){var source=Path.Combine(work,name);await Add(name,source,new FileInfo(source).Length,null,false);}
   foreach(var f in files.OrderBy(x=>x.Relative,StringComparer.Ordinal)){var source=Path.GetFullPath(Path.Combine(storage,f.Relative));if(!source.StartsWith(Path.GetFullPath(storage).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Unsafe source.");var name="storage/"+f.Relative.Replace('\\','/');if(selection.Includes(f.Group)){await Add(name,source,f.Bytes,f.Sha256,f.Prefix);plan.Add(new(name,f.Bytes,entries[^1].Sha256,f.Prefix,f.Group,true));}else{var hash=f.Sha256;if(string.IsNullOrEmpty(hash)){SafePackage.NoLinkedParents(Path.GetDirectoryName(source)!);if((File.GetAttributes(source)&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked source refused.");await using var input=new FileStream(source,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete,131072,true);if(input.Length<f.Bytes||!f.Prefix&&input.Length!=f.Bytes)throw new InvalidDataException("Omitted file size mismatch.");using var hasher=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);var buffer=new byte[131072];long left=f.Bytes;while(left>0){int n=await input.ReadAsync(buffer.AsMemory(0,(int)Math.Min(left,buffer.Length)),ct);if(n==0)throw new EndOfStreamException();hasher.AppendData(buffer,0,n);left-=n;}hash=Convert.ToHexString(hasher.GetHashAndReset());}plan.Add(new(name,f.Bytes,hash,f.Prefix,f.Group,false));}}
   var configPath=Path.Combine(work,"portable-config.json");await File.WriteAllTextAsync(configPath,JsonSerializer.Serialize(cfg with{FilePlan=plan}),ct);await Add("portable-config.json",configPath,new FileInfo(configPath).Length,null,false);
   var manifest=new PackageManifest(1,BackupRelease.Current,major,time,entries);BackupSelection.ValidatePlan(cfg with{FilePlan=plan},manifest);await using(var m=zip.CreateEntry("manifest.json").Open())await JsonSerializer.SerializeAsync(m,manifest,cancellationToken:ct);
  }
  return(time,major,entries.Count,total,plan.Count(f=>!f.Included));
 }
}
