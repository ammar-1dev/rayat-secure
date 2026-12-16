using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;
public static class ReviewQueries{
 public static bool Correct(Question q,Dictionary<Guid,List<Guid>> answers)=>answers.TryGetValue(q.Id,out var selected)&&selected.Distinct().Order().SequenceEqual(q.Options.Where(o=>o.Correct).Select(o=>o.Id).Order());
 // Deliberately excludes questions, checkpoints, practice, flags, attempts and personal scores.
 public static object ReadOnly(Definition d)=>new{sections=d.Sections().Where(s=>s.Type is not("SectionTest" or "Practical")).Select(s=>new{s.Id,s.Title,s.TitleEn,s.Content,s.ContentEn,blocks=s.Blocks.Where(b=>b.Kind!="Simulation").Select(b=>new{b.Id,b.Title,b.TitleEn,b.Kind,b.Text,b.TextEn,b.FocusItems,b.Tone,url=b.AssetId.HasValue?"/api/assets/"+b.AssetId+"/content":null})})};
}
public static class LearningJourneyEndpoints{
 public static void Map(WebApplication app){
  app.MapGet("/api/labs/{id:guid}/overview",async(Guid id,AppDb db)=>{
   var l=await CatalogEndpoints.Find(db,id);Rules.Require(l.Published&&l.RoomId==null,"اللاب غير متاح.","NOT_FOUND",404);var d=Json.Read<Definition>(l.Definition);
   return new{lab=CatalogEndpoints.Summary(l),modules=d.Modules.Select(m=>new{m.Id,m.Name,sections=m.Sections.Select(s=>new{s.Id,s.Title,s.Type,s.ExpectedMinutes})}),finalTest=d.FinalTest==null?null:new{d.FinalTest.Title,d.FinalTest.Type,d.FinalTest.Test.Minutes,count=d.FinalTest.Type=="Practical"?d.FinalTest.Simulation?.App.Goals.Count??0:d.FinalTest.Test.Count},sectionCount=d.Sections().Count()};
  });
  var g=app.MapGroup("/api/play").RequireAuthorization().RequireRateLimiting("play").AddEndpointFilter<PolicyFilter>();
  g.MapGet("/labs/{id:guid}/enrollment",async(Guid id,AppDb db,HttpContext c)=>{
   var u=await c.Actor(db);Security.Student(u);var e=await db.Enrollments.AsNoTracking().SingleOrDefaultAsync(e=>e.StudentId==u.Id&&e.LabId==id);var r=await db.Runs.AsNoTracking().SingleOrDefaultAsync(r=>r.StudentId==u.Id&&r.LabId==id&&r.RoomId==null);
   return new{enrolled=e!=null||r!=null,enrolledAt=e?.EnrolledAt,runId=r?.Id,finishedAt=r?.FinishedAt};
  });
  // Lightweight student-only response for the lab overview: do not preload exam questions or lesson media.
  g.MapGet("/runs/{id:guid}/overview-progress",async(Guid id,AppDb db,HttpContext c)=>{
   var u=await c.Actor(db);Security.Student(u);var r=await db.Runs.AsNoTracking().SingleOrDefaultAsync(r=>r.Id==id&&r.StudentId==u.Id)??throw new DomainError("NOT_FOUND","التشغيل غير موجود.",404);
   return new{runId=r.Id,r.FinishedAt,progress=Json.Read<Dictionary<Guid,decimal>>(r.Progress)};
  });
  g.MapPost("/labs/{id:guid}/enroll",async(Guid id,AppDb db,HttpContext c)=>{
   var u=await c.Actor(db);Security.Student(u);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(u.Id);await db.Lock(id);var l=await CatalogEndpoints.Find(db,id);Rules.Require(l.Published&&l.RoomId==null,"اللاب غير متاح للتسجيل.","LAB_UNAVAILABLE",409);
   var r=await db.Runs.SingleOrDefaultAsync(r=>r.StudentId==u.Id&&r.LabId==id&&r.RoomId==null);Rules.Require(r?.FinishedAt==null,"انتهى هذا اللاب ولا يحتاج تسجيلًا جديدًا.","RUN_FINISHED",409);
   var e=await db.Enrollments.SingleOrDefaultAsync(e=>e.StudentId==u.Id&&e.LabId==id);if(e==null){e=new(){StudentId=u.Id,LabId=id};db.Enrollments.Add(e);db.Log(u.Id,"LabEnrolled",id);await db.SaveChangesAsync();}await tx.CommitAsync();return new{enrolled=true,e.EnrolledAt};
  });
  g.MapGet("/runs/{id:guid}/summary",async(Guid id,AppDb db,HttpContext c)=>{
   var(r,l,d)=await PlayEndpoints.Access(id,await c.Actor(db),db,false,c);var attempts=await db.Attempts.AsNoTracking().Where(a=>a.RunId==id).OrderBy(a=>a.Number).ToListAsync();
   return new{id=r.Id,r.LabId,l.Name,l.TotalPoints,r.Points,startedAt=r.CreatedAt,r.FinishedAt,r.RoomId,r.CompletionReason,elapsedSeconds=Math.Max(0,((r.FinishedAt??DateTime.UtcNow)-r.CreatedAt).TotalSeconds),exams=d.Sections().Where(s=>s.Type is "SectionTest" or "Practical").Select(s=>new{s.Id,s.Title,maximumPoints=ContentRules.CorePoints(s),attempts=attempts.Where(a=>a.SectionId==s.Id).Select(a=>new{a.Number,a.Percentage,a.WarningCount,a.AwardedPoints,a.Passed,a.SubmittedAt,a.ExpiresAt})})};
  });
  g.MapGet("/runs/{id:guid}/review",async(Guid id,AppDb db,HttpContext c)=>{
   var(r,l,d)=await PlayEndpoints.Access(id,await c.Actor(db),db,false,c);Rules.Require(r.FinishedAt!=null,"مراجعة الاطلاع متاحة بعد إنهاء اللاب.","RUN_NOT_FINISHED",409);return new{name=l.Name,content=ReviewQueries.ReadOnly(d)};
  });
 }
}
