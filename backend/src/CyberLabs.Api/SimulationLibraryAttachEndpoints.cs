using System.Security.Cryptography;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CyberLabs.Api;
public sealed record SimulationLibraryAttachDto(bool Assessment);

/// <summary>Copies an approved package reference into an editable lab snapshot.</summary>
public static class SimulationLibraryAttachEndpoints {
 public static void Map(RouteGroupBuilder g){
  g.MapPost("/external/{id:guid}/attach/labs/{labId:guid}",async(Guid id,Guid labId,SimulationLibraryAttachDto x,HttpContext c,AppDb db,FileVault vault,LocalReferenceService refs)=>{
   var u=await c.Actor(db);SimulationService.Author(u);await using var tx=await db.Database.BeginTransactionAsync(c.RequestAborted);
   await db.Lock(u.Id);await db.Lock(labId);await db.Lock(id);await db.Lock(Guid.Parse("ef8d0036-c6f2-4231-9369-9c5a0c481adc"));
   var lab=await CatalogEndpoints.Find(db,labId);await CatalogEndpoints.Editable(u,lab,db);
   var p=await db.SimulationPackages.AsNoTracking().SingleOrDefaultAsync(p=>p.Id==id&&p.Kind=="External"&&p.Active&&(p.OwnerId==u.Id||p.Shared||u.Role=="SuperAdmin"||u.Role=="Admin"&&u.Catalog),c.RequestAborted)??throw new DomainError("NOT_FOUND","المحاكي غير متاح.",404);
   var document=Json.Read<ExternalSimulationPackage>(p.Document);ExternalSimulationPackageReader.Validate(document);
   if(p.LibraryProfile==null)return new{document,reference=(LocalReferenceLink?)null}; // legacy package
   var profile=Json.Read<SimulationLibraryProfile>(p.LibraryProfile);var errors=SimulationLibraryProfileRules.Validate(profile);Rules.Require(errors.Count==0,"بيانات المحاكي غير صالحة؛ راجع المكتبة.","SIMULATION_PROFILE_INVALID",409);
   Rules.Require(profile.Usage==(x.Assessment?"Assessment":"Training"),"نوع المحاكي لا يطابق نوع النشاط؛ اختر محاكيًا مناسبًا.","SIMULATION_USAGE_MISMATCH",409);
   document.Name=profile.Name.Trim();ExternalSimulationPackageReader.Validate(document);
   var link=profile.Reference;if(link==null){await tx.CommitAsync(c.RequestAborted);return new{document,reference=(LocalReferenceLink?)null};}
   var pdf=await db.Assets.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==link.SourcePdfAssetId&&a.SimulationPackageId==id&&a.LabId==null&&a.Purpose==ReferenceRules.Pdf&&!a.Deleted,c.RequestAborted);
   var reviewed=await db.Assets.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==link.AssetId&&a.SimulationPackageId==id&&a.LabId==null&&a.Purpose==ReferenceRules.Learning&&!a.Deleted,c.RequestAborted);
   Rules.Require(pdf!=null&&reviewed!=null,"مرجع المحاكي أو PDF غير متاح.","REFERENCE_SCOPE",409);
   var payload=await refs.Payload(reviewed!,c.RequestAborted);Rules.Require(payload.SourceSha256.Equals(pdf!.Sha256,StringComparison.OrdinalIgnoreCase),"المرجع لا يطابق PDF.","REFERENCE_SCOPE",409);
   Rules.Require(pdf.Bytes>0&&pdf.Bytes<=ReferenceRules.PdfBytes&&reviewed!.Bytes>0&&reviewed.Bytes<=ReferenceRules.PayloadBytes,"حجم المرجع غير صالح.","REFERENCE_SCOPE",409);
   var totalBytes=pdf!.Bytes+reviewed!.Bytes;var owned=await db.Assets.Where(a=>a.OwnerId==u.Id&&!a.Deleted).SumAsync(a=>(long?)a.Bytes,c.RequestAborted)??0;var total=await db.Assets.Where(a=>!a.Deleted).SumAsync(a=>(long?)a.Bytes,c.RequestAborted)??0;
   Rules.Require(owned+totalBytes<=2L*1024*1024*1024&&total+totalBytes<=40L*1024*1024*1024,"حصة التخزين لا تتسع لنسخ المرجع.","STORAGE_QUOTA",409);
   var written=new List<string>();var saved=false;
   try{
    async Task<MediaAsset> Copy(MediaAsset source){
     var sourcePath=vault.FilePath(source);Rules.Require(File.Exists(sourcePath)&&new FileInfo(sourcePath).Length==source.Bytes,"ملف المرجع غير متاح.","REFERENCE_FILE_MISSING",409);
     var bytes=await File.ReadAllBytesAsync(sourcePath,c.RequestAborted);Rules.Require(Convert.ToHexString(SHA256.HashData(bytes)).Equals(source.Sha256,StringComparison.OrdinalIgnoreCase),"بصمة المرجع غير مطابقة.","REFERENCE_CHECKSUM",409);
     var dest=new MediaAsset{OwnerId=u.Id,LabId=labId,Purpose=source.Purpose,Name=source.Name,Mime=source.Mime,Bytes=source.Bytes,Sha256=source.Sha256,ScanEngine=source.ScanEngine,ValidatedAt=source.ValidatedAt};dest.StorageKey=dest.Id+".bin";
     var path=vault.FilePath(dest);await using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,true)){written.Add(path);await f.WriteAsync(bytes,c.RequestAborted);}db.Assets.Add(dest);return dest;
    }
    var pdfCopy=await Copy(pdf);var refCopy=await Copy(reviewed);var result=new LocalReferenceLink{AssetId=refCopy.Id,SourcePdfAssetId=pdfCopy.Id,Title=link.Title,Purpose=ReferenceRules.Learning};
    db.Log(u.Id,"SimulationReferenceCopiedToLab",labId,Json.Write(new{packageId=id,reference=refCopy.Id,pdf=pdfCopy.Id,contentsNeverLogged=true}));await db.SaveChangesAsync(c.RequestAborted);await tx.CommitAsync(c.RequestAborted);saved=true;return new{document,reference=(LocalReferenceLink?)result};
   }finally{if(!saved)foreach(var path in written)if(File.Exists(path))BackupFileFence.Delete(path);}
  });
 }
}
