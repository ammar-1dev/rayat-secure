using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Channels;
using CyberLabs.Api.Auditing;
using CyberLabs.Backup;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using CyberLabs.Transfer;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;

public sealed class ReportJobR14 {
 public Guid Id {get;}=Guid.NewGuid();
 public Guid OwnerId {get;init;}
 public ReportRequestR14 Request {get;init;}=new();
 public string Fingerprint {get;init;}="";
 public DateTime CreatedAt {get;}=DateTime.UtcNow;
 public DateTime ExpiresAt=>CreatedAt+ReportingR14.Lifetime;
 public string State {get;set;}="SnapshotQueued";
 public string Error {get;set;}="";
 public string ErrorCode {get;set;}="";
 public ReportSnapshotR14? Snapshot {get;set;}
 public ReportArtifactR14? Artifact {get;set;}
 public string Sha256 {get;set;}="";
 public long Bytes {get;set;}
 public int Completed {get;set;}
 public int Total {get;set;}
 public bool WorkerActive {get;set;}
 public int Readers {get;set;}
 public object Sync {get;}=new();
 public CancellationTokenSource Cancel {get;}=new();
 public bool Pending=>State is "SnapshotQueued" or "Snapshotting" or "ExportQueued" or "Rendering";
 public object View(){lock(Sync)return new{Id,Request.Dataset,Request.Title,Request.Format,Request.Layout,CreatedAt,ExpiresAt,State,Error,ErrorCode,Completed,Total,Bytes,Sha256,rows=Snapshot?.Rows.Count,students=Snapshot?.Students.Count,questions=Snapshot?.QuestionCount,files=Artifact?.Files,snapshotAt=Snapshot?.SnapshotAt,canPreview=Snapshot!=null&&State is not("Cancelled" or "Expired"),canDownload=State=="Ready",request=Request};}
}
public sealed record ReportWorkR14(Guid Id,bool Export);

