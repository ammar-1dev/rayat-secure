using System.Security.Cryptography;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CyberLabs.Api;
/// <summary>Unencrypted author-only transfer including the reviewed reference, if present.</summary>
public static class SimulationLibraryPortableEndpoints {
 public static void Map(RouteGroupBuilder g){
  g.MapGet("/external/{id:guid}/portable",async(Guid id,HttpContext c,AppDb db,FileVault vault,LocalReferenceService refs)=>{
   var u=await c.Actor(db);SimulationService.Author(u);using var pin=BackupFileFence.Begin();
   var p=await db.SimulationPackages.AsNoTracking().SingleOrDefaultAsync(p=>p.Id==id&&p.Kind=="External"&&(p.OwnerId==u.Id||p.Shared||u.Role=="SuperAdmin"||u.Role=="Admin"&&u.Catalog),c.RequestAborted)??throw new DomainError("NOT_FOUND","المحاكي غير متاح.",404);
   var doc=ExternalSimulationPackageReader.Read(p.Document);var profile=p.LibraryProfile==null?new SimulationLibraryProfile{Name=p.Name}:Json.Read<SimulationLibraryProfile>(p.LibraryProfile);
   Rules.Require(SimulationLibraryProfileRules.Validate(profile).Count==0,"بيانات المحاكي غير صالحة.","SIMULATION_PROFILE_INVALID",409);
   byte[]? pdfBytes=null,refBytes=null;string? pdfName=null,refTitle=null;
   if(profile.Reference is {} link){
    var pdf=await db.Assets.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==link.SourcePdfAssetId&&a.SimulationPackageId==id&&a.LabId==null&&a.Purpose==ReferenceRules.Pdf&&!a.Deleted,c.RequestAborted);
    var reviewed=await db.Assets.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==link.AssetId&&a.SimulationPackageId==id&&a.LabId==null&&a.Purpose==ReferenceRules.Learning&&!a.Deleted,c.RequestAborted);
    Rules.Require(pdf!=null&&reviewed!=null,"مرجع المحاكي غير متاح.","REFERENCE_SCOPE",409);await refs.Payload(reviewed!,c.RequestAborted);
    async Task<byte[]> Verified(MediaAsset a,long max){var path=vault.FilePath(a);Rules.Require(a.Bytes>0&&a.Bytes<=max&&File.Exists(path)&&new FileInfo(path).Length==a.Bytes,"ملف المرجع غير متاح.","REFERENCE_FILE_MISSING",409);var bytes=await File.ReadAllBytesAsync(path,c.RequestAborted);Rules.Require(Convert.ToHexString(SHA256.HashData(bytes)).Equals(a.Sha256,StringComparison.OrdinalIgnoreCase),"بصمة الملف غير مطابقة.","REFERENCE_CHECKSUM",409);return bytes;}
    pdfBytes=await Verified(pdf!,ReferenceRules.PdfBytes);refBytes=await Verified(reviewed!,ReferenceRules.PayloadBytes);pdfName=pdf!.Name;refTitle=link.Title;
   }
   var portable=new ExternalSimulationPortableContent(doc,new(){Name=profile.Name,Description=profile.Description,Usage=profile.Usage,PdfName=pdfName,ReferenceTitle=refTitle},pdfBytes,refBytes);
   byte[] bytes;try{bytes=ExternalSimulationPortableBundle.Write(portable);}catch(FormatException){throw new DomainError("SIMULATION_PACKAGE_INVALID","تعذر تجهيز الحزمة؛ تحقق من المرجع.",409);}
   db.Log(u.Id,"ExternalSimulationBundleExported",id,"Unencrypted package contains private grading rules and optional reviewed reference");await db.SaveChangesAsync(c.RequestAborted);
   return Results.File(bytes,"application/zip","external-simulation.rayatsimbundle");
  }).RequireRateLimiting("backup-sensitive");
  g.MapPost("/external/portable",async(HttpContext c,AppDb db,FileVault vault)=>{
   var u=await c.Actor(db);SimulationService.Author(u);Rules.Require(vault.IsPrivate,"مخزن المراجع يجب أن يكون خاصًا.","STORAGE_CONFIGURATION",503);
   Rules.Require(c.Request.ContentLength is >0 and <=ExternalSimulationPortableBundle.MaxArchiveBytes,"حجم الحزمة خارج الحد.","FILE_TOO_LARGE",413);
   byte[] bytes;using(var ms=new MemoryStream((int)c.Request.ContentLength!.Value)){var buffer=new byte[81920];int n;while((n=await c.Request.Body.ReadAsync(buffer,c.RequestAborted))>0){Rules.Require(ms.Length+n<=ExternalSimulationPortableBundle.MaxArchiveBytes,"حجم الحزمة خارج الحد.","FILE_TOO_LARGE",413);await ms.WriteAsync(buffer.AsMemory(0,n),c.RequestAborted);}Rules.Require(ms.Length==c.Request.ContentLength,"لم يكتمل رفع الحزمة.");bytes=ms.ToArray();}
   ExternalSimulationPortableContent bundle;try{bundle=ExternalSimulationPortableBundle.Read(bytes);}catch(FormatException){throw new DomainError("SIMULATION_PACKAGE_INVALID","الحزمة غير صالحة أو مفقودة المحتوى. لم تُثبت أي إضافة.");}
   // The archive is editable and unauthenticated. Keep imported reference text
   // as a preview only; the author must review and approve it again locally.
   var preview=bundle.Reviewed==null?null:Json.Read<ReferencePayload>(System.Text.Encoding.UTF8.GetString(bundle.Reviewed));
   await using var tx=await db.Database.BeginTransactionAsync(c.RequestAborted);await db.Lock(u.Id);await db.Lock(Guid.Parse("ef8d0036-c6f2-4231-9369-9c5a0c481adc"));
   Rules.Require(await db.SimulationPackages.CountAsync(p=>p.OwnerId==u.Id,c.RequestAborted)<500,"حد مكتبة المؤلف500 إضافة.");
   var pdfSize=bundle.Pdf?.LongLength??0;var owned=await db.Assets.Where(a=>a.OwnerId==u.Id&&!a.Deleted).SumAsync(a=>(long?)a.Bytes,c.RequestAborted)??0;var total=await db.Assets.Where(a=>!a.Deleted).SumAsync(a=>(long?)a.Bytes,c.RequestAborted)??0;
   Rules.Require(owned+pdfSize<=2L*1024*1024*1024&&total+pdfSize<=40L*1024*1024*1024,"حصة تخزين المراجع ممتلئة.","STORAGE_QUOTA",409);
   var profile=new SimulationLibraryProfile{Name=bundle.Profile.Name.Trim(),Description=bundle.Profile.Description.Trim(),Usage=bundle.Profile.Usage};
   var p=new SimulationPackage{OwnerId=u.Id,Kind="External",Engine="External",Name=profile.Name,Version=bundle.Document.Version,Document=Json.Write(bundle.Document),LibraryProfile=Json.Write(profile),Active=false};
   MediaAsset? pdf=null;string? path=null;bool saved=false;
   try{
    db.SimulationPackages.Add(p);await db.SaveChangesAsync(c.RequestAborted);
    if(bundle.Pdf!=null){
     pdf=new MediaAsset{OwnerId=u.Id,SimulationPackageId=p.Id,Purpose=ReferenceRules.Pdf,Name=bundle.Profile.PdfName!,Mime="application/pdf",Bytes=bundle.Pdf.Length,Sha256=Convert.ToHexString(SHA256.HashData(bundle.Pdf)),ScanEngine="FormatValidationOnly",ValidatedAt=DateTime.UtcNow};pdf.StorageKey=pdf.Id+".bin";Directory.CreateDirectory(vault.Root);path=vault.FilePath(pdf);
     await using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,true))await f.WriteAsync(bundle.Pdf,c.RequestAborted);db.Assets.Add(pdf);
    }
    db.Log(u.Id,"ExternalSimulationBundleImported",p.Id,"Validated unencrypted bundle; PDF text awaits author review");await db.SaveChangesAsync(c.RequestAborted);await tx.CommitAsync(c.RequestAborted);saved=true;
    return new{items=new[]{SimulationEndpoints.LibraryView(p,u)},stagedReference=pdf==null?null:new{title=bundle.Profile.ReferenceTitle,pdf=FileVault.View(pdf),pages=preview!.Pages}};
   }finally{if(!saved&&path!=null&&File.Exists(path))BackupFileFence.Delete(path);}
  }).RequireRateLimiting("backup-sensitive");
 }
}
