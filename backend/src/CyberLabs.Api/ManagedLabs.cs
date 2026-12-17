using System.Net.Http.Headers;
using System.Net.Security;
using System.Security.Cryptography;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;

public class ManagedWorkerOptions {
 public string Name {get;set;}=""; public string Url {get;set;}="";
 public string Key {get;set;}=""; public string CertificateSha256 {get;set;}="";
 public string PublicHost {get;set;}="";
 public bool TestLoopbackHttp {get;set;}
}
public sealed class ManagedAgentClient(IConfiguration cfg,IHostEnvironment env) {
 public List<ManagedWorkerOptions> Workers=>cfg.GetSection("ManagedLabs:Workers").Get<List<ManagedWorkerOptions>>()??[];
 public bool Enabled=>cfg.GetValue<bool>("ManagedLabs:Enabled")&&Workers.Count>0;
 public bool SharedEnabled=>cfg.GetValue<bool>("ManagedLabs:SharedEnabled");
 public int SharedCapacity=>Math.Clamp(cfg.GetValue("ManagedLabs:MaxSharedStudents",30),1,1000);
 public int Capacity=>Math.Clamp(cfg.GetValue("ManagedLabs:MaxActive",1),1,200);
 public ManagedWorkerOptions Worker(string name)=>Workers.SingleOrDefault(w=>w.Name==name)??throw new DomainError("WORKER_NOT_CONFIGURED","عامل البيئة غير مهيأ؛ راجع الإدارة.",409);
 public async Task<T> Call<T>(string name,HttpMethod method,string path,object? body=null,CancellationToken ct=default){
  var w=Worker(name);Rules.Require(Uri.TryCreate(w.Url,UriKind.Absolute,out var u)&&u.UserInfo==""&&u.AbsolutePath=="/","عنوان العامل غير صالح.");
  var test=w.TestLoopbackHttp&&env.IsDevelopment()&&u!.IsLoopback;
  Rules.Require(w.Key.Length>=48&&(u!.Scheme=="https"&&w.CertificateSha256.Length==64||test&&u.Scheme=="http"),"يلزم HTTPS ببصمة معتمدة ومفتاح إدارة قوي للعامل.","WORKER_TRANSPORT_UNSAFE",409);
  using var handler=new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseProxy=false};
  if(!test)handler.ServerCertificateCustomValidationCallback=(_,cert,_,_)=>cert!=null&&cert.NotBefore.ToUniversalTime()<=DateTime.UtcNow&&cert.NotAfter.ToUniversalTime()>DateTime.UtcNow&&ManagedRules.EqualHash(cert.GetCertHashString(HashAlgorithmName.SHA256).ToUpperInvariant(),w.CertificateSha256.ToUpperInvariant());
  using var http=new HttpClient(handler){BaseAddress=u,Timeout=TimeSpan.FromSeconds(20)};
  using var request=new HttpRequestMessage(method,path);request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",w.Key);
  if(body!=null)request.Content=JsonContent.Create(body,options:Json.Options);
  using var response=await http.SendAsync(request,ct);
  if(!response.IsSuccessStatusCode)throw new DomainError("LAB_AGENT_UNAVAILABLE","عامل التشغيل لم يقبل الطلب؛ تحقق من السعة والقالب والاتصال في الإدارة.",503);
  if(typeof(T)==typeof(bool))return (T)(object)true;
  return await response.Content.ReadFromJsonAsync<T>(Json.Options,ct)??throw new DomainError("LAB_AGENT_REPLY","استجابة العامل غير مكتملة.",503);
 }
}
public static class ManagedLabs {
 public static void ValidateGrant(AgentGrant grant,ManagedWorkerOptions worker,string platformHost){
  var valid=Uri.TryCreate(grant.Gateway,UriKind.Absolute,out var gateway)&&gateway.Host.Equals(worker.PublicHost,StringComparison.OrdinalIgnoreCase)&&!gateway.Host.Equals(platformHost,StringComparison.OrdinalIgnoreCase)&&gateway.UserInfo==""&&gateway.AbsolutePath=="/"&&gateway.Query==""&&gateway.Fragment==""&&gateway.Port is >=1024 and <=65535;
  valid=valid&&((gateway!.Scheme=="https"&&ManagedRules.EqualHash(grant.CertificateSha256.ToUpperInvariant(),worker.CertificateSha256.ToUpperInvariant()))||(worker.TestLoopbackHttp&&gateway!.Scheme=="http"&&gateway.IsLoopback));
  valid=valid&&(grant.Url==""||Uri.TryCreate(grant.Url,UriKind.Absolute,out var web)&&web.Scheme==gateway!.Scheme&&web.Host.Equals(worker.PublicHost,StringComparison.OrdinalIgnoreCase)&&web.UserInfo==""&&web.Port is >=1024 and <=65535&&web.AbsolutePath=="/__rayat/enter"&&web.Fragment=="");
  Rules.Require(valid,"يجب أن تكون بوابة الهدف على أصل مستقل وببصمة العامل المعتمدة، دون بيانات مستخدم أو إعادة توجيه غير موثوقة.","GATEWAY_ORIGIN_UNSAFE",409);
 }
 public static readonly Guid QueueLock=Guid.Parse("cffb5b01-568b-49a8-ad00-545f145a9969");
 public static object Objective(TaskFlagObjective f,ISet<Guid> solved,string? dynamicPrefix=null)=>new{f.Id,f.Key,f.Title,f.Question,f.Points,f.Required,FlagHint=dynamicPrefix==null?f.FlagHint:f.FlagContentOnly?FlagHints.WithPrefix(f.FlagHint,dynamicPrefix):dynamicPrefix+"{"+new string('*',32)+"}",solved=solved.Contains(f.Id)};
 public static async Task<List<TaskFlagObjective>> Flags(Run r,Section s,Lab l,AppDb db,FileVault vault,IConfiguration cfg){
  if(CatalogRules.Shared(s))return CatalogRules.Assigned(await Session(db,r.Id,s.Id))?.Flags??[];
  if(s.TaskMode is "LinkPool" or "ZipPool"){
   var a=await db.TaskAssignments.SingleOrDefaultAsync(a=>a.RunId==r.Id&&a.SectionId==s.Id);
   if(a==null)a=await ZipTasks.Assign(r.Id,s,db,vault,LabSecrets.For(l,cfg));
   var list=Json.Read<List<TaskFlagObjective>>(a.FlagsJson);
   if(list.Count==0)return [new(){Id=s.Id,Key="FLAG1",Title="فلاغ الهدف المخصص",Points=ContentRules.CorePoints(s),FlagHash=a.FlagHash,FlagContentOnly=a.FlagContentOnly,FlagHint=s.TaskVariants.FirstOrDefault(v=>v.FlagHash==a.FlagHash)?.FlagHint??""}];
   return list;
  }
  return s.Flags;
 }
 public static Section TaskSection(Definition d,Guid sid){var s=d.Sections().SingleOrDefault(s=>s.Id==sid);Rules.Require(s?.Type=="Task"&&ManagedRules.Flexible(s),"هذه ليست مهمة فلاغات مرنة.");return s!;}
 public static async Task<ManagedLabSession?> Session(AppDb db,Guid run,Guid sid)=>await db.ManagedSessions.SingleOrDefaultAsync(s=>s.RunId==run&&s.SectionId==sid);
 public static async Task Live(AppDb db,Run r,Section s){
  if(s.TaskMode!="ManagedEnvironment")return;
  var session=await Session(db,r.Id,s.Id);Rules.Require(session?.State=="Ready"&&session.ExpiresAt>DateTime.UtcNow&&session.RequestedAction=="","انتهت صلاحية البيئة أو لم تصبح جاهزة؛ الوقت لا يتجدد بتحديث الصفحة.","LAB_SESSION_NOT_READY",409);
 }
 public static bool CanFinish(Section s,List<TaskFlagObjective> flags,ISet<Guid> solved)=>ManagedRules.Complete(new Section{Flags=flags,MinimumFlags=s.MinimumFlags},solved);
 public static async Task<object> View(ManagedLabSession? x,AppDb db,Section s){
  var template=x==null?null:await db.ManagedTemplates.AsNoTracking().SingleAsync(t=>t.Id==x.TemplateId);
  return new{serverTime=DateTime.UtcNow,session=x==null?null:new{x.Id,x.State,x.Detail,x.ReadyAt,x.ExpiresAt,x.Resets,x.RequestedAction,templateName=template!.Name,runtime=template.Runtime},minutes=x?.Minutes??s.Managed.Minutes,allowReset=!CatalogRules.Shared(s)&&s.Managed.AllowReset,maxResets=s.Managed.MaxResets,shared=CatalogRules.Shared(s)};
 }
 public static void Map(WebApplication app){
  var g=app.MapGroup("/api/managed").RequireAuthorization().RequireRateLimiting("play").AddEndpointFilter<PolicyFilter>();
  g.MapGet("/connector/windows",(HttpContext c)=>{var path=Path.Combine(AppContext.BaseDirectory,"connectors","RayatSecure-Connect.exe");if(!File.Exists(path))return Results.Json(new{code="CONNECTOR_NOT_PACKAGED",message="ملف الموصل غير موجود في runtime/connectors؛ راجع تثبيت الحزمة الكاملة."},statusCode:503);c.Response.Headers.CacheControl="no-store";return Results.File(path,"application/octet-stream","RayatSecure-Connect.exe",enableRangeProcessing:true);});
  g.MapGet("/templates",async(AppDb db,HttpContext c)=>{
   var u=await c.Actor(db);Rules.Require(u.Role is "Admin" or "SuperAdmin" or "Doctor","غير مصرح.","FORBIDDEN",403);
   return await db.ManagedTemplates.AsNoTracking().Where(t=>t.Active).OrderBy(t=>t.Name).Select(t=>new{t.Id,t.Name,t.Runtime,t.MemoryMiB,t.FlagKeys,t.Ports,t.VerifiedAt}).Take(500).ToListAsync();
  });
  g.MapGet("/operations",async(AppDb db,HttpContext c,ManagedAgentClient client)=>{
   Security.Admin(await c.Actor(db));var rows=await db.ManagedSessions.AsNoTracking().OrderByDescending(x=>x.CreatedAt).Take(150).Join(db.ManagedTemplates,x=>x.TemplateId,t=>t.Id,(x,t)=>new{x.Id,x.State,x.CreatedAt,x.ReadyAt,x.ExpiresAt,x.Detail,x.Resets,x.RequestedAction,x.StudentId,x.RunId,templateName=t.Name,t.Runtime,t.Worker}).ToListAsync();
   return new{enabled=client.Enabled,capacity=client.Capacity,workers=client.Workers.Select(w=>new{w.Name,w.PublicHost,configured=w.Key.Length>=48&&w.CertificateSha256.Length==64}),sessions=rows};
  });
  g.MapPost("/workers/{name}/sync",async(string name,AppDb db,HttpContext c,ManagedAgentClient client)=>{
   Security.Owner(await c.Actor(db));var templates=await client.Call<List<AgentTemplateInfo>>(name,HttpMethod.Get,"control/templates");
   Rules.Require(templates.Count<=200,"قوالب العامل كثيرة جدًا.");
   foreach(var t in templates){Rules.Require(t.Id.Length is >0 and <=80&&t.Fingerprint.Length==64&&t.FlagKeys.All(ManagedRules.FlagKey),"بيانات قالب العامل غير صالحة.");
    var row=await db.ManagedTemplates.SingleOrDefaultAsync(x=>x.Worker==name&&x.RemoteId==t.Id&&x.Fingerprint==t.Fingerprint);
    if(row==null){row=new(){Worker=name,RemoteId=t.Id,Fingerprint=t.Fingerprint};db.ManagedTemplates.Add(row);}
    row.Name=t.Name;row.Runtime=t.Runtime;row.MemoryMiB=t.MemoryMiB;row.FlagKeys=Json.Write(t.FlagKeys);row.Ports=Json.Write(t.Ports);row.Active=true;row.VerifiedAt=DateTime.UtcNow;
    await db.ManagedTemplates.Where(x=>x.Worker==name&&x.RemoteId==t.Id&&x.Fingerprint!=t.Fingerprint).ExecuteUpdateAsync(p=>p.SetProperty(x=>x.Active,false));
   }
   var remote=templates.Select(t=>t.Id).ToArray();await db.ManagedTemplates.Where(x=>x.Worker==name&&!remote.Contains(x.RemoteId)).ExecuteUpdateAsync(p=>p.SetProperty(x=>x.Active,false));
   db.Log(c.Id(),"ManagedTemplatesSynced",name,Json.Write(new{count=templates.Count}));await db.SaveChangesAsync();return new{count=templates.Count};
  });
  g.MapPost("/sessions/{id:guid}/stop",async(Guid id,AppDb db,HttpContext c)=>{Security.Admin(await c.Actor(db));var row=await db.ManagedSessions.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id)??throw new DomainError("NOT_FOUND","الجلسة غير موجودة.",404);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(row.StudentId);var x=await db.ManagedSessions.SingleAsync(x=>x.Id==id);x.RequestedAction="Stop";x.ActionAt=DateTime.UtcNow;x.Revision++;db.Log(c.Id(),"ManagedSessionStopRequested",id);await db.SaveChangesAsync();await tx.CommitAsync();return Results.Ok();});
  var p=app.MapGroup("/api/play/runs/{id:guid}/sections/{sid:guid}").RequireAuthorization().RequireRateLimiting("play").AddEndpointFilter<PolicyFilter>();
  p.MapGet("/flags",async(Guid id,Guid sid,AppDb db,HttpContext c,FileVault vault,IConfiguration cfg)=>{
   var u=await c.Actor(db);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(u.Id);var(r,l,d)=await PlayEndpoints.Access(id,u,db,false,c);var s=TaskSection(d,sid);
   var flags=await Flags(r,s,l,db,vault,cfg);var solved=(await db.RunItems.Where(i=>i.RunId==id&&i.Kind=="TaskFlag"&&i.SectionId==sid).Select(i=>i.ItemId).ToListAsync()).ToHashSet();
   var assignment=await db.TaskAssignments.AsNoTracking().SingleOrDefaultAsync(a=>a.RunId==id&&a.SectionId==sid);var session=await Session(db,id,sid);await tx.CommitAsync();
   var selected=CatalogRules.Assigned(session);
   return new{assigned=selected==null?null:new{selected.Title,selected.Description,selected.Version},flags=flags.Select(f=>Objective(f,solved,s.TaskMode=="ManagedEnvironment"&&!CatalogRules.Shared(s)?session?.FlagPrefix??"RayatSecure":f.FlagContentOnly?assignment?.FlagPrefix:null)),s.MinimumFlags,s.SequentialFlags,canFinish=CanFinish(s,flags,solved),closed=Json.Read<Dictionary<Guid,decimal>>(r.Progress).ContainsKey(sid)||await db.RunItems.AnyAsync(i=>i.RunId==id&&i.ItemId==sid),targetUrl=assignment?.TargetUrl,fileUrl=assignment?.TemplateAssetId!=null?$"/api/play/runs/{id}/sections/{sid}/task-file/content":null,fileName=assignment?.FileName,environment=s.TaskMode=="ManagedEnvironment"?await View(session,db,s):null};
  });
  p.MapPost("/flags/{flagId:guid}",async(Guid id,Guid sid,Guid flagId,FlagDto x,AppDb db,HttpContext c,FileVault vault,IConfiguration cfg)=>{
   var u=await c.Actor(db);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(u.Id);var(r,l,d)=await PlayEndpoints.Access(id,u,db,true,c);var s=TaskSection(d,sid);
   Rules.Require(!Json.Read<Dictionary<Guid,decimal>>(r.Progress).ContainsKey(sid)&&!await db.RunItems.AnyAsync(i=>i.RunId==id&&i.ItemId==sid),"أُغلقت المهمة.","SECTION_CLOSED",409);await Live(db,r,s);Rules.Require(x.Flag.Length is >0 and <=500,"الفلاغ غير صالح.");
   var flags=await Flags(r,s,l,db,vault,cfg);var f=flags.SingleOrDefault(f=>f.Id==flagId)??throw new DomainError("NOT_FOUND","فلاغ غير مسند لهذه المهمة.",404);
   var solved=(await db.RunItems.Where(i=>i.RunId==id&&i.SectionId==sid&&i.Kind=="TaskFlag").Select(i=>i.ItemId).ToListAsync()).ToHashSet();
   if(solved.Contains(f.Id)){await tx.CommitAsync();return new{correct=true,alreadySolved=true};}
   Rules.Require(!s.SequentialFlags||flags.TakeWhile(z=>z.Id!=flagId).All(z=>solved.Contains(z.Id)),"أكمل الفلاغات السابقة أولًا.","FLAG_ORDER",409);
   var expected=f.FlagHash;if(s.TaskMode=="ManagedEnvironment"&&!CatalogRules.Shared(s)){var session=(await Session(db,id,sid))!;expected=Security.HashFlag(LabSecrets.Verifier(l,cfg),ManagedRules.PersonalFlag(LabSecrets.Verifier(l,cfg),session.Id,f.Id,session.FlagPrefix));}
   var verifier=CatalogRules.Shared(s)?CatalogRules.Assigned(await Session(db,r.Id,s.Id))!.Verifier:LabSecrets.Verifier(l,cfg);
   var value=x.Flag;var valid=true;if(f.FlagContentOnly){var assignment=await db.TaskAssignments.AsNoTracking().SingleOrDefaultAsync(a=>a.RunId==id&&a.SectionId==sid);valid=FlagStandard.TryExtract(x.Flag,assignment?.FlagPrefix,out value);}var correct=valid&&ManagedRules.EqualHash(expected,Security.HashFlag(verifier,value));
   db.Log(u.Id,"TaskFlagSubmission",flagId,Json.Write(new{runId=id,sectionId=sid,correct}));
   if(correct)await LearningService.Record(r,d,s,f.Id,"TaskFlag",f.Points,db);else await db.SaveChangesAsync();
   await tx.CommitAsync();return new{correct,alreadySolved=false};
  });
  p.MapPost("/flags/finish",async(Guid id,Guid sid,AppDb db,HttpContext c,FileVault vault,IConfiguration cfg)=>{
   var u=await c.Actor(db);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(u.Id);var(r,l,d)=await PlayEndpoints.Access(id,u,db,false,c);var s=TaskSection(d,sid);if(await db.RunItems.AnyAsync(i=>i.RunId==id&&i.ItemId==sid)){await tx.CommitAsync();return new{r.Points,r.FinishedAt};}await PlayEndpoints.Access(id,u,db,true,c);await Live(db,r,s);
   var flags=await Flags(r,s,l,db,vault,cfg);var solved=(await db.RunItems.Where(i=>i.RunId==id&&i.SectionId==sid&&i.Kind=="TaskFlag").Select(i=>i.ItemId).ToListAsync()).ToHashSet();
   Rules.Require(CanFinish(s,flags,solved),"لم تستوفِ الفلاغات المطلوبة بعد.","FLAGS_REQUIRED",409);
   await LearningService.Record(r,d,s,s.Id,"Task",0,db);var session=await Session(db,id,sid);if(session!=null){session.RequestedAction="Stop";session.ActionAt=DateTime.UtcNow;session.Revision++;await db.SaveChangesAsync();}
   await tx.CommitAsync();return new{r.Points,r.FinishedAt};
  });
  p.MapPost("/environment/start",async(Guid id,Guid sid,AppDb db,HttpContext c,ManagedAgentClient client)=>{
   var u=await c.Actor(db);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(u.Id);await db.Lock(QueueLock);var(r,l,d)=await PlayEndpoints.Access(id,u,db,true,c);var s=TaskSection(d,sid);
   Rules.Require(s.TaskMode=="ManagedEnvironment"&&client.Enabled&&(!CatalogRules.Shared(s)||client.SharedEnabled),"خدمة البيئات غير مهيأة؛ راجع الإدارة.","LABS_NOT_CONFIGURED",409);Rules.Require(!Json.Read<Dictionary<Guid,decimal>>(r.Progress).ContainsKey(sid),"المهمة مكتملة.","SECTION_CLOSED",409);
   var session=await Session(db,id,sid);
   if(session==null){
    Rules.Require(!await db.ManagedSessions.AnyAsync(x=>x.StudentId==u.Id&&(x.State=="Queued"||x.State=="Starting"||x.State=="Prepared"||x.State=="Ready"||x.State=="Resetting"||x.State=="Stopping")),"لديك بيئة قائمة أو في الطابور؛ لا تشغّل بيئات متعددة في الوقت نفسه.","STUDENT_ENVIRONMENT_LIMIT",409);
    Rules.Require(await db.ManagedSessions.CountAsync(x=>x.State=="Queued")<500,"طابور البيئات ممتلئ؛ حاول لاحقًا.","LAB_QUEUE_FULL",409);
    if(CatalogRules.Shared(s)){
     var ids=s.Managed.Choices.Select(q=>q.ExerciseId).ToList();
     var active=await db.EnvironmentExercises.Where(e=>ids.Contains(e.Id)&&e.Active&&db.ManagedTemplates.Any(t=>t.Id==e.TemplateId&&t.Active&&t.Runtime==CatalogRules.Runtime)).Select(e=>e.Id).ToListAsync();
     var candidates=s.Managed.Choices.Where(q=>active.Contains(q.ExerciseId)).ToList();Rules.Require(candidates.Count>0,"تمارين المجموعة في صيانة أو غير متاحة.","LAB_TEMPLATE_UNAVAILABLE",409);
     if(s.Managed.Distribution=="Balanced"){
      var counts=await db.ManagedSessions.Where(q=>q.SectionId==sid&&q.CatalogExerciseId!=null&&db.Runs.Any(rr=>rr.Id==q.RunId&&rr.LabId==l.Id)).GroupBy(q=>q.CatalogExerciseId!.Value).Select(g=>new{Id=g.Key,Count=g.Count()}).ToDictionaryAsync(q=>q.Id,q=>q.Count);
      var min=candidates.Min(q=>counts.GetValueOrDefault(q.ExerciseId));candidates=candidates.Where(q=>counts.GetValueOrDefault(q.ExerciseId)==min).ToList();
     }
     var choice=candidates[RandomNumberGenerator.GetInt32(candidates.Count)];DateTime? hard=null;if(r.RoomId is Guid roomId)hard=(await db.Rooms.SingleAsync(q=>q.Id==roomId)).ExpiresAt;
     session=new(){StudentId=u.Id,RunId=id,SectionId=sid,TemplateId=choice.TemplateId,CatalogExerciseId=choice.ExerciseId,ExerciseSnapshot=Json.Write(choice),Minutes=s.Managed.Minutes,HardDeadline=hard};
    }else{
    var candidates=await db.ManagedTemplates.Where(t=>s.Managed.TemplateIds.Contains(t.Id)&&t.Active).OrderBy(t=>t.Id).ToListAsync();Rules.Require(candidates.Count==s.Managed.TemplateIds.Count&&candidates.Count>0,"قوالب المهمة غير متاحة.","LAB_TEMPLATE_UNAVAILABLE",409);
    if(s.Managed.Distribution=="Balanced"){
     var counts=await db.ManagedSessions.Where(x=>x.SectionId==sid&&x.RunId!=id&&db.Runs.Any(rr=>rr.Id==x.RunId&&rr.LabId==l.Id)).GroupBy(x=>x.TemplateId).Select(g=>new{Id=g.Key,Count=g.Count()}).ToDictionaryAsync(x=>x.Id,x=>x.Count);
     var min=candidates.Min(t=>counts.GetValueOrDefault(t.Id));candidates=candidates.Where(t=>counts.GetValueOrDefault(t.Id)==min).ToList();
    }
    DateTime? hard=null;if(r.RoomId is Guid roomId)hard=(await db.Rooms.SingleAsync(x=>x.Id==roomId)).ExpiresAt;
    session=new(){StudentId=u.Id,RunId=id,SectionId=sid,TemplateId=candidates[RandomNumberGenerator.GetInt32(candidates.Count)].Id,Minutes=s.Managed.Minutes,HardDeadline=hard};    }
    if(!CatalogRules.Shared(s))session.FlagPrefix=FlagStandard.PrefixOrDefault((await db.ReportBranding.AsNoTracking().SingleOrDefaultAsync(z=>z.Id==1))?.FlagPrefix);
    db.ManagedSessions.Add(session);db.Log(u.Id,"ManagedEnvironmentAssigned",session.Id,Json.Write(new{runId=id,sectionId=sid,templateId=session.TemplateId}));await db.SaveChangesAsync();
   }
   await tx.CommitAsync();return await View(session,db,s);
  });
  p.MapPost("/environment/{action}",async(Guid id,Guid sid,string action,AppDb db,HttpContext c,ManagedAgentClient client)=>{
   var u=await c.Actor(db);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(u.Id);var(r,l,d)=await PlayEndpoints.Access(id,u,db,true,c);var s=TaskSection(d,sid);Rules.Require(s.TaskMode=="ManagedEnvironment","ليست بيئة مُدارة.");
   var x=await Session(db,id,sid)??throw new DomainError("NOT_FOUND","ابدأ البيئة أولًا.",404);var t=await db.ManagedTemplates.SingleAsync(t=>t.Id==x.TemplateId);
   if(action is "open" or "connector"){
    await Live(db,r,s);var grant=await client.Call<AgentGrant>(t.Worker,HttpMethod.Post,$"control/sessions/{x.Id}/grant",new AgentGrantRequest(await db.Sessions.Where(z=>z.Id==Guid.Parse(c.User.FindFirst("session_id")!.Value)).Select(z=>z.Family).SingleAsync()));var w=client.Worker(t.Worker);
    ValidateGrant(grant,w,c.Request.Host.Host);
    c.Response.Headers.CacheControl="no-store";await tx.CommitAsync();
    if(action=="connector")return Results.File(System.Text.Encoding.UTF8.GetBytes(Json.Write(new{version=1,sessionId=x.Id,gateway=grant.Gateway,certificateSha256=grant.CertificateSha256,token=grant.Token,target=grant.Target,ports=grant.Ports,expiresAt=grant.ExpiresAt,socksPort=1080})),"application/json","session.rayat.json");
    return Results.Ok(new{url=grant.Url,target=grant.Target,ports=grant.Ports,expiresAt=grant.ExpiresAt});
   }
   Rules.Require(action is "reset" or "stop","إجراء غير معروف.");
   if(action=="reset"){await Live(db,r,s);Rules.Require(!CatalogRules.Shared(s)&&s.Managed.AllowReset&&x.Resets<s.Managed.MaxResets,"إعادة الضبط غير متاحة أو استنفدت.","RESET_LIMIT",409);x.Resets++;}
   Rules.Require(!ManagedRules.Terminal(x.State),"الاستحقاق منتهٍ ولا يتجدد بزر التشغيل.","LAB_SESSION_ENDED",409);
   x.RequestedAction=action=="reset"?"Reset":"Stop";x.ActionAt=DateTime.UtcNow;x.Revision++;db.Log(u.Id,"ManagedEnvironment"+x.RequestedAction,x.Id);await db.SaveChangesAsync();await tx.CommitAsync();return Results.Ok(await View(x,db,s));
  });
 }
}

