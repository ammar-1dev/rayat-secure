using System.Security.Cryptography;
using System.Text.Json;
using Npgsql;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using CyberLabs.Transfer;
namespace CyberLabs.Backup;
public record RecoveryResult(string Mode,string Database,string Location,int Files,int Tables,DateTime SnapshotUtc,bool Complete=true,int MissingFiles=0,string? MissingReport=null,int SupplementedFiles=0);
public static class RecoveryEngine {
 static string Q(string v)=>"\""+v.Replace("\"","\"\"")+"\"";
 public static async Task<RecoveryResult> Run(string mode,string root,string archive,string innerPassword,string rarPrefix,string rar,string pgBin,string pgUser,int pgPort,string pgPassword,string? originalStamp=null,CancellationToken ct=default,IReadOnlyList<SupplementArchive>? supplements=null){
  if(mode is not ("verify" or "test" or "restore"))throw new ArgumentException("Mode.");root=Path.GetFullPath(root);SafePackage.NoLinkedParents(root);SafePackage.NoLinkedParents(Path.GetDirectoryName(Path.GetFullPath(archive))!);
  if(!File.Exists(archive)||(File.GetAttributes(archive)&FileAttributes.ReparsePoint)!=0)throw new IOException("Trusted, regular archive required.");
  var cfgPath=Path.Combine(root,"runtime","appsettings.Local.json");if(mode=="restore"&&File.Exists(cfgPath))throw new InvalidOperationException("Restore requires a NEW unconfigured project folder; no existing configuration is overwritten.");
  var control=Path.Combine(root,".local","recovery");BackupState.PrivateDirectory(control);using var single=new FileStream(Path.Combine(control,"recovery.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
  var work=Path.Combine(control,"work-"+Guid.NewGuid().ToString("N"));BackupState.PrivateDirectory(work);var payload=Path.Combine(work,"payload");
  try {
   var manifest=await RecoveryFiles.Open(archive,innerPassword,rarPrefix,rar,originalStamp,work,payload,ct);
   var portable=JsonSerializer.Deserialize<PortableBackup>(await File.ReadAllTextAsync(Path.Combine(payload,"portable-config.json"),ct))??throw new InvalidDataException();
   if(portable.Schema is not ("public" or "cyberlabs")||portable.JwtKey.Length<48||portable.FlagKey.Length<48||portable.TableCounts==null||portable.TableCounts.Count>500||portable.QuestPdfLicense is not ("Community" or "Professional" or "Enterprise"))throw new InvalidDataException("Portable settings invalid.");
   var initialMissing=portable.FilePlan?.Count(f=>!f.Included)??0;
   var missing=await RecoveryFiles.Complete(portable,manifest,payload,work,rar,innerPassword,rarPrefix,supplements,ct);
   string? missingReport=null;if(missing.Count>0){missingReport=Path.Combine(control,"missing-files-"+Guid.NewGuid().ToString("N")+".json");await File.WriteAllTextAsync(missingReport,JsonSerializer.Serialize(new{release=BackupRelease.Current,source=Path.GetFileName(archive),snapshot=portable.SnapshotUtc,complete=false,missingCount=missing.Count,groups=missing.GroupBy(f=>f.Group).ToDictionary(g=>g.Key,g=>g.Count()),files=missing},new JsonSerializerOptions{WriteIndented=true}),ct);BackupState.ProtectFile(missingReport);}
   if(mode=="verify")return new(mode,"","",manifest.Files.Count,portable.TableCounts.Count,portable.SnapshotUtc,missing.Count==0,missing.Count,missingReport,initialMissing-missing.Count);
   if(missing.Count>0)throw new IncompleteBackupException(missing.Count,missingReport!); // No database connection or new role exists yet.
   if(!BackupRelease.RuntimeMatches(Path.Combine(root,"runtime","CyberLabs.Api.dll")))throw new InvalidOperationException("Destination requires the complete application runtime matching this recovery tool.");
   if(pgPort is <1 or >65535||string.IsNullOrWhiteSpace(pgUser)||string.IsNullOrEmpty(pgPassword))throw new ArgumentException("Local PostgreSQL administrator input required.");
   var admin=new NpgsqlConnectionStringBuilder{Host="127.0.0.1",Port=pgPort,Database="postgres",Username=pgUser,Password=pgPassword,Pooling=false,SslMode=SslMode.Prefer};await using var c=new NpgsqlConnection(admin.ConnectionString);await c.OpenAsync(ct);
   int major;await using(var cmd=new NpgsqlCommand("SELECT current_setting('server_version_num')::int/10000",c))major=Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));if(major<manifest.PostgreSqlMajor||major>18)throw new InvalidOperationException("Local PostgreSQL major must match or be newer, at most18.");
   var suffix=DateTime.UtcNow.ToString("yyyyMMddHHmmss")+"_"+Guid.NewGuid().ToString("N")[..8];var database="rayat_"+(mode=="test"?"test_":"restore_")+suffix;var role="rayat_copy_"+suffix;var rolePassword=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
   var location=Path.Combine(root,".local",database);BackupState.PrivateDirectory(location);var storage=Path.Combine(location,"storage");
   var appCs=new NpgsqlConnectionStringBuilder{Host="127.0.0.1",Port=pgPort,Database=database,Username=role,Password=rolePassword,Pooling=false,SearchPath=portable.Schema,SslMode=SslMode.Prefer};
   // Write private recovery information BEFORE creating resources. On failure retain only this NEW database for diagnosis.
   var config=new {Database=new{Schema=portable.Schema},ConnectionStrings=new{Database=appCs.ConnectionString},Jwt=new{Key=portable.JwtKey},Security=new{FlagKey=portable.FlagKey},Reports=new{QuestPdfLicense=portable.QuestPdfLicense},Storage=new{Root=storage},Cloud=new{Enabled=false},Backup=new{ProjectRoot=root},AllowedHosts="*",Setup=new{PgPort=pgPort,Database=database,Username=role,InstallationMode="Recovery-0.6.1",Complete=true}};
   var configFile=Path.Combine(location,"appsettings.recovered.json");await File.WriteAllTextAsync(configFile,JsonSerializer.Serialize(config,new JsonSerializerOptions{WriteIndented=true}),ct);
   var journal=Path.Combine(location,"recovery-status.json");await File.WriteAllTextAsync(journal,JsonSerializer.Serialize(new{status="Incomplete",database,role,source=Path.GetFileName(archive),snapshot=portable.SnapshotUtc}),ct);
   await using(var cmd=new NpgsqlCommand("CREATE ROLE "+Q(role)+" LOGIN PASSWORD '"+rolePassword+"' NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION",c))await cmd.ExecuteNonQueryAsync(ct);
   await using(var cmd=new NpgsqlCommand("CREATE DATABASE "+Q(database)+" OWNER "+Q(role)+" TEMPLATE template0 ENCODING 'UTF8'",c))await cmd.ExecuteNonQueryAsync(ct);
   var restoreTool=Path.Combine(pgBin,"pg_restore"+(OperatingSystem.IsWindows()?".exe":""));var restoreArgs=new List<string>{"--dbname",database,"--no-owner","--no-privileges","--exit-on-error","--single-transaction"};
   if(portable.Schema=="public"){
    using var toc=new MemoryStream();await BackupTools.Run(restoreTool,["--list",Path.Combine(payload,"database.dump")],ct:ct,output:toc);
    var lines=System.Text.Encoding.UTF8.GetString(toc.ToArray()).Split('\n');var filtered=lines.Where(l=>!System.Text.RegularExpressions.Regex.IsMatch(l,@"^\d+;\s+\d+\s+\d+\s+SCHEMA\s+-\s+public\s"));
    var list=Path.Combine(work,"restore.list");await File.WriteAllLinesAsync(list,filtered,new System.Text.UTF8Encoding(false),ct);restoreArgs.AddRange(["--use-list",list]);
   }
   restoreArgs.Add(Path.Combine(payload,"database.dump"));await BackupTools.Run(restoreTool,restoreArgs,appCs,ct:ct);
   await using(var target=new NpgsqlConnection(appCs.ConnectionString)){
    await target.OpenAsync(ct);
    foreach(var (table,count) in portable.TableCounts){if(table.Length>128||!System.Text.RegularExpressions.Regex.IsMatch(table,@"^[A-Za-z_][A-Za-z0-9_]*$"))throw new InvalidDataException("Invalid inventory table.");await using var cmd=new NpgsqlCommand("SELECT count(*) FROM "+Q(portable.Schema)+"."+Q(table),target);if(Convert.ToInt64(await cmd.ExecuteScalarAsync(ct))!=count)throw new InvalidDataException("Restored table count mismatch.");}
    // Compare the original snapshot first, then add 0.7 schema objects in this NEW database.
    await using(var upgrade=new AppDb(new DbContextOptionsBuilder<AppDb>().UseNpgsql(appCs.ConnectionString,n=>n.MigrationsHistoryTable("__EFMigrationsHistory",portable.Schema)).Options))await upgrade.Database.MigrateAsync(ct);
    // Security state cannot be replayed as live sessions. Preserve study and submission records.
    await using var tx=await target.BeginTransactionAsync(ct);await using var security=new NpgsqlCommand("UPDATE \"Sessions\" SET \"Revoked\"=true; UPDATE \"Users\" SET \"AuthVersion\"=\"AuthVersion\"+1; UPDATE \"CaptchaSettings\" SET \"Version\"=\"Version\"+1; UPDATE \"CourseworkExports\" SET \"Status\"='Failed',\"Phase\"='Restored',\"Error\"='استعدت نسخة أثناء تجهيز الحزمة؛ أعد تجهيزها من التسليمات الأصلية.' WHERE \"Status\" IN ('Queued','Building');",target,tx);await security.ExecuteNonQueryAsync(ct);await using(var jobs=new NpgsqlCommand("UPDATE \"AccountPresences\" SET \"UntilUtc\"=now(); UPDATE \"LabTransferJobs\" SET \"Status\"='Failed',\"SecretCipher\"='',\"Error\"='Restored without private transient job files; submit a new request.' WHERE \"Status\" IN ('Queued','Working'); UPDATE \"LabTransferUploads\" SET \"State\"='RestoredUnavailable' WHERE \"State\" IN ('Queued','Uploading');",target,tx))await jobs.ExecuteNonQueryAsync(ct);await tx.CommitAsync(ct);
   }
   if(Directory.Exists(Path.Combine(payload,"storage")))Directory.Move(Path.Combine(payload,"storage"),storage);else Directory.CreateDirectory(storage);
   foreach(var file in RecoveryFiles.Required(portable,manifest)){var p=Path.Combine(storage,file.Path[8..]);if(!File.Exists(p)||new FileInfo(p).Length!=file.Bytes||await BackupTools.Hash(p,ct)!=file.Sha256.ToUpperInvariant())throw new InvalidDataException("Installed storage mismatch.");}
   var result=new RecoveryResult(mode,database,location,manifest.Files.Count+initialMissing,portable.TableCounts.Count,portable.SnapshotUtc,true,0,null,initialMissing);await File.WriteAllTextAsync(journal,JsonSerializer.Serialize(new{status="Verified",result,notes="Row counts and every storage hash verified. Copied sessions revoked; clocks are not rewound. No existing database was changed. Scheduler remains unconfigured."},new JsonSerializerOptions{WriteIndented=true}),ct);
   if(mode=="restore"){SafePackage.NoLinkedParents(Path.Combine(root,"runtime"));if(File.Exists(cfgPath))throw new IOException("Configuration appeared concurrently; refusing overwrite.");var publishConfig=Path.Combine(location,"publish.settings.json");File.Copy(configFile,publishConfig,false);BackupState.ProtectFile(publishConfig);File.Move(publishConfig,cfgPath,false);var restoredState=new BackupState(root);if(restoredState.Settings().Version==0)restoredState.Save(new BackupSettings(false,Math.Clamp(portable.IntervalMinutes,1,10080),HourlyFiles:FileSelection.None),null);}
   return result;
  }finally{try{Directory.Delete(work,true);}catch{}}
 }
}
