using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;

public sealed class CatalogExerciseInput {
 public string Name {get;set;}="";
 public string Description {get;set;}="";
 public Guid TemplateId {get;set;}
 public List<TaskFlagObjective> Flags {get;set;}=[];
}
public record CatalogAvailability(bool Active);
public record CatalogPreviewInput(string Template);
public static class EnvironmentCatalog {
 public static object FlagView(TaskFlagObjective f)=>new{f.Id,f.Key,f.Title,f.Question,f.Points,f.Required,f.FlagHint,hasValue=f.FlagHash.Length==64};
 public static object View(EnvironmentExercise e)=>new{e.Id,e.FamilyId,e.Version,e.Name,e.Description,e.TemplateId,e.Active,flags=Json.Read<List<TaskFlagObjective>>(e.FlagsJson).Select(FlagView)};
 public static async Task Prepare(Section section,AppDb db){
  Rules.Require(section.Type=="Task"&&section.Flags.Count==0&&section.TaskVariants.Count==0&&section.TemplateAssetId==null&&section.Managed.TemplateIds.Count==0,"لا تخلط تمارين البنك بفلاغات أو ملفات مهمة مستقلة.");
  Rules.Require(section.Managed.Choices.Count<=30,"اختر حتى 30 تمرينًا.");
  var prepared=new List<CatalogTaskChoice>();
  foreach(var choice in section.Managed.Choices){
   var row=await db.EnvironmentExercises.AsNoTracking().SingleOrDefaultAsync(e=>e.Id==choice.ExerciseId&&e.Active)??throw new DomainError("CATALOG_EXERCISE_UNAVAILABLE","إصدار التمرين غير متاح.",409);
   Rules.Require(await db.ManagedTemplates.AnyAsync(t=>t.Id==row.TemplateId&&t.Active&&t.Runtime==CatalogRules.Runtime),"الهدف المشترك غير معتمد أو غير متاح.");
   var snapshot=CatalogRules.Snapshot(row,choice.Flags);
   foreach(var flag in snapshot.Flags)flag.Id=CatalogRules.ObjectiveId(section.Id,row.Id,flag.CatalogSourceId);
   prepared.Add(snapshot);
  }
  section.Managed.Choices=prepared;section.Managed.TemplateIds=[];section.Managed.AllowReset=false;section.Flags=[];
 }
 public static async Task<EnvironmentExercise> Create(CatalogExerciseInput input,EnvironmentExercise? previous,Guid owner,AppDb db,IConfiguration cfg){
  Rules.Require(input.Name.Trim().Length is >0 and <=160&&input.Description.Length<=20000,"عنوان التمرين أو الشرح غير صالح.");
  var target=await db.ManagedTemplates.SingleOrDefaultAsync(t=>t.Id==input.TemplateId&&t.Active&&t.Runtime==CatalogRules.Runtime)??throw new DomainError("CATALOG_TARGET_REQUIRED","اختر هدف VMware مشتركًا معتمدًا.",409);
  var keys=Json.Read<string[]>(target.FlagKeys);var old=previous==null?[]:Json.Read<List<TaskFlagObjective>>(previous.FlagsJson);
  Rules.Require(input.Flags.Count is >=1 and <=20&&input.Flags.Select(f=>f.Id).Distinct().Count()==input.Flags.Count&&input.Flags.Select(f=>f.Key).Distinct().Count()==input.Flags.Count,"حدد من 1 إلى 20 فلاغًا بمعرفات ومفاتيح مختلفة.");
  var verifier=previous?.Verifier??Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
  var flags=new List<TaskFlagObjective>();
  foreach(var f in input.Flags){
   Rules.Require(f.Id!=Guid.Empty&&ManagedRules.FlagKey(f.Key)&&keys.Contains(f.Key)&&f.Title.Trim().Length is >0 and <=160&&f.Question.Length<=4000&&f.Points>=0&&f.Points==decimal.Round(f.Points,2),"تحقق من مفتاح الفلاغ وسؤاله ونقاطه وتوافقه مع الهدف.");
   var existing=old.SingleOrDefault(o=>o.Id==f.Id&&o.Key==f.Key);var hash=existing?.FlagHash??"";var hint=existing?.FlagHint??"";
   if(f.NewFlag!=null){Rules.Require(f.NewFlag.Trim().Length is >=3 and <=500,"قيمة الفلاغ من 3 إلى 500 محرف.");hash=Security.HashFlag(verifier,f.NewFlag);hint=FlagHints.Create(f.NewFlag);}
   Rules.Require(hash.Length==64,"أدخل قيمة كل فلاغ جديد. لا توضع القيم داخل الهدف تلقائيًا.");
   flags.Add(new(){Id=f.Id,Key=f.Key,Title=f.Title.Trim(),Question=f.Question,Points=f.Points,Required=f.Required,FlagHash=hash,FlagHint=hint});
  }
  var record=new EnvironmentExercise{OwnerId=owner,Name=input.Name.Trim(),Description=input.Description,TemplateId=target.Id,Version=previous==null?1:previous.Version+1,Verifier=verifier,FlagsJson=Json.Write(flags)};
  record.FamilyId=previous?.FamilyId??record.Id;db.EnvironmentExercises.Add(record);return record;
 }
 public static void Map(WebApplication app){
  var g=app.MapGroup("/api/environment-center").RequireAuthorization().RequireRateLimiting("play").AddEndpointFilter<PolicyFilter>();
  g.MapGet("/exercises",async(AppDb db,HttpContext c)=>{
   var u=await c.Actor(db);Rules.Require(u.Role is "Admin" or "SuperAdmin" or "Doctor","غير مصرح.","FORBIDDEN",403);
   var rows=await db.EnvironmentExercises.AsNoTracking().OrderBy(e=>e.Name).ThenByDescending(e=>e.Version).Take(500).ToListAsync();
   return rows.Select(View);
  });
  g.MapPost("/exercises",async(CatalogExerciseInput input,AppDb db,HttpContext c,IConfiguration cfg)=>{
   Security.Admin(await c.Actor(db));var row=await Create(input,null,c.Id(),db,cfg);db.Log(c.Id(),"EnvironmentExerciseCreated",row.Id,Json.Write(new{row.Name,row.TemplateId}));await db.SaveChangesAsync();return View(row);
  });
  g.MapPost("/exercises/{id:guid}/version",async(Guid id,CatalogExerciseInput input,AppDb db,HttpContext c,IConfiguration cfg)=>{
   Security.Admin(await c.Actor(db));await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(id);
   var previous=await db.EnvironmentExercises.SingleOrDefaultAsync(e=>e.Id==id)??throw new DomainError("NOT_FOUND","التمرين غير موجود.",404);
   Rules.Require(!await db.EnvironmentExercises.AnyAsync(e=>e.FamilyId==previous.FamilyId&&e.Version>previous.Version),"افتح أحدث إصدار قبل إنشاء إصدار جديد.","CATALOG_VERSION_STALE",409);
   var row=await Create(input,previous,c.Id(),db,cfg);db.Log(c.Id(),"EnvironmentExerciseVersionCreated",row.Id,Json.Write(new{previous=id,row.Version}));await db.SaveChangesAsync();await tx.CommitAsync();return View(row);
  });
  g.MapPost("/exercises/{id:guid}/availability",async(Guid id,CatalogAvailability input,AppDb db,HttpContext c)=>{
   Security.Admin(await c.Actor(db));var row=await db.EnvironmentExercises.SingleOrDefaultAsync(e=>e.Id==id)??throw new DomainError("NOT_FOUND","التمرين غير موجود.",404);
   row.Active=input.Active;db.Log(c.Id(),"EnvironmentExerciseAvailability",id,Json.Write(input));await db.SaveChangesAsync();return View(row);
  });
  g.MapGet("/status",async(AppDb db,HttpContext c,ManagedAgentClient client)=>{
   Security.Admin(await c.Actor(db));return new{enabled=client.Enabled,sharedEnabled=client.SharedEnabled,maxSharedStudents=client.SharedCapacity,workers=client.Workers.Select(w=>new{w.Name,w.PublicHost}),targets=await db.ManagedTemplates.AsNoTracking().Where(t=>t.Runtime==CatalogRules.Runtime).Select(t=>new{t.Id,t.Name,t.Worker,t.RemoteId,t.Active,t.FlagKeys,t.Ports,t.VerifiedAt}).ToListAsync()};
  });
  g.MapGet("/workers/{worker}/registration",async(string worker,AppDb db,HttpContext c,ManagedAgentClient client)=>{Security.Owner(await c.Actor(db));return await client.Call<System.Text.Json.JsonElement>(worker,HttpMethod.Get,"control/shared/registration");});
  g.MapPost("/workers/{worker}/machines",async(string worker,SharedMachineRegistration input,AppDb db,HttpContext c,ManagedAgentClient client)=>{
   Security.Owner(await c.Actor(db));Rules.Require(client.SharedEnabled,"النمط المشترك غير مفعل.");db.Log(c.Id(),"SharedMachineApprovalRequested",worker+":"+input.Id);await db.SaveChangesAsync();
   return await client.Call<SharedControlReply>(worker,HttpMethod.Post,"control/shared/machines",input);
  });
  g.MapPost("/workers/{worker}/targets",async(string worker,SharedTargetRegistration input,AppDb db,HttpContext c,ManagedAgentClient client)=>{
   Security.Owner(await c.Actor(db));Rules.Require(client.SharedEnabled,"النمط المشترك غير مفعل.");db.Log(c.Id(),"SharedTargetApprovalRequested",worker+":"+input.Id);await db.SaveChangesAsync();
   return await client.Call<AgentTemplateInfo>(worker,HttpMethod.Post,"control/shared/targets",input);
  });
  g.MapGet("/workers/{worker}",async(string worker,AppDb db,HttpContext c,ManagedAgentClient client)=>{
   Security.Admin(await c.Actor(db));return await client.Call<System.Text.Json.JsonElement>(worker,HttpMethod.Get,"control/shared/inventory");
  });
  g.MapPost("/workers/{worker}/machines/{machine}/actions",async(string worker,string machine,SharedControlRequest request,AppDb db,HttpContext c,ManagedAgentClient client)=>{
   Security.Admin(await c.Actor(db));if(request.Force)Security.Owner(await c.Actor(db));Rules.Require(client.SharedEnabled,"النمط المشترك غير مفعل في إعدادات الربط.");
   Rules.Require(System.Text.RegularExpressions.Regex.IsMatch(machine,@"\A[A-Za-z0-9_-]{1,64}\z")&&request.Action is "start" or "stop" or "rebuild" or "drain" or "admit","إجراء مشين غير صالح.");
   db.Log(c.Id(),"SharedMachineActionRequested",worker+":"+machine,Json.Write(new{worker,machine,request.Action,request.Force}));await db.SaveChangesAsync();
   return await client.Call<SharedControlReply>(worker,HttpMethod.Post,$"control/shared/machines/{machine}/actions",request);
  });
  g.MapPost("/workers/{worker}/targets/{target}/actions",async(string worker,string target,SharedControlRequest request,AppDb db,HttpContext c,ManagedAgentClient client)=>{
   Security.Admin(await c.Actor(db));if(request.Force)Security.Owner(await c.Actor(db));Rules.Require(client.SharedEnabled,"النمط المشترك غير مفعل.");
   Rules.Require(System.Text.RegularExpressions.Regex.IsMatch(target,@"\A[A-Za-z0-9_-]{1,80}\z")&&request.Action is "start" or "stop" or "drain" or "admit","إجراء خدمة غير صالح.");
   db.Log(c.Id(),"SharedTargetActionRequested",worker+":"+target,Json.Write(new{worker,target,request.Action,request.Force}));await db.SaveChangesAsync();
   return await client.Call<SharedControlReply>(worker,HttpMethod.Post,$"control/shared/targets/{target}/actions",request);
  });
  g.MapPost("/workers/{worker}/preview",async(string worker,CatalogPreviewInput input,AppDb db,HttpContext c,ManagedAgentClient client)=>{
   Security.Admin(await c.Actor(db));Rules.Require(client.SharedEnabled,"النمط المشترك غير مفعل.");
   Rules.Require(await db.ManagedTemplates.AnyAsync(t=>t.Worker==worker&&t.RemoteId==input.Template&&t.Active&&t.Runtime==CatalogRules.Runtime),"الهدف غير معتمد.");
   var id=Guid.NewGuid();db.Log(c.Id(),"SharedPreviewRequested",id,Json.Write(new{worker,input.Template}));await db.SaveChangesAsync();
   return await client.Call<AgentStatus>(worker,HttpMethod.Post,"control/shared/preview",new SharedPreviewRequest(id,input.Template,c.Id()));
  });
  g.MapPost("/workers/{worker}/preview/{id:guid}/status",async(string worker,Guid id,AppDb db,HttpContext c,ManagedAgentClient client)=>{
   Security.Admin(await c.Actor(db));var family=await db.Sessions.Where(s=>s.Id==Guid.Parse(c.User.FindFirst("session_id")!.Value)).Select(s=>s.Family).SingleAsync();
   return await client.Call<AgentStatus>(worker,HttpMethod.Post,$"control/shared/preview/{id}/status",new SharedPreviewOpen(c.Id(),family));
  });
  g.MapPost("/workers/{worker}/preview/{id:guid}/open",async(string worker,Guid id,AppDb db,HttpContext c,ManagedAgentClient client)=>{
   Security.Admin(await c.Actor(db));
   var family=await db.Sessions.Where(s=>s.Id==Guid.Parse(c.User.FindFirst("session_id")!.Value)).Select(s=>s.Family).SingleAsync();
   var grant=await client.Call<AgentGrant>(worker,HttpMethod.Post,$"control/shared/preview/{id}/open",new SharedPreviewOpen(c.Id(),family));
   ManagedLabs.ValidateGrant(grant,client.Worker(worker),c.Request.Host.Host);
   c.Response.Headers.CacheControl="no-store";return grant;
  });
 }
}
