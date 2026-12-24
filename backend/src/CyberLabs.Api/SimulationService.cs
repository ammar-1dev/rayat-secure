using System.Security.Cryptography;
using System.IO;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;

public static class SimulationService {
 public static void Author(User u){Rules.Require(u.Active&&u.Approval=="Approved"&&u.Role is "Doctor" or "Admin" or "SuperAdmin","مركز المحاكيات للمؤلفين المخوّلين فقط.","FORBIDDEN",403);if(u.Role=="Admin")Security.Catalog(u);}
 public static void Manage(User u,SimulationPackage p){Author(u);Rules.Require(u.Id==p.OwnerId||u.Role=="SuperAdmin"||u.Role=="Admin"&&u.Catalog,"لا تملك تعديل هذه الإضافة.","FORBIDDEN",403);}
 public static string Client(HttpContext c){var key=c.Request.Headers["X-RayatSecure-Tab"].ToString();Rules.Require(key.Length==64&&key.All(Uri.IsHexDigit),"معرّف نافذة المنصة مطلوب.","SIMULATION_CLIENT_REQUIRED",400);return key;}
 public static SimActivity Spec(SimulationSession s)=>Json.Read<SimActivity>(s.Specification);
 public static SimState State(SimulationSession s)=>Json.Read<SimState>(s.State);
 public static void CheckEnvironment(SimEnvironment e){var errors=SimRules.Validate(e);Rules.Require(errors.Count==0,string.Join("\n",errors));var g=e.Engine==CodeSimulationEngine.Key?new SimGoal{Title="فحص",Kind="CodeExecutes",TestCases=[new(){Input="",Expected=""}]}:e.Engine=="Router"?new SimGoal{Title="فحص",Kind="RouterUp",Device=e.Devices[0].Name,Port=e.Devices[0].Interfaces[0].Name}:e.Engine==CustomEngine.Key?e.Flags.Count>0?new SimGoal{Title="فحص",Kind="Flag",Flag=e.Flags[0].Key}:new SimGoal{Title="فحص",Kind="CommandCount",Expected="1"}:new SimGoal{Title="فحص",Kind="FileExists",Path=e.StartPath};_ = SimulationEngine.Create(new(){Environment=e,App=new(){Engine=e.Engine,Goals=[g]}},"RAYAT{validation}");}
 public static void Check(SimActivity a){var errors=SimRules.Validate(a);Rules.Require(errors.Count==0,string.Join("\n",errors));if(a.External==null)_ = SimulationEngine.Create(a,"RAYAT{preview-check}");}
 public static SimState CreateState(SimActivity spec,string flag){if(spec.External==null)return SimulationEngine.Create(spec,flag);var values=ExternalSimulationStateMachine.Create(spec.External).Values;return new SimState{ExternalValues=values,ExternalGrade=ExternalSimulationGrader.Grade(spec.External,values)};}
 public static decimal Percentage(SimActivity spec,SimState state){
  if(spec.External!=null)return (state.ExternalGrade??ExternalSimulationGrader.Grade(spec.External,state.ExternalValues)).Percentage;
  if(IsCompareOnlyCode(spec))return CompareCode(spec,state,PassThreshold(spec,null)).SimilarityPercent;
  return SimulationEngine.Percentage(spec,state);
 }
 public static bool IsCompareOnlyCode(SimActivity spec)=>
  spec.External==null&&spec.Environment.Engine==CodeSimulationEngine.Key&&!spec.App.Goals.Any(g=>g.Kind=="CodeExecutes")&&spec.App.Goals.Any(g=>g.Kind=="CodeMatches");
 public static decimal EffectiveCodeThreshold(SimActivity spec,decimal passThreshold){
  var m=spec.App.Goals.FirstOrDefault(g=>g.Kind=="CodeMatches")?.MinimumPercent??0m;
  return passThreshold is >0 and <100?passThreshold:(m is >0 and <=100?m:passThreshold);
 }
 public static SimulationCodeComparison.Result CompareCode(SimActivity spec,SimState state,decimal passThreshold){
  var threshold=EffectiveCodeThreshold(spec,passThreshold);
  return SimulationCodeComparison.Compare(CodeSimulationEngine.ReferenceCode(spec.Environment),state.Code??"",threshold);
 }
 public static object? BuildCodeComparison(SimActivity spec,SimState state,decimal passThreshold){
  if(spec.External!=null||spec.Environment.Engine!=CodeSimulationEngine.Key||string.IsNullOrEmpty(spec.Environment.Reference))return null;
  var effective=EffectiveCodeThreshold(spec,passThreshold);
  var cmp=SimulationCodeComparison.Compare(CodeSimulationEngine.ReferenceCode(spec.Environment),state.Code??"",effective);
  return new{
   similarityPercent=cmp.SimilarityPercent,
   passThreshold=effective,
   accepted=cmp.SimilarityPercent>=effective,
   deltaPercent=Math.Round(cmp.SimilarityPercent-effective,2),
   differingLines=cmp.DifferingStudentLines,
   additionalDifferences=cmp.AdditionalDifferences,
   referenceLength=cmp.ReferenceLength,
   studentLength=cmp.StudentLength,
   differingChars=cmp.DifferingChars
  };
 }
 /// <summary>
 /// Execute the student's submitted source for a Code-engine simulation in an isolated,
 /// bounded temp directory and return the functional result. The compiler/interpreter is
 /// allow-listed (see CodeProcessRunner); the working directory is removed after grading.
 /// Never throws on a failing program — failures become a CodeExecutionResult the UI can show.
 /// </summary>
 public static CodeExecutionResult ExecuteCode(SimActivity spec,SimState state)
 {
  var workingDir=Path.Combine(Path.GetTempPath(),"rayat-code-"+Guid.NewGuid().ToString("N"));
  try{Directory.CreateDirectory(workingDir);return CodeSimulationEngine.Execute(spec,state,workingDir);}
  catch(Exception ex)
  {
   return new CodeExecutionResult{Compiled=false,Executed=false,Error="تعذّر تنفيذ الكود. راجع إعدادات المحاكاة.",Stderr=ex.Message};
  }
  finally{try{if(Directory.Exists(workingDir))Directory.Delete(workingDir,true);}catch{/* best effort cleanup */}}
 }
 public static object Public(SimActivity? a)=>a==null?new{}:a.External!=null?(object)new{a.ButtonLabel,a.Minutes,a.ClockPolicy,a.AllowReset,a.MaxAttempts,a.ExternalTrainingPassPercentage,external=true,simFamily="external",name=a.External.Name,assistantEnabled=a.ExternalAssistantEnabled&&a.ExternalAssistantReference!=null}:new{a.ButtonLabel,a.Minutes,a.ClockPolicy,a.AllowReset,a.MaxAttempts,passPercentage=a.PassPercentage,requireCompletion=a.RequireCompletion,blockClipboard=a.BlockClipboard,bindBrowser=a.BindBrowser,restricted=a.Restricted,allowAnswerReview=a.AllowAnswerReview,awardFlagOnSuccess=a.AwardFlagOnSuccess,cooldownMinutes=a.CooldownMinutes,assistantEnabled=a.ExternalAssistantEnabled&&(a.AssistantReference!=null||a.ExternalAssistantReference!=null),compareOnly=IsCompareOnlyCode(a),simFamily=a.Environment.Engine==CodeSimulationEngine.Key?"code":"terminal",environment=new{a.Environment.Key,a.Environment.Version,a.Environment.Name,a.Environment.Engine,a.Environment.EngineVersion,view=SimulationAdapters.Find(a.Environment.Engine)?.View,a.Environment.Accent,a.Environment.Appearance,a.Environment.Commands},app=new{a.App.Key,a.App.Version,a.App.Name,a.App.Instructions,code=a.Environment.Engine==CodeSimulationEngine.Key?a.App.Code:null,language=a.Environment.Engine==CodeSimulationEngine.Key?a.Environment.Language:null,goals=a.App.Goals.Select(g=>new{g.Id,g.Title,flag=g.Kind=="Flag",g.Points,g.Kind,g.MinimumPercent,tests=a.Environment.Engine==CodeSimulationEngine.Key?g.TestCases.Select(t=>new{t.Input,t.Expected}):null})},
   board=a.Environment.Engine==CyberLabs.Domain.CustomEngine.Key&&a.Environment.Board=="esp32"
     ? new{a.Environment.Board,components=a.Environment.Components,unlockPoints=a.Environment.UnlockPoints,serialFlags=a.Environment.Flags.Select(f=>new{f.Key,f.Title,f.Hint,command=f.SerialCommand})}
     : null};

