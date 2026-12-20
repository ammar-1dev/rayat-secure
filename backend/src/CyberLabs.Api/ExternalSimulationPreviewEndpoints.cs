using System.Text.Json;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
namespace CyberLabs.Api;

public record ExternalPreviewSaveDto(int Revision,Guid RequestId,Dictionary<string,string> Changes);
// Grade is server-owned, saved beside the exact values and revision it describes.
// Older previews lack this optional field and are evaluated on first use.
public record ExternalPreviewSnapshot(int Revision,Guid? LastRequestId,Dictionary<string,string> Values,ExternalSimulationGrade? Grade=null);
/// <summary>Author-only preview storage. Not a student runtime and never executes HTML.</summary>
public static class ExternalSimulationPreviewEndpoints {
 public static bool IsExternal(SimulationSession s){
  using var doc=JsonDocument.Parse(s.Specification);
  return doc.RootElement.ValueKind==JsonValueKind.Object&&doc.RootElement.TryGetProperty("type",out var type)&&type.ValueKind==JsonValueKind.String&&type.GetString()=="RayatSecure-ExternalSimulation";
 }
 static ExternalSimulationPackage Package(SimulationSession s){var p=Json.Read<ExternalSimulationPackage>(s.Specification);ExternalSimulationPackageReader.Validate(p);return p;}
 public static ExternalPreviewSnapshot CreateSnapshot(ExternalSimulationPackage package){
  var state=ExternalSimulationStateMachine.Create(package);
  return new(state.Revision,state.LastRequestId,state.Values,ExternalSimulationGrader.Grade(package,state.Values));
 }
 public static ExternalPreviewSnapshot SaveSnapshot(ExternalSimulationPackage package,ExternalPreviewSnapshot state,int revision,Guid requestId,IReadOnlyDictionary<string,string> changes){
  var next=ExternalSimulationStateMachine.Save(package,new(state.Revision,state.LastRequestId,state.Values),revision,requestId,changes);
  var grade=next.Revision==state.Revision?state.Grade:null;
  grade??=ExternalSimulationGrader.GradeAfterChanges(package,state.Values,state.Grade,next.Values);
  return new(next.Revision,next.LastRequestId,next.Values,grade);
 }
 static object View(SimulationSession s){
  var package=Package(s);var state=Json.Read<ExternalPreviewSnapshot>(s.State);
  return new{s.Id,s.Preview,s.Revision,document=ExternalSimulationPackageReader.Public(package),values=state.Values,grade=state.Grade??ExternalSimulationGrader.Grade(package,state.Values)};
 }
 static async Task<SimulationSession> Owned(Guid id,User user,AppDb db){
  SimulationService.Author(user);
  var s=await db.SimulationSessions.SingleOrDefaultAsync(x=>x.Id==id&&x.OwnerId==user.Id&&x.Preview);
  Rules.Require(s!=null&&IsExternal(s),"معاينة المحاكي غير موجودة.","NOT_FOUND",404);
  return s!;
 }
 // Convert non-DomainError failures in the author-preview path into a specific,
 // logged error instead of the generic 500 "حدث خطأ داخلي". The full exception
 // (with TraceId) is written to the server log so the real cause is diagnosable.
 static T Guard<T>(HttpContext c,Func<T> work)
 {
  try{return work();}
  catch(DomainError){throw;}
  catch(FormatException ex){
   Logger(c).LogError(ex,"External simulation preview: invalid package/state for {TraceId}",c.TraceIdentifier);
   throw new DomainError("SIMULATION_PREVIEW_INVALID","بيانات حزمة المعاينة غير صالحة أو تغيّرت. أعد استيراد الحزمة أو أعد فتح المعاينة.",400);
  }
  catch(JsonException ex){
   Logger(c).LogError(ex,"External simulation preview: malformed JSON for {TraceId}",c.TraceIdentifier);
   throw new DomainError("SIMULATION_PREVIEW_FORMAT","تعذّر تحليل بيانات المعاينة المخزّنة. أعد فتح المعاينة.",400);
  }
  catch(Exception ex){
   Logger(c).LogError(ex,"External simulation preview failed for {TraceId}",c.TraceIdentifier);
   throw new DomainError("SIMULATION_PREVIEW_FAILED","تعذّرت معاينة المحاكي. راجع سجلات الخادم بمعرف الطلب.",500);
  }
 }
 static ILogger Logger(HttpContext c)=>c.RequestServices.GetRequiredService<ILogger>();
 public static void Map(RouteGroupBuilder g){
  g.MapGet("/external/{id:guid}/previews",async(Guid id,HttpContext c,AppDb db)=>{
   var u=await c.Actor(db);SimulationService.Author(u);
   var allowed=await db.SimulationPackages.AsNoTracking().AnyAsync(x=>x.Id==id&&x.Kind=="External"&&(x.OwnerId==u.Id||x.Shared||u.Role=="SuperAdmin"||u.Role=="Admin"&&u.Catalog));
   Rules.Require(allowed,"الحزمة غير موجودة أو غير متاحة.","NOT_FOUND",404);
   var items=await db.SimulationSessions.AsNoTracking().Where(s=>s.OwnerId==u.Id&&s.Preview&&s.ActivityId==id).OrderByDescending(s=>s.CreatedAt).Take(20).Select(s=>new{s.Id,s.CreatedAt,s.Revision}).ToListAsync();
   return new{items};
  });
  g.MapPost("/external/{id:guid}/preview",async(Guid id,HttpContext c,AppDb db)=>{
   var u=await c.Actor(db);SimulationService.Author(u);
   await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(u.Id);
   var item=await db.SimulationPackages.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id&&x.Kind=="External"&&x.Active&&(x.OwnerId==u.Id||x.Shared||u.Role=="SuperAdmin"||u.Role=="Admin"&&u.Catalog));
   Rules.Require(item!=null,"الحزمة غير موجودة أو غير متاحة.","NOT_FOUND",404);
   Rules.Require(await db.SimulationSessions.CountAsync(s=>s.OwnerId==u.Id&&s.Preview&&s.CreatedAt>DateTime.UtcNow.AddHours(-1))<60,"حد المعاينات60 جلسة جديدة في الساعة.");
   var p=Json.Read<ExternalSimulationPackage>(item!.Document);ExternalSimulationPackageReader.Validate(p);var state=CreateSnapshot(p);
   var s=new SimulationSession{OwnerId=u.Id,Preview=true,ActivityId=id,Status="Open",Specification=Json.Write(p),State=Json.Write(state),Revision=0};
   db.SimulationSessions.Add(s);db.Log(u.Id,"ExternalSimulationPreviewOpened",s.Id,"Author preview only; no execution or student grade");await db.SaveChangesAsync();await tx.CommitAsync();return Guard(c,()=>View(s));
  });
  g.MapGet("/external/previews/{id:guid}",async(Guid id,HttpContext c,AppDb db)=>{var u=await c.Actor(db);var s=await Owned(id,u,db);return Guard(c,()=>View(s));});
  g.MapPost("/external/previews/{id:guid}/save",async(Guid id,ExternalPreviewSaveDto x,HttpContext c,AppDb db)=>{
   var u=await c.Actor(db);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(u.Id);var s=await Owned(id,u,db);
   Rules.Require(x.Changes!=null&&x.RequestId!=Guid.Empty,"بيانات الحفظ غير صالحة.");var (p,state)=Guard(c,()=>(Package(s),Json.Read<ExternalPreviewSnapshot>(s.State)));
   Rules.Require(s.Revision==state.Revision,"تعذر التحقق من نسخة المعاينة.","SIMULATION_STATE_INVALID",409);
   ExternalPreviewSnapshot next;
   try{next=SaveSnapshot(p,state,x.Revision,x.RequestId,x.Changes!);}
   catch(InvalidOperationException){throw new DomainError("SIMULATION_REVISION","تغيرت البيانات؛ حدّث المعاينة قبل الحفظ.",409);}
   catch(FormatException){throw new DomainError("SIMULATION_FIELDS_INVALID","بيانات المعاينة غير صالحة أو تجاوزت حدودها.");}
   s.State=Json.Write(next);s.Revision=next.Revision;await db.SaveChangesAsync();await tx.CommitAsync();return Guard(c,()=>View(s));
  });
 }
}
