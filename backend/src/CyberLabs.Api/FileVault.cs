using System.Security.Cryptography;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;
// Private storage and local format validation only; no antivirus subprocess.
public sealed class FileVault(IConfiguration cfg,IWebHostEnvironment env) {
 public string Root {get;}=Path.GetFullPath(cfg["Storage:Root"]??(CloudDeployment.Enabled(cfg)?Path.Combine(DeploymentSettings.DataRoot(cfg),"storage"):Path.Combine(env.ContentRootPath,"..",".local","storage")));
 public bool IsPrivate=>!Root.StartsWith(Path.GetFullPath(env.WebRootPath??Path.Combine(env.ContentRootPath,"wwwroot")),StringComparison.OrdinalIgnoreCase);
 public string FilePath(MediaAsset a){var path=Path.GetFullPath(Path.Combine(Root,a.StorageKey));Rules.Require(path.StartsWith(Root.TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),"مسار تخزين غير صالح.");return path;}
 public async Task<(string mime,double duration,string sha,long bytes)> Inspect(string path,string purpose,string extension,CancellationToken ct,bool withinHeavy=false){
  using var heavy=withinHeavy?null:await CyberLabs.Infrastructure.ResourceBudget.Enter(ct);
  MediaContent.CheckExtension(purpose,extension);string mime;double duration=0;
  if(purpose is "Image" or "Avatar" or "Background" or "Badge"){
   var converted=path+".normalized";
   try{await MediaContent.NormalizeImage(path,converted,extension,ct);File.Move(converted,path,true);}finally{if(File.Exists(converted))CyberLabs.Infrastructure.BackupFileFence.Delete(converted);}
   mime="image/webp";
  }else if(purpose is "Video" or "WelcomeVideo"){duration=MediaContent.VideoDuration(path,extension);mime=extension==".webm"?"video/webm":"video/mp4";}
  else if(purpose=="TaskZip"){ZipTasks.ValidateArchive(path);mime="application/zip";}
  else if(purpose==ReferenceRules.Pdf){await using var pdf=File.OpenRead(path);var magic=new byte[5];Rules.Require(pdf.Length is >5&&pdf.Length<=ReferenceRules.PdfBytes&&await pdf.ReadAsync(magic,ct)==5&&System.Text.Encoding.ASCII.GetString(magic)=="%PDF-","ملف PDF غير صالح.","FILE_TYPE_UNSUPPORTED",415);mime="application/pdf";}
  else if(purpose is ReferenceRules.Learning or ReferenceRules.Grading){Rules.Require(new FileInfo(path).Length<=ReferenceRules.PayloadBytes,"ملف المرجع أكبر من الحد.");var payload=System.Text.Json.JsonSerializer.Deserialize<ReferencePayload>(await File.ReadAllTextAsync(path,ct))??throw new InvalidDataException();ReferenceRules.ValidatePayload(payload);Rules.Require(payload.Purpose==purpose,"نوع المرجع غير متسق.");mime="application/json";}
  else{await MediaContent.ValidateTemplate(path,ct);mime="text/plain";}
  await using var stream=File.OpenRead(path);return(mime,duration,Convert.ToHexString(await SHA256.HashDataAsync(stream,ct)),stream.Length);
 }
 public static object View(MediaAsset a)=>new{a.Id,a.Name,a.Purpose,a.Mime,a.Bytes,a.Sha256,a.DurationSeconds,a.CreatedAt,a.ScannedAt,a.ScanEngine,a.ValidatedAt,validationMode=a.ScanEngine=="FormatValidationOnly"?"LocalFormatOnly":"LegacyAntivirus",url="/api/assets/"+a.Id+"/content"};
 public static async Task AuthorizeWrite(User u,Guid? labId,string purpose,AppDb db){
  StudentProfilePolicy.RequirePersonalUpload(u,purpose);
  if(labId.HasValue){Rules.Require(purpose is "Image" or "Video" or "TaskTemplate" or "TaskZip" or ReferenceRules.Pdf,"نوع ملف اللاب غير مسموح.");await CatalogEndpoints.Editable(u,await CatalogEndpoints.Find(db,labId.Value),db);}
  else if(purpose==CyberLabs.Api.Studio.WelcomeVideos.Purpose){Security.Owner(u);Rules.Require(await db.Assets.CountAsync(a=>a.Purpose==CyberLabs.Api.Studio.WelcomeVideos.Purpose&&!a.Deleted)<CyberLabs.Api.Studio.WelcomeVideos.MaxUploads,"وصلت إلى الحد الأقصى لفيديوهات الترحيب. احذف فيديو غير مستخدم قبل رفع آخر.","WELCOME_QUOTA",409);}
  else if(purpose=="Avatar"){Rules.Require(u.Approval=="Approved","الحساب غير معتمد.","FORBIDDEN",403);}
  else{Security.Admin(u);Rules.Require(purpose is "Badge" or "Background","حدد لابًا لهذا الملف.");}
 }
 public static async Task<bool> CanRead(User u,MediaAsset a,AppDb db){
  if(a.Deleted)return false;
  if(ReferenceRules.IsPrivate(a.Purpose)&&u.Role=="Student")return false;
  if(a.OwnerId==u.Id)return true;
  if(a.LabId is Guid lid){var l=await db.Labs.SingleAsync(l=>l.Id==lid);
   if(u.Role is "Admin" or "SuperAdmin")return u.Role=="SuperAdmin"||u.Catalog;
   if(l.RoomId is Guid roomId&&u.Role=="Doctor")return await db.Rooms.AnyAsync(r=>r.Id==roomId&&r.DoctorId==u.Id);
   if(u.Role!="Student"||u.Approval!="Approved"||a.Purpose is "TaskTemplate" or "TaskZip")return false;
   var d=Json.Read<Definition>(l.Definition);
   var inBlocks=d.Sections().SelectMany(s=>s.Blocks).Any(b=>b.AssetId==a.Id);
   var isImage=d.ImageAssets().Contains(a.Id);
   if(!inBlocks&&!isImage)return false;
   // A lab cover is part of the public catalog card: any approved student may see it.
   if(d.CoverAssetId==a.Id&&l.Published&&!l.Archived&&a.Purpose=="Image")return true;
   // Exam / section / option images are only served to students who actually have a run.
   return await db.Runs.AnyAsync(r=>r.StudentId==u.Id&&r.LabId==lid&&(r.FinishedAt!=null||r.RoomId!=null||l.Published&&!l.Archived));
  }
  if(u.Role is "Admin" or "SuperAdmin")return a.Purpose is "Background" or "Badge";
  if(u.Approval!="Approved")return false;
  if(a.Purpose=="Background")return await db.Backgrounds.AnyAsync(b=>b.AssetId==a.Id&&(b.Active||b.Id==u.BackgroundId));
  if(a.Purpose=="Badge")return await db.Achievements.AnyAsync(d=>d.BadgeAssetId==a.Id&&(d.Active||db.Awards.Any(w=>w.StudentId==u.Id&&w.AchievementId==d.Id)));
  return false;
 }
}
