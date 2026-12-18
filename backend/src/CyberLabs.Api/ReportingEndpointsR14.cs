using System.Security.Cryptography;
using CyberLabs.Api.Auditing;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using CyberLabs.Transfer;
using Microsoft.EntityFrameworkCore;
using ImageMagick;
namespace CyberLabs.Api;

public sealed record FlagPrefixInput(string? Prefix);
public sealed record ReportBrandingInput(bool Enabled, byte[]? LogoPng, bool RemoveLogo = false, string? Institution = null);
public static class ReportingEndpointsR14 {
 public static void Map(WebApplication app){
  var routes=app.MapGroup("/api/reporting").RequireAuthorization().RequireRateLimiting("reporting-read").AddEndpointFilter(async(context,next)=>{var c=context.HttpContext;ReportingR14.Staff(await c.Actor(c.RequestServices.GetRequiredService<AppDb>()));c.Response.Headers.CacheControl="no-store, private";c.Response.Headers.Pragma="no-cache";c.Response.Headers["X-Content-Type-Options"]="nosniff";return await next(context);});
  routes.MapGet("/branding",async(AppDb db)=>{var item=await db.ReportBranding.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==1);return new{enabled=item?.Enabled??false,logoPng=item?.LogoPng??[],institution=item?.Institution??""};});
  routes.MapPut("/branding",async(ReportBrandingInput input,HttpContext c,AppDb db)=>{
   Security.SameOrigin(c);var actor=await c.Actor(db);Rules.Require(ReportingR14.IsAdmin(actor),"إعداد شعار التقارير للإدارة فقط.","FORBIDDEN",403);
   var item=await db.ReportBranding.SingleOrDefaultAsync(x=>x.Id==1);if(item==null){item=new ReportBranding();db.ReportBranding.Add(item);}
   if(input.Institution!=null){Rules.Require(input.Institution.Trim().Length<=160&&!input.Institution.Any(char.IsControl),"اسم الجهة حتى 160 محرفًا دون محارف تحكم.","REPORT_INSTITUTION_INVALID",422);item.Institution=input.Institution.Trim();}
   Rules.Require(!input.RemoveLogo||(!input.Enabled&&input.LogoPng==null),"تعذر حذف الشعار وتفعيله أو استبداله في الطلب نفسه.","REPORT_LOGO_INVALID",422);
   if(input.RemoveLogo){item.LogoPng=[];item.Enabled=false;}
   if(input.LogoPng!=null){var bytes=input.LogoPng;Rules.Require(bytes.Length is >0 and <=1048576,"اختر صورة PNG أو JPEG بحجم لا يتجاوز 1 ميغابايت.","REPORT_LOGO_INVALID",422);
    bool png=bytes.Length>=8&&bytes.AsSpan(0,8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10});bool jpg=bytes.Length>=3&&bytes[0]==255&&bytes[1]==216&&bytes[2]==255;Rules.Require(png||jpg,"الصيغ المدعومة للشعار PNG وJPEG فقط.","REPORT_LOGO_INVALID",422);
    try{MediaContent.Initialize();using var image=new MagickImage();image.Read(bytes,new MagickReadSettings{FrameIndex=0,FrameCount=1});Rules.Require(image.Width>0&&image.Height>0&&image.Width<=6000&&image.Height<=6000&&(long)image.Width*image.Height<=16000000,"أبعاد الشعار كبيرة جدًا.","REPORT_LOGO_INVALID",422);image.AutoOrient();if(image.Width>600||image.Height>600)image.Resize(new MagickGeometry(600,600){IgnoreAspectRatio=false});image.Strip();item.LogoPng=image.ToByteArray(MagickFormat.Png);Rules.Require(item.LogoPng.Length<=1048576,"تعذر تصغير الشعار إلى الحجم المسموح.","REPORT_LOGO_INVALID",422);}
    catch(MagickException){throw new DomainError("REPORT_LOGO_INVALID","تعذر قراءة الصورة؛ اختر ملف PNG أو JPEG صالحًا.",422);}
   }
   Rules.Require(!input.Enabled||item.LogoPng.Length>0,"ارفع الشعار قبل تفعيله.","REPORT_LOGO_INVALID",422);item.Enabled=input.Enabled;db.Log(actor.Id,"ReportBrandingChanged","platform");await db.SaveChangesAsync();return new{enabled=item.Enabled,logoPng=item.LogoPng,institution=item.Institution};
  }).RequireRateLimiting("reporting-create");
  routes.MapGet("/flag-prefix",async(AppDb db)=>new{prefix=(await db.ReportBranding.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==1))?.FlagPrefix??FlagStandard.DefaultPrefix});
  routes.MapPut("/flag-prefix",async(FlagPrefixInput input,HttpContext c,AppDb db)=>{
   Security.SameOrigin(c);var actor=await c.Actor(db);Rules.Require(ReportingR14.IsAdmin(actor),"الإعداد للإدارة فقط.","FORBIDDEN",403);
   var raw=input.Prefix?.Trim()??"";Rules.Require(raw.Length==0||FlagStandard.IsValidPrefix(raw),"البادئة من 1 إلى 32 حرفًا إنجليزيًا أو رقمًا أو شرطة سفلية.","FLAG_PREFIX_INVALID",422);
   var item=await db.ReportBranding.SingleOrDefaultAsync(x=>x.Id==1);if(item==null){item=new ReportBranding();db.ReportBranding.Add(item);}
   item.FlagPrefix=FlagStandard.PrefixOrDefault(raw);db.Log(actor.Id,"FlagPrefixChanged","platform");await db.SaveChangesAsync();return new{prefix=item.FlagPrefix};
  }).RequireRateLimiting("reporting-create");
  routes.MapGet("/catalog",async(HttpContext c,AppDb db)=>{var actor=await c.Actor(db);return new{version="RayatSecure-Reporting-1",datasets=ReportingR14.Datasets.Select(d=>d with{Columns=d.Columns.Where(col=>!col.AdminOnly||ReportingR14.IsAdmin(actor)).ToList()}),limits=new{rows=ReportingR14.MaxRows,students=ReportingR14.MaxStudents,questions=ReportingR14.MaxQuestions,fileMiB=ReportingR14.MaxFileBytes/1048576,hours=ReportingR14.Lifetime.TotalHours,perUser=ReportJobsR14.MaxPerUser},scope=actor.Role=="Doctor"?"نتائج وأوراق غرفك فقط. استعراض المجموعات وبيانات الطلاب وفق صلاحية الاستعراض الحالية، وليس إذنًا لإدارة مجموعات الآخرين.":"الغرف المصرح بها ونتائج التعلم العام، مع فصل نطاق التقرير صراحة.",generalAllowed=ReportingR14.IsAdmin(actor)};});
  routes.MapGet("/options/{kind}",Options);
  routes.MapGet("/jobs",async(ReportJobsR14 store,HttpContext c,AppDb db)=>new{items=store.List(await c.Actor(db))});
  routes.MapPost("/jobs",async(ReportRequestR14 input,HttpContext c,AppDb db,ReportJobsR14 store)=>{
   Security.SameOrigin(c);var actor=await c.Actor(db);await ReportDataR14.Access(input,actor,db,c.RequestAborted);var job=store.Create(actor,input);AuditLog.Emit(AuditActions.ReportQueued,new{jobId=job.Id,input.Dataset,input.Format,input.Layout,columnCount=input.Columns.Count,roomCount=input.RoomIds.Count,groupCount=input.GroupIds.Count,studentCount=input.StudentIds.Count,privateFiltersNeverLogged=true},target:job.Id.ToString(),context:c,outcome:AuditOutcomes.Info);return Results.Accepted("/api/reporting/jobs/"+job.Id,job.View());
  }).RequireRateLimiting("reporting-create");
  routes.MapGet("/jobs/{id:guid}",async(Guid id,HttpContext c,AppDb db,ReportJobsR14 store)=>{var actor=await c.Actor(db);var job=store.Get(id,actor.Id);using var use=store.Use(job);await Authorize(job,actor,db,c.RequestAborted);return Results.Ok(job.View());});
  routes.MapGet("/jobs/{id:guid}/preview",async(Guid id,HttpContext c,AppDb db,ReportJobsR14 store,int? page,int? student,int? attempt,int? questionPage)=>{
   var actor=await c.Actor(db);var job=store.Get(id,actor.Id);using var use=store.Use(job);await Authorize(job,actor,db,c.RequestAborted);ReportSnapshotR14 s;lock(job.Sync)s=job.Snapshot??throw new DomainError("REPORT_NOT_READY","المعاينة قيد التجهيز.",409);
   var p=Positive(page,1,1000);var st=Positive(student,1,ReportingR14.MaxStudents);var at=Positive(attempt,1,ReportingR14.MaxRows);var qp=Positive(questionPage,1,1000);object? archive=null,detail=null;
   if(s.Students.Count>0&&s.Dataset!="student-detail"){Rules.Require(st<=s.Students.Count,"صفحة الطالب خارج النطاق.");var person=s.Students[st-1];Rules.Require(at<=person.Attempts.Count,"المحاولة خارج النطاق.");var a=person.Attempts[at-1];var questions=a.Questions.Skip((qp-1)*10).Take(10).Select((q,i)=>new{number=(qp-1)*10+i+1,q.Text,q.Type,q.Weight,q.EarnedWeight,q.Correct,q.Answered,q.VerdictSource,hasImage=q.ImageAssetId.HasValue,options=q.Options.Select((o,n)=>new{number=n+1,o.Text,o.Selected,o.Correct,hasImage=o.ImageAssetId.HasValue})}).ToList();
    archive=new{student=st,students=s.Students.Count,identity=person.Identity,studentChoices=s.Students.Select((p,i)=>new{index=i+1,label=p.Identity.GetValueOrDefault("fullName")??p.Identity.GetValueOrDefault("universityId")??p.Identity.GetValueOrDefault("username")??"طالب "+(i+1)}),attempt=at,attempts=person.Attempts.Select((v,i)=>new{index=i+1,label=v.Lab+" / "+v.Section+" / "+v.Room+" / #"+v.Number}),a.Lab,a.Room,a.Section,a.Number,a.SubmittedAt,a.ExpiresAt,a.Passed,a.Percentage,a.AwardedPoints,a.RunPoints,a.LabPoints,rawEarned=a.Questions.Sum(q=>q.EarnedWeight),rawPossible=a.Questions.Sum(q=>q.Weight),questionPage=qp,questionPages=(int)Math.Ceiling(a.Questions.Count/10.0),questionCount=a.Questions.Count,questions,notes=a.Notes};
   }
   if(s.Dataset=="student-detail"&&s.Students.Count>0){Rules.Require(st<=s.Students.Count,"صفحة الطالب خارج النطاق.");var person=s.Students[st-1];detail=new{student=st,students=s.Students.Count,identity=person.Identity,studentChoices=s.Students.Select((v,i)=>new{index=i+1,label=v.Identity.GetValueOrDefault("fullName")??v.Identity.GetValueOrDefault("universityId")??v.Identity.GetValueOrDefault("username")??"طالب "+(i+1)}),labs=person.Labs};}
   return Results.Ok(new{s.Title,s.Institution,s.Dataset,s.SnapshotAt,s.Filters,s.Columns,s.RoomContexts,total=s.Rows.Count,page=p,pageSize=30,rows=s.Rows.Skip((p-1)*30).Take(30).ToList(),s.Notes,archive,detail,previewNote="معاينة نصية. الصور تُضمّن في الملف النهائي بعد التحقق من أصولها؛ وجود صورة مفقودة يمنع نشر ورقة ناقصة."});
  });
  routes.MapPost("/jobs/{id:guid}/export",async(Guid id,HttpContext c,AppDb db,ReportJobsR14 store)=>{Security.SameOrigin(c);var actor=await c.Actor(db);var job=store.Get(id,actor.Id);using var use=store.Use(job);await Authorize(job,actor,db,c.RequestAborted);store.Export(job);return Results.Accepted("/api/reporting/jobs/"+id,job.View());}).RequireRateLimiting("reporting-create");
  routes.MapDelete("/jobs/{id:guid}",async(Guid id,HttpContext c,AppDb db,ReportJobsR14 store)=>{Security.SameOrigin(c);var actor=await c.Actor(db);var job=store.Get(id,actor.Id);store.Delete(job);AuditLog.Emit(AuditActions.ReportCancelled,new{jobId=id,derivedCacheOnly=true,downloadedArchivesAndOriginalsUntouched=true},target:id.ToString(),context:c,outcome:AuditOutcomes.Success);return Results.NoContent();});
  routes.MapGet("/jobs/{id:guid}/download",async(Guid id,HttpContext c,AppDb db,ReportJobsR14 store)=>{
   var actor=await c.Actor(db);var job=store.Get(id,actor.Id);var use=store.Use(job);FileStream? stream=null;
   try{await Authorize(job,actor,db,c.RequestAborted);ReportArtifactR14 artifact;lock(job.Sync){Rules.Require(job.State=="Ready"&&job.Artifact!=null,"الملف لم يجهز بعد أو تعذر تجهيزه.","REPORT_NOT_READY",409);artifact=job.Artifact!;}
    SafePackage.NoLinkedParents(Path.GetDirectoryName(artifact.File)!);Rules.Require((File.GetAttributes(artifact.File)&FileAttributes.ReparsePoint)==0,"ملف مشتق غير صالح؛ أعد التجهيز.","REPORT_INTEGRITY",409);stream=new FileStream(artifact.File,FileMode.Open,FileAccess.Read,FileShare.Read,65536,true);Rules.Require(stream.Length==job.Bytes&&Convert.ToHexString(await SHA256.HashDataAsync(stream,c.RequestAborted)).Equals(job.Sha256,StringComparison.OrdinalIgnoreCase),"بصمة التقرير لا تطابق الملف المجهز. أعد الإنشاء؛ لا نرسل ملفًا مختلفًا.","REPORT_INTEGRITY",409);stream.Position=0;c.Response.Headers["X-Report-SHA256"]=job.Sha256;var filename="RayatSecure-"+job.Request.Dataset+"-"+job.CreatedAt.ToString("yyyyMMdd-HHmmss")+"-"+job.Id.ToString("N")[..8]+"."+artifact.Extension;
    AuditLog.Emit(AuditActions.ReportDownloaded,new{jobId=id,bytes=job.Bytes,sha256=job.Sha256,privatePayloadNeverLogged=true},target:id.ToString(),context:c,outcome:AuditOutcomes.Success);return (IResult)new ReportDownloadR14(Results.File(stream,artifact.Mime,filename,enableRangeProcessing:false),use);
   }catch{if(stream!=null)await stream.DisposeAsync();use.Dispose();throw;}
  });
 }
 static int Positive(int? value,int fallback,int max){var n=value??fallback;Rules.Require(n>=1&&n<=max,"رقم الصفحة أو الطالب أو المحاولة خارج النطاق.");return n;}
 public static Task Authorize(ReportJobR14 job,User actor,AppDb db,CancellationToken ct){ReportSnapshotR14? s;lock(job.Sync)s=job.Snapshot;return ReportDataR14.Reauthorize(job.Request,actor,db,s?.ScopeRooms??[],s?.RequiresAdmin??job.Request.Columns.Contains("email"),ct);}
 sealed class ReportDownloadR14(IResult result,IDisposable use):IResult {public async Task ExecuteAsync(HttpContext context){try{await result.ExecuteAsync(context);}finally{use.Dispose();}}}
 sealed record Choice(Guid Id,string Label,string Detail);
 static async Task<IResult> Options(string kind,HttpContext c,AppDb db,int? page,string? search,string? ids,bool? archived,string? roomIds){
  var actor=await c.Actor(db);ReportingR14.Staff(actor);var p=Positive(page,1,100000);var term=(search??"").Trim();Rules.Require(term.Length<=100&&!term.Any(char.IsControl),"البحث حتى100محرفًا.");var selected=ParseIds(ids,250);var rooms=ParseIds(roomIds,50);if(rooms.Count>0)await ReportDataR14.Access(new ReportRequestR14{Dataset="room-members",Columns=["username"],RoomIds=rooms},actor,db,c.RequestAborted);var ct=c.RequestAborted;
  if(kind=="rooms"){
   var q=ReportDataR14.Rooms(actor,db);if(selected.Count>0)q=q.Where(r=>selected.Contains(r.Id));if(term!="")q=q.Where(r=>r.Name.Contains(term));var total=await q.CountAsync(ct);var rows=await(from room in q join owner in db.Users.AsNoTracking() on room.DoctorId equals owner.Id orderby room.Name,room.Id select new{room.Id,room.Name,Owner=owner.FullName,room.Status,room.ExpiresAt}).Skip((p-1)*30).Take(30).ToListAsync(ct);return Results.Ok(new{total,items=rows.Select(r=>new Choice(r.Id,r.Name,r.Owner+" • "+ReportingR14.Status(r.Status=="Active"&&r.ExpiresAt<=DateTime.UtcNow?"Expired":r.Status)))});
  }
  if(kind=="groups"){
   var q=db.StudentGroups.AsNoTracking().Where(g=>archived==true||g.DeletedAt==null);if(selected.Count>0)q=q.Where(g=>selected.Contains(g.Id));if(term!="")q=q.Where(g=>g.Name.Contains(term));var total=await q.CountAsync(ct);var rows=await(from g in q join owner in db.Users.AsNoTracking() on g.OwnerId equals owner.Id orderby g.Name,g.Id select new{g.Id,g.Name,Owner=owner.FullName,g.DeletedAt,Members=db.StudentGroupMembers.Count(m=>m.GroupId==g.Id)}).Skip((p-1)*30).Take(30).ToListAsync(ct);return Results.Ok(new{total,items=rows.Select(g=>new Choice(g.Id,g.Name,g.Owner+" • "+g.Members+" طالب"+(g.DeletedAt!=null?" • مؤرشفة":"")))});
  }
  if(kind=="students"){
   var q=db.Users.AsNoTracking().Where(u=>u.Role=="Student");if(selected.Count>0)q=q.Where(u=>selected.Contains(u.Id));if(rooms.Count>0)q=q.Where(u=>db.Members.Any(m=>m.StudentId==u.Id&&rooms.Contains(m.RoomId)));if(term!="")q=q.Where(u=>u.FullName.Contains(term)||u.Username.Contains(term)||(u.UniversityId!=null&&u.UniversityId.Contains(term)));var total=await q.CountAsync(ct);var items=await q.OrderBy(u=>u.FullName).ThenBy(u=>u.Id).Skip((p-1)*30).Take(30).Select(u=>new Choice(u.Id,u.FullName,(u.UniversityId??"—")+" • "+u.Username+(u.Active?"":" • غير نشط"))).ToListAsync(ct);return Results.Ok(new{total,items});
  }
  if(kind=="labs"){
   var q=db.Labs.AsNoTracking().Where(l=>actor.Role!="Doctor"||db.RoomLabs.Any(rl=>rl.LabId==l.Id&&db.Rooms.Any(r=>r.Id==rl.RoomId&&r.DoctorId==actor.Id)));if(selected.Count>0)q=q.Where(l=>selected.Contains(l.Id));if(rooms.Count>0)q=q.Where(l=>db.RoomLabs.Any(rl=>rl.LabId==l.Id&&rooms.Contains(rl.RoomId)));if(term!="")q=q.Where(l=>l.Name.Contains(term));var total=await q.CountAsync(ct);var items=await q.OrderBy(l=>l.Name).ThenBy(l=>l.Id).Skip((p-1)*30).Take(30).Select(l=>new Choice(l.Id,l.Name,l.Kind+(l.Archived?" • مؤرشف":"")+(l.RoomId!=null?" • خاص بغرفة":" • عام"))).ToListAsync(ct);return Results.Ok(new{total,items});
  }
  throw new DomainError("REPORT_OPTIONS","اختيار غير معتمد.");
 }
 static List<Guid> ParseIds(string? text,int max){if(string.IsNullOrEmpty(text))return [];var tokens=text.Split(',');Rules.Require(tokens.Length<=max&&tokens.All(v=>Guid.TryParse(v,out var id)&&id!=Guid.Empty),"قائمة معرفات غير صالحة.");var ids=tokens.Select(Guid.Parse).ToList();Rules.Require(ids.Distinct().Count()==ids.Count,"قائمة معرفات مكررة.");return ids;}
}
