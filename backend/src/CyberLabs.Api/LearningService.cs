using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using CyberLabs.Api.Auditing;
namespace CyberLabs.Api;
public static class LearningService {
 public static decimal Net(IEnumerable<RunItem> items)=>Math.Max(0,items.Where(x=>x.Kind!="Clarification").Sum(x=>x.Points)-items.Where(x=>x.Kind=="Clarification").Sum(x=>x.Points));
 public static async Task Record(Run r,Definition d,Section section,Guid item,string kind,decimal points,AppDb db){
  var progress=Json.Read<Dictionary<Guid,decimal>>(r.Progress);if(progress.ContainsKey(section.Id))return;
  if(!await db.RunItems.AnyAsync(i=>i.RunId==r.Id&&i.ItemId==item))db.RunItems.Add(new(){RunId=r.Id,SectionId=section.Id,ItemId=item,Kind=kind,Points=points});
  await db.SaveChangesAsync();var items=await db.RunItems.Where(i=>i.RunId==r.Id).ToListAsync();
  foreach(var s in d.Sections()){
   var required=ExperienceEndpoints.Required(s);
   if(!progress.ContainsKey(s.Id)&&required.All(id=>items.Any(i=>i.ItemId==id))){progress[s.Id]=Net(items.Where(i=>i.SectionId==s.Id));var activity=await db.SectionActivities.SingleOrDefaultAsync(a=>a.RunId==r.Id&&a.SectionId==s.Id);if(activity==null){activity=new SectionActivity{RunId=r.Id,SectionId=s.Id};db.SectionActivities.Add(activity);}activity.CompletedAt??=DateTime.UtcNow;}
  }
  r.Progress=Json.Write(progress);r.Points=progress.Values.Sum()+items.Where(i=>!progress.ContainsKey(i.SectionId)).GroupBy(i=>i.SectionId).Sum(g=>Net(g));
  if(d.Sections().All(s=>progress.ContainsKey(s.Id))){r.FinishedAt??=DateTime.UtcNow;r.CompletionReason="Completed";}
  var key=r.Id+":"+item;
  if(!await db.LearningEvents.AnyAsync(e=>e.Key==key))db.LearningEvents.Add(new(){StudentId=r.StudentId,RunId=r.Id,Key=key,Kind=kind,Evidence=Json.Write(new{sectionId=section.Id,itemId=item,points})});
  await db.SaveChangesAsync();await AchievementsEngine.Grant(r.StudentId,db);
  await db.LearningEvents.Where(e=>e.RunId==r.Id&&e.ProcessedAt==null).ExecuteUpdateAsync(p=>p.SetProperty(e=>e.ProcessedAt,DateTime.UtcNow));
 }
 public static void ValidateAnswers(List<Question> qs,Dictionary<Guid,List<Guid>> answers){Rules.Require(answers.Count<=qs.Count&&answers.All(kv=>qs.Any(q=>q.Id==kv.Key&&kv.Value!=null&&kv.Value.Count==kv.Value.Distinct().Count()&&kv.Value.Count<=q.Options.Count&&kv.Value.All(id=>q.Options.Any(o=>o.Id==id)))),"إجابات خارج مجموعة الأسئلة.");}
 public static async Task Submit(Attempt a,Run r,Definition d,Dictionary<Guid,List<Guid>> answers,AppDb db){
  if(a.SubmittedAt!=null)return;var s=d.Sections().Single(s=>s.Id==a.SectionId);if(s.Type=="Practical"){await SimulationService.SubmitAttempt(a,r,d,db);return;}var qs=Json.Read<List<Question>>(a.Questions);ValidateAnswers(qs,answers);
  var result=Rules.Grade(s,qs,answers,a.Number);a.SubmittedAt=DateTime.UtcNow;a.Passed=result.passed;a.Percentage=result.percentage;a.AwardedPoints=result.points;a.Answers=Json.Write(answers);
  var archive=Json.Read<AttemptArchiveEvidence>(a.ArchiveEvidence);if(archive.Version!=1){var archiveLab=await db.Labs.AsNoTracking().SingleAsync(l=>l.Id==r.LabId);archive=AttemptArchiving.Start(archiveLab,s,"CapturedAtSubmission");}AttemptArchiving.Grade(archive,s,a,qs,answers);a.ArchiveEvidence=Json.Write(archive);
  foreach(var q in qs){var selected=answers.GetValueOrDefault(q.Id,[]);db.AssessmentAnswers.Add(new(){AttemptId=a.Id,QuestionId=q.Id,Text=q.Text,Weight=q.Weight,Correct=selected.Order().SequenceEqual(q.Options.Where(o=>o.Correct).Select(o=>o.Id).Order()),Selected=Json.Write(selected)});}
  await db.SaveChangesAsync();if(a.Passed)await Record(r,d,s,s.Id,"Assessment",a.AwardedPoints,db);
 }
 public static async Task FinalizeRun(Run r,string reason,AppDb db){
  if(r.FinishedAt!=null)return;var lab=await db.Labs.SingleAsync(l=>l.Id==r.LabId);var d=Json.Read<Definition>(lab.Definition);
  var attempts=await db.Attempts.Where(a=>a.RunId==r.Id&&a.SubmittedAt==null).ToListAsync();foreach(var a in attempts)await Submit(a,r,d,Json.Read<Dictionary<Guid,List<Guid>>>(a.SavedAnswers),db);
  if(r.FinishedAt==null){r.FinishedAt=DateTime.UtcNow;r.CompletionReason=reason;}
  await db.SaveChangesAsync();await AchievementsEngine.Grant(r.StudentId,db);
 }
}
public static class AchievementsEngine {
 public static async Task Grant(Guid student,AppDb db){
  if(!await db.Users.AnyAsync(u=>u.Id==student&&u.Active&&u.Approval=="Approved"))return;
  var awarded=await db.Awards.Where(a=>a.StudentId==student).Select(a=>a.AchievementId).ToListAsync();var defs=await db.Achievements.Where(a=>a.Active&&!awarded.Contains(a.Id)).ToListAsync();if(defs.Count==0)return;
  var runs=await db.Runs.AsNoTracking().Where(r=>r.StudentId==student).ToListAsync();
  foreach(var a in defs){IEnumerable<Run> eligible=runs;List<Guid> required=[];
   if(a.Scope=="Room"){eligible=runs.Where(r=>r.RoomId==a.ScopeId);required=await db.RoomLabs.Where(x=>x.RoomId==a.ScopeId).Select(x=>x.LabId).ToListAsync();}
   else{eligible=runs.Where(r=>r.RoomId==null&&r.FinishedAt!=null);if(a.Scope=="Lab"){required=[a.ScopeId!.Value];eligible=eligible.Where(r=>r.LabId==a.ScopeId);}else if(a.Scope is "Path" or "Category"){required=await db.CollectionLabs.Where(c=>c.CollectionId==a.ScopeId).Select(c=>c.LabId).ToListAsync();eligible=eligible.Where(r=>required.Contains(r.LabId));}}
   var list=eligible.ToList();var complete=list.Where(r=>r.FinishedAt!=null&&(r.CompletionReason=="Completed"||r.RoomId==null)).Select(r=>r.LabId).Distinct().ToList();var points=list.Sum(r=>r.Points);
   var pass=a.Rule switch{"Labs"=>complete.Count>=a.Threshold,"Points"=>points>=a.Threshold,"Completion"=>required.Count>0&&required.All(complete.Contains),_=>false};
   if(pass)db.Awards.Add(new(){StudentId=student,AchievementId=a.Id,Evidence=Json.Write(new{scope=a.Scope,scopeId=a.ScopeId,rule=a.Rule,threshold=a.Threshold,completedLabs=complete,points,requiredLabs=required,evaluatedAt=DateTime.UtcNow})});
  }await db.SaveChangesAsync();
 }
 public static async Task Validate(AchievementDto x,AppDb db){
  Rules.Require(x.Name.Trim().Length is >=3 and <=160&&x.Description.Length<=4000&&x.Rule is "Labs" or "Points" or "Completion"&&x.Threshold is >0 and <=1000000,"تعريف الإنجاز غير صالح.");
  Rules.Require(x.Scope is "Platform" or "Lab" or "Path" or "Category" or "Room","نطاق إنجاز غير صالح.");
  if(x.Scope=="Platform")Rules.Require(x.ScopeId==null&&x.Rule!="Completion","نطاق المنصة لا يحتاج موردًا؛ اختر نقاطًا أو عدد لابات.");
  else{Rules.Require(x.ScopeId.HasValue,"اختر مورد النطاق.");var exists=x.Scope switch{"Lab"=>await db.Labs.AnyAsync(l=>l.Id==x.ScopeId&&l.RoomId==null&&!l.Archived),"Room"=>await db.Rooms.AnyAsync(r=>r.Id==x.ScopeId),_=>await db.Collections.AnyAsync(c=>c.Id==x.ScopeId&&c.Kind==x.Scope)};Rules.Require(exists,"مورد نطاق الإنجاز غير موجود.");}
  if(x.BadgeAssetId.HasValue)Rules.Require(await db.Assets.AnyAsync(a=>a.Id==x.BadgeAssetId&&a.Purpose=="Badge"&&!a.Deleted),"ملف الشارة غير صالح.");
 }
 public static void Apply(Achievement a,AchievementDto x){a.Name=x.Name.Trim();a.Description=x.Description;a.Rule=x.Rule;a.Threshold=x.Threshold;a.Active=x.Active;a.Scope=x.Scope;a.ScopeId=x.ScopeId;a.BadgeAssetId=x.BadgeAssetId;}
}
public sealed class LifecycleWorker(IServiceScopeFactory scopes,ILogger<LifecycleWorker> logger,OperationGate gate):BackgroundService {
 protected override async Task ExecuteAsync(CancellationToken token){using var timer=new PeriodicTimer(TimeSpan.FromSeconds(5));while(!token.IsCancellationRequested){try{await Tick(token);}catch(OperationCanceledException)when(token.IsCancellationRequested){break;}catch(Exception ex){logger.LogError(ex,"Lifecycle background task failed; will retry without deleting data.");}try{if(!await timer.WaitForNextTickAsync(token))break;}catch(OperationCanceledException){break;}}}
 async Task Tick(CancellationToken token){
  using var lease=gate.TryRead();if(gate.Root!=null&&(lease==null||gate.Maintenance))return;
  await using var scope=scopes.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<AppDb>();if(!(await db.Database.CanConnectAsync(token))||(await db.Database.GetPendingMigrationsAsync(token)).Any())return;
  var lost=await db.Attempts.AsNoTracking().Where(a=>a.Restricted&&!a.TrackingLost&&a.SubmittedAt==null&&a.ExpiresAt>DateTime.UtcNow&&a.TrackingAt<DateTime.UtcNow.AddSeconds(-60)).OrderBy(a=>a.TrackingAt).Take(50).Join(db.Runs,a=>a.RunId,r=>r.Id,(a,r)=>new{a.Id,r.StudentId}).ToListAsync(token);
  foreach(var item in lost){await using var lossTx=await db.Database.BeginTransactionAsync(token);await db.Lock(item.StudentId);var a=await db.Attempts.SingleAsync(a=>a.Id==item.Id,token);if(!a.TrackingLost&&a.TrackingAt<DateTime.UtcNow.AddSeconds(-60)){await AssessmentMonitor.Warn(a,Guid.NewGuid(),"TrackingInterrupted",db);a.TrackingLost=true;await db.SaveChangesAsync(token);}await lossTx.CommitAsync(token);db.ChangeTracker.Clear();}
  var expired=await db.Rooms.AsNoTracking().Where(r=>r.Status=="Active"&&r.ExpiresAt<=DateTime.UtcNow).OrderBy(r=>r.ExpiresAt).ThenBy(r=>r.Id).Select(r=>r.Id).Take(100).ToListAsync(token);
  foreach(var id in expired){await using var tx=await db.Database.BeginTransactionAsync(token);await db.Lock(id);var room=await db.Rooms.SingleAsync(r=>r.Id==id,token);if(room.Status=="Active"&&room.ExpiresAt<=DateTime.UtcNow){room.Status="Expired";room.ClosedAt=room.ExpiresAt;db.Log(null,"RoomExpired",id);await db.SaveChangesAsync(token);}await tx.CommitAsync(token);db.ChangeTracker.Clear();}
  var stale=await db.Runs.AsNoTracking().Where(r=>r.FinishedAt==null&&(r.RoomId!=null&&db.Rooms.Any(t=>t.Id==r.RoomId&&(t.Status=="Closed"||t.Status=="Expired"))||db.Attempts.Any(a=>a.RunId==r.Id&&a.SubmittedAt==null&&a.ExpiresAt<=DateTime.UtcNow))).OrderBy(r=>r.CreatedAt).ThenBy(r=>r.Id).Select(r=>new{r.Id,r.StudentId}).Take(100).ToListAsync(token);
  foreach(var x in stale){await using var tx=await db.Database.BeginTransactionAsync(token);await db.Lock(x.StudentId);var r=await db.Runs.SingleAsync(r=>r.Id==x.Id,token);if(r.FinishedAt==null){var room=r.RoomId.HasValue?await db.Rooms.SingleAsync(t=>t.Id==r.RoomId,token):null;if(room?.Status is "Closed" or "Expired")await LearningService.FinalizeRun(r,room.Status,db);else{var l=await db.Labs.SingleAsync(l=>l.Id==r.LabId,token);var d=Json.Read<Definition>(l.Definition);foreach(var a in await db.Attempts.Where(a=>a.RunId==r.Id&&a.SubmittedAt==null&&a.ExpiresAt<=DateTime.UtcNow).ToListAsync(token)){await LearningService.Submit(a,r,d,Json.Read<Dictionary<Guid,List<Guid>>>(a.SavedAnswers),db);AuditLog.Emit(AuditActions.AssessmentExpired,new{attemptId=a.Id,runId=r.Id,expiresAt=a.ExpiresAt,automaticSubmission=true,savedAnswersUsed=true,clockNeverPaused=true},target:a.Id.ToString(),outcome:AuditOutcomes.Success,severity:AuditSeverities.Warning);}}}await tx.CommitAsync(token);db.ChangeTracker.Clear();}
  await using var jobTransaction=await db.Database.BeginTransactionAsync(token);
  if(!await db.Database.SqlQueryRaw<bool>("SELECT pg_try_advisory_xact_lock(7071362910042::bigint) AS \"Value\"").SingleAsync(token))return;
  var job=await db.AchievementJobs.OrderBy(j=>j.CreatedAt).FirstOrDefaultAsync(j=>j.Status=="Pending"||j.Status=="Running",token);if(job==null)return;job.Status="Running";job.Total=await db.Users.CountAsync(u=>u.Role=="Student"&&u.CreatedAt<=job.CreatedAt,token);await db.SaveChangesAsync(token);
  var ids=await db.Users.Where(u=>u.Role=="Student"&&u.CreatedAt<=job.CreatedAt).OrderBy(u=>u.Id).Skip(job.Processed).Take(30).Select(u=>u.Id).ToListAsync(token);
  foreach(var id in ids){await using var child=scopes.CreateAsyncScope();var other=child.ServiceProvider.GetRequiredService<AppDb>();await using var tx=await other.Database.BeginTransactionAsync(token);await other.Lock(id);await AchievementsEngine.Grant(id,other);await tx.CommitAsync(token);job.Processed++;await db.SaveChangesAsync(token);}
  if(job.Processed>=job.Total){job.Status="Completed";job.FinishedAt=DateTime.UtcNow;await db.SaveChangesAsync(token);}
  await jobTransaction.CommitAsync(token);
 }
}
