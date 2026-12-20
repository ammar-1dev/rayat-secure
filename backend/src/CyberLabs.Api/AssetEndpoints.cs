using CyberLabs.Api.Studio;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;
public record ProfileDto(string FullName,Guid? AvatarAssetId,Guid? BackgroundId,string? Username=null,string? Email=null,string? UniversityId=null,int? AcademicYear=null,string? StudyProgram=null);
[System.Text.Json.Serialization.JsonUnmappedMemberHandling(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public record ProfileBackgroundDto(Guid? BackgroundId);
public record BackgroundDto(string Name,Guid AssetId,bool Active,int Order);
public static class AssetEndpoints {
 static async Task AuthorizeUpload(User u,Guid? labId,Guid? packageId,string purpose,AppDb db){
  if(packageId is not Guid id){await FileVault.AuthorizeWrite(u,labId,purpose,db);return;}
  Rules.Require(labId==null&&purpose==ReferenceRules.Pdf,"نوع الملف أو نطاقه غير صالح.");
  var p=await db.SimulationPackages.AsNoTracking().SingleOrDefaultAsync(p=>p.Id==id&&p.Kind=="External")??throw new DomainError("NOT_FOUND","المحاكي غير موجود.",404);
  SimulationService.Manage(u,p);
 }
 public static void Map(WebApplication app){
 app.MapGet("/api/assets/formats",()=>new{imageExtensions=MediaContent.ImageExtensions,videoExtensions=MediaContent.VideoExtensions,imageMaxBytes=MediaContent.ImageLimit,videoMaxBytes=MediaContent.VideoLimit,taskZipMaxBytes=ZipTasks.MaxBytes,templateMaxBytes=MediaContent.TemplateLimit,validationMode="LocalFormatOnly",imageOutput="image/webp",firstFrameOnly=true}).RequireAuthorization();
 var g=app.MapGroup("/api/assets").RequireAuthorization();
 g.MapPost("/upload",async(HttpContext c,AppDb db,FileVault vault,string purpose,string name,Guid? labId,Guid? simulationPackageId)=>{
  Security.SameOrigin(c);var u=await c.Actor(db);await AuthorizeUpload(u,labId,simulationPackageId,purpose,db);
  var max=MediaContent.Limit(purpose);
  Rules.Require(c.Request.ContentLength is >0&&c.Request.ContentLength<=max,"حجم الملف غير مقبول: فيديو 256MB، صورة 20MB، قالب 1MB، مهمة ZIP حتى 256MB.","FILE_TOO_LARGE",413);
  name=name.Split('/','\\').Last();Rules.Require(name.Length is >0 and <=160&&!name.Any(char.IsControl),"اسم ملف غير صالح.");var ext=Path.GetExtension(name).ToLowerInvariant();MediaContent.CheckExtension(purpose,ext);
  var web=Path.GetFullPath(app.Environment.WebRootPath??Path.Combine(app.Environment.ContentRootPath,"wwwroot"));Rules.Require(!vault.Root.StartsWith(web,StringComparison.OrdinalIgnoreCase),"مخزن الملفات يجب أن يكون خارج wwwroot.","STORAGE_CONFIGURATION",503);
  Directory.CreateDirectory(vault.Root);var quarantine=Path.Combine(vault.Root,"quarantine");Directory.CreateDirectory(quarantine);var temp=Path.Combine(quarantine,Guid.NewGuid()+".upload");string? final=null;
  try{
   long count=0;await using(var stream=File.Create(temp)){var buffer=new byte[81920];int n;while((n=await c.Request.Body.ReadAsync(buffer,c.RequestAborted))>0){count+=n;Rules.Require(count<=max,"الملف أكبر من الحد.","FILE_TOO_LARGE",413);await stream.WriteAsync(buffer.AsMemory(0,n),c.RequestAborted);}}
   Rules.Require(count==c.Request.ContentLength,"لم يكتمل الرفع.");var check=await vault.Inspect(temp,purpose,ext,c.RequestAborted);
   await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(u.Id);if(labId.HasValue)await db.Lock(labId.Value);if(simulationPackageId.HasValue)await db.Lock(simulationPackageId.Value);await db.Lock(Guid.Parse("ef8d0036-c6f2-4231-9369-9c5a0c481adc"));await AuthorizeUpload(u,labId,simulationPackageId,purpose,db);
   var owned=await db.Assets.Where(a=>a.OwnerId==u.Id&&!a.Deleted).SumAsync(a=>(long?)a.Bytes)??0;Rules.Require(owned+check.bytes<=2L*1024*1024*1024,"تجاوزت حصة الملفات للحساب (2GB).","STORAGE_QUOTA",409);
   var total=await db.Assets.Where(a=>!a.Deleted).SumAsync(a=>(long?)a.Bytes)??0;Rules.Require(total+check.bytes<=40L*1024*1024*1024,"حصة مخزن الملفات ممتلئة (40GB).","STORAGE_QUOTA",409);
   var a=new MediaAsset{OwnerId=u.Id,LabId=labId,SimulationPackageId=simulationPackageId,Purpose=purpose,Name=check.mime=="image/webp"?Path.ChangeExtension(name,".webp"):name,Bytes=check.bytes,Mime=check.mime,DurationSeconds=check.duration,Sha256=check.sha,ScanEngine="FormatValidationOnly",ScannedAt=null,ValidatedAt=DateTime.UtcNow};a.StorageKey=a.Id+".bin";final=vault.FilePath(a);File.Move(temp,final);db.Assets.Add(a);db.Log(u.Id,"FileAccepted",a.Id,purpose);await db.SaveChangesAsync();await tx.CommitAsync();final=null;return Results.Ok(FileVault.View(a));
  }finally{if(File.Exists(temp))CyberLabs.Infrastructure.BackupFileFence.Delete(temp);if(final!=null&&File.Exists(final))CyberLabs.Infrastructure.BackupFileFence.Delete(final);}
 }).RequireRateLimiting("upload");
 g.MapGet("",async(HttpContext c,AppDb db,Guid? labId,string? purpose,int? page)=>{
  var u=await c.Actor(db);var q=db.Assets.AsNoTracking().Where(a=>!a.Deleted);
  if(labId.HasValue){var l=await CatalogEndpoints.Find(db,labId.Value);if(l.RoomId is Guid rid)Security.ManageRoom(u,await db.Rooms.SingleAsync(r=>r.Id==rid));else Security.Catalog(u);q=q.Where(a=>a.LabId==labId);}
  else{q=q.Where(a=>a.OwnerId==u.Id&&a.LabId==null);}if(purpose!=null)q=q.Where(a=>a.Purpose==purpose);
  var total=await q.CountAsync();var rows=await q.OrderByDescending(a=>a.CreatedAt).ThenBy(a=>a.Id).Skip((Math.Clamp(page??1,1,100000)-1)*30).Take(30).ToListAsync();return new{total,items=rows.Select(FileVault.View)};
 });
 g.MapGet("/{id:guid}/content",async(Guid id,HttpContext c,AppDb db,FileVault vault)=>{var u=await c.Actor(db);var a=await db.Assets.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==id)??throw new DomainError("NOT_FOUND","الملف غير موجود.",404);Rules.Require(a.Purpose==WelcomeVideos.Purpose?!a.Deleted&&u.Role=="SuperAdmin":await FileVault.CanRead(u,a,db),"لا يسمح بقراءة الملف.","FORBIDDEN",403);var path=vault.FilePath(a);Rules.Require(File.Exists(path),"ملف التخزين غير موجود؛ راجع الاستعادة.","FILE_MISSING",404);return Results.File(path,a.Mime,fileDownloadName:a.Purpose is "TaskTemplate" or "TaskZip"||ReferenceRules.IsPrivate(a.Purpose)?a.Name:null,enableRangeProcessing:true);});
 g.MapDelete("/{id:guid}",async(Guid id,HttpContext c,AppDb db,FileVault vault,StudioStore store)=>{var u=await c.Actor(db);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(u.Id);await db.Lock(id);var a=await db.Assets.SingleOrDefaultAsync(a=>a.Id==id&&a.OwnerId==u.Id&&!a.Deleted)??throw new DomainError("NOT_FOUND","الملف غير موجود.",404);if(a.SimulationPackageId is Guid packageId){await db.Lock(packageId);var package=await db.SimulationPackages.SingleOrDefaultAsync(p=>p.Id==packageId)??throw new DomainError("REFERENCE_SCOPE","المحاكي المرتبط بالملف غير موجود.",409);SimulationService.Manage(u,package);Rules.Require(SimulationLibraryAssetPolicy.CanDelete(package.LibraryProfile,a.Id),"أزل المرجع من بيانات المحاكي واحفظها قبل حذف الملف.","FILE_IN_USE",409);}if(a.Purpose==WelcomeVideos.Purpose){Security.Owner(u);await db.Lock(WelcomeVideos.SelectionLock);Rules.Require(!WelcomeVideos.IsActive(a.Id,await WelcomeVideos.Load(store)),"اختر فيديو ترحيب آخر واحفظه قبل حذف الفيديو النشط.","WELCOME_VIDEO_IN_USE",409);}if(a.LabId.HasValue){await db.Lock(a.LabId.Value);var lab=await CatalogEndpoints.Find(db,a.LabId.Value);await CatalogEndpoints.Editable(u,lab,db);var d=Json.Read<Definition>(lab.Definition);Rules.Require(!ReferenceRules.Assets(d).Contains(id),"أزل ارتباط المرجع ونموذج السؤال قبل حذفه.","FILE_IN_USE",409);Rules.Require(!d.Sections().Any(s=>s.TemplateAssetId==id||s.TaskVariants.Any(v=>v.AssetId==id)||s.Blocks.Any(b=>b.AssetId==id))||d.ImageAssets().Contains(id),"أزل ارتباط الملف بالمحتوى أو الصور أولًا.","FILE_IN_USE",409);}Rules.Require(!await db.Users.AnyAsync(u=>u.AvatarAssetId==id)&&!await db.Backgrounds.AnyAsync(b=>b.AssetId==id)&&!await db.Achievements.AnyAsync(d=>d.BadgeAssetId==id)&&!await db.TaskAssignments.AnyAsync(t=>t.TemplateAssetId==id),"ملف مستخدم؛ لا يمكن حذفه.","FILE_IN_USE",409);a.Deleted=true;db.Log(u.Id,"FileDeleted",id);await db.SaveChangesAsync();await tx.CommitAsync();var path=vault.FilePath(a);if(File.Exists(path))CyberLabs.Infrastructure.BackupFileFence.Delete(path);return Results.Ok();});
 app.MapPatch("/api/profile",async(ProfileDto x,HttpContext c,AppDb db)=>{
  var u=await c.Actor(db);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(u.Id);await db.Entry(u).ReloadAsync();
  StudentProfilePolicy.RequireSelfProfile(u,x);
  if(x.BackgroundId.HasValue)await db.Lock(x.BackgroundId.Value);
  Rules.Require(!string.IsNullOrWhiteSpace(x.FullName)&&x.FullName.Trim().Length is >=3 and <=160,"الاسم من 3 إلى 160 محرفًا.");
  if(x.AvatarAssetId.HasValue&&x.AvatarAssetId!=u.AvatarAssetId)Rules.Require(await db.Assets.AnyAsync(a=>a.Id==x.AvatarAssetId&&a.OwnerId==u.Id&&a.Purpose=="Avatar"&&!a.Deleted),"الصورة غير صالحة.");
  await RequireAvailableBackground(x.BackgroundId,db);
  // Do not rewrite an approved student's identity, even when an older client sends unchanged fields.
  if(!StudentProfilePolicy.Locked(u))u.FullName=x.FullName.Trim();
  u.AvatarAssetId=x.AvatarAssetId;u.BackgroundId=x.BackgroundId;db.Log(u.Id,"ProfileUpdated",u.Id);await db.SaveChangesAsync();await tx.CommitAsync();return Security.Profile(u);
 }).RequireAuthorization().RequireRateLimiting("play");
 app.MapPatch("/api/profile/background",async(ProfileBackgroundDto x,HttpContext c,AppDb db)=>{
  var u=await c.Actor(db);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(u.Id);await db.Entry(u).ReloadAsync();if(u.Role=="Student")Security.Student(u);
  if(x.BackgroundId.HasValue)await db.Lock(x.BackgroundId.Value);
  await RequireAvailableBackground(x.BackgroundId,db);u.BackgroundId=x.BackgroundId;
  db.Log(u.Id,"ProfileUpdated",u.Id,Json.Write(new{backgroundOnly=true,platformApprovedOnly=true}));await db.SaveChangesAsync();await tx.CommitAsync();return Security.Profile(u);
 }).RequireAuthorization().RequireRateLimiting("play");
 app.MapGet("/api/backgrounds",async(HttpContext c,AppDb db)=>{var u=await c.Actor(db);return await db.Backgrounds.AsNoTracking().Where(b=>b.Active||u.Role=="SuperAdmin"||u.Role=="Admin").OrderBy(b=>b.Order).Select(b=>new{b.Id,b.Name,b.AssetId,b.Active,b.Order,url="/api/assets/"+b.AssetId+"/content"}).ToListAsync();}).RequireAuthorization();
 app.MapPost("/api/manage/backgrounds",async(BackgroundDto x,HttpContext c,AppDb db)=>{var u=await c.Actor(db);Security.Admin(u);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(x.AssetId);await Validate(x,db);var b=new ProfileBackground{Name=x.Name.Trim(),AssetId=x.AssetId,Active=x.Active,Order=x.Order};db.Backgrounds.Add(b);db.Log(u.Id,"BackgroundCreated",b.Id);await db.SaveChangesAsync();await tx.CommitAsync();return b;}).RequireAuthorization();
 app.MapPut("/api/manage/backgrounds/{id:guid}",async(Guid id,BackgroundDto x,HttpContext c,AppDb db)=>{var u=await c.Actor(db);Security.Admin(u);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(id);await db.Lock(x.AssetId);await Validate(x,db);var b=await db.Backgrounds.SingleOrDefaultAsync(b=>b.Id==id)??throw new DomainError("NOT_FOUND","خلفية غير موجودة.",404);b.Name=x.Name.Trim();b.AssetId=x.AssetId;b.Active=x.Active;b.Order=x.Order;db.Log(u.Id,"BackgroundUpdated",id);await db.SaveChangesAsync();await tx.CommitAsync();return b;}).RequireAuthorization();
 app.MapDelete("/api/manage/backgrounds/{id:guid}",async(Guid id,HttpContext c,AppDb db)=>{
  var actor=await c.Actor(db);Security.Admin(actor);
  await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(id);
  var background=await db.Backgrounds.SingleOrDefaultAsync(b=>b.Id==id)??throw new DomainError("NOT_FOUND","الخلفية غير موجودة.",404);
  var detached=await db.Users.Where(u=>u.BackgroundId==id).ExecuteUpdateAsync(p=>p.SetProperty(u=>u.BackgroundId,(Guid?)null));
  db.Backgrounds.Remove(background);db.Log(actor.Id,"BackgroundDeleted",id,Json.Write(new{detachedUsers=detached,assetPreserved=true}));
  await db.SaveChangesAsync();await tx.CommitAsync();return Results.Ok(new{detachedUsers=detached,assetPreserved=true});
 }).RequireAuthorization().RequireRateLimiting("play");
 }
 static async Task RequireAvailableBackground(Guid? id,AppDb db){
  if(!id.HasValue)return;
  Rules.Require(await db.Backgrounds.AnyAsync(b=>b.Id==id&&b.Active&&db.Assets.Any(a=>a.Id==b.AssetId&&a.Purpose=="Background"&&!a.Deleted)),"هذه الخلفية غير موجودة أو غير معتمدة حاليًا؛ اختر من قائمة المنصة.","BACKGROUND_UNAVAILABLE",409);
 }
 static async Task Validate(BackgroundDto x,AppDb db){Rules.Require(x.Name.Trim().Length is >=2 and <=100&&await db.Assets.AnyAsync(a=>a.Id==x.AssetId&&a.Purpose=="Background"&&!a.Deleted),"اسم أو صورة خلفية غير صالحة.");}
}
