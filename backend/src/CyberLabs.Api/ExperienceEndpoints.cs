using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;
public static class ExperienceEndpoints {
 public static readonly Guid IdentityLock=Guid.Parse("06a0ef6b-88d7-469d-a203-b9480a942ba1");
 public static async Task EnsureIdentity(AppDb db,string username,string? universityId,Guid? except){
  var name=username.Trim().ToUpperInvariant();var academic=universityId?.Trim().ToUpperInvariant();
  Rules.Require(!await db.Users.AnyAsync(u=>u.Id!=except&&(u.Username.ToUpper()==name||u.UniversityId==name||(academic!=null&&(u.Username.ToUpper()==academic||u.UniversityId==academic)))),"اسم المستخدم أو الرقم الأكاديمي مستخدم أو يتعارض مع معرف حساب آخر.","IDENTITY_CONFLICT",409);
 }
 public static IEnumerable<Guid> Required(Section s)=>(s.Type=="Explanation"&&s.Blocks.Count>0?s.Blocks.SelectMany(b=>new[]{b.Id}.Concat(b.Checkpoints.Select(c=>c.Id))):new[]{s.Id}).Concat(s.Practice.Select(p=>p.Id));
 public static object[] Missing(Definition d,List<RunItem> items,Dictionary<Guid,decimal> progress)=>d.Sections().Where(s=>!progress.ContainsKey(s.Id)).Select(s=>(object)new{s.Id,s.Title,items=Required(s).Where(id=>!items.Any(i=>i.ItemId==id)).Select(id=>MissingItem(s,id,items)).ToArray()}).ToArray();
 public static MissingRequirement MissingItem(Section s,Guid id,List<RunItem> items){
  var block=s.Blocks.FirstOrDefault(b=>b.Id==id);
  var video=s.Blocks.FirstOrDefault(b=>b.Checkpoints.Any(c=>c.Id==id));
  var checkpoint=video?.Checkpoints.FirstOrDefault(c=>c.Id==id);var practice=s.Practice.FirstOrDefault(p=>p.Id==id);
  var pending=block?.FocusItems.Where(f=>!items.Any(i=>i.ItemId==f.Id&&i.Kind=="ReviewItem")).Select(f=>new MissingReviewItem(f.Id,f.Title)).ToArray()??[];
  var kind=practice!=null?"practice":checkpoint!=null?"checkpoint":block?.Kind=="Video"?"video":block?.Kind=="Simulation"?"simulation":block!=null?"reading":s.Type=="Task"?"task":s.Type is "SectionTest" or "Practical"?"assessment":"section";
  var reason=kind switch{"simulation"=>"افتح التطبيق وأكمل أهدافه ثم سلّمه؛ حفظ القراءة لا ينجز المحاكاة.","practice"=>"لم يُنجز هذا التدريب بعد.","checkpoint"=>"أجب عن سؤال الفيديو عند موضعه؛ لا يكفي تشغيل الفيديو وحده.","video"=>"أكمل نسبة المشاهدة المطلوبة وجميع أسئلة الفيديو.","reading" when pending.Length>0=>"راجع العناصر المحددة أدناه ثم احفظ الاطلاع على هذا الجزء.","reading"=>"لم يُحفظ إقرار الاطلاع على هذا الجزء بعد.","task"=>"لم تُقبل إجابة التحدي بعد.","assessment"=>"لم يكتمل الاختبار وفق شروطه ونتيجته المعتمدة.",_=>"اقرأ مقدمة القسم واحفظ إقرار الاطلاع."};
  return new(id,block?.Title??checkpoint?.Question.Text??practice?.Text??s.Title,kind,block?.Id??video?.Id,reason,pending);
 }