 /// <summary>Weighted percentage of completed non-Flag goals (or exact character similarity % in compare-only Code mode).</summary>
 public static decimal RequiredGoalsPercentage(SimActivity spec,SimState state){
  if(IsCompareOnlyCode(spec))return CompareCode(spec,state,PassThreshold(spec,null)).SimilarityPercent;
  var required=spec.App.Goals.Where(g=>g.Kind!="Flag").ToList();
  if(required.Count==0)return 0;
  var total=required.Sum(g=>g.Points<=0?1m:g.Points);
  var earned=required.Where(g=>SimulationEngine.Goal(g,spec.Environment,state)).Sum(g=>g.Points<=0?1m:g.Points);
  return total<=0?0:Math.Round(earned*100m/total,2);
 }

 /// <summary>True when every non-Flag goal in the activity evaluates as completed.</summary>
 public static bool AllRequiredGoalsComplete(SimActivity spec,SimState state){
  var required=spec.App.Goals.Where(g=>g.Kind!="Flag").ToList();
  if(required.Count==0)return false;
  return required.All(g=>SimulationEngine.Goal(g,spec.Environment,state));
 }

 /// <summary>Effective pass percentage threshold: Lab exam section setting wins, else package passPercentage, else 100%.</summary>
 public static decimal PassThreshold(SimActivity spec,Section? section)=>
  section?.Test.PassPercentage ?? (spec.PassPercentage is >=1 and <=100 ? spec.PassPercentage : 100m);