public sealed class ManagedEnvironmentWorker(IServiceScopeFactory scopes,ManagedAgentClient client,ILogger<ManagedEnvironmentWorker> log,OperationGate gate,IConfiguration cfg):BackgroundService {
 protected override async Task ExecuteAsync(CancellationToken ct){
  using var timer=new PeriodicTimer(TimeSpan.FromSeconds(3));
  while(!ct.IsCancellationRequested){try{if(client.Enabled)await Tick(ct);}catch(OperationCanceledException)when(ct.IsCancellationRequested){break;}catch(Exception ex){log.LogWarning("Managed reconciliation failed ({Type}); original assignments and deadlines retained.",ex.GetType().Name);}try{await timer.WaitForNextTickAsync(ct);}catch(OperationCanceledException){break;}}
 }
 async Task Tick(CancellationToken ct){
  using var lease=gate.TryRead();if(gate.Root!=null&&(lease==null||gate.Maintenance))return;
  await using var scan=scopes.CreateAsyncScope();var source=scan.ServiceProvider.GetRequiredService<AppDb>();
  if(!await source.Database.CanConnectAsync(ct)||(await source.Database.GetPendingMigrationsAsync(ct)).Any())return;
  // Heartbeats and cleanup always precede queue admissions; a large queue cannot hide active leases.
  var ids=await source.ManagedSessions.AsNoTracking().Where(x=>x.State!="Expired"&&x.State!="Stopped"&&x.State!="Failed").OrderBy(x=>x.State=="Queued"?1:0).ThenBy(x=>x.CreatedAt).ThenBy(x=>x.Id).Select(x=>new ManagedWorkItem(x.Id,x.State=="Queued",x.CreatedAt)).Take(1000).ToListAsync(ct);
  await ManagedReconciliation.Run(ids,Process,ex=>log.LogWarning("Managed reconciliation deferred ({Type}); FIFO order and original entitlement retained.",ex.GetType().Name),ct);
 }
 async Task Process(Guid id,CancellationToken ct){
  await using var scope=scopes.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<AppDb>();
  var student=await db.ManagedSessions.Where(x=>x.Id==id).Select(x=>x.StudentId).SingleAsync(ct);
  // Same lock/order as the player's writes. Each session commits independently, never an entire fleet transaction.
  await using var tx=await db.Database.BeginTransactionAsync(ct);await db.Lock(student);
  var x=await db.ManagedSessions.SingleAsync(x=>x.Id==id,ct);if(ManagedRules.Terminal(x.State))return;
  var r=await db.Runs.SingleAsync(r=>r.Id==x.RunId,ct);var l=await db.Labs.SingleAsync(l=>l.Id==r.LabId,ct);var s=Json.Read<Definition>(l.Definition).Sections().Single(z=>z.Id==x.SectionId);var t=await db.ManagedTemplates.SingleAsync(t=>t.Id==x.TemplateId,ct);
  var invalid=r.FinishedAt!=null||Json.Read<Dictionary<Guid,decimal>>(r.Progress).ContainsKey(s.Id)||await db.RunItems.AnyAsync(i=>i.RunId==r.Id&&i.ItemId==s.Id,ct)||!await db.Users.AnyAsync(u=>u.Id==x.StudentId&&u.Active&&u.Approval=="Approved",ct);
  if(r.RoomId is Guid rid){var room=await db.Rooms.AsNoTracking().SingleAsync(q=>q.Id==rid,ct);invalid|=room.Status!="Active"||room.ExpiresAt<=DateTime.UtcNow;}
  var due=x.ExpiresAt<=DateTime.UtcNow||x.HardDeadline<=DateTime.UtcNow;
  try{
   if(invalid||due||x.RequestedAction=="Stop"||x.State=="Stopping"){
    if(x.State=="Queued"){x.State=due?"Expired":"Stopped";x.RequestedAction="";}
    else{
     x.State="Stopping";
     await client.Call<bool>(t.Worker,HttpMethod.Post,$"control/sessions/{x.Id}/stop",new AgentCommand(++x.Revision),ct);
     x.State=due?"Expired":"Stopped";x.RequestedAction="";x.Detail=x.CatalogExerciseId!=null?"سُحب وصول الطالب وأغلقت اتصالاته؛ بقي الهدف المشترك للآخرين.":"سُحب الوصول وأكد العامل تنظيف هذه النسخة فقط.";
    }
   }else{
    if(x.State=="Queued"){
     await db.Lock(ManagedLabs.QueueLock);
     var shared=CatalogRules.Shared(s);
     var occupied=await db.ManagedSessions.CountAsync(q=>q.Id!=x.Id&&q.State!="Queued"&&q.State!="Expired"&&q.State!="Stopped"&&q.State!="Failed"&&(q.CatalogExerciseId!=null)==shared,ct);
     if(occupied>=(shared?client.SharedCapacity:client.Capacity)||shared&&!client.SharedEnabled){x.Detail="بانتظار سعة آمنة؛ لم يبدأ الوقت.";await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return;}
     var values=shared?new Dictionary<string,string>():s.Flags.ToDictionary(f=>f.Key,f=>ManagedRules.PersonalFlag(LabSecrets.Verifier(l,cfg),x.Id,f.Id,x.FlagPrefix));
     var started=await client.Call<AgentStatus>(t.Worker,HttpMethod.Post,$"control/sessions/{x.Id}/start",new AgentStartRequest(x.Id,t.RemoteId,t.Fingerprint,values,x.Minutes,x.HardDeadline,x.Revision),ct);
     x.State=started.State;x.Detail=shared?"جارٍ التحقق من جاهزية الهدف المشترك؛ وقتك لم يبدأ.":"جارٍ تجهيز نسخة مستقلة؛ الوقت لم يبدأ.";
    }
    if(x.RequestedAction=="Reset"){
     await client.Call<bool>(t.Worker,HttpMethod.Post,$"control/sessions/{x.Id}/reset",new AgentCommand(x.Revision),ct);x.RequestedAction="";x.State="Starting";x.Detail="إعادة ضبط النسخة؛ الموعد الأصلي مستمر.";
    }
    var state=await client.Call<AgentStatus>(t.Worker,HttpMethod.Get,$"control/sessions/{x.Id}",ct:ct);
    if(state.State=="Prepared"){
     if(x.ReadyAt==null){
      x.ReadyAt=DateTime.UtcNow;x.ExpiresAt=ManagedRules.Deadline(x.ReadyAt.Value,x.Minutes,x.HardDeadline);x.State="Prepared";x.Detail="جاهزة؛ حُفظ الموعد الأصلي قبل تفعيل الوصول.";x.UpdatedAt=DateTime.UtcNow;
      await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
      // A durable two-phase lease: a lost reply or API restart cannot propose a later start time.
      return;
     }
     await client.Call<AgentStatus>(t.Worker,HttpMethod.Post,$"control/sessions/{x.Id}/activate",new AgentLeaseRequest(x.ReadyAt.Value,x.ExpiresAt!.Value,x.Revision),ct);x.State="Ready";x.Detail="جاهزة للفحص؛ الموعد ثابت عند الإغلاق والتحديث.";
    }else if(ManagedRules.Terminal(state.State)){x.State=state.State;x.Detail=state.Detail;}
    else if(state.State=="Ready"){
     if(x.ReadyAt!=state.ReadyAt||x.ExpiresAt!=state.ExpiresAt)throw new DomainError("LEASE_MISMATCH","رفض اختلاف موعد البيئة؛ الوصول لن يُفعّل من الخادم.",409);
     x.State="Ready";
    }else{x.State=state.State;x.Detail=state.Detail;}
    if(x.State=="Ready"){
     var families=await db.Sessions.Where(z=>z.UserId==x.StudentId&&!z.Revoked&&z.ExpiresAt>DateTime.UtcNow).Select(z=>z.Family).Distinct().ToArrayAsync(ct);
     await client.Call<bool>(t.Worker,HttpMethod.Post,$"control/sessions/{x.Id}/authorization",new AgentAuthorization(families),ct);
    }
    if(x.State=="Starting"&&DateTime.UtcNow-(x.ActionAt??x.CreatedAt)>TimeSpan.FromMinutes(30)){x.RequestedAction="Stop";x.Detail="تجاوز التجهيز مهلة الأمان؛ سيؤكد العامل إيقاف الموارد.";}
   }
  }catch(DomainError){x.Detail=x.State=="Stopping"?"الوصول محجوب أو محدود بموعد العامل؛ لم يؤكد التنظيف بعد وستعاد المحاولة.":"العامل غير متاح أو مشغول؛ ستعاد المحاولة دون تغيير الهدف أو الموعد.";}
  x.UpdatedAt=DateTime.UtcNow;await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
 }
}
