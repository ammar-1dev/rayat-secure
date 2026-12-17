using System.Text;
using System.Text.RegularExpressions;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;
public static class ContentAuthoring {
 public static string Normalize(string value)=>Regex.Replace(value.Normalize(NormalizationForm.FormKC).Trim(),@"\s+"," ").ToUpperInvariant();
 public static string AnswerHash(IConfiguration cfg,string value)=>Security.HashFlag(cfg["Security:FlagKey"]!,"practice:"+Normalize(value));
 public static async Task Prepare(Lab lab,Definition d,AppDb db,IConfiguration cfg){
  cfg=LabSecrets.For(lab,cfg);
  await LocalReferenceService.ValidateLinks(lab,d,db);
  foreach(var s in d.Sections()){
   await ZipTasks.Prepare(lab,s,db,cfg);
   var oldSection=Json.Read<Definition>(lab.Definition).Sections().FirstOrDefault(z=>z.Id==s.Id);
   if(CatalogRules.Shared(s))await EnvironmentCatalog.Prepare(s,db);
   PrepareFlags(s.Flags,oldSection?.Flags??[],cfg,s.TaskMode=="ManagedEnvironment");
   if(s.TaskMode=="ManagedEnvironment"&&!CatalogRules.Shared(s)){
    var ids=s.Managed.TemplateIds;var templates=await db.ManagedTemplates.AsNoTracking().Where(t=>ids.Contains(t.Id)&&t.Active).ToListAsync();
    Rules.Require(templates.All(t=>t.Runtime!=CatalogRules.Runtime),"اختر تمارين الأهداف المشتركة من بنك التمارين لا من قوالب النسخ المستقلة.");
    Rules.Require(templates.Count==ids.Count,"أحد قوالب البيئة غير معتمد أو لم يعد متاحًا.");
    Rules.Require(templates.All(t=>s.Flags.All(f=>Json.Read<List<string>>(t.FlagKeys).Contains(f.Key))),"كل قالب في المجموعة يجب أن يدعم مفاتيح الفلاغات المحددة للمهمة.");
   }
   if(s.NewFlag!=null){Rules.Require(s.NewFlag.Trim().Length is >=3 and <=500,"العلم من 3 إلى 500 محرف.");s.FlagHint=FlagHints.Create(s.NewFlag);s.FlagHash=Security.HashFlag(cfg["Security:FlagKey"]!,s.NewFlag);s.NewFlag=null;}
   foreach(var p in s.Practice){if(p.Type=="Rubric"){p.AnswerHashes=[];p.AcceptedAnswers=null;} }
   foreach(var p in s.Practice)if(p.AcceptedAnswers!=null){p.AcceptedAnswers=p.AcceptedAnswers.Where(a=>!string.IsNullOrWhiteSpace(a)).ToList();Rules.Require(p.AcceptedAnswers.Count<=20&&p.AcceptedAnswers.All(a=>!string.IsNullOrWhiteSpace(a)&&a.Length<=1000),"حدد 1–20 إجابة تدريب غير فارغة.");p.AnswerHashes=p.AcceptedAnswers.Select(a=>AnswerHash(cfg,a)).Distinct().ToList();p.AcceptedAnswers=null;}
   if(s.TemplateAssetId.HasValue)Rules.Require(await db.Assets.AnyAsync(a=>a.Id==s.TemplateAssetId&&a.LabId==lab.Id&&a.Purpose=="TaskTemplate"&&!a.Deleted),"قالب المهمة لا يتبع هذا اللاب أو لم يُفحص.");
   foreach(var b in s.Blocks)if(b.AssetId.HasValue){var asset=await db.Assets.SingleOrDefaultAsync(a=>a.Id==b.AssetId&&a.LabId==lab.Id&&!a.Deleted);Rules.Require(asset!=null&&asset.Purpose==b.Kind,"ملف الكتلة لا يطابق النوع أو اللاب.");b.DurationSeconds=b.Kind=="Video"?asset!.DurationSeconds:0;}
  }
  var images=d.ImageAssets().Distinct().ToList();
  if(images.Count>0){
   var found=await db.Assets.CountAsync(a=>images.Contains(a.Id)&&a.LabId==lab.Id&&a.Purpose=="Image"&&!a.Deleted);
   Rules.Require(found==images.Count,"صورة مستخدمة في اللاب أو الاختبار مفقودة أو لا تتبع هذا اللاب أو حُذفت.", "IMAGE_ASSET_MISSING",409);
  }
  Rules.Require(d.Difficulty is "Beginner" or "Intermediate" or "Advanced","مستوى اللاب غير صالح.");
  Rules.Require(d.Skills.Count<=20&&d.Skills.All(x=>x.Length<=80),"قائمة المهارات غير صالحة.");
  Rules.Require(d.Prerequisites.Count<=30,"قائمة المتطلبات غير صالحة.");
  Rules.Require(d.Objectives.Length<=4000&&d.Tools.Length<=4000&&d.Notes.Length<=4000,"نصوص الأهداف أو الأدوات أو الملاحظات طويلة.");
 }
 public static void PrepareFlags(List<TaskFlagObjective> flags,List<TaskFlagObjective> old,IConfiguration cfg,bool dynamic=false,bool contentOnly=false){
  Rules.Require(flags.Count<=20,"الحد 20 فلاغًا للمهمة.");
  foreach(var f in flags){
   if(dynamic){f.FlagHash="";f.NewFlag=null;f.FlagHint="RAYAT{"+new string('*',32)+"}";continue;}
   if(f.NewFlag!=null){Rules.Require(contentOnly?FlagStandard.IsValidContent(f.NewFlag):f.NewFlag.Trim().Length is >=3 and <=500,contentOnly?"أدخل محتوى الفلاغ فقط دون البادئة والأقواس (حتى 400 محرف).":"قيمة الفلاغ من 3 إلى 500 محرف.");f.FlagContentOnly=contentOnly;f.FlagHash=Security.HashFlag(cfg["Security:FlagKey"]!,f.NewFlag);f.FlagHint=FlagHints.Create(f.NewFlag);}
   else {var previous=old.FirstOrDefault(o=>o.Id==f.Id);f.FlagHash=previous?.FlagHash??"";f.FlagContentOnly=previous?.FlagContentOnly??false;}
   f.NewFlag=null;
  }
 }
 public static async Task EnsureAssets(Lab l,AppDb db){
  var d=Json.Read<Definition>(l.Definition);var ids=d.Sections().SelectMany(s=>s.Blocks.Where(b=>b.AssetId!=null).Select(b=>b.AssetId!.Value).Concat(s.TaskVariants.Where(v=>v.AssetId!=Guid.Empty).Select(v=>v.AssetId)).Concat(s.TemplateAssetId is Guid id?new[]{id}:[])).Concat(d.ImageAssets()).Concat(ReferenceRules.Assets(d)).Distinct().ToList();
  Rules.Require(await db.Assets.CountAsync(a=>ids.Contains(a.Id)&&a.LabId==l.Id&&!a.Deleted)==ids.Count,"ملف أو صورة مستخدمة مفقودة أو لم تعد متاحة.");
 }
 // Authoring needs selection metadata, never the shared exercise verifier or answer hashes.
 public static System.Text.Json.Nodes.JsonNode AuthorDefinition(Definition d){
  var node=System.Text.Json.Nodes.JsonNode.Parse(Json.Write(d))!;
  void Redact(System.Text.Json.Nodes.JsonNode? n){
   if(n is System.Text.Json.Nodes.JsonObject o){foreach(var key in new[]{"verifier","flagHash","newFlag"})o.Remove(key);foreach(var value in o.Select(p=>p.Value).ToArray())Redact(value);}
   else if(n is System.Text.Json.Nodes.JsonArray a)foreach(var value in a)Redact(value);
  }
  void Walk(System.Text.Json.Nodes.JsonNode? n){
   if(n is System.Text.Json.Nodes.JsonObject o){if(o["managed"] is {} managed)Redact(managed);foreach(var value in o.Select(p=>p.Value).ToArray())Walk(value);}
   else if(n is System.Text.Json.Nodes.JsonArray a)foreach(var value in a)Walk(value);
  }
  Walk(node);return node;
 }
 public static object Full(Lab l)=>new{l.Id,l.Name,l.Description,l.Kind,l.TotalPoints,l.Minutes,l.Published,l.Archived,l.FirstPublishedAt,l.Revision,l.RoomId,definition=AuthorDefinition(Json.Read<Definition>(l.Definition))};
 public static async Task CanPreview(User u,Lab l,AppDb db){if(l.RoomId is Guid rid)Security.ManageRoom(u,await db.Rooms.SingleAsync(r=>r.Id==rid));else Security.Catalog(u);}
}
