using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using CyberLabs.Domain;
using CyberLabs.Api.Auditing;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;
// One bounded-buffer writer per application instance. A fenced, renewable DB lease prevents
// two instances (or a restarted instance) from publishing different files for the same job.
public sealed class CourseworkExportWorker(IServiceScopeFactory scopes,FileVault vault,ILogger<CourseworkExportWorker> log,OperationGate gate):BackgroundService {
 protected override async Task ExecuteAsync(CancellationToken stop){while(!stop.IsCancellationRequested){try{using var lease=gate.TryRead();if(gate.Root==null||(lease!=null&&!gate.Maintenance)){var job=await Claim(stop);if(job!=null){await Build(job,stop);continue;}}}catch(OperationCanceledException)when(stop.IsCancellationRequested){break;}catch(Exception e){log.LogError(e,"Coursework export worker failed; no original submissions were deleted.");}await Task.Delay(2000,stop);}}
 async Task<CourseworkExport?> Claim(CancellationToken ct){using var scope=scopes.CreateScope();var db=scope.ServiceProvider.GetRequiredService<AppDb>();await using var tx=await db.Database.BeginTransactionAsync(ct);await db.Lock(CourseworkEndpoints.ExportGate);var cutoff=DateTime.UtcNow.AddSeconds(-90);var job=await db.CourseworkExports.Where(x=>x.Status=="Queued"||x.Status=="Building"&&x.UpdatedAt<cutoff).OrderBy(x=>x.CreatedAt).FirstOrDefaultAsync(ct);if(job!=null){job.LeaseToken=Guid.NewGuid();job.Status="Building";job.Phase="Copying";job.CopiedBytes=0;job.CompletedFiles=0;job.UpdatedAt=DateTime.UtcNow;await db.SaveChangesAsync(ct);}await tx.CommitAsync(ct);return job;}
 async Task<bool> Update(CourseworkExport j,string status,CancellationToken ct){using var scope=scopes.CreateScope();var db=scope.ServiceProvider.GetRequiredService<AppDb>();return await db.CourseworkExports.Where(x=>x.Id==j.Id&&x.LeaseToken==j.LeaseToken&&x.Status=="Building").ExecuteUpdateAsync(p=>p.SetProperty(x=>x.Status,status).SetProperty(x=>x.Phase,j.Phase).SetProperty(x=>x.UpdatedAt,DateTime.UtcNow).SetProperty(x=>x.CopiedBytes,j.CopiedBytes).SetProperty(x=>x.CompletedFiles,j.CompletedFiles).SetProperty(x=>x.StorageKey,j.StorageKey).SetProperty(x=>x.Bytes,j.Bytes).SetProperty(x=>x.Sha256,j.Sha256).SetProperty(x=>x.Error,j.Error),ct)==1;}
 async Task Build(CourseworkExport j,CancellationToken ct){var key=j.Id+"-"+j.LeaseToken+".zip";var final=CourseworkEndpoints.PathFor(vault,"exports",key);var temp=final+".part";var retained=false;var last=DateTime.MinValue;
  async Task Beat(bool force=false){if(force||DateTime.UtcNow-last>TimeSpan.FromSeconds(1)){if(!await Update(j,"Building",ct))throw new OperationCanceledException("Export lease lost.");last=DateTime.UtcNow;}}
  AuditLog.Emit(AuditActions.HeavyOperationStarted,new{jobId=j.Id,kind="CourseworkDoctorExport",workingMiB=CyberLabs.Infrastructure.ResourceBudget.WorkingBytes/1048576,pressure=CyberLabs.Infrastructure.ResourceBudget.Pressure},target:j.Id.ToString(),outcome:AuditOutcomes.Info,severity:AuditSeverities.Info);
  using var heavy=await CyberLabs.Infrastructure.ResourceBudget.Enter(ct);
  try{
   // These are derived cache files only. Never enumerate or delete original student archives.
   foreach(var old in Directory.EnumerateFiles(Path.GetDirectoryName(final)!,j.Id+"-*")){if(old==final||old==temp)continue;try{CyberLabs.Infrastructure.BackupFileFence.Delete(old);}catch(IOException){}catch(UnauthorizedAccessException){}}
   using var scope=scopes.CreateScope();var db=scope.ServiceProvider.GetRequiredService<AppDb>();var submissions=await db.CourseworkSubmissions.AsNoTracking().Where(x=>x.AssignmentId==j.AssignmentId).OrderBy(x=>x.UniversityId).ThenBy(x=>x.StudentId).ToListAsync(ct);
   Rules.Require(submissions.Count==j.TotalFiles&&submissions.Sum(x=>x.Bytes)==j.TotalBytes,"تغيرت قائمة التسليمات؛ أعد التجهيز.");
   await using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,81920,true)){
    using(var zip=new ZipArchive(output,ZipArchiveMode.Create,true,Encoding.UTF8)){
     var buffer=new byte[81920];
     foreach(var s in submissions){ct.ThrowIfCancellationRequested();var path=CourseworkEndpoints.UploadPath(vault,s.UploadId);await using var input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,81920,true);Rules.Require(input.Length==s.Bytes,"ملف تسليم مفقود أو تغير حجمه؛ راجع النسخة الاحتياطية.");var entry=zip.CreateEntry(CourseworkRules.SafeSegment(s.UniversityId)+"_"+s.StudentId+"/"+s.FileName,CompressionLevel.NoCompression);using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);await using(var dst=entry.Open()){int n;while((n=await input.ReadAsync(buffer,ct))>0){await dst.WriteAsync(buffer.AsMemory(0,n),ct);hash.AppendData(buffer,0,n);j.CopiedBytes+=n;await Beat();}}Rules.Require(Convert.ToHexString(hash.GetHashAndReset())==s.Sha256,"بصمة أحد التسليمات تغيرت؛ راجع النسخة الاحتياطية.");j.CompletedFiles++;await Beat(true);}
     var roster=zip.CreateEntry("submission-roster-UTC.csv",CompressionLevel.NoCompression);await using var csv=new StreamWriter(roster.Open(),new UTF8Encoding(true));await csv.WriteLineAsync("AcademicId,FullName,SubmittedAtUtc,OriginalFileName,Bytes,SHA256,ReceiptId");foreach(var s in submissions)await csv.WriteLineAsync(string.Join(',',new[]{CourseworkRules.Csv(s.UniversityId),CourseworkRules.Csv(s.FullName),CourseworkRules.Csv(s.SubmittedAt.ToString("O")),CourseworkRules.Csv(s.FileName),s.Bytes.ToString(System.Globalization.CultureInfo.InvariantCulture),s.Sha256,s.Id.ToString()}));
    }
    await output.FlushAsync(ct);
   }
   j.Phase="Hashing";await Beat(true);using(var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256)){await using var input=File.OpenRead(temp);var buffer=new byte[81920];int n;while((n=await input.ReadAsync(buffer,ct))>0){hash.AppendData(buffer,0,n);await Beat();}j.Sha256=Convert.ToHexString(hash.GetHashAndReset());j.Bytes=input.Length;}
   Rules.Require(j.Bytes<=j.ReservedBytes,"الحزمة تجاوزت مساحة التخزين المحجوزة.");File.Move(temp,final);j.StorageKey=key;j.Phase="Ready";retained=await Update(j,"Ready",ct);
   AuditLog.Emit(AuditActions.CourseworkExportCompleted,new{jobId=j.Id,assignmentId=j.AssignmentId,completedFiles=j.CompletedFiles,bytes=j.Bytes,sha256=j.Sha256,originalSubmissionsUntouched=true},target:j.Id.ToString(),outcome:AuditOutcomes.Success,severity:AuditSeverities.Info);
   AuditLog.Emit(AuditActions.HeavyOperationFinished,new{jobId=j.Id,kind="CourseworkDoctorExport",workingMiB=CyberLabs.Infrastructure.ResourceBudget.WorkingBytes/1048576,pressure=CyberLabs.Infrastructure.ResourceBudget.Pressure,cpuFraction=CyberLabs.Infrastructure.ResourceBudget.CpuFraction},target:j.Id.ToString(),outcome:AuditOutcomes.Success,severity:AuditSeverities.Info);
  }catch(OperationCanceledException)when(ct.IsCancellationRequested){/* The persisted lease is retried after expiry. */}
  catch(Exception e){log.LogError(e,"Coursework export {Job} could not finish",j.Id);j.Error="تعذر تجهيز الحزمة. راجع مساحة القرص وسلامة ملفات التسليم وسجل الخادم، ثم أعد المحاولة.";j.Phase="Failed";await Update(j,"Failed",CancellationToken.None);
   AuditLog.Emit(AuditActions.CourseworkExportFailed,new{jobId=j.Id,assignmentId=j.AssignmentId,errorType=e.GetType().Name,completedFiles=j.CompletedFiles,originalSubmissionsUntouched=true,secretsNeverLogged=true},target:j.Id.ToString(),outcome:AuditOutcomes.Failure,severity:AuditSeverities.Warning);
   AuditLog.Emit(AuditActions.HeavyOperationFinished,new{jobId=j.Id,kind="CourseworkDoctorExport",failed=true,errorType=e.GetType().Name},target:j.Id.ToString(),outcome:AuditOutcomes.Failure,severity:AuditSeverities.Warning);}
  finally{foreach(var p in new[]{temp,retained?"":final})if(p.Length>0&&File.Exists(p))try{CyberLabs.Infrastructure.BackupFileFence.Delete(p);}catch(IOException){}catch(UnauthorizedAccessException){}}
 }
}