 public static async Task Reconcile(Run r,Definition d,AppDb db){
  var progress=Json.Read<Dictionary<Guid,decimal>>(r.Progress);var items=await db.RunItems.Where(i=>i.RunId==r.Id).ToListAsync();
  foreach(var s in d.Sections())if(!progress.ContainsKey(s.Id)&&Required(s).All(id=>items.Any(i=>i.ItemId==id)))progress[s.Id]=LearningService.Net(items.Where(i=>i.SectionId==s.Id));
  r.Progress=Json.Write(progress);r.Points=progress.Values.Sum()+items.Where(i=>!progress.ContainsKey(i.SectionId)).GroupBy(i=>i.SectionId).Sum(g=>LearningService.Net(g));
  if(d.Sections().Any()&&d.Sections().All(s=>progress.ContainsKey(s.Id))){r.FinishedAt??=DateTime.UtcNow;r.CompletionReason="Completed";}
  await db.SaveChangesAsync();await AchievementsEngine.Grant(r.StudentId,db);
 }
 public static bool AnswerReviewAllowed(Definition d,Guid sectionId)=>d.Sections().SingleOrDefault(s=>s.Id==sectionId)?.Test.AllowAnswerReview==true;
 public static void RequireAnswerReview(Definition d,Guid sectionId)=>Rules.Require(AnswerReviewAllowed(d,sectionId),"مراجعة الإجابات غير متاحة لهذا الاختبار؛ نتيجتك محفوظة.","REVIEW_DISABLED",403);
 public static object Review(Attempt a,Definition d){RequireAnswerReview(d,a.SectionId);var answers=Json.Read<Dictionary<Guid,List<Guid>>>(a.Answers);var section=d.Sections().Single(s=>s.Id==a.SectionId);
   return new{a.Id,a.Number,a.Percentage,a.Passed,a.AwardedPoints,passPercentage=section.Test.PassPercentage,maximumPoints=ContentRules.CorePoints(section),questions=Json.Read<List<Question>>(a.Questions).Select(q=>new{q.Id,q.Text,q.Type,q.Weight,correct=ReviewQueries.Correct(q,answers),guidance=ReviewQueries.Correct(q,answers)?null:q.Guidance,selectedAnswers=q.Options.Where(o=>answers.GetValueOrDefault(q.Id,[]).Contains(o.Id)).Select(o=>new{o.Id,o.Text})})};}
 public static void Map(WebApplication app){
  var g=app.MapGroup("/api/play").RequireAuthorization().RequireRateLimiting("play").AddEndpointFilter<PolicyFilter>();
  g.MapPost("/runs/{id:guid}/continue",async(Guid id,AppDb db,HttpContext c)=>{
   var u=await c.Actor(db);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(u.Id);var(r,l,d)=await PlayEndpoints.Access(id,u,db,false,c);
   if(r.FinishedAt==null){await PlayEndpoints.Access(id,u,db,true,c);await Reconcile(r,d,db);}var progress=Json.Read<Dictionary<Guid,decimal>>(r.Progress);var items=await db.RunItems.Where(i=>i.RunId==id).ToListAsync();await tx.CommitAsync();return new{r.FinishedAt,r.Points,progress,missing=Missing(d,items,progress)};
  });
  g.MapPost("/runs/{id:guid}/sections/{sid:guid}/clarifications/{cid:guid}/reveal",async(Guid id,Guid sid,Guid cid,RevealDto x,AppDb db,HttpContext c)=>{
   Rules.Require(x.Confirm,"أكد تكلفة كشف الإجابة أولًا.","CONFIRM_REQUIRED",409);var u=await c.Actor(db);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(u.Id);var(r,l,d)=await PlayEndpoints.Access(id,u,db,false,c);
   var s=d.Sections().SingleOrDefault(s=>s.Id==sid)??throw new DomainError("NOT_FOUND","القسم غير موجود.",404);var item=s.Clarifications.SingleOrDefault(q=>q.Id==cid)??throw new DomainError("NOT_FOUND","التوضيح غير موجود.",404);
   var used=await db.RunItems.AnyAsync(i=>i.RunId==id&&i.ItemId==cid&&i.Kind=="Clarification");
   if(!used){await PlayEndpoints.Access(id,u,db,true,c);Rules.Require(!Json.Read<Dictionary<Guid,decimal>>(r.Progress).ContainsKey(sid),"أُغلقت درجة هذا القسم؛ لا يمكن شراء توضيح جديد بعد إكماله.","SECTION_CLOSED",409);db.RunItems.Add(new(){RunId=id,SectionId=sid,ItemId=cid,Kind="Clarification",Points=item.Cost});db.Log(u.Id,"ClarificationRevealed",cid,Json.Write(new{runId=id,sectionId=sid,cost=item.Cost}));await db.SaveChangesAsync();await Reconcile(r,d,db);}
   await tx.CommitAsync();c.Response.Headers.CacheControl="no-store";return new{item.Id,item.Answer,item.Cost,chargedNow=!used,r.Points};
  });
  g.MapPost("/attempts/{id:guid}/review",async(Guid id,AppDb db,HttpContext c)=>{
   var u=await c.Actor(db);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(u.Id);var a=await db.Attempts.SingleOrDefaultAsync(a=>a.Id==id)??throw new DomainError("NOT_FOUND","المحاولة غير موجودة.",404);var(r,l,d)=await PlayEndpoints.Access(a.RunId,u,db,false,c);Rules.Require(a.SubmittedAt!=null,"لم يتم تصحيح المحاولة بعد.","NOT_SUBMITTED",409);RequireAnswerReview(d,a.SectionId);
   var key="review:"+a.Id;
   var hasRequest=c.Request.Query.TryGetValue("requestId",out var requestText);
   var requestId=Guid.Empty;if(hasRequest)Rules.Require(Guid.TryParse(requestText,out requestId),"معرف فتح المراجعة غير صالح.");
   var prior=await db.LearningEvents.SingleOrDefaultAsync(e=>e.Key==key);
   if(prior!=null){
    var lease=Json.Read<ReviewDeliveryLease>(prior.Evidence);
    Rules.Require(hasRequest&&lease.RequestId==requestId&&lease.ExpiresAt>DateTime.UtcNow&&lease.LoginSession==c.User.FindFirst("session_id")?.Value,"تم عرض مراجعة هذه المحاولة سابقًا؛ المتاح الآن ملخص النتيجة فقط.","REVIEW_CONSUMED",410);
    await tx.CommitAsync();c.Response.Headers.CacheControl="no-store";return Review(a,d);
   }
   db.LearningEvents.Add(new(){StudentId=u.Id,RunId=r.Id,Key=key,Kind="ReviewConsumed",Evidence=Json.Write(new ReviewDeliveryLease(requestId,DateTime.UtcNow.AddMinutes(2),c.User.FindFirst("session_id")?.Value)),ProcessedAt=DateTime.UtcNow});await db.SaveChangesAsync();await tx.CommitAsync();c.Response.Headers.CacheControl="no-store";return Review(a,d);
  });
 }
}
public record RevealDto(bool Confirm);

public record MissingReviewItem(Guid Id,string Title);
public record MissingRequirement(Guid Id,string Title,string Kind,Guid? BlockId,string Reason,MissingReviewItem[] PendingReviewItems);

public record ReviewDeliveryLease(Guid RequestId=default,DateTime ExpiresAt=default,string? LoginSession=null);