/// <summary>Only derived private cache is disposable. No academic originals, stored results or uploads are enumerated for deletion.</summary>
public sealed class ReportJobsR14:IDisposable {
 public const int MaxJobs=6,MaxPerUser=3;
 const string Marker="RayatSecure-DERIVED-REPORT-CACHE-1\n";
 readonly object sync=new();readonly Dictionary<Guid,ReportJobR14> jobs=[];
 readonly Channel<ReportWorkR14> channel=Channel.CreateBounded<ReportWorkR14>(new BoundedChannelOptions(MaxJobs){SingleReader=true,SingleWriter=false,FullMode=BoundedChannelFullMode.Wait});
 readonly FileStream instanceLease;
 readonly ILogger<ReportJobsR14> logger;
 public string Root {get;}
 public ChannelReader<ReportWorkR14> Reader=>channel.Reader;
 public ReportJobsR14(BackupState state,IWebHostEnvironment env,ILogger<ReportJobsR14> log){
  logger=log;var parent=Path.Combine(state.Control,"reporting-cache-r14");var web=Path.GetFullPath(env.WebRootPath??Path.Combine(env.ContentRootPath,"wwwroot")).TrimEnd(Path.DirectorySeparatorChar);Rules.Require(!Path.GetFullPath(parent).StartsWith(web+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),"مخزن التقارير يجب أن يكون خاصًا خارجwwwroot.");BackupState.PrivateDirectory(parent);
  foreach(var dir in Directory.EnumerateDirectories(parent,"instance-*"))TryRemoveAbandoned(dir);
  Root=Path.Combine(parent,"instance-"+Guid.NewGuid().ToString("N"));BackupState.PrivateDirectory(Root);File.WriteAllText(Path.Combine(Root,"CACHE-MARKER.txt"),Marker);instanceLease=new FileStream(Path.Combine(Root,"instance.lock"),FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None);BackupState.ProtectFile(Path.Combine(Root,"CACHE-MARKER.txt"));BackupState.ProtectFile(Path.Combine(Root,"instance.lock"));
 }
 void TryRemoveAbandoned(string dir){
  if(!Regex.IsMatch(Path.GetFileName(dir),"^instance-[0-9a-f]{32}$"))return;
  try{SafePackage.NoLinkedParents(dir);var marker=Path.Combine(dir,"CACHE-MARKER.txt");var lease=Path.Combine(dir,"instance.lock");if(!File.Exists(marker)||(File.GetAttributes(marker)&FileAttributes.ReparsePoint)!=0||new FileInfo(marker).Length!=Encoding.UTF8.GetByteCount(Marker)||File.ReadAllText(marker)!=Marker||!File.Exists(lease)||(File.GetAttributes(lease)&FileAttributes.ReparsePoint)!=0)return;using(var held=new FileStream(lease,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){foreach(var child in Directory.EnumerateDirectories(dir)){if(!Guid.TryParseExact(Path.GetFileName(child),"N",out _))return;SafeDelete(child);}if(Directory.EnumerateFiles(dir).Any(p=>Path.GetFileName(p) is not("CACHE-MARKER.txt" or "instance.lock")))return;File.Delete(marker);}File.Delete(lease);Directory.Delete(dir);
  }catch(Exception e)when(e is IOException or UnauthorizedAccessException){logger.LogWarning("An abandoned derived report cache could not be cleaned; no originals were touched ({Type}).",e.GetType().Name);}
 }
 public string DirectoryFor(ReportJobR14 job)=>Path.Combine(Root,job.Id.ToString("N"));
 public ReportJobR14 Create(User actor,ReportRequestR14 input){
  ReportingR14.Validate(input,actor);Rules.Require(input.RequestId!=Guid.Empty,"معرف طلب فريد مطلوب لتجنب تجهيز الملف مرتين.","REPORT_REQUEST_ID");
  var request=Json.Read<ReportRequestR14>(Json.Write(input));var fingerprint=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Json.Write(request))));
  lock(sync){PruneLocked(DateTime.UtcNow);var existing=jobs.Values.SingleOrDefault(j=>j.OwnerId==actor.Id&&j.Request.RequestId==request.RequestId);if(existing!=null){Rules.Require(existing.Fingerprint==fingerprint,"أُعيد استخدام معرف الطلب بإعدادات مختلفة؛ أنشئ معرفًا جديدًا.","REPORT_REQUEST_CONFLICT",409);return existing;}
   Rules.Require(jobs.Count<MaxJobs,"مخزن التقارير المؤقت ممتلئ. احذف تقريرًا قديمًا لك أو انتظر انتهاء صلاحيته؛ لا تُحذف ملفات الأرشيف التي نزلتها.","REPORT_CACHE_FULL",429);
   Rules.Require(jobs.Values.Count(j=>j.OwnerId==actor.Id)<MaxPerUser,"احتفظ بثلاثة تقارير مؤقتة كحد أقصى؛ نزّل ما تحتاجه ثم احذف تجهيزًا قديمًا.","REPORT_USER_LIMIT",429);
   Rules.Require(!jobs.Values.Any(j=>j.OwnerId==actor.Id&&j.Pending),"يوجد تقرير قيد التجهيز لحسابك؛ انتظر أو ألغِه أولًا.","REPORT_ALREADY_PENDING",429);
   var job=new ReportJobR14{OwnerId=actor.Id,Request=request,Fingerprint=fingerprint};jobs.Add(job.Id,job);if(!channel.Writer.TryWrite(new(job.Id,false))){jobs.Remove(job.Id);job.Cancel.Dispose();throw new DomainError("REPORT_QUEUE_FULL","طابور التقارير ممتلئ؛ حاول لاحقًا.",429);}return job;
  }
 }
 public IReadOnlyList<object> List(User actor){ReportingR14.Staff(actor);lock(sync){PruneLocked(DateTime.UtcNow);return jobs.Values.Where(j=>j.OwnerId==actor.Id).OrderByDescending(j=>j.CreatedAt).Select(j=>j.View()).ToList();}}
 public ReportJobR14 Get(Guid id,Guid owner){lock(sync){PruneLocked(DateTime.UtcNow);if(!jobs.TryGetValue(id,out var j)||j.OwnerId!=owner)throw new DomainError("NOT_FOUND","تجهيز التقرير غير متاح أو انتهت صلاحيته. أعد إنشاؤه إن أُعيد تشغيل الخادم.",404);return j;}}
 public ReportJobR14? Work(Guid id){lock(sync){PruneLocked(DateTime.UtcNow);if(!jobs.TryGetValue(id,out var job))return null;lock(job.Sync){if(job.Cancel.IsCancellationRequested)return null;job.WorkerActive=true;return job;}}}
 public void Export(ReportJobR14 job){lock(sync)lock(job.Sync){Rules.Require(!job.Cancel.IsCancellationRequested&&job.ExpiresAt>DateTime.UtcNow,"انتهت صلاحية التجهيز أو أُلغي.","REPORT_EXPIRED",410);if(job.State is "ExportQueued" or "Rendering" or "Ready")return;Rules.Require(!jobs.Values.Any(other=>other.OwnerId==job.OwnerId&&other.Id!=job.Id&&other.Pending),"يوجد تقرير آخر قيد التجهيز لحسابك؛ انتظر أو ألغِه أولًا.","REPORT_ALREADY_PENDING",429);Rules.Require(job.State=="PreviewReady"&&job.Snapshot!=null,"انتظر اكتمال المعاينة قبل التصدير.","REPORT_NOT_READY",409);Rules.Require(job.Snapshot!.Rows.Count>0,"لا بيانات مطابقة؛ غيّر الفلاتر بدل تصدير ملف فارغ.","REPORT_EMPTY",422);job.State="ExportQueued";if(!channel.Writer.TryWrite(new(job.Id,true))){job.State="PreviewReady";throw new DomainError("REPORT_QUEUE_FULL","طابور التصدير ممتلئ؛ حاول لاحقًا.",429);}}}
 public IDisposable Use(ReportJobR14 job){lock(job.Sync){Rules.Require(job.ExpiresAt>DateTime.UtcNow&&!job.Cancel.IsCancellationRequested,"انتهت صلاحية التقرير أو أُلغي.","REPORT_EXPIRED",410);job.Readers++;}return new Release(()=>{lock(job.Sync){job.Readers--;}Prune();});}
 public void Delete(ReportJobR14 job){lock(sync){lock(job.Sync){job.State="Cancelled";job.Cancel.Cancel();}PruneLocked(DateTime.UtcNow);}}
 public void Prune(){lock(sync)PruneLocked(DateTime.UtcNow);}
 void PruneLocked(DateTime now){foreach(var job in jobs.Values.ToArray())lock(job.Sync){if(job.ExpiresAt<=now&&!job.Cancel.IsCancellationRequested){job.State="Expired";job.Cancel.Cancel();}if(!job.Cancel.IsCancellationRequested||job.WorkerActive||job.Readers>0)continue;try{SafeDelete(DirectoryFor(job));jobs.Remove(job.Id);job.Snapshot=null;job.Cancel.Dispose();}catch(Exception e)when(e is IOException or UnauthorizedAccessException){logger.LogWarning("Derived report cleanup postponed ({Type}); academic originals were not touched.",e.GetType().Name);}}}
 public void Complete(ReportJobR14 job){lock(job.Sync)job.WorkerActive=false;Prune();}
 public static void SafeDelete(string directory){
  if(!Directory.Exists(directory))return;SafePackage.NoLinkedParents(directory);
  if(Directory.EnumerateDirectories(directory).Any())throw new IOException("Refusing nested/unknown report-cache directory.");
  var files=Directory.EnumerateFiles(directory).ToList();foreach(var p in files)if(!Regex.IsMatch(Path.GetFileName(p),@"^(report\.(pdf|xlsx|zip)|student-\d{4}\.(pdf|xlsx))$")||(File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)throw new IOException("Refusing unknown/linked report-cache entry.");foreach(var file in files)File.Delete(file);Directory.Delete(directory);
 }
 public void Dispose(){channel.Writer.TryComplete();lock(sync)foreach(var j in jobs.Values)j.Cancel.Cancel();instanceLease.Dispose();}
 sealed class Release(Action action):IDisposable{int disposed;public void Dispose(){if(Interlocked.Exchange(ref disposed,1)==0)action();}}
}