 /// <summary>True when required goals score (or comparison %) meets or exceeds the effective pass percentage threshold.</summary>
 public static bool FlagThresholdMet(SimActivity spec,SimState state,decimal threshold)=>
  RequiredGoalsPercentage(spec,state)>=threshold;
 public static void Schedule(SimulationSession s,SimActivity spec,DateTime now){
  if(s.Status is "Expired" or "Submitted"){s.NextCheckAt=null;return;}
  DateTime? next=s.LeaseUntil;
  if(spec.ClockPolicy=="Wall")next=Min(next,s.CreatedAt.AddMinutes(spec.Minutes));
  if(s.Deadline is DateTime d)next=Min(next,d);
  if(s.Status=="Open")next=Min(next,now.AddSeconds(SimClock.Remaining(s,spec,now)));
  s.NextCheckAt=next;
 }
 static DateTime Min(DateTime? a,DateTime b)=>a.HasValue&&a.Value<b?a.Value:b;
 public static async Task Settle(SimulationSession s,AppDb db){
  var spec=Spec(s);var now=DateTime.UtcNow;SimClock.Settle(s,spec,now);
  if(s.Status=="Expired"&&s.AttemptId is Guid aid){var a=await db.Attempts.SingleAsync(a=>a.Id==aid);if(a.SubmittedAt==null){var r=await db.Runs.SingleAsync(r=>r.Id==a.RunId);var lab=await db.Labs.SingleAsync(l=>l.Id==r.LabId);await SubmitAttempt(a,r,Json.Read<Definition>(lab.Definition),db);}}
  Schedule(s,spec,now);
 }
 public static async Task<(Run?,Lab?,Definition?,Section?,Attempt?)> Access(SimulationSession s,User u,HttpContext c,AppDb db,bool interactive){
  Rules.Require(s.OwnerId==u.Id,"جلسة غير موجودة.","NOT_FOUND",404);
  if(s.Preview){Author(u);return(null,null,null,null,null);}
  var(r,l,d)=await PlayEndpoints.Access(s.RunId!.Value,u,db,false,c);var section=d.Sections().Single(x=>x.Id==s.SectionId);
  Attempt? attempt=null;if(s.AttemptId is Guid aid){attempt=await db.Attempts.SingleAsync(a=>a.Id==aid);await AssessmentMonitor.Bound(attempt,c,db);}
  if(r.RoomId is Guid rid){await db.Lock(rid);var room=await db.Rooms.SingleAsync(x=>x.Id==rid);s.Deadline=Min(s.Deadline,room.ExpiresAt??DateTime.MaxValue);if(room.Status!="Active")s.Deadline=Min(s.Deadline,room.ClosedAt??DateTime.UtcNow);}
  if(interactive){Rules.Require(r.FinishedAt==null,"تم تثبيت نتيجة هذا التشغيل.","RUN_FINISHED",409);Rules.Require(r.RoomId!=null||l.Published&&!l.Archived,"اللاب غير متاح.","LAB_UNAVAILABLE",409);if(attempt!=null)AssessmentMonitor.Writable(attempt);}
  if(!s.Preview&&attempt==null&&s.Status is not("Submitted" or "Expired")){var spec=Spec(s);if(spec.BindBrowser||spec.Restricted){var st=State(s);if(st.BoundBrowserId is Guid bid){var dev=await BrowserSecurity.Current(c,db);Rules.Require(bid==dev.Id,"المحاولة مرتبطة بالمتصفح الذي بدأها.","ASSESSMENT_BROWSER_CHANGED",409);}}}
  return(r,l,d,section,attempt);
 }
 static async Task<object?> Approval(SimulationSession s,AppDb db,HttpContext? c){
  if(c==null||s.Preview||s.AttemptId==null)return null;
  var a=await db.Attempts.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==s.AttemptId);if(a==null||!a.Restricted)return null;
  if(!await BrowserSecurity.Live(c,db))return new{state="PageInactive"};
  var r=await db.Runs.AsNoTracking().SingleAsync(r=>r.Id==s.RunId);var browser=await BrowserSecurity.Current(c,db);var scope=r.RoomId??r.LabId;
  var row=await db.BrowserApprovals.AsNoTracking().Where(x=>x.StudentId==r.StudentId&&x.BrowserId==browser.Id&&x.ScopeId==scope).OrderByDescending(x=>x.CreatedAt).FirstOrDefaultAsync();
  return new{state=row?.State??"Missing",requestId=row?.Id,browserId=browser.Id,scopeKind=r.RoomId.HasValue?"Room":"Lab"};
 }
 /// <summary>Reward is separate from any in-world flags and never returned to previews or before a successful submission.</summary>
 public static string? Reward(SimulationSession session,SimState state)=>!session.Preview&&session.Status=="Submitted"&&session.SubmittedAt.HasValue&&session.Passed&&!string.IsNullOrEmpty(state.RewardFlag)?state.RewardFlag:null;
 public static async Task<object> View(SimulationSession s,AppDb db)=>await View(s,db,null);
 public static async Task<object> View(SimulationSession s,AppDb db,HttpContext? c){
  var spec=Spec(s);var state=State(s);var e=spec.Environment;var now=DateTime.UtcNow;Attempt? attempt=s.AttemptId.HasValue?await db.Attempts.SingleAsync(a=>a.Id==s.AttemptId):null;
  var held=attempt!=null&&AssessmentProtection.Held(attempt,now);
  var reviewAllowed=true;
  Section? examSection=null;
  if(!s.Preview&&s.RunId.HasValue){
   var lab=await db.Runs.AsNoTracking().Where(r=>r.Id==s.RunId.Value).Join(db.Labs.AsNoTracking(),r=>r.LabId,l=>l.Id,(r,l)=>new{l.Id,l.Definition}).SingleAsync();
   var definition=Json.Read<Definition>(lab.Definition);
   if(s.AttemptId.HasValue)examSection=definition.Sections().SingleOrDefault(x=>x.Id==s.SectionId);
   if(attempt?.SubmittedAt!=null){
    await AssessmentReviewPolicies.Apply(db,lab.Id,definition);
    reviewAllowed=ExperienceEndpoints.AnswerReviewAllowed(definition,attempt.SectionId);
   }else if(attempt==null&&s.Status is "Submitted" or "Expired"){
    reviewAllowed=spec.AllowAnswerReview;
   }
  }
  var rawThreshold=PassThreshold(spec,examSection);
  var passThreshold=IsCompareOnlyCode(spec)?EffectiveCodeThreshold(spec,rawThreshold):rawThreshold;
  var requiredPercent=RequiredGoalsPercentage(spec,state);
  var canSubmit=!spec.RequireCompletion||requiredPercent>=passThreshold;
  var blockClipboard=(attempt?.BlockClipboard==true||spec.BlockClipboard)&&attempt?.SubmittedAt==null&&s.Status is not("Submitted" or "Expired");
  var hideDetail=held||!reviewAllowed;
  var assistantPreviewAvailable=s.Preview&&(spec.AssistantReference!=null||spec.ExternalAssistantReference!=null);
  if(spec.External!=null){
   var grade=hideDetail?null:state.ExternalGrade??ExternalSimulationGrader.Grade(spec.External,state.ExternalValues);
   return new{s.Id,s.Preview,s.Number,s.Status,s.Revision,s.SubmittedAt,s.Percentage,s.Passed,rewardFlag=Reward(s,state),serverTime=now,remainingSeconds=SimClock.Remaining(s,spec,now),s.Deadline,activity=Public(spec),assistantPreviewAvailable=s.Preview&&spec.ExternalAssistantReference!=null,external=true,document=hideDetail?null:ExternalSimulationPackageReader.Public(spec.External),values=hideDetail?null:state.ExternalValues,grade,reviewAllowed,blockClipboard,attempt=attempt==null?null:PlayEndpoints.ViewAttempt(attempt,allowAnswerReview:reviewAllowed),copyAllowed=!blockClipboard,pasteAllowed=!blockClipboard,leaseGraceSeconds=SimClock.LeaseSeconds,approval=await Approval(s,db,c)};
  }
  var prefix=state.Cwd=="/"?"/":state.Cwd+"/";
  var codeComparison=hideDetail?null:BuildCodeComparison(spec,state,passThreshold);
  return new{s.Id,s.Preview,s.Number,s.Status,s.Revision,s.SubmittedAt,s.Percentage,s.Passed,rewardFlag=Reward(s,state),passThreshold,requiredPercent,requireCompletion=spec.RequireCompletion,canSubmit,codeComparison,serverTime=now,remainingSeconds=SimClock.Remaining(s,spec,now),s.Deadline,activity=Public(spec),assistantPreviewAvailable,prompt=SimulationEngine.Prompt(e,state),cwd=SimulationEngine.DisplayPath(state.Cwd,e.Engine),reviewAllowed,blockClipboard,transcript=hideDetail?[]:state.Transcript,
   earned=hideDetail?0:state.Earned,unlocked=!hideDetail&&state.Unlocked,serialOut=hideDetail?"":state.SerialOut,sketch=hideDetail?[]:state.Sketch,compiled=!hideDetail&&state.Compiled,uploaded=!hideDetail&&state.Uploaded,
   code=hideDetail?"":state.Code,codeResult=hideDetail?null:state.CodeResult,
   components=hideDetail?[]:state.Components,
   goals=hideDetail?[]:spec.App.Goals.Select(g=>new{g.Id,g.Title,flag=g.Kind=="Flag",g.Points,g.Kind,g.MinimumPercent,complete=g.Kind=="CodeMatches"&&IsCompareOnlyCode(spec)?CompareCode(spec,state,passThreshold).SimilarityPercent>=passThreshold:SimulationEngine.Goal(g,e,state)}).ToArray(),
   files=hideDetail?[]:state.Files.Where(f=>f.Path!=state.Cwd&&f.Path.StartsWith(prefix)&&!f.Path[prefix.Length..].Contains('/')).OrderByDescending(f=>f.Directory).ThenBy(f=>f.Path).Select(f=>new{path=SimulationEngine.DisplayPath(f.Path,e.Engine),name=f.Path[prefix.Length..],f.Directory,bytes=f.Content.Length}).ToArray(),
   allPaths=hideDetail?[]:state.Files.OrderBy(f=>f.Path).Select(f=>new{path=SimulationEngine.DisplayPath(f.Path,e.Engine),f.Directory}).Take(256).ToArray(),
   devices=hideDetail?[]:state.Devices.Select(d=>new{d.Name,d.Interfaces}).ToArray(),links=e.Links,device=state.Device,attempt=attempt==null?null:PlayEndpoints.ViewAttempt(attempt,allowAnswerReview:reviewAllowed),copyAllowed=!blockClipboard,pasteAllowed=!blockClipboard,leaseGraceSeconds=SimClock.LeaseSeconds,approval=await Approval(s,db,c)};
 }
 public static async Task SubmitAttempt(Attempt a,Run r,Definition d,AppDb db){
  if(a.SubmittedAt!=null)return;var session=await db.SimulationSessions.SingleOrDefaultAsync(s=>s.AttemptId==a.Id);var section=d.Sections().Single(s=>s.Id==a.SectionId);
  if(session==null){a.SubmittedAt=DateTime.UtcNow;a.Passed=false;a.Percentage=0;a.AwardedPoints=0;await db.SaveChangesAsync();return;}
  var spec=Spec(session);SimClock.Pause(session,spec,DateTime.UtcNow);var state=State(session);var percent=Percentage(spec,state);a.SubmittedAt=DateTime.UtcNow;a.Percentage=percent;a.Passed=percent>=section.Test.PassPercentage;
  a.AwardedPoints=a.Passed?Math.Round(ContentRules.CorePoints(section)*(100-section.Test.Penalties[a.Number-1])/100,2):0;
  session.SubmittedAt=a.SubmittedAt;session.Percentage=percent;session.Passed=a.Passed;session.ActiveSince=null;session.LeaseUntil=null;if(session.Status!="Expired")session.Status="Submitted";session.NextCheckAt=null;
  db.Log(session.OwnerId,"SimulationAssessmentSubmitted",session.Id,Json.Write(new{session.RunId,session.ActivityId,session.Number,percent,a.Passed,a.AwardedPoints,serverGraded=true}));await db.SaveChangesAsync();
  if(a.Passed&&r.FinishedAt==null)await LearningService.Record(r,d,section,section.Id,"PracticalAssessment",a.AwardedPoints,db);
 }
 public static bool TrainingPassed(SimActivity spec,decimal percentage)=>percentage>=(spec.External!=null?spec.ExternalTrainingPassPercentage:PassThreshold(spec,null));
 public static async Task SubmitTraining(SimulationSession s,Run? r,Definition? d,Section? section,AppDb db){
  var spec=Spec(s);var state=State(s);s.Percentage=Percentage(spec,state);s.Passed=TrainingPassed(spec,s.Percentage);s.SubmittedAt=DateTime.UtcNow;SimClock.Pause(s,spec,DateTime.UtcNow);s.Status="Submitted";s.NextCheckAt=null;
  if(!s.Preview&&r!=null&&d!=null&&section!=null&&r.FinishedAt==null){
   var block=section.Blocks.Single(b=>b.Id==s.ActivityId);
   var penalty=spec.Penalties.Count>0&&s.Number>0&&s.Number-1<spec.Penalties.Count?Math.Clamp(spec.Penalties[s.Number-1],0,90):0;
   // In Learning mode, submitting marks the block completed so the student can advance to the next stage.
   // Award full points when passed, or proportional score when submitted below threshold.
   var fullPts=Math.Round(block.Points*(100-penalty)/100m,2);
   var pts=s.Passed?fullPts:Math.Round(fullPts*Math.Clamp(s.Percentage,0m,100m)/100m,2);
   await LearningService.Record(r,d,section,block.Id,"Simulation",pts,db);
  }
  db.Log(s.OwnerId,s.Preview?"SimulationPreviewSubmitted":"SimulationTrainingSubmitted",s.Id,Json.Write(new{s.Percentage,s.Passed,serverGraded=true}));
 }
}

