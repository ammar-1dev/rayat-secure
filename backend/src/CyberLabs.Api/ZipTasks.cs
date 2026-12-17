using System.IO.Compression;
using System.Buffers.Binary;
using System.Security.Cryptography;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;
// ZIPs remain opaque downloadable artifacts: never extract or execute student challenge contents.
public static class ZipTasks {
 public const long MaxBytes=256L*1024*1024,MaxExpandedBytes=2L*1024*1024*1024;
 public static void ValidateArchive(string path){
  try{
   using var stream=File.OpenRead(path);Rules.Require(stream.Length>=22,"ملف ZIP غير صالح.");
   var tail=new byte[(int)Math.Min(stream.Length,65557)];stream.Position=stream.Length-tail.Length;stream.ReadExactly(tail);
   var end=-1;for(var i=tail.Length-22;i>=0;i--)if(BinaryPrimitives.ReadUInt32LittleEndian(tail.AsSpan(i,4))==0x06054b50&&i+22+BinaryPrimitives.ReadUInt16LittleEndian(tail.AsSpan(i+20,2))==tail.Length){end=i;break;}
   Rules.Require(end>=0,"ملف ZIP غير مكتمل أو غير صالح.");
   var count=BinaryPrimitives.ReadUInt16LittleEndian(tail.AsSpan(end+10,2));
   Rules.Require(count is >0 and <=10000&&BinaryPrimitives.ReadUInt16LittleEndian(tail.AsSpan(end+4,2))==0&&BinaryPrimitives.ReadUInt16LittleEndian(tail.AsSpan(end+6,2))==0,"استخدم ZIP عاديًا غير متعدد الأجزاء، يحتوي 1–10000 عنصر.");
   stream.Position=0;using var zip=new ZipArchive(stream,ZipArchiveMode.Read);Rules.Require(zip.Entries.Count==count,"دليل ZIP غير متسق.");long expanded=0;
   foreach(var entry in zip.Entries){
    var n=entry.FullName.Replace('\\','/');Rules.Require(n.Length>0&&n.Length<=1024&&!n.StartsWith('/')&&!n.Contains(':')&&!n.Any(char.IsControl)&&!n.Split('/').Contains(".."),"ZIP يحتوي مسارًا غير آمن.");
    Rules.Require(((entry.ExternalAttributes>>16)&0xF000)!=0xA000,"الروابط الرمزية داخل ZIP غير مسموحة.");
    Rules.Require(entry.Length<=MaxExpandedBytes-expanded,"الحجم المعلن بعد فك الضغط يتجاوز 2GB.");expanded+=entry.Length;
   }
  }catch(InvalidDataException){throw new DomainError("INVALID_ZIP","تعذر قراءة بنية ZIP؛ ارفع أرشيفًا صالحًا.",400);}
 }
 public static async Task Prepare(Lab lab,Section section,AppDb db,IConfiguration cfg){
  Rules.Require(section.TaskVariants!=null&&section.TaskVariants.Count<=50,"الحد 50 ملف ZIP للمهمة.");
  var old=Json.Read<Definition>(lab.Definition).Sections().FirstOrDefault(s=>s.Id==section.Id)?.TaskVariants??[];
  foreach(var v in section.TaskVariants!){
   Rules.Require(v.Id!=Guid.Empty,"معرف ملف المهمة غير صالح.");
   ContentAuthoring.PrepareFlags(v.Flags,old.FirstOrDefault(o=>o.Id==v.Id&&(section.TaskMode=="LinkPool"?o.Url==v.Url:o.AssetId==v.AssetId))?.Flags??[],cfg,contentOnly:true);
   if(section.TaskMode=="LinkPool"){
    v.Url=v.Url.Trim();Rules.Require(v.Name.Length<=160&&(v.Url.Length==0||LinkSafety.Valid(v.Url)),"اسم الرابط أو عنوانه غير صالح.");v.AssetId=Guid.Empty;v.Bytes=0;v.Sha256="";v.ExpectedSha256=null;
    if(v.NewFlag!=null){Rules.Require(FlagStandard.IsValidContent(v.NewFlag),"أدخل محتوى الفلاغ فقط دون البادئة أو الأقواس، حتى 400 محرف.");v.FlagContentOnly=true;v.FlagHint=FlagHints.Create(v.NewFlag);v.FlagHash=Security.HashFlag(cfg["Security:FlagKey"]!,v.NewFlag);}else {var previous=old.FirstOrDefault(o=>o.Id==v.Id&&o.Url==v.Url);v.FlagHash=previous?.FlagHash??"";v.FlagContentOnly=previous?.FlagContentOnly??false;}
    v.NewFlag=null;continue;
   }
   v.Url="";
   if(v.AssetId==Guid.Empty){v.Name="";v.Sha256="";v.Bytes=0;v.FlagHash="";v.NewFlag=null;v.ExpectedSha256=null;continue;}
   var asset=await db.Assets.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==v.AssetId&&a.LabId==lab.Id&&a.Purpose=="TaskZip"&&!a.Deleted);
   Rules.Require(asset!=null,"ملف ZIP لا يتبع هذا اللاب أو غير متاح.");
   if(!string.IsNullOrWhiteSpace(v.ExpectedSha256))Rules.Require(string.Equals(v.ExpectedSha256.Trim(),asset!.Sha256,StringComparison.OrdinalIgnoreCase),"SHA-256 الذي أدخلته لا يطابق الملف المرفوع.");
   v.Name=asset!.Name;v.Sha256=asset.Sha256;v.Bytes=asset.Bytes;v.ExpectedSha256=null;
   if(v.NewFlag!=null){Rules.Require(FlagStandard.IsValidContent(v.NewFlag),"أدخل محتوى الفلاغ فقط دون البادئة أو الأقواس، حتى 400 محرف.");v.FlagContentOnly=true;v.FlagHint=FlagHints.Create(v.NewFlag);v.FlagHash=Security.HashFlag(cfg["Security:FlagKey"]!,v.NewFlag);}
   else {var previous=old.FirstOrDefault(o=>o.Id==v.Id&&o.AssetId==v.AssetId);v.FlagHash=previous?.FlagHash??"";v.FlagContentOnly=previous?.FlagContentOnly??false;}
   v.NewFlag=null;
  }
 }
 // Caller holds the per-student transaction lock; the database also enforces (RunId,SectionId) uniqueness.
 public static async Task<TaskAssignment> Assign(Guid run,Section section,AppDb db,FileVault vault,IConfiguration cfg){
  Rules.Require(section.TaskVariants.Count>0,"لم يضف المؤلف ملفات لهذه المهمة.");
  var v=section.TaskVariants[RandomNumberGenerator.GetInt32(section.TaskVariants.Count)];
  var prefix=(v.FlagContentOnly||v.Flags.Any(f=>f.FlagContentOnly))?FlagStandard.PrefixOrDefault((await db.ReportBranding.AsNoTracking().SingleOrDefaultAsync(z=>z.Id==1))?.FlagPrefix):null;
  if(section.TaskMode=="LinkPool"){Rules.Require(LinkSafety.Valid(v.Url)&&(v.FlagHash.Length==64||v.Flags.Count>0),"الرابط أو فلاغه غير صالح.");var a=new TaskAssignment{FlagPrefix=prefix,FlagContentOnly=v.FlagContentOnly,FlagsJson=Json.Write(v.Flags),RunId=run,SectionId=section.Id,FlagHash=v.FlagHash,TargetUrl=v.Url,FileName=v.Name.Length>0?v.Name:"موقع المهمة"};db.TaskAssignments.Add(a);await db.SaveChangesAsync();return a;}
  var asset=await db.Assets.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==v.AssetId&&a.Purpose=="TaskZip"&&!a.Deleted);
  Rules.Require(asset!=null&&(v.FlagHash.Length==64||v.Flags.Count>0),"ملف المهمة أو فلاغه غير متاح.");
  Rules.Require(File.Exists(vault.FilePath(asset!)),"ملف التخزين غير موجود؛ راجع الاستعادة.","FILE_MISSING",404);
  var assignment=new TaskAssignment{FlagPrefix=prefix,FlagContentOnly=v.FlagContentOnly,FlagsJson=Json.Write(v.Flags),RunId=run,SectionId=section.Id,TemplateAssetId=asset!.Id,FlagHash=v.FlagHash,Artifact="",Sha256=asset.Sha256,FileName=asset.Name};
  db.TaskAssignments.Add(assignment);await db.SaveChangesAsync();return assignment;
 }
}
