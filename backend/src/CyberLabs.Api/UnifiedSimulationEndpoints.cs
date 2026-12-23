using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace CyberLabs.Api;

public record UnifiedValidateDto(string Payload,string? ExpectedKind=null);
public record UnifiedImportDto(string Payload,string? ExpectedKind=null,SimAppearance? Appearance=null,string? Mode=null,SimEmbeddedReference? AssistantReference=null,bool RemoveAssistantReference=false);
public record UnifiedExportDto(SimEnvironment? Environment,SimApp? App,SimAppearance? Appearance=null,List<SimVariable>? Variables=null,List<SimVariant>? Variants=null,List<string>? RenameIdentifiers=null,List<SimDynamicRule>? DynamicReplacements=null,SimEmbeddedReference? AssistantReference=null,decimal? PassPercentage=null,string? Description=null,List<string>? Tags=null);
public record UnifiedPdfExtractDto(string FileName,string Payload);

/// <summary>
/// Single-file unified import/export endpoints strictly separating
/// Terminal/Network simulators (.rayatterm) from Code simulators (.rayatcode).
/// </summary>
public static class UnifiedSimulationEndpoints {
 public static void Map(RouteGroupBuilder g){
  g.MapGet("/themes",async(HttpContext c,AppDb db)=>{
   SimulationService.Author(await c.Actor(db));
   return new{
    codeThemes=SimThemes.CodeThemes,
    terminalThemes=SimThemes.TerminalThemes,
    themes=SimThemes.All,
    fonts=SimThemes.FontFamilies,
    fontSizeMin=12,
    fontSizeMax=20,
    terminalExtension=UnifiedSimulationPackageRules.TerminalExtension,
    codeExtension=UnifiedSimulationPackageRules.CodeExtension
   };
  });

  g.MapGet("/schemas/{kind}",async(string kind,HttpContext c,AppDb db)=>{
   SimulationService.Author(await c.Actor(db));
   var normalized=UnifiedSimulationPackageRules.NormalizeKind(kind);
   Rules.Require(normalized is UnifiedSimulationPackageRules.TerminalKind or UnifiedSimulationPackageRules.CodeKind,"نوع القالب غير معروف. استخدم terminal أو code.");
   var schema=UnifiedSimulationPackageRules.JsonSchema(normalized);
   var fileName=normalized==UnifiedSimulationPackageRules.CodeKind?"code-sim.schema.json":"terminal-sim.schema.json";
   return Results.File(Encoding.UTF8.GetBytes(schema),"application/schema+json",fileName);
  });

  g.MapPost("/unified/validate",async(UnifiedValidateDto x,HttpContext c,AppDb db)=>{
   SimulationService.Author(await c.Actor(db));
   var text=DecodePayload(x.Payload);
   var preview=UnifiedSimulationPackageRules.ParseAndValidate(text,x.ExpectedKind);
   return new{
    valid=true,
    kind=preview.Kind,
    extension=preview.Extension,
    packageType=preview.PackageType,
    name=preview.Name,
    description=preview.Description,
    version=preview.Version,
    engine=preview.Engine,
    language=preview.Language,
    appearance=preview.Appearance,
    variables=preview.Variables,
    renameIdentifiers=preview.RenameIdentifiers,
    dynamicReplacements=preview.Activity.DynamicReplacements,
    assistantReference=preview.Activity.AssistantReference,
    passPercentage=preview.PassPercentage,
    tags=preview.Tags,
    tasksCount=preview.TasksCount,
    totalPoints=preview.TotalPoints,
    goals=preview.Activity.App.Goals.Select(goal=>new{goal.Id,goal.Title,goal.Kind,goal.Points,testCasesCount=goal.TestCases.Count}),
    warnings=preview.Warnings
   };
  }).RequireRateLimiting("backup-sensitive");

  g.MapPost("/unified/import",async(UnifiedImportDto x,HttpContext c,AppDb db)=>{
   var u=await c.Actor(db);SimulationService.Author(u);
   var text=DecodePayload(x.Payload);
   var preview=UnifiedSimulationPackageRules.ParseAndValidate(text,x.ExpectedKind);
   var activity=preview.Activity;

   if(x.Appearance!=null){
    var appErrors=SimThemes.Validate(x.Appearance,preview.Kind);
    Rules.Require(appErrors.Count==0,string.Join("\n",appErrors),"SIMULATION_THEME_INVALID");
    activity.Environment.Appearance=SimThemes.Normalize(x.Appearance);
   }

   SimulationService.Check(activity);
   var mode=NormalizeMode(x.Mode);
   var pkgKind=preview.Kind==UnifiedSimulationPackageRules.CodeKind?"Code":"Terminal";

   await using var tx=await db.Database.BeginTransactionAsync(c.RequestAborted);
   await db.Lock(u.Id);
   Rules.Require(await db.SimulationPackages.CountAsync(p=>p.OwnerId==u.Id,c.RequestAborted)<500,"حد مكتبة المؤلف 500 إضافة.");
   var row=new SimulationPackage{
    OwnerId=u.Id,
    Kind=pkgKind,
    Name=preview.Name,
    Engine=preview.Engine,
    Version=preview.Version,
    Mode=mode,
    Document=Json.Write(activity),
    Active=true
   };
   db.SimulationPackages.Add(row);
   db.Log(u.Id,"UnifiedSimulationImported",row.Id,$"{pkgKind}/{preview.Engine} v{preview.Version} ({preview.Extension})");
   await db.SaveChangesAsync(c.RequestAborted);
   await tx.CommitAsync(c.RequestAborted);
   return new{
    kind=preview.Kind,
    extension=preview.Extension,
    item=SimulationEndpoints.LibraryView(row,u)
   };
  }).RequireRateLimiting("backup-sensitive");

  g.MapPost("/unified/export",async(UnifiedExportDto x,HttpContext c,AppDb db)=>{
   var u=await c.Actor(db);SimulationService.Author(u);
   Rules.Require(x.Environment!=null&&x.App!=null,"التصدير الموحّد يتطلب البيئة والتطبيق معًا لتوليد ملف واحد متكامل.");
   var env=Json.Read<SimEnvironment>(Json.Write(x.Environment!));
   if(x.Appearance!=null){
    var exportKind=env.Engine==CodeSimulationEngine.Key?UnifiedSimulationPackageRules.CodeKind:UnifiedSimulationPackageRules.TerminalKind;
    var appErrors=SimThemes.Validate(x.Appearance,exportKind);
    Rules.Require(appErrors.Count==0,string.Join("\n",appErrors),"SIMULATION_THEME_INVALID");
    env.Appearance=SimThemes.Normalize(x.Appearance);
   }
   var activity=new SimActivity{
    Environment=env,
    App=x.App!,
    Variables=x.Variables??[],
    Variants=x.Variants??[],
    RenameIdentifiers=x.RenameIdentifiers??[],
    DynamicReplacements=x.DynamicReplacements??[],
    AssistantReference=x.AssistantReference,
    PassPercentage=x.PassPercentage is >=1 and <=100?x.PassPercentage.Value:100
   };
   var (fileName,contentType,json)=UnifiedSimulationPackageRules.Export(activity,x.Description,x.Tags);
   Rules.Require(json.Length<=SimRules.DocumentLimit,"حجم الحزمة خارج الحد.");
   db.Log(u.Id,"UnifiedSimulationExported",u.Id,fileName);
   await db.SaveChangesAsync(c.RequestAborted);
   return Results.File(Encoding.UTF8.GetBytes(json),contentType,fileName);
  }).RequireRateLimiting("backup-sensitive");

  g.MapPost("/unified/extract-reference",async(UnifiedPdfExtractDto x,HttpContext c,AppDb db)=>{
   SimulationService.Author(await c.Actor(db));
   var name=Path.GetFileName(x.FileName??"reference.pdf");
   Rules.Require(name.EndsWith(".pdf",StringComparison.OrdinalIgnoreCase),"ارفع ملف PDF نصيًا فقط.");
   Rules.Require(!string.IsNullOrEmpty(x.Payload)&&x.Payload.Length<=14_000_000,"حجم ملف PDF يتجاوز الحد المسموح (10MB).");
   byte[] bytes;
   try{bytes=Convert.FromBase64String(x.Payload);}
   catch(FormatException){throw new DomainError("INVALID_PDF","ترميز ملف PDF غير صالح.");}
   Rules.Require(bytes.Length is >16 and <=10*1024*1024&&bytes[0]=='%'&&bytes[1]=='P'&&bytes[2]=='D'&&bytes[3]=='F'&&bytes[4]=='-',"الملف المرفوع ليس PDF صالحًا.");
   var sha=Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
   var pages=new List<ReferencePage>();
   try{
    using var ms=new MemoryStream(bytes,false);
    using var pdf=PdfDocument.Open(ms,new ParsingOptions{UseLenientParsing=false});
    Rules.Require(!pdf.IsEncrypted,"ملف PDF محمي بكلمة مرور؛ استخدم ملفًا غير مشفر.");
    Rules.Require(pdf.NumberOfPages is >=1 and <=ReferenceRules.MaxPages,"عدد صفحات PDF يجب أن يكون بين 1 و100 صفحة.");
    var total=0;
    foreach(var page in pdf.GetPages()){
     c.RequestAborted.ThrowIfCancellationRequested();
     var text=ContentOrderTextExtractor.GetText(page,true).Normalize(NormalizationForm.FormKC);
     text=new string(text.Where(ch=>!char.IsControl(ch)||ch is '\n' or '\r' or '\t').ToArray()).Trim();
     total+=text.Length;
     Rules.Require(total<=SimEmbeddedReference.MaxCharacters,$"نص PDF يتجاوز الحد المدمج ({SimEmbeddedReference.MaxCharacters:N0} محرف). اختصر الملف أو ارفع ملفًا نصيًا أصغر.");
     pages.Add(new ReferencePage{Number=page.Number,Text=text});
    }
   }catch(DomainError){throw;}
   catch{throw new DomainError("PDF_TEXT_UNAVAILABLE","تعذر استخراج نص مقروء من ملف PDF (قد يكون مصوّرًا أو تالفًا). يمكنك رفع ملف .txt أو لصق النص مباشرة.");}
   var title=Path.GetFileNameWithoutExtension(name).Trim();
   if(title.Length==0)title="مرجع المحاكي";
   if(title.Length>150)title=title[..150];
   var refDoc=new SimEmbeddedReference{Title=title,SourceName=name.Length>160?name[..160]:name,SourceSha256=sha,Pages=pages};
   var errs=SimEmbeddedReference.Validate(refDoc);
   Rules.Require(errs.Count==0,string.Join("\n",errs));
   return refDoc;
  }).RequireRateLimiting("backup-sensitive");

  g.MapGet("/library/{id:guid}/export",async(Guid id,HttpContext c,AppDb db)=>{
   var u=await c.Actor(db);SimulationService.Author(u);
   var p=await db.SimulationPackages.AsNoTracking()
    .SingleOrDefaultAsync(x=>x.Id==id&&(x.OwnerId==u.Id||x.Shared||u.Role=="SuperAdmin"||u.Role=="Admin"&&u.Catalog),c.RequestAborted)
    ??throw new DomainError("NOT_FOUND","الإضافة غير موجودة.",404);
   Rules.Require(p.Kind is "Terminal" or "Code","هذا التصدير الموحّد مخصص لحزم الترمينال (.rayatterm) أو البرمجة (.rayatcode).");
   var activity=Json.Read<SimActivity>(p.Document);
   var (fileName,contentType,json)=UnifiedSimulationPackageRules.Export(activity);
   db.Log(u.Id,"UnifiedSimulationExported",id,fileName);
   await db.SaveChangesAsync(c.RequestAborted);
   return Results.File(Encoding.UTF8.GetBytes(json),contentType,fileName);
  }).RequireRateLimiting("backup-sensitive");
 }

 static string NormalizeMode(string? mode)=>mode?.Trim().ToLowerInvariant() switch{
  "test" or "assessment"=>"Test",
  _=>"Training"
 };

 static string DecodePayload(string? payload){
  Rules.Require(!string.IsNullOrEmpty(payload)&&payload.Length<=1400000,"حجم الملف خارج الحد المسموح (512KiB).","SIMULATION_PACKAGE_INVALID");
  byte[] bytes;
  try{bytes=Convert.FromBase64String(payload!);}
  catch(FormatException){throw new DomainError("SIMULATION_PACKAGE_INVALID","ترميز ملف المحاكي غير صالح.");}
  Rules.Require(bytes.Length is >2 and <=SimRules.DocumentLimit,"حجم الملف خارج الحد المسموح (512KiB).","SIMULATION_PACKAGE_INVALID");
  try{return new UTF8Encoding(false,true).GetString(bytes);}
  catch(DecoderFallbackException){throw new DomainError("SIMULATION_PACKAGE_INVALID","ملف المحاكي ليس UTF-8 صالحًا.");}
 }
}
