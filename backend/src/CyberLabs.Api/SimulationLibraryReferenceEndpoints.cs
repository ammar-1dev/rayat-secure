using System.Security.Cryptography;
using System.Text.Json;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CyberLabs.Api;

/// <summary>Private reference preparation for a library package, not a student endpoint.</summary>
public static class SimulationLibraryReferenceEndpoints {
 static async Task<(User user,SimulationPackage package)> Author(Guid id,HttpContext c,AppDb db,bool write){
  var u=await c.Actor(db);SimulationService.Author(u);
  var p=await db.SimulationPackages.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id&&x.Kind=="External")??throw new DomainError("NOT_FOUND","المحاكي غير موجود.",404);
  if(write)SimulationService.Manage(u,p);
  else Rules.Require(p.OwnerId==u.Id||p.Shared||u.Role=="SuperAdmin"||u.Role=="Admin"&&u.Catalog,"المحاكي غير متاح.","NOT_FOUND",404);
  return(u,p);
 }
 public static void Map(RouteGroupBuilder g){
  g.MapGet("/external/{id:guid}/reference/pdfs",async(Guid id,HttpContext c,AppDb db)=>{
   await Author(id,c,db,true);var rows=await db.Assets.AsNoTracking().Where(a=>a.SimulationPackageId==id&&a.Purpose==ReferenceRules.Pdf&&!a.Deleted).OrderByDescending(a=>a.CreatedAt).Take(50).ToListAsync();return new{items=rows.Select(FileVault.View)};
  });
  g.MapPost("/external/{id:guid}/reference/extract",async(Guid id,ReferenceExtractDto x,HttpContext c,AppDb db,ReferenceWorker worker)=>{
   var(u,_)=await Author(id,c,db,true);var a=await db.Assets.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==x.AssetId&&a.SimulationPackageId==id&&a.Purpose==ReferenceRules.Pdf&&!a.Deleted)??throw new DomainError("NOT_FOUND","PDF لا يتبع هذا المحاكي.",404);return worker.Enqueue(id,u.Id,a).View();
  });
  g.MapGet("/external/{id:guid}/reference/extract/{job:guid}",async(Guid id,Guid job,HttpContext c,AppDb db,ReferenceWorker worker)=>{
   var(u,_)=await Author(id,c,db,true);var j=worker.Find(job,id,u.Id);ReferencePayload? payload=null;
   if(j.Status=="Ready"){Rules.Require(File.Exists(j.Output)&&new FileInfo(j.Output).Length<=ReferenceRules.PayloadBytes,"انتهت معاينة التجهيز؛ أعد التجهيز.","REFERENCE_PREVIEW_EXPIRED",409);payload=JsonSerializer.Deserialize<ReferencePayload>(await File.ReadAllTextAsync(j.Output,c.RequestAborted));}
   return new{job=j.View(),pages=payload?.Pages};
  });
  g.MapPost("/external/{id:guid}/reference/documents",async(Guid id,ReferenceCreateDto x,HttpContext c,AppDb db,FileVault vault)=>{
   var(u,_)=await Author(id,c,db,true);Rules.Require(vault.IsPrivate,"مخزن المراجع يجب أن يكون خاصًا.","STORAGE_CONFIGURATION",503);
   Rules.Require(x.ConfirmReviewed&&x.ConfirmLearningSafe&&x.Purpose==ReferenceRules.Learning,"راجع النص وأكد خلو المرجع من الحلول الخاصة قبل اعتماده.");
   Rules.Require(x.Title is not null&&x.Title.Trim().Length is >=1 and <=150&&!x.Title.Any(char.IsControl)&&x.SourcePdfAssetId.HasValue,"العنوان وملف PDF مطلوبان.");
   var pdf=await db.Assets.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==x.SourcePdfAssetId&&a.SimulationPackageId==id&&a.Purpose==ReferenceRules.Pdf&&!a.Deleted,c.RequestAborted)??throw new DomainError("REFERENCE_SCOPE","PDF لا يتبع هذا المحاكي.",409);
   var payload=new ReferencePayload{Purpose=ReferenceRules.Learning,SourceName=pdf.Name,SourceSha256=pdf.Sha256,Pages=x.Pages};ReferenceRules.ValidatePayload(payload);
   var bytes=JsonSerializer.SerializeToUtf8Bytes(payload);Rules.Require(bytes.LongLength<=ReferenceRules.PayloadBytes,"نص المرجع أكبر من الحد.","FILE_TOO_LARGE",413);
   await using var tx=await db.Database.BeginTransactionAsync(c.RequestAborted);await db.Lock(u.Id);await db.Lock(id);await db.Lock(Guid.Parse("ef8d0036-c6f2-4231-9369-9c5a0c481adc"));await Author(id,c,db,true);
   Rules.Require(await db.Assets.AnyAsync(a=>a.Id==pdf.Id&&a.SimulationPackageId==id&&!a.Deleted,c.RequestAborted),"ملف PDF لم يعد متاحًا.","REFERENCE_SCOPE",409);
   var owned=await db.Assets.Where(a=>a.OwnerId==u.Id&&!a.Deleted).SumAsync(a=>(long?)a.Bytes,c.RequestAborted)??0;var total=await db.Assets.Where(a=>!a.Deleted).SumAsync(a=>(long?)a.Bytes,c.RequestAborted)??0;
   Rules.Require(owned+bytes.Length<=2L*1024*1024*1024&&total+bytes.Length<=40L*1024*1024*1024,"حصة تخزين المراجع ممتلئة.","STORAGE_QUOTA",409);
   var asset=new MediaAsset{OwnerId=u.Id,SimulationPackageId=id,Purpose=ReferenceRules.Learning,Name=x.Title!.Trim()+".json",Mime="application/json",Bytes=bytes.Length,Sha256=Convert.ToHexString(SHA256.HashData(bytes)),ValidatedAt=DateTime.UtcNow,ScanEngine="FormatValidationOnly"};asset.StorageKey=asset.Id+".bin";Directory.CreateDirectory(vault.Root);var path=vault.FilePath(asset);bool saved=false;
   try{await using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,true))await output.WriteAsync(bytes,c.RequestAborted);db.Assets.Add(asset);db.Log(u.Id,"SimulationReferenceApproved",asset.Id,Json.Write(new{packageId=id,sourcePdf=pdf.Id,asset.Sha256,reviewConfirmed=true,contentsNeverLogged=true}));await db.SaveChangesAsync(c.RequestAborted);await tx.CommitAsync(c.RequestAborted);saved=true;return new LocalReferenceLink{AssetId=asset.Id,SourcePdfAssetId=pdf.Id,Title=x.Title.Trim(),Purpose=ReferenceRules.Learning};}
   finally{if(!saved&&File.Exists(path))BackupFileFence.Delete(path);}
  });
 }
}