public sealed class ReportWorkerR14(ReportJobsR14 jobs,IServiceScopeFactory scopes,OperationGate gate,IWebHostEnvironment env,IConfiguration cfg,FileVault vault,ILogger<ReportWorkerR14> log):BackgroundService {
 protected override async Task ExecuteAsync(CancellationToken stop){
  using var pruneStop=CancellationTokenSource.CreateLinkedTokenSource(stop);var cleanup=Cleanup(pruneStop.Token);
  try{await foreach(var work in jobs.Reader.ReadAllAsync(stop)){var job=jobs.Work(work.Id);if(job==null)continue;try{await Build(job,work.Export,stop);}finally{jobs.Complete(job);}}}
  catch(OperationCanceledException)when(stop.IsCancellationRequested){}finally{pruneStop.Cancel();try{await cleanup;}catch(OperationCanceledException){}}
 }
 async Task Cleanup(CancellationToken stop){using var timer=new PeriodicTimer(TimeSpan.FromSeconds(30));while(await timer.WaitForNextTickAsync(stop))jobs.Prune();}
 async Task Build(ReportJobR14 job,bool export,CancellationToken stop){
  using var timeout=CancellationTokenSource.CreateLinkedTokenSource(stop,job.Cancel.Token);timeout.CancelAfter(TimeSpan.FromMinutes(5));var ct=timeout.Token;
  try{
   using var heavy=await ResourceBudget.Enter(ct);ct.ThrowIfCancellationRequested();using var maintenance=gate.TryRead();Rules.Require(gate.Root==null||maintenance!=null&&!gate.Maintenance,"الصيانة أو النسخ الجاري يمنعان تجهيز تقرير الآن؛ أعد المحاولة لاحقًا.","REPORT_MAINTENANCE",503);
   using var scope=scopes.CreateScope();var db=scope.ServiceProvider.GetRequiredService<AppDb>();db.Database.SetCommandTimeout(30);var actor=await db.Users.AsNoTracking().SingleOrDefaultAsync(u=>u.Id==job.OwnerId,ct)??throw new DomainError("FORBIDDEN","الحساب لم يعد متاحًا.",403);ReportingR14.Staff(actor);
   if(!export){lock(job.Sync){ct.ThrowIfCancellationRequested();job.State="Snapshotting";}var snapshot=await ReportDataR14.Build(job.Request,actor,db,ct);ct.ThrowIfCancellationRequested();lock(job.Sync){job.Snapshot=snapshot;job.State="PreviewReady";job.Completed=0;job.Total=snapshot.Students.Count;}AuditLog.Emit(AuditActions.ReportSnapshotReady,new{jobId=job.Id,job.Request.Dataset,rows=snapshot.Rows.Count,students=snapshot.Students.Count,questions=snapshot.QuestionCount,privatePayloadNeverLogged=true},target:job.Id.ToString(),actorId:job.OwnerId,actorRole:actor.Role,outcome:AuditOutcomes.Success);return;}
   var saved=job.Snapshot??throw new DomainError("REPORT_NOT_READY","لا توجد لقطة تقرير.",409);await ReportDataR14.Reauthorize(job.Request,actor,db,saved.ScopeRooms,saved.RequiresAdmin,ct);lock(job.Sync){ct.ThrowIfCancellationRequested();job.State="Rendering";}
   Rules.Require(new DriveInfo(Path.GetPathRoot(jobs.Root)!).AvailableFreeSpace>=256L*1024*1024,"مساحة القرص الحرة أقل من256MiB؛ حرر مساحة قبل تجهيز التقرير، دون حذف الأصول.","REPORT_DISK_RESERVE",503);
   var renderSnapshot=new ReportSnapshotR14{Title=saved.Title,Institution=saved.Institution,Dataset=saved.Dataset,LogoPng=saved.LogoPng,RoomContexts=saved.RoomContexts,SnapshotAt=saved.SnapshotAt,Columns=saved.Columns,Rows=saved.Rows,Students=saved.Students,Notes=[..saved.Notes],Filters=saved.Filters};var images=await ReportRenderR14.Images(renderSnapshot,db,vault,ct);var artifact=ReportRenderR14.Write(renderSnapshot,job.Request,jobs.DirectoryFor(job),env,cfg,images,ct,(done,total)=>{lock(job.Sync){job.Completed=done;job.Total=total;}});ct.ThrowIfCancellationRequested();BackupState.ProtectFile(artifact.File);var sha=await BackupTools.Hash(artifact.File,ct);var size=new FileInfo(artifact.File).Length;Rules.Require(size<=ReportingR14.MaxFileBytes,"ملف التقرير أكبر من الحد.","REPORT_TOO_LARGE",422);
   db.ChangeTracker.Clear();actor=await db.Users.AsNoTracking().SingleAsync(u=>u.Id==job.OwnerId,ct);await ReportDataR14.Reauthorize(job.Request,actor,db,saved.ScopeRooms,saved.RequiresAdmin,ct);lock(job.Sync){ct.ThrowIfCancellationRequested();job.Artifact=artifact;job.Bytes=size;job.Sha256=sha.ToLowerInvariant();job.State="Ready";job.Completed=job.Total;}
   AuditLog.Emit(AuditActions.ReportExported,new{jobId=job.Id,job.Request.Dataset,job.Request.Format,job.Request.Layout,rows=saved.Rows.Count,students=saved.Students.Count,questions=saved.QuestionCount,bytes=size,sha256=job.Sha256,files=artifact.Files,gradesUnchanged=true,clocksUnchanged=true,privatePayloadNeverLogged=true},target:job.Id.ToString(),actorId:job.OwnerId,actorRole:actor.Role,outcome:AuditOutcomes.Success);
  }catch(OperationCanceledException){lock(job.Sync)if(!job.Cancel.IsCancellationRequested){job.State=stop.IsCancellationRequested?"Cancelled":"Failed";job.ErrorCode="REPORT_TIMEOUT";job.Error="توقف تجهيز التقرير أو انتهت مهلة التجهيز. لا ملف جزئي منشور ولا تغيير في النتائج؛ ضيّق النطاق وأعد المحاولة.";}}
  catch(Exception e){lock(job.Sync){if(!job.Cancel.IsCancellationRequested){job.State="Failed";job.ErrorCode=e is DomainError d?d.Code:"REPORT_BUILD_FAILED";job.Error=e is DomainError error?error.Message:"تعذر تجهيز التقرير. تحقق من القرص والصور وترخيصPDFوسجل الخادم؛ لا نتائج أو مؤقتات تغيّرت.";}}log.LogWarning("Report {Job} failed ({Type}); report content, answers and private filters were not logged.",job.Id,e.GetType().Name);AuditLog.Emit(AuditActions.ReportFailed,new{jobId=job.Id,errorType=e.GetType().Name,errorCode=job.ErrorCode,partialFilePublished=false,gradesUnchanged=true,privatePayloadNeverLogged=true},target:job.Id.ToString(),actorId:job.OwnerId,outcome:AuditOutcomes.Failure,severity:AuditSeverities.Warning);}
  finally{lock(job.Sync)if(job.State!="Ready")try{ReportJobsR14.SafeDelete(jobs.DirectoryFor(job));}catch(Exception e)when(e is IOException or UnauthorizedAccessException){log.LogWarning("Partial derived report cleanup delayed ({Type}).",e.GetType().Name);}}
 }
}
