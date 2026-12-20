using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;

/// <summary>Room-scoped staff review of existing simulation session snapshots.</summary>
public static class SimulationReviewEndpoints {
 static async Task Authorize(Guid roomId,Guid studentId,User actor,AppDb db){
  ReportingR14.Staff(actor);
  var room=await db.Rooms.AsNoTracking().SingleOrDefaultAsync(r=>r.Id==roomId)??throw new DomainError("NOT_FOUND","الغرفة غير موجودة.",404);
  Security.ManageRoom(actor,room);
  Rules.Require(await db.Members.AsNoTracking().AnyAsync(m=>m.RoomId==roomId&&m.StudentId==studentId),"الطالب غير موجود في الغرفة.","NOT_FOUND",404);
 }
 public static void Map(RouteGroupBuilder g){
  g.MapGet("/review/rooms/{roomId:guid}/students/{studentId:guid}/sessions",async(Guid roomId,Guid studentId,int? page,HttpContext c,AppDb db)=>{
   c.Response.Headers.CacheControl="no-store, private";var actor=await c.Actor(db);await Authorize(roomId,studentId,actor,db);var number=page??1;Rules.Require(number is >=1 and <=10000,"رقم الصفحة غير صالح.");
   var q=from s in db.SimulationSessions.AsNoTracking() join r in db.Runs.AsNoTracking() on s.RunId equals (Guid?)r.Id join l in db.Labs.AsNoTracking() on r.LabId equals l.Id where !s.Preview&&s.OwnerId==studentId&&r.StudentId==studentId&&r.RoomId==roomId select new{s,r,lab=l.Name};
   var total=await q.CountAsync();var rows=await q.OrderByDescending(x=>x.s.CreatedAt).ThenByDescending(x=>x.s.Id).Skip((number-1)*20).Take(20).ToListAsync();
   return new{page=number,pageSize=20,total,items=rows.Select(x=>new{x.s.Id,x.lab,x.s.ActivityId,x.s.Number,x.s.Status,x.s.CreatedAt,x.s.SubmittedAt,x.s.Percentage,x.s.Passed})};
  });
  g.MapGet("/review/rooms/{roomId:guid}/students/{studentId:guid}/sessions/{sessionId:guid}/events",async(Guid roomId,Guid studentId,Guid sessionId,int? page,HttpContext c,AppDb db)=>{
   c.Response.Headers.CacheControl="no-store, private";var actor=await c.Actor(db);await Authorize(roomId,studentId,actor,db);var number=page??1;Rules.Require(number is >=1 and <=10000,"رقم الصفحة غير صالح.");
   var exists=await(from s in db.SimulationSessions.AsNoTracking() join r in db.Runs.AsNoTracking() on s.RunId equals (Guid?)r.Id where s.Id==sessionId&&!s.Preview&&s.OwnerId==studentId&&r.StudentId==studentId&&r.RoomId==roomId select s.Id).AnyAsync();
   Rules.Require(exists,"جلسة المحاكاة غير موجودة.","NOT_FOUND",404);
   var query=db.SimulationEvents.AsNoTracking().Where(e=>e.SessionId==sessionId);var total=await query.CountAsync();var items=await query.OrderBy(e=>e.Sequence).Skip((number-1)*50).Take(50).Select(e=>new{e.Sequence,e.Kind,e.Input,e.Output,e.CreatedAt}).ToListAsync();
   db.Log(actor.Id,"SimulationStudentEventsViewed",sessionId,"Room-scoped event review; content omitted from log");await db.SaveChangesAsync();return new{sessionId,page=number,pageSize=50,total,items,note="الأحداث تبدأ عند تفعيل تسجيل الخطوات ولا تشمل محاولات التسليم المرفوضة. تُحجب الفلاغات المعروفة وقيم التسليم في السجلات الجديدة فقط؛ قد تتضمن البيانات الأخرى أو القديمة أسرارًا."};
  });
  g.MapGet("/review/rooms/{roomId:guid}/students/{studentId:guid}/sessions/{sessionId:guid}",async(Guid roomId,Guid studentId,Guid sessionId,HttpContext c,AppDb db)=>{
   c.Response.Headers.CacheControl="no-store, private";var actor=await c.Actor(db);await Authorize(roomId,studentId,actor,db);
   var row=await(from s in db.SimulationSessions.AsNoTracking() join r in db.Runs.AsNoTracking() on s.RunId equals (Guid?)r.Id join l in db.Labs.AsNoTracking() on r.LabId equals l.Id where s.Id==sessionId&&!s.Preview&&s.OwnerId==studentId&&r.StudentId==studentId&&r.RoomId==roomId select new{s,lab=l.Name}).SingleOrDefaultAsync()??throw new DomainError("NOT_FOUND","جلسة المحاكاة غير موجودة.",404);
   var session=row.s;var state=SimulationService.State(session);var spec=SimulationService.Spec(session);var points=session.AttemptId.HasValue?await db.Attempts.AsNoTracking().Where(a=>a.Id==session.AttemptId).Select(a=>(decimal?)a.AwardedPoints).SingleOrDefaultAsync():null;
   db.Log(actor.Id,"SimulationStudentWorkViewed",session.Id,"Room-scoped staff review; content omitted from log");await db.SaveChangesAsync();
   if(spec.External!=null){var grade=state.ExternalGrade??ExternalSimulationGrader.Grade(spec.External,state.ExternalValues);return (object)new{session.Id,row.lab,session.Number,session.Status,session.CreatedAt,session.SubmittedAt,session.Percentage,session.Passed,points,environment="تصميم خارجي",app=spec.External.Name,goals=spec.External.Rules.Select(g=>new{g.Title,complete=grade.Goals.Any(r=>r.Id==g.Id&&r.Complete)}),externalValues=state.ExternalValues,transcript=Array.Empty<SimTranscript>(),files=Array.Empty<SimFile>(),sketch=Array.Empty<string>(),devices=Array.Empty<SimDevice>(),notes="تُعرض القيم المحفوظة الحالية؛ راجع السجل المؤرخ للتغييرات المسجلة."};}
   return (object)new{session.Id,row.lab,session.Number,session.Status,session.CreatedAt,session.SubmittedAt,session.Percentage,session.Passed,points,environment=spec.Environment.Name,app=spec.App.Name,goals=spec.App.Goals.Select(goal=>new{goal.Title,complete=SimulationEngine.Goal(goal,spec.Environment,state)}),transcript=state.Transcript,files=state.Files.Where(f=>!f.Directory).Select(f=>new{f.Path,f.Content,f.Permissions}),state.Sketch,devices=state.Devices,notes="السجل المحفوظ محدود بآخر 80 مدخلة؛ لا تتوفر أوقات مستقلة للأوامر. الملفات تمثل الحالة الحالية وقد تتضمن محتوى أوليًا أو فلاغات."};
  });
 }
}
