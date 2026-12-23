using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CyberLabs.Backup;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;
public record SimLibraryDto(string Kind,JsonElement Document,int Revision=0,string Mode="Training");
public record SimOpenDto(bool NewAttempt=false);
public record SimActionDto(string Kind,Guid RequestId,int Revision,string Input="",string Flag="",Dictionary<string,string>? Fields=null);
public record SimExportDto(SimEnvironment? Environment,SimApp? App);
public record SimImportDto(string Payload);
public record SimulationProfileUpdateDto(SimulationLibraryProfile Profile,int Revision,bool Publish=false);
public record SimPortable(int Format,string Type,SimEnvironment? Environment,SimApp? App);
public static class SimulationEndpoints {
 static string NormalizeMode(string? mode)=>mode?.Trim().ToLowerInvariant() switch{ "test" or "assessment"=>"Test","training"=>"Training",_=>"Training"};
 // Limit an action independently of the package-specific validation. Allow a full
 // 4,000-character code field plus its id; larger edits can be split into batches.
 public static bool ValidExternalFieldBatch(IReadOnlyDictionary<string,string>? fields)=>
  fields!=null&&fields.Count is >0 and <=50&&
  fields.All(f=>f.Key is {Length:>0 and <=64}&&f.Value is {Length:<=4000})&&
  fields.Sum(f=>(long)f.Key.Length+f.Value.Length)<=8192;
 /// <summary>Code engine: the student sends their source as the "code" field (plus "revision"). Bounded like external batches.</summary>
 public static bool ValidCodeFieldBatch(IReadOnlyDictionary<string,string>? fields)=>
  fields!=null&&fields.Count is >0 and <=4&&
  fields.All(f=>f.Key is {Length:>0 and <=64}&&f.Value is {Length:<=SimulationCodeComparison.MaxCharacters})&&
  fields.Sum(f=>(long)f.Key.Length+f.Value.Length)<=CodeSimulationEngine.CodeFieldLimit;
 static readonly JsonSerializerOptions Strict=new(JsonSerializerDefaults.Web){RespectNullableAnnotations=true,MaxDepth=16,UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow};
 static string ValidateDocument(SimLibraryDto x,out string name,out string engine,out string version){
  Rules.Require((x.Kind is "Environment" or "App" or "Terminal" or "Code")&&x.Document.ValueKind==JsonValueKind.Object&&x.Document.GetRawText().Length<=SimRules.DocumentLimit,"نوع/حجم إضافة غير صالح.");
  try{
   if(x.Kind=="Environment"){var e=x.Document.Deserialize<SimEnvironment>(Strict)??throw new JsonException();Rules.Require(SimRules.Validate(e).Count==0,string.Join("\n",SimRules.Validate(e)));SimulationService.CheckEnvironment(e);name=e.Name;engine=e.Engine;version=e.Version;return Json.Write(e);}
   else if(x.Kind=="App"){var a=x.Document.Deserialize<SimApp>(Strict)??throw new JsonException();Rules.Require(SimRules.Validate(a).Count==0,string.Join("\n",SimRules.Validate(a)));name=a.Name;engine=a.Engine;version=a.Version;return Json.Write(a);}
   else{
    var activity=x.Document.Deserialize<SimActivity>(Strict)??throw new JsonException();
    Rules.Require(activity.External==null,"لا يمكن حفظ محاكاة خارجية كحزمة ترمينال أو برمجة.");
    SimulationService.Check(activity);
    if(x.Kind=="Terminal")Rules.Require(activity.Environment.Engine!=CodeSimulationEngine.Key,"لا يمكن حفظ محرك البرمجة داخل نوع Terminal.");
    if(x.Kind=="Code")Rules.Require(activity.Environment.Engine==CodeSimulationEngine.Key,"نوع Code يقبل محرك البرمجة فقط.");
    name=activity.App.Name;engine=activity.Environment.Engine;version=activity.App.Version;return Json.Write(activity);
   }
  }
  catch(JsonException){throw new DomainError("SIMULATION_FORMAT","بنية الإضافة غير صالحة أو تحتوي حقولًا غير معتمدة. استخدم القالب الخاص بالمنصة.");}
 }
 public static object LibraryView(SimulationPackage p,User u)=>new{p.Id,p.OwnerId,p.Kind,p.Name,p.Engine,p.Version,p.Mode,p.Revision,p.Active,p.Shared,profile=p.LibraryProfile==null?null:Json.Read<SimulationLibraryProfile>(p.LibraryProfile),document=JsonSerializer.Deserialize<JsonElement>(p.Document),canEdit=u.Id==p.OwnerId||u.Role is "Admin" or "SuperAdmin"};
 public static void Map(WebApplication app){
  // Library definitions may contain reference answers, while sessions and reviews
  // contain learner work. Do not let browsers or intermediaries retain API responses.
  var g=app.MapGroup("/api/simulations").RequireAuthorization().RequireRateLimiting("play").AddEndpointFilter<PolicyFilter>();
  g.AddEndpointFilter(async(context,next)=>{context.HttpContext.Response.Headers.CacheControl="no-store, private";return await next(context);});
  ExternalSimulationPreviewEndpoints.Map(g);
  SimulationLibraryReferenceEndpoints.Map(g);
  SimulationLibraryAttachEndpoints.Map(g);
  SimulationLibraryPortableEndpoints.Map(g);
  UnifiedSimulationEndpoints.Map(g);
  SimulationReviewEndpoints.Map(g);
  g.MapGet("/templates",async(HttpContext c,AppDb db)=>{SimulationService.Author(await c.Actor(db));return new{format=1,engines=SimulationAdapters.All.Select(engine=>new{key=engine.Key,engineVersion=engine.Version,view=engine.View,template=engine.Template(),commands=engine.Commands,goalKinds=engine.GoalKinds})};});
  g.MapGet("/library",async(HttpContext c,AppDb db)=>{var u=await c.Actor(db);SimulationService.Author(u);var rows=await db.SimulationPackages.AsNoTracking().Where(p=>p.OwnerId==u.Id||p.Shared||u.Role=="SuperAdmin"||u.Role=="Admin"&&u.Catalog).OrderByDescending(p=>p.CreatedAt).Take(500).ToListAsync();return new{items=rows.Select(p=>LibraryView(p,u)),limit=500};});
  g.MapPost("/library",async(SimLibraryDto x,HttpContext c,AppDb db)=>{
   var u=await c.Actor(db);SimulationService.Author(u);var doc=ValidateDocument(x,out var name,out var engine,out var version);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(u.Id);Rules.Require(await db.SimulationPackages.CountAsync(p=>p.OwnerId==u.Id)<500,"حد مكتبة المؤلف500 إضافة.");var p=new SimulationPackage{OwnerId=u.Id,Kind=x.Kind,Name=name,Engine=engine,Version=version,Document=doc,Mode=NormalizeMode(x.Mode)};db.SimulationPackages.Add(p);db.Log(u.Id,"SimulationPackageCreated",p.Id,x.Kind+"/"+engine);await db.SaveChangesAsync();await tx.CommitAsync();return LibraryView(p,u);
  });
  g.MapPut("/library/{id:guid}",async(Guid id,SimLibraryDto x,HttpContext c,AppDb db)=>{
   var u=await c.Actor(db);var doc=ValidateDocument(x,out var name,out var engine,out var version);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(id);var p=await db.SimulationPackages.SingleOrDefaultAsync(p=>p.Id==id)??throw new DomainError("NOT_FOUND","إضافة غير موجودة.",404);SimulationService.Manage(u,p);Rules.Require(x.Revision==p.Revision,"تغيرت الإضافة؛ أعد تحميلها.","CONCURRENT_UPDATE",409);Rules.Require(p.Kind==x.Kind&&p.Engine==engine,"نوع الإضافة ومحركها ثابتان؛ أنشئ إضافة أخرى.");Rules.Require(p.Document==doc||p.Version!=version,"غيّر رقم الإصدار عند تعديل محتوى إضافة محفوظة. الأنشطة السابقة تحتفظ بنسختها.");p.Document=doc;p.Name=name;p.Version=version;p.Mode=NormalizeMode(x.Mode);p.Revision++;db.Log(u.Id,"SimulationPackageRevised",id,version);await db.SaveChangesAsync();await tx.CommitAsync();return LibraryView(p,u);
  });
  // The profile does not itself grant access to assets. Both files must belong to
  // this package, and the reviewed text must identify the same PDF by hash.
  g.MapPut("/library/{id:guid}/profile",async(Guid id,SimulationProfileUpdateDto x,HttpContext c,AppDb db,LocalReferenceService refs)=>{
   var u=await c.Actor(db);Rules.Require(x.Profile!=null,"بيانات المحاكي مطلوبة.");
   var errors=SimulationLibraryProfileRules.Validate(x.Profile!);Rules.Require(errors.Count==0,string.Join("\n",errors));
   await using var tx=await db.Database.BeginTransactionAsync(c.RequestAborted);await db.Lock(id);
   var p=await db.SimulationPackages.SingleOrDefaultAsync(p=>p.Id==id,c.RequestAborted)??throw new DomainError("NOT_FOUND","المحاكي غير موجود.",404);
   SimulationService.Manage(u,p);Rules.Require(p.Kind=="External","البيانات خاصة بالمحاكيات الخارجية.");
   Rules.Require(x.Revision==p.Revision,"تغير المحاكي؛ أعد تحميله.","CONCURRENT_UPDATE",409);
   var profile=x.Profile!;
   if(profile.Reference is {} link){
    var pdf=await db.Assets.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==link.SourcePdfAssetId&&a.SimulationPackageId==id&&a.LabId==null&&a.Purpose==ReferenceRules.Pdf&&!a.Deleted,c.RequestAborted);
    var reviewed=await db.Assets.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==link.AssetId&&a.SimulationPackageId==id&&a.LabId==null&&a.Purpose==ReferenceRules.Learning&&!a.Deleted,c.RequestAborted);
    Rules.Require(pdf!=null&&reviewed!=null,"المرجع أو ملف PDF لا يتبع هذا المحاكي.","REFERENCE_SCOPE",409);
    var payload=await refs.Payload(reviewed!,c.RequestAborted);
    Rules.Require(payload.SourceSha256.Equals(pdf!.Sha256,StringComparison.OrdinalIgnoreCase),"المرجع لا يطابق ملف PDF المحدد.","REFERENCE_SCOPE",409);
   }
   profile.Name=profile.Name.Trim();profile.Description=profile.Description.Trim();p.LibraryProfile=Json.Write(profile);p.Name=profile.Name;if(x.Publish)p.Active=true;p.Revision++;
   db.Log(u.Id,"ExternalSimulationProfileUpdated",id,"Library metadata and optional reviewed reference; contents omitted");
   await db.SaveChangesAsync(c.RequestAborted);await tx.CommitAsync(c.RequestAborted);return LibraryView(p,u);
  });
  g.MapPost("/library/{id:guid}/active",async(Guid id,PublishDto x,HttpContext c,AppDb db)=>{var u=await c.Actor(db);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(id);var p=await db.SimulationPackages.SingleOrDefaultAsync(p=>p.Id==id)??throw new DomainError("NOT_FOUND","إضافة غير موجودة.",404);SimulationService.Manage(u,p);Rules.Require(!x.Published||p.Kind!="External"||p.LibraryProfile!=null,"أكمل بيانات المحاكي واعتمدها أولًا.","SIMULATION_PROFILE_REQUIRED",409);p.Active=x.Published;p.Revision++;db.Log(u.Id,"SimulationPackageAvailability",id,p.Active.ToString());await db.SaveChangesAsync();await tx.CommitAsync();return LibraryView(p,u);});
  g.MapPost("/library/{id:guid}/sharing",async(Guid id,PublishDto x,HttpContext c,AppDb db)=>{var u=await c.Actor(db);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(id);var p=await db.SimulationPackages.SingleOrDefaultAsync(p=>p.Id==id)??throw new DomainError("NOT_FOUND","إضافة غير موجودة.",404);SimulationService.Manage(u,p);p.Shared=x.Published;p.Revision++;db.Log(u.Id,"SimulationPackageSharing",id,p.Shared?"Explicit author-library sharing (includes private grader definitions); never student access":"Private author library");await db.SaveChangesAsync();await tx.CommitAsync();return LibraryView(p,u);});
  g.MapPost("/preview",async(SimActivity spec,HttpContext c,AppDb db)=>{
   var u=await c.Actor(db);SimulationService.Author(u);SimulationService.Check(spec);var client=SimulationService.Client(c);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(u.Id);
   Rules.Require(await db.SimulationSessions.CountAsync(s=>s.OwnerId==u.Id&&s.Preview&&s.CreatedAt>DateTime.UtcNow.AddHours(-1))<60,"حد المعاينات60 جلسة جديدة في الساعة؛ استأنف جلسة موجودة.");
   var session=New(u.Id,spec,true,await Prefix(db));SimClock.Renew(session,spec,client,DateTime.UtcNow);SimulationService.Schedule(session,spec,DateTime.UtcNow);db.SimulationSessions.Add(session);db.Log(u.Id,"SimulationPreviewOpened",session.Id);await db.SaveChangesAsync();await tx.CommitAsync();return await SimulationService.View(session,db);
  });
  g.MapPost("/preview/labs/{lid:guid}/sections/{sid:guid}/activities/{aid:guid}",async(Guid lid,Guid sid,Guid aid,HttpContext c,AppDb db)=>{
   var u=await c.Actor(db);var lab=await CatalogEndpoints.Find(db,lid);await ContentAuthoring.CanPreview(u,lab,db);SimulationService.Author(u);var section=Json.Read<Definition>(lab.Definition).Sections().SingleOrDefault(s=>s.Id==sid)??throw new DomainError("NOT_FOUND","قسم غير موجود.",404);var spec=section.Type=="Practical"&&aid==sid?section.Simulation:section.Blocks.SingleOrDefault(b=>b.Id==aid&&b.Kind=="Simulation")?.Simulation;Rules.Require(spec!=null,"نشاط غير موجود.","NOT_FOUND",404);SimulationService.Check(spec!);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(u.Id);Rules.Require(await db.SimulationSessions.CountAsync(s=>s.OwnerId==u.Id&&s.Preview&&s.CreatedAt>DateTime.UtcNow.AddHours(-1))<60,"حد المعاينات60 جلسة جديدة في الساعة.");var session=New(u.Id,spec!,true,await Prefix(db));SimClock.Renew(session,spec!,SimulationService.Client(c),DateTime.UtcNow);SimulationService.Schedule(session,spec!,DateTime.UtcNow);db.SimulationSessions.Add(session);await db.SaveChangesAsync();await tx.CommitAsync();return await SimulationService.View(session,db);
  });
  g.MapPost("/runs/{rid:guid}/sections/{sid:guid}/activities/{aid:guid}/open",async(Guid rid,Guid sid,Guid aid,SimOpenDto x,HttpContext c,AppDb db)=>{
   var u=await c.Actor(db);var client=SimulationService.Client(c);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(u.Id);var(r,lab,d)=await PlayEndpoints.Access(rid,u,db,true,c);var section=d.Sections().SingleOrDefault(s=>s.Id==sid)??throw new DomainError("NOT_FOUND","قسم غير موجود.",404);
   var practical=section.Type=="Practical"&&aid==sid;var block=section.Type=="Explanation"?section.Blocks.SingleOrDefault(b=>b.Id==aid&&b.Kind=="Simulation"):null;var spec=practical?section.Simulation:block?.Simulation;Rules.Require(spec!=null,"نشاط محاكاة غير موجود.","NOT_FOUND",404);SimulationService.Check(spec!);if(!practical&&spec!.External!=null)Rules.Require(spec.FlagFreeTraining,"التدريب الخارجي يجب أن يكون مضبوطًا بلا فلاغات.");Rules.Require(spec!.External==null||app.Configuration.GetValue<bool>("Simulation:ExternalStudentRuntime"),"تشغيل المحاكيات الخارجية للطلاب لم يُفعّل بعد.","EXTERNAL_SIMULATION_NOT_READY",409);
   var sessions=await db.SimulationSessions.Where(s=>s.RunId==rid&&s.ActivityId==aid&&!s.Preview).OrderBy(s=>s.Number).ToListAsync();var previous=sessions.LastOrDefault();
   if(previous!=null){await SimulationService.Access(previous,u,c,db,false);await SimulationService.Settle(previous,db);if(previous.Status is not("Expired" or "Submitted")){SimClock.Renew(previous,SimulationService.Spec(previous),client,DateTime.UtcNow);SimulationService.Schedule(previous,SimulationService.Spec(previous),DateTime.UtcNow);await db.SaveChangesAsync();await tx.CommitAsync();return await SimulationService.View(previous,db,c);}if(!x.NewAttempt){await db.SaveChangesAsync();await tx.CommitAsync();return await SimulationService.View(previous,db,c);}}
   Rules.Require(!await db.RunItems.AnyAsync(i=>i.RunId==rid&&i.ItemId==aid),"تم إنجاز هذا النشاط بالفعل.","ALREADY_PASSED",409);
   Rules.Require(sessions.Count<(practical?section.Test.Attempts:spec!.MaxAttempts),"استنفدت محاولات هذا النشاط.","ATTEMPTS_EXHAUSTED",409);
   var prefix=await Prefix(db);var session=New(u.Id,spec!,false,prefix);if(practical&&section.Test.AwardFlagOnSuccess){var initial=SimulationService.State(session);initial.RewardFlag=FlagStandard.Compose(prefix,Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant());session.State=Json.Write(initial);}session.RunId=rid;session.SectionId=sid;session.ActivityId=aid;session.Number=sessions.Count+1;
   if(r.RoomId is Guid roomId)session.Deadline=(await db.Rooms.SingleAsync(q=>q.Id==roomId)).ExpiresAt;
   if(practical){
    if(previous?.SubmittedAt is DateTime submitted&&submitted.AddMinutes(section.Test.CooldownMinutes)>DateTime.UtcNow)throw new DomainError("COOLDOWN","فترة انتظار المحاولة التالية مستمرة.",409,submitted.AddMinutes(section.Test.CooldownMinutes));
    await StudentGuideEndpoints.RequireReady(u,db);var browser=await AssessmentMonitor.AuthorizeStart(r,lab,section,c,db);var expiry=DateTime.UtcNow.AddMinutes(section.Test.Minutes);if(session.Deadline<expiry)expiry=session.Deadline.Value;session.Deadline=expiry;
    var attempt=new Attempt{ArchiveEvidence=Json.Write(AttemptArchiving.Start(lab,section)),RunId=rid,SectionId=sid,Number=session.Number,ExpiresAt=expiry,Restricted=section.Test.Restricted,BlockClipboard=section.Test.BlockClipboard,SplitView=false,BrowserId=browser,TrackingAt=DateTime.UtcNow};session.AttemptId=attempt.Id;db.Attempts.Add(attempt);await AssessmentMonitor.Reserve(attempt,r,db);
   }
   SimClock.Renew(session,spec!,client,DateTime.UtcNow);SimulationService.Schedule(session,spec!,DateTime.UtcNow);db.SimulationSessions.Add(session);db.Log(u.Id,"SimulationOpened",session.Id,Json.Write(new{rid,sid,aid,session.Number,spec!.ClockPolicy,practical}));await db.SaveChangesAsync();await tx.CommitAsync();return await SimulationService.View(session,db,c);
  });
  // Session-scoped assistant: never use the general lab chat or accept a reference id from the client.
  g.MapPost("/sessions/{id:guid}/assistant",async(Guid id,AssistantAskDto x,HttpContext c,AppDb db,LocalReferenceService refs,LocalAssistantGate gate,IConfiguration cfg)=>{
   using var deadline=CancellationTokenSource.CreateLinkedTokenSource(c.RequestAborted);deadline.CancelAfter(TimeSpan.FromSeconds(8));var ct=deadline.Token;
   try{
    var u=await c.Actor(db);Security.Student(u);Rules.Require(x.Question is {Length:>=2 and <=500}&&x.Question.Trim().Length>=2,"اكتب سؤالًا من 2–500 محرف.");
    Rules.Require(cfg.GetValue("LocalAssistant:Enabled",true),"المساعد المحلي معطّل.","ASSISTANT_DISABLED",409);
    using var lease=await gate.Enter(u.Id,ct);await using var tx=await db.Database.BeginTransactionAsync(ct);await db.Lock(u.Id);
    var s=await Owned(id,u.Id,db);RequireExternalEnabled(app,s);Rules.Require(!s.Preview&&s.RunId.HasValue,"المساعد متاح فقط لجلسة طالب فعلية.","ASSISTANT_DISABLED",409);
    var context=await SimulationService.Access(s,u,c,db,true);var (run,lab,_)=await PlayEndpoints.Access(s.RunId!.Value,u,db,true,c);
    if(run.RoomId is Guid roomId)Rules.Require(await db.Members.AnyAsync(m=>m.RoomId==roomId&&m.StudentId==u.Id&&m.JoinedAt!=null,ct)&&await db.RoomLabs.AnyAsync(r=>r.RoomId==roomId&&r.LabId==lab.Id,ct),"لم تعد عضوًا في هذا المختبر.","FORBIDDEN",403);
    await SimulationService.Settle(s,db);var spec=SimulationService.Spec(s);var now=DateTime.UtcNow;
    Rules.Require(s.Status=="Open"&&s.LeaseUntil>now&&s.ClientKey==SimulationService.Client(c),"جلسة المحاكاة مغلقة أو منقطعة.","SIMULATION_LEASE_EXPIRED",409);
    Rules.Require(spec.External!=null&&spec.ExternalAssistantEnabled&&spec.ExternalAssistantReference!=null,"لم يُفعّل المؤلف مساعد هذه المحاكاة.","ASSISTANT_DISABLED",403);
    if(s.AttemptId.HasValue)Rules.Require(context.Item5 is {SubmittedAt:null} a&&a.ExpiresAt>now,"انتهت محاولة التقييم.","SIMULATION_CLOSED",409);
    Rules.Require(!await db.Attempts.AnyAsync(a=>a.SubmittedAt==null&&a.ExpiresAt>now&&(!s.AttemptId.HasValue||a.Id!=s.AttemptId.Value)&&db.Runs.Any(r=>r.Id==a.RunId&&r.StudentId==u.Id),ct),"مساعد نشاط آخر غير متاح أثناء محاولة تقييم جارية.","ASSISTANT_ASSESSMENT_BLOCKED",403);
    var link=spec.ExternalAssistantReference!;Rules.Require(link.Purpose==ReferenceRules.Learning&&link.SourcePdfAssetId.HasValue,"مرجع المحاكاة غير صالح.","REFERENCE_SCOPE",409);
    var asset=await db.Assets.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==link.AssetId&&a.LabId==lab.Id&&a.Purpose==ReferenceRules.Learning&&!a.Deleted,ct);
    var pdf=await db.Assets.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==link.SourcePdfAssetId&&a.LabId==lab.Id&&a.Purpose==ReferenceRules.Pdf&&!a.Deleted,ct);
    Rules.Require(asset!=null&&pdf!=null,"مرجع المحاكاة أو PDF غير متاح.","REFERENCE_FILE_MISSING",409);
    var payload=await refs.Payload(asset!,ct);Rules.Require(payload.SourceSha256.Length==64&&string.Equals(payload.SourceSha256,pdf!.Sha256,StringComparison.OrdinalIgnoreCase),"PDF لا يطابق مصدر المرجع المعتمد.","REFERENCE_SCOPE",409);
    var passages=await refs.Read(asset!,link.Title,ct);var answer=LocalSearch.Ask(passages,Array.Empty<LocalAssistantFaq>(),Array.Empty<LocalSynonym>(),x.Question,ct);
    Rules.Require(s.LeaseUntil>DateTime.UtcNow&&SimClock.Remaining(s,spec,DateTime.UtcNow)>0&&(!s.AttemptId.HasValue||context.Item5!.ExpiresAt>DateTime.UtcNow),"انتهى وقت الجلسة أثناء البحث.","SIMULATION_CLOSED",409);
    await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return answer;
   }catch(OperationCanceledException)when(!c.RequestAborted.IsCancellationRequested){throw new DomainError("ASSISTANT_TIMEOUT","تعذر إكمال البحث ضمن المهلة.",503);}
  });
  g.MapGet("/sessions/{id:guid}",async(Guid id,HttpContext c,AppDb db)=>{
   var u=await c.Actor(db);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(u.Id);var s=await Owned(id,u.Id,db);RequireExternalEnabled(app,s);await SimulationService.Access(s,u,c,db,false);await SimulationService.Settle(s,db);await db.SaveChangesAsync();await tx.CommitAsync();return await SimulationService.View(s,db,c);
  });
  g.MapPost("/sessions/{id:guid}/actions",async(Guid id,SimActionDto x,HttpContext c,AppDb db)=>{
   var u=await c.Actor(db);var client=SimulationService.Client(c);Rules.Require(x.RequestId!=Guid.Empty&&x.Input is {Length:<=2000}&&x.Flag is {Length:<=500}&&x.Kind is "Heartbeat" or "Command" or "Pause" or "Reset" or "Submit" or "Verify" or "Device" or "Fields","فعل المحاكاة غير صالح.");
   await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(u.Id);var s=await Owned(id,u.Id,db);RequireExternalEnabled(app,s);var context=await SimulationService.Access(s,u,c,db,false);await SimulationService.Settle(s,db);var spec=SimulationService.Spec(s);
   if(s.LastRequestId==x.RequestId||s.Status is "Expired" or "Submitted"){await db.SaveChangesAsync();await tx.CommitAsync();return await SimulationService.View(s,db,c);}
   await SimulationService.Access(s,u,c,db,x.Kind!="Pause");Rules.Require(s.ClientKey==client&&s.LeaseUntil>DateTime.UtcNow,"جلسة الاستخدام منقطعة أو مفتوحة بنافذة أخرى؛ استأنف من زر الفتح.","SIMULATION_LEASE_EXPIRED",409);
   Rules.Require(x.Kind is "Heartbeat" or "Pause"||x.Revision==s.Revision,"تغيرت حالة المحاكاة؛ حدّثها قبل تكرار الأمر.","SIMULATION_REVISION",409);
   Rules.Require((spec.External!=null||spec.Environment.Engine==CodeSimulationEngine.Key)?x.Kind is "Heartbeat" or "Pause" or "Reset" or "Submit" or "Verify" or "Fields":x.Kind!="Fields","نوع الفعل غير مدعوم لهذه المحاكاة.");
   if(x.Kind=="Fields")Rules.Require(spec.External!=null?ValidExternalFieldBatch(x.Fields):ValidCodeFieldBatch(x.Fields),"تغييرات الحقول خارج الحدود.");
   // Reserve the final archive slot for submission. A full archive never silently drops steps.
   if(!s.Preview&&x.Kind is "Command" or "Device" or "Reset" or "Fields" or "Verify")Rules.Require(await db.SimulationEvents.CountAsync(e=>e.SessionId==s.Id)<999,"بلغت الجلسة حد تسجيل الخطوات؛ يمكنك تسليمها الآن.","SIMULATION_EVENT_LIMIT",409);
   string eventOutput="";
   if(x.Kind=="Pause")SimClock.Pause(s,spec,DateTime.UtcNow);else {
    SimClock.Renew(s,spec,client,DateTime.UtcNow);var state=SimulationService.State(s);
    if(x.Kind=="Fields"){
     if(spec.Environment.Engine==CodeSimulationEngine.Key){
      var code=x.Fields!.TryGetValue("code",out var codeValue)?codeValue:"";
      Rules.Require(code.Length<=SimulationCodeComparison.MaxCharacters,"الكود طويل جدًا.");
      state.Code=code;
      state.Revision=x.Revision;
      s.Revision++;
     }
     else{
      try{var next=ExternalSimulationStateMachine.Save(spec.External!,new ExternalSimulationState(s.Revision,s.LastRequestId,state.ExternalValues),x.Revision,x.RequestId,x.Fields!);state.ExternalGrade=ExternalSimulationGrader.GradeAfterChanges(spec.External!,state.ExternalValues,state.ExternalGrade,next.Values);state.ExternalValues=next.Values;s.Revision=next.Revision;}
      catch(FormatException){throw new DomainError("SIMULATION_FIELDS_INVALID","بيانات المحاكاة غير صالحة أو تجاوزت حدودها.");}
      catch(InvalidOperationException){throw new DomainError("SIMULATION_REVISION","تغيرت حالة المحاكاة؛ حدّثها قبل الحفظ.",409);}
     }
    }
    if(x.Kind=="Command"){
     var board=spec.Environment.Engine==CustomEngine.Key&&spec.Environment.Board=="esp32";
     // Award before executing so an earned point can unlock a NeedPoints command.
     if(board)state.Earned+=ArduinoEngine.AwardFor(spec.App.Goals.ToArray(),spec.Environment,state,x.Input);
     eventOutput=SimulationEngine.Execute(spec.Environment,state,x.Input);
     if(board)ArduinoEngine.Settle(spec.Environment,state,spec);
     if(spec.FlagConfig?.RevealOnTasksComplete==true&&SimulationService.AllRequiredGoalsComplete(spec,state))state.Unlocked=true;
     s.Revision++;
    }
    if(x.Kind=="Verify"){
     if(spec.Environment.Engine==CodeSimulationEngine.Key){
      if(x.Fields?.TryGetValue("code",out var checkCode)==true){
       Rules.Require(checkCode.Length<=SimulationCodeComparison.MaxCharacters,"الكود طويل جدًا.");
       state.Code=checkCode;
      }
      state.CodeResult=SimulationService.ExecuteCode(spec,state);
     }
     if(spec.FlagConfig?.RevealOnTasksComplete==true&&SimulationService.AllRequiredGoalsComplete(spec,state))state.Unlocked=true;
     s.Revision++;
    }
    if(x.Kind=="Device"){Rules.Require(spec.Environment.Engine=="Router"&&state.Devices.Any(d=>d.Name==x.Input),"جهاز غير موجود.");state.Device=x.Input;state.Mode="user";state.Interface="";s.Revision++;}
    // Arduino: reading the board's serial monitor reveals the student's own flag once unlocked.
    if(x.Kind=="Command"&&spec.Environment.Engine==CustomEngine.Key&&spec.Environment.Board=="esp32"){
     var verb=x.Input.Trim().Split(' ',StringSplitOptions.RemoveEmptyEntries);
     if(verb.Length>0&&spec.Environment.Flags.Any(f=>f.SerialCommand.Equals(verb[0],StringComparison.OrdinalIgnoreCase))){
      state.SerialOut=ArduinoEngine.ReadFlag(spec.Environment,state,verb[0]);
     }
    }
    if(x.Kind=="Reset"){Rules.Require(spec.AllowReset,"إعادة الضبط غير مسموحة لهذا النشاط.","FORBIDDEN",403);var rewardFlag=state.RewardFlag;state=SimulationService.CreateState(spec,state.Flag);state.RewardFlag=rewardFlag;s.Revision++;db.Log(u.Id,"SimulationReset",s.Id,"Time balance preserved");}
    // Custom engine: a submit may be one of several per-session flags. Record which key matched
    // before the normal Submit path runs, so multi-flag activities grade correctly.
    if(x.Kind=="Submit"&&spec.External==null&&spec.Environment.Engine==CustomEngine.Key&&spec.App.Goals.Any(g=>g.Kind=="Flag")){
     var key=CustomEngine.Submit(spec.Environment,state,x.Flag);
     if(key.Length==0)throw new DomainError("SIM_FLAG_INVALID","الفلاغ غير صحيح. لم تُضف نقاط.",400);
    }
    if(x.Kind=="Submit"){
     if(spec.Environment.Engine==CodeSimulationEngine.Key){
      if(x.Fields?.TryGetValue("code",out var submittedCode)==true)state.Code=submittedCode;
      state.CodeResult=SimulationService.ExecuteCode(spec,state);
     }
     if(spec.FlagConfig?.RevealOnTasksComplete==true&&!spec.FlagFreeTraining&&SimulationService.AllRequiredGoalsComplete(spec,state)){
      var expectedFlag=!string.IsNullOrEmpty(state.Flag)?state.Flag:state.RewardFlag;
      if(!string.IsNullOrEmpty(expectedFlag)){
       var aBytes=Encoding.UTF8.GetBytes(x.Flag.Trim());
       var bBytes=Encoding.UTF8.GetBytes(expectedFlag);
       if(aBytes.Length!=bBytes.Length||!CryptographicOperations.FixedTimeEquals(aBytes,bBytes)){
        state.Unlocked=true;
        s.State=Json.Write(state);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        throw new DomainError("SIM_FLAG_INVALID","أكملت المهام المطلوبة. أدخل فلاغ التحقق الظاهر في الحقل المخصص قبل التسليم النهائي.",400);
       }
      }
     }
     state.SubmittedFlag=x.Flag.Trim();s.State=Json.Write(state);if(s.AttemptId is Guid attemptId){Rules.Require(context.Item5?.SubmittedAt==null,"سُلّمت المحاولة.","SIMULATION_CLOSED",409);await SimulationService.SubmitAttempt(context.Item5!,context.Item1!,context.Item3!,db);}else await SimulationService.SubmitTraining(s,context.Item1,context.Item3,context.Item4,db);s.Revision++;}
    s.State=Json.Write(state);
    if(!s.Preview&&x.Kind is "Command" or "Device" or "Reset" or "Submit" or "Fields" or "Verify")db.SimulationEvents.Add(new(){SessionId=s.Id,Sequence=s.Revision,Kind=x.Kind,Input=SimulationEventPrivacy.Input(x.Kind,x.Input,x.Flag,x.Fields,state),Output=SimulationEventPrivacy.RedactKnownFlags(eventOutput,state)});
   }
   if(x.Kind!="Heartbeat")s.LastRequestId=x.RequestId;SimulationService.Schedule(s,spec,DateTime.UtcNow);await db.SaveChangesAsync();await tx.CommitAsync();return await SimulationService.View(s,db,c);
  });
  g.MapPost("/packages/export",async(SimExportDto x,HttpContext c,AppDb db)=>{
   var u=await c.Actor(db);SimulationService.Author(u);ValidatePair(x.Environment,x.App);
   var json=Json.Write(new SimPortable(1,"RayatSecure-Simulation",x.Environment,x.App));
   Rules.Require(json.Length<=SimRules.DocumentLimit,"حجم الإضافة خارج الحد.");
   db.Log(u.Id,"SimulationPackageExported",u.Id,"Plain declarative JSON; no encryption; no sessions or platform keys");await db.SaveChangesAsync();
   return Results.File(Encoding.UTF8.GetBytes(json),"application/json",x.Environment!=null&&x.App!=null?"simulation.rayatsimpkg":x.Environment!=null?"environment.rayatvm":"application.rayatapp");
  }).RequireRateLimiting("backup-sensitive");
  g.MapPost("/packages/import",async(SimImportDto x,HttpContext c,AppDb db)=>{
   var u=await c.Actor(db);SimulationService.Author(u);Rules.Require(x.Payload is {Length:<=1400000},"الحد1MiB للحزمة.");
   byte[] input;try{input=Convert.FromBase64String(x.Payload);}catch(FormatException){throw new DomainError("SIMULATION_FORMAT","ترميز ملف الإضافة غير صالح.");}
   Rules.Require(input.Length is >2 and <=SimRules.DocumentLimit,"حجم الحزمة خارج الحد.");
   string text;try{text=new UTF8Encoding(false,true).GetString(input);}catch(DecoderFallbackException){throw new DomainError("SIMULATION_PACKAGE_INVALID","الحزمة غير مدعومة أو معدّلة. لم تُثبت أي إضافة.");}
   var rows=ParsePortable(text,u.Id);
   await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(u.Id);Rules.Require(await db.SimulationPackages.CountAsync(p=>p.OwnerId==u.Id)+rows.Count<=500,"حد مكتبة المؤلف500 إضافة.");db.SimulationPackages.AddRange(rows);db.Log(u.Id,"SimulationPackageImported",u.Id,"Validated plain JSON package; count="+rows.Count);await db.SaveChangesAsync();await tx.CommitAsync();return new{items=rows.Select(p=>LibraryView(p,u))};
  }).RequireRateLimiting("backup-sensitive");
 }
 // Format 2 is stored for authors only. Storage/import does not execute the HTML;
 // it must not be attached to a student session until an isolated runtime exists.
 public static List<SimulationPackage> ParsePortable(string text,Guid owner){
  try{
   using var root=JsonDocument.Parse(text,new JsonDocumentOptions{MaxDepth=16});
   if(root.RootElement.ValueKind!=JsonValueKind.Object)throw new JsonException();
   if(root.RootElement.TryGetProperty("format",out var format)&&format.ValueKind==JsonValueKind.Number&&format.TryGetInt32(out var n)&&n==2){
    var p=ExternalSimulationPackageReader.Read(text);
    return [new(){OwnerId=owner,Kind="External",Name=p.Name,Engine="External",Version=p.Version,Document=Json.Write(p),Active=false}];
   }
   var package=JsonSerializer.Deserialize<SimPortable>(text,Strict)??throw new JsonException();
   Rules.Require(package.Format==1&&package.Type=="RayatSecure-Simulation","إصدار حزمة غير مدعوم.");
   ValidatePair(package.Environment,package.App);var rows=new List<SimulationPackage>();
   if(package.Environment!=null){var e=package.Environment;rows.Add(new(){OwnerId=owner,Kind="Environment",Name=e.Name,Engine=e.Engine,Version=e.Version,Document=Json.Write(e)});}
   if(package.App!=null){var a=package.App;rows.Add(new(){OwnerId=owner,Kind="App",Name=a.Name,Engine=a.Engine,Version=a.Version,Document=Json.Write(a)});}
   return rows;
  }catch(Exception ex)when(ex is JsonException or FormatException or ArgumentException){throw new DomainError("SIMULATION_PACKAGE_INVALID","الحزمة غير مدعومة أو معدّلة. لم تُثبت أي إضافة.");}
 }
 static void RequireExternalEnabled(WebApplication app,SimulationSession s){if(!s.Preview&&!app.Configuration.GetValue<bool>("Simulation:ExternalStudentRuntime"))Rules.Require(SimulationService.Spec(s).External==null,"تشغيل المحاكيات الخارجية للطلاب لم يُفعّل بعد.","EXTERNAL_SIMULATION_NOT_READY",409);}
 static async Task<SimulationSession> Owned(Guid id,Guid uid,AppDb db){var s=await db.SimulationSessions.SingleOrDefaultAsync(s=>s.Id==id&&s.OwnerId==uid)??throw new DomainError("NOT_FOUND","جلسة غير موجودة.",404);Rules.Require(!ExternalSimulationPreviewEndpoints.IsExternal(s),"جلسة غير موجودة.","NOT_FOUND",404);return s;}
 static async Task<string> Prefix(AppDb db)=>FlagStandard.PrefixOrDefault((await db.ReportBranding.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==1))?.FlagPrefix);
 static SimulationSession New(Guid owner,SimActivity spec,bool preview,string prefix){var s=new SimulationSession{OwnerId=owner,Preview=preview,Specification=Json.Write(spec)};var flag=spec.External!=null||spec.FlagFreeTraining?"":FlagStandard.Compose(prefix,Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant());s.State=Json.Write(SimulationService.CreateState(spec,flag));return s;}
 static void ValidatePair(SimEnvironment? environment,SimApp? app){Rules.Require(environment!=null||app!=null,"حدد البيئة أو التطبيق أو الاثنين.");if(environment!=null)SimulationService.CheckEnvironment(environment);if(app!=null)Rules.Require(SimRules.Validate(app).Count==0,string.Join("\n",SimRules.Validate(app)));if(environment!=null&&app!=null)SimulationService.Check(new(){Environment=environment,App=app});Rules.Require(Json.Write(new{environment,app}).Length<=SimRules.DocumentLimit,"حجم الإضافة خارج الحد.");}
}