public sealed class SimulationLifecycle(IServiceScopeFactory scopes,OperationGate gate,ILogger<SimulationLifecycle> logger):BackgroundService {
 protected override async Task ExecuteAsync(CancellationToken token){using var timer=new PeriodicTimer(TimeSpan.FromSeconds(5));while(!token.IsCancellationRequested){try{
  using var lease=gate.TryRead();if(gate.Root==null||lease!=null&&!gate.Maintenance){await using var scope=scopes.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<AppDb>();if(await db.Database.CanConnectAsync(token)&&!(await db.Database.GetPendingMigrationsAsync(token)).Any()){
   var ids=await db.SimulationSessions.AsNoTracking().Where(s=>s.NextCheckAt!=null&&s.NextCheckAt<=DateTime.UtcNow).OrderBy(s=>s.NextCheckAt).Take(100).Select(s=>new{s.Id,s.OwnerId}).ToListAsync(token);
   foreach(var item in ids){await using var tx=await db.Database.BeginTransactionAsync(token);await db.Lock(item.OwnerId);var s=await db.SimulationSessions.SingleAsync(x=>x.Id==item.Id,token);await SimulationService.Settle(s,db);await db.SaveChangesAsync(token);await tx.CommitAsync(token);db.ChangeTracker.Clear();}
  }}
 }catch(OperationCanceledException)when(token.IsCancellationRequested){break;}catch(Exception ex){logger.LogError(ex,"Simulation lifecycle will retry without deleting state");}
 try{if(!await timer.WaitForNextTickAsync(token))break;}catch(OperationCanceledException){break;}}}
}
