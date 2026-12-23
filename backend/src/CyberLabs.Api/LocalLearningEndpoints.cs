using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;
public sealed record ReferenceExtractDto(Guid AssetId);
public sealed record ReferenceCreateDto(string Title,string Purpose,Guid? SourcePdfAssetId,List<ReferencePage> Pages,bool ConfirmReviewed,bool ConfirmLearningSafe);
public sealed record AssistantAskDto(string Question);
public sealed record RubricTryDto(ShortAnswerRubric Rubric,string Answer);
public static class LocalLearningEndpoints {
 static async Task<(User,Lab)> Author(Guid id,HttpContext c,AppDb db,bool write){var u=await c.Actor(db);var l=await CatalogEndpoints.Find(db,id);if(write)await CatalogEndpoints.Editable(u,l,db);else await ContentAuthoring.CanPreview(u,l,db);return(u,l);}
 public static void Map(WebApplication app){
  var g=app.MapGroup("/api/manage/labs/{id:guid}/local-learning").RequireAuthorization().RequireRateLimiting("play");
  g.MapGet("/pdfs",async(Guid id,HttpContext c,AppDb db)=>{await Author(id,c,db,false);var rows=await db.Assets.AsNoTracking().Where(a=>a.LabId==id&&a.Purpose==ReferenceRules.Pdf&&!a.Deleted).OrderByDescending(a=>a.CreatedAt).Take(50).ToListAsync();return new{items=rows.Select(FileVault.View)};});
  g.MapGet("/documents",async(Guid id,HttpContext c,AppDb db)=>{
   await Author(id,c,db,false);
   var rows=await db.Assets.AsNoTracking()
    .Where(a=>a.LabId==id&&a.Purpose==ReferenceRules.Learning&&!a.Deleted)
    .OrderByDescending(a=>a.CreatedAt).Take(50).ToListAsync(c.RequestAborted);
   return new{items=rows.Select(a=>new{assetId=a.Id,title=a.Name.EndsWith(".json",StringComparison.OrdinalIgnoreCase)?a.Name[..^5]:a.Name,name=a.Name,bytes=a.Bytes,createdAt=a.CreatedAt})};
  });
  g.MapPost("/extract",async(Guid id,ReferenceExtractDto x,HttpContext c,AppDb db,ReferenceWorker worker)=>{
   var(u,_)=await Author(id,c,db,true);var a=await db.Assets.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==x.AssetId&&a.LabId==id&&a.Purpose==ReferenceRules.Pdf&&!a.Deleted)??throw new DomainError("NOT_FOUND","PDF لا يتبع هذا اللاب.",404);return worker.Enqueue(id,u.Id,a).View();
  });
  g.MapGet("/extract/{job:guid}",async(Guid id,Guid job,HttpContext c,AppDb db,ReferenceWorker worker)=>{
   var(u,_)=await Author(id,c,db,false);var j=worker.Find(job,id,u.Id);ReferencePayload? payload=null;if(j.Status=="Ready"){Rules.Require(File.Exists(j.Output)&&new FileInfo(j.Output).Length<=ReferenceRules.PayloadBytes,"انتهت معاينة التجهيز؛ أعد التجهيز.","REFERENCE_PREVIEW_EXPIRED",409);payload=JsonSerializer.Deserialize<ReferencePayload>(await File.ReadAllTextAsync(j.Output,c.RequestAborted));}return new{job=j.View(),pages=payload?.Pages};
  });
  g.MapPost("/documents",async(Guid id,ReferenceCreateDto x,HttpContext c,AppDb db,FileVault vault)=>{
   var(u,_)=await Author(id,c,db,true);Rules.Require(vault.IsPrivate,"مخزن المراجع يجب أن يكون خارج wwwroot.","STORAGE_CONFIGURATION",503);
   Rules.Require(x.ConfirmReviewed&&(x.Purpose!=ReferenceRules.Learning||x.ConfirmLearningSafe),"راجع النص وأكد أن المرجع التعليمي لا يحتوي حلولًا خاصة أو توضيحات مدفوعة قبل اعتماده.");
   Rules.Require(x.Title.Trim().Length is >=1 and <=150&&x.Purpose is ReferenceRules.Learning or ReferenceRules.Grading,"عنوان المرجع أو نوعه غير صالح.");
   MediaAsset? pdf=null;if(x.SourcePdfAssetId is Guid pdfId)pdf=await db.Assets.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==pdfId&&a.LabId==id&&a.Purpose==ReferenceRules.Pdf&&!a.Deleted,c.RequestAborted)??throw new DomainError("REFERENCE_SCOPE","ملف PDF لا يتبع هذا اللاب.",409);
   var payload=new ReferencePayload{Purpose=x.Purpose,SourceName=pdf?.Name??"نص مُدخل من المؤلف",SourceSha256=pdf?.Sha256??"",Pages=x.Pages};ReferenceRules.ValidatePayload(payload);
   var bytes=JsonSerializer.SerializeToUtf8Bytes(payload);Rules.Require(bytes.LongLength<=ReferenceRules.PayloadBytes,"نص المرجع أكبر من الحد.","FILE_TOO_LARGE",413);
   await using var tx=await db.Database.BeginTransactionAsync(c.RequestAborted);await db.Lock(u.Id);await db.Lock(id);await db.Lock(Guid.Parse("ef8d0036-c6f2-4231-9369-9c5a0c481adc"));await Author(id,c,db,true);
   var owned=await db.Assets.Where(a=>a.OwnerId==u.Id&&!a.Deleted).SumAsync(a=>(long?)a.Bytes,c.RequestAborted)??0;var total=await db.Assets.Where(a=>!a.Deleted).SumAsync(a=>(long?)a.Bytes,c.RequestAborted)??0;
   Rules.Require(owned+bytes.Length<=2L*1024*1024*1024&&total+bytes.Length<=40L*1024*1024*1024,"حصة تخزين المراجع ممتلئة.","STORAGE_QUOTA",409);
   var asset=new MediaAsset{OwnerId=u.Id,LabId=id,Purpose=x.Purpose,Name=x.Title.Trim()+".json",Mime="application/json",Bytes=bytes.Length,Sha256=Convert.ToHexString(SHA256.HashData(bytes)),ValidatedAt=DateTime.UtcNow,ScanEngine="FormatValidationOnly"};asset.StorageKey=asset.Id+".bin";Directory.CreateDirectory(vault.Root);var path=vault.FilePath(asset);bool saved=false;
   try{await using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,true))await output.WriteAsync(bytes,c.RequestAborted);db.Assets.Add(asset);db.Log(u.Id,"LocalReferenceApproved",asset.Id,Json.Write(new{labId=id,purpose=x.Purpose,pages=x.Pages.Count,sourcePdf=x.SourcePdfAssetId,asset.Sha256,reviewConfirmed=true,contentsNeverLogged=true}));await db.SaveChangesAsync(c.RequestAborted);await tx.CommitAsync(c.RequestAborted);saved=true;return new LocalReferenceLink{AssetId=asset.Id,SourcePdfAssetId=pdf?.Id,Title=x.Title.Trim(),Purpose=x.Purpose};}
   finally{if(!saved&&File.Exists(path))BackupFileFence.Delete(path);}
  });
  g.MapGet("/documents/{asset:guid}",async(Guid id,Guid asset,HttpContext c,AppDb db,LocalReferenceService refs)=>{
   await Author(id,c,db,false);var a=await db.Assets.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==asset&&a.LabId==id&&(a.Purpose==ReferenceRules.Learning||a.Purpose==ReferenceRules.Grading)&&!a.Deleted,c.RequestAborted)??throw new DomainError("NOT_FOUND","مرجع غير موجود.",404);return await refs.Payload(a,c.RequestAborted);
  });
  g.MapPost("/try-rubric",async(Guid id,RubricTryDto x,HttpContext c,AppDb db,LocalAssistantGate gate)=>{
   var(u,_)=await Author(id,c,db,false);using var deadline=CancellationTokenSource.CreateLinkedTokenSource(c.RequestAborted);deadline.CancelAfter(TimeSpan.FromSeconds(8));try{using var lease=await gate.Enter(u.Id,deadline.Token);var errors=RubricGrader.Validate(x.Rubric).ToList();Rules.Require(errors.Count==0,string.Join("\n",errors));return RubricGrader.Grade(x.Rubric,x.Answer);}catch(OperationCanceledException)when(!c.RequestAborted.IsCancellationRequested){throw new DomainError("ASSISTANT_TIMEOUT","انتهت مهلة المعاينة؛ أعد المحاولة بعد قليل.",503);}
  });
  g.MapPost("/try-search",async(Guid id,AssistantAskDto x,HttpContext c,AppDb db,LocalReferenceService refs,LocalAssistantGate gate)=>{
   var(u,l)=await Author(id,c,db,false);using var deadline=CancellationTokenSource.CreateLinkedTokenSource(c.RequestAborted);deadline.CancelAfter(TimeSpan.FromSeconds(8));try{using var lease=await gate.Enter(u.Id,deadline.Token);return await Search(id,Json.Read<Definition>(l.Definition),null,x.Question,db,refs,deadline.Token);}catch(OperationCanceledException)when(!c.RequestAborted.IsCancellationRequested){throw new DomainError("ASSISTANT_TIMEOUT","انتهت مهلة البحث؛ أعد المحاولة بعد قليل.",503);}
  });
  app.MapPost("/api/play/runs/{id:guid}/sections/{sid:guid}/assistant",async(Guid id,Guid sid,AssistantAskDto x,HttpContext c,AppDb db,LocalReferenceService refs,LocalAssistantGate gate,IConfiguration cfg)=>{
   using var deadline=CancellationTokenSource.CreateLinkedTokenSource(c.RequestAborted);deadline.CancelAfter(TimeSpan.FromSeconds(8));var ct=deadline.Token;
   try{
    var u=await c.Actor(db);Security.Student(u);using var lease=await gate.Enter(u.Id,ct);
    Rules.Require(cfg.GetValue("LocalAssistant:Enabled",true),"المساعد المحلي معطّل من إدارة التثبيت.","ASSISTANT_DISABLED",409);
    var r=await db.Runs.AsNoTracking().SingleOrDefaultAsync(r=>r.Id==id&&r.StudentId==u.Id,ct)??throw new DomainError("NOT_FOUND","التشغيل غير موجود.",404);
    Rules.Require(r.FinishedAt==null,"انتهى التشغيل؛ المساعد غير متاح.","RUN_FINISHED",409);
    var lab=await db.Labs.AsNoTracking().SingleAsync(l=>l.Id==r.LabId,ct);Rules.Require(lab.Published&&!lab.Archived&&lab.Kind!="Exam","اللاب غير متاح للمساعد.","LAB_UNAVAILABLE",409);
    if(r.RoomId is Guid rid){var room=await db.Rooms.AsNoTracking().SingleAsync(x=>x.Id==rid,ct);Security.RoomOpen(room);Rules.Require(await db.Members.AnyAsync(m=>m.RoomId==rid&&m.StudentId==u.Id&&m.JoinedAt!=null,ct)&&await db.RoomLabs.AnyAsync(l=>l.RoomId==rid&&l.LabId==lab.Id,ct),"لا تملك صلاحية هذا اللاب في الغرفة.","FORBIDDEN",403);}
    var d=Json.Read<Definition>(lab.Definition);var section=d.Sections().SingleOrDefault(s=>s.Id==sid);Rules.Require(section!=null&&section.Type is not("SectionTest" or "Practical"),"المساعد غير متاح أثناء التقييم.","ASSISTANT_ASSESSMENT_BLOCKED",403);
    Rules.Require(!await db.Attempts.AnyAsync(a=>a.SubmittedAt==null&&a.ExpiresAt>DateTime.UtcNow&&db.Runs.Any(run=>run.Id==a.RunId&&run.StudentId==u.Id),ct),"المساعد غير متاح أثناء محاولة اختبار جارية.","ASSISTANT_ASSESSMENT_BLOCKED",403);
    Rules.Require(d.Assistant?.Enabled==true,"لم يفعّل المؤلف التشات لهذا اللاب.","ASSISTANT_DISABLED",409);
    var result=await Search(lab.Id,d,sid,x.Question,db,refs,ct);return result;
   }catch(OperationCanceledException)when(!c.RequestAborted.IsCancellationRequested){throw new DomainError("ASSISTANT_TIMEOUT","تعذر إكمال البحث ضمن المهلة؛ حاول مجددًا بعد قليل.",503);}
  }).RequireAuthorization().RequireRateLimiting("play").AddEndpointFilter<PolicyFilter>();
 }
 static async Task<LocalSearchAnswer> Search(Guid lab,Definition d,Guid? section,string question,AppDb db,LocalReferenceService refs,CancellationToken ct){
  Rules.Require(question.Trim().Length is >=2 and <=500,"اكتب سؤالًا من2–500 محرف.");
  var a=d.Assistant??new();var links=a.References.Where(r=>r.Purpose==ReferenceRules.Learning&&(!section.HasValue||r.SectionIds.Count==0||r.SectionIds.Contains(section.Value))).Take(ReferenceRules.MaxReferences).ToList();
  var ids=links.Select(l=>l.AssetId).ToList();var assets=await db.Assets.AsNoTracking().Where(x=>ids.Contains(x.Id)&&x.LabId==lab&&x.Purpose==ReferenceRules.Learning&&!x.Deleted).ToListAsync(ct);
  Rules.Require(assets.Count==links.Count,"مرجع تعليمي غير متاح؛ تواصل مع المؤلف.","REFERENCE_FILE_MISSING",409);
  var source=new List<SearchPassage>();foreach(var link in links){ct.ThrowIfCancellationRequested();source.AddRange(await refs.Read(assets.Single(x=>x.Id==link.AssetId),link.Title,ct));}
  var faqs=a.Faqs.Where(f=>!section.HasValue||f.SectionIds.Count==0||f.SectionIds.Contains(section.Value));
  return LocalSearch.Ask(source,faqs,a.Synonyms,question,ct);
 }
}
