using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace CyberLabs.Domain;

/// <summary>Built-in offline-safe appearance themes shared across Terminal and Code simulators.</summary>
public sealed record SimThemeDescriptor(
 string Id,
 string NameAr,
 string NameEn,
 string Tone,
 string Bg,
 string Surface,
 string Text,
 string Muted,
 string Border,
 string Console,
 string ConsoleText,
 string Accent
);

/// <summary>Per-simulation visual customization stored inside SimEnvironment (optional, backwards-compatible).</summary>
public sealed class SimAppearance {
 public string Theme {get;set;}="";
 public string FontFamily {get;set;}="mono";
 public int FontSize {get;set;}=13;
 public string AccentColor {get;set;}="";
 public string ConsoleBackground {get;set;}="";
 public string ConsoleText {get;set;}="";
}

/// <summary>Optional author-defined metadata variables carried inside unified .rayatterm / .rayatcode files.</summary>
public sealed class SimVariable {
 public string Key {get;set;}="";
 public string Label {get;set;}="";
 public string Value {get;set;}="";
 public string Description {get;set;}="";
 /// <summary>Optional per-student randomized pool. One value is picked per session when non-empty.</summary>
 public List<string> Options {get;set;}=[];
}

/// <summary>Correlated per-student variant set (e.g. matching values + expected output).</summary>
public sealed class SimVariant {
 public string Label {get;set;}="";
 public Dictionary<string,string> Values {get;set;}=new(StringComparer.Ordinal);
}

/// <summary>Single-file unified package for Terminal &amp; Network simulators (.rayatterm).</summary>
public sealed class UnifiedTerminalSimPackage {
 public int Format {get;set;}=2;
 public string Type {get;set;}=UnifiedSimulationPackageRules.TerminalType;
 public string Kind {get;set;}="terminal";
 public string Version {get;set;}="1.0.0";
 public string Name {get;set;}="";
 public string Description {get;set;}="";
 public List<string> Tags {get;set;}=[];
 public SimAppearance? Appearance {get;set;}
 public List<SimVariable> Variables {get;set;}=[];
 public List<SimVariant> Variants {get;set;}=[];
 public List<SimDynamicRule> DynamicReplacements {get;set;}=[];
 public SimEmbeddedReference? AssistantReference {get;set;}
 public decimal PassPercentage {get;set;}=100;
 public SimEnvironment? Environment {get;set;}
 public SimApp? App {get;set;}
}

/// <summary>Single-file unified package for Programming / Code simulators (.rayatcode).</summary>
public sealed class UnifiedCodeSimPackage {
 public int Format {get;set;}=2;
 public string Type {get;set;}=UnifiedSimulationPackageRules.CodeType;
 public string Kind {get;set;}="code";
 public string Version {get;set;}="1.0.0";
 public string Name {get;set;}="";
 public string Description {get;set;}="";
 public List<string> Tags {get;set;}=[];
 public SimAppearance? Appearance {get;set;}
 public List<SimVariable> Variables {get;set;}=[];
 public List<SimVariant> Variants {get;set;}=[];
 /// <summary>Identifiers in starterCode/referenceCode/instructions auto-renamed per student to readable English identifiers of the exact same length.</summary>
 public List<string> RenameIdentifiers {get;set;}=[];
 public List<SimDynamicRule> DynamicReplacements {get;set;}=[];
 public SimEmbeddedReference? AssistantReference {get;set;}
 public string Language {get;set;}="python";
 public string Hostname {get;set;}="lab";
 public string Welcome {get;set;}="اكتب البرنامج الكامل في المحرّر ثم اختبر نسبة التطابق أو سلّمه.";
 public string Accent {get;set;}="green";
 public string StarterCode {get;set;}="";
 public string ReferenceCode {get;set;}="";
 public string Instructions {get;set;}="";
 public decimal PassPercentage {get;set;}=100;
 public List<SimGoal> Goals {get;set;}=[];
}

public sealed record UnifiedImportPreview(
 string Kind,
 string Extension,
 string PackageType,
 string Name,
 string Description,
 string Version,
 string Engine,
 string? Language,
 SimAppearance Appearance,
 List<SimVariable> Variables,
 List<string> RenameIdentifiers,
 decimal PassPercentage,
 List<string> Tags,
 SimActivity Activity,
 int TasksCount,
 decimal TotalPoints,
 List<string> Warnings
);

public static class SimThemes {
 /// <summary>5 dedicated themes exclusively for Programming / Code simulators (.rayatcode).</summary>
 public static readonly IReadOnlyList<SimThemeDescriptor> CodeThemes=[
  new("code-vscode-dark","VS Code داكن","VS Code Dark+","dark","#181818","#1f1f1f","#d4d4d4","#858585","#333333","#1e1e1e","#d4d4d4","#569cd6"),
  new("code-monokai","مونوكاي برو","Monokai Pro","dark","#221f22","#2d2a2e","#fcfcfa","#939293","#403e41","#19181a","#f8f8f2","#a9dc76"),
  new("code-dracula","دراكولا بنفسجي","Dracula","dark","#21222c","#282a36","#f8f8f2","#98a3c7","#44475a","#191a21","#f8f8f2","#bd93f9"),
  new("code-github-light","GitHub فاتح","GitHub Light","light","#f6f8fa","#ffffff","#1f2328","#59636e","#d1d9e0","#ffffff","#1f2328","#0969da"),
  new("code-nord","نورد أزرق هادئ","Nord Frost","dark","#242933","#2e3440","#eceff4","#a5b1c2","#434c5e","#1e222a","#d8dee9","#88c0d0")
 ];

 /// <summary>5 dedicated themes exclusively for Terminal &amp; Network simulators (.rayatterm).</summary>
 public static readonly IReadOnlyList<SimThemeDescriptor> TerminalThemes=[
  new("term-ubuntu-purple","أوبونتو الكلاسيكي","Ubuntu Terminal","dark","#22061a","#300a24","#f6edf3","#c09eb4","#542344","#1b0414","#eeeeec","#e95420"),
  new("term-kali-cyber","كالي سيبراني","Kali Cyber","dark","#0a1220","#101b2e","#e2eeff","#8ca3c4","#223656","#060b14","#b8f2ff","#22d3ee"),
  new("term-matrix-green","ماتريكس أخضر","Matrix Hacker","dark","#060f08","#0b190f","#d7f9e0","#6eab80","#1c4227","#030804","#5ef28f","#22c55e"),
  new("term-solarized-dark","سولارايزد داكن","Solarized Shell","dark","#002b36","#073642","#eee8d5","#93a1a1","#1c4d59","#001f27","#d3e2e4","#2aa198"),
  new("term-powershell-blue","باور شيل أزرق","PowerShell Blue","dark","#011b40","#012456","#eef4ff","#9bb7e0","#1c457d","#011635","#f0f4ff","#facc15")
 ];

 public static readonly IReadOnlyList<SimThemeDescriptor> All=[..CodeThemes,..TerminalThemes];

 public static readonly IReadOnlyList<string> FontFamilies=["mono","code","system","arabic","serif"];
 static readonly Regex HexColor=new("^#[0-9a-fA-F]{6}$",RegexOptions.CultureInvariant);

 public static bool IsValidTheme(string? id,string? kind=null){
  if(string.IsNullOrEmpty(id))return true;
  var pool=kind?.ToLowerInvariant() switch{
   "code" or "programming" or ".rayatcode"=>CodeThemes,
   "terminal" or "term" or ".rayatterm"=>TerminalThemes,
   _=>All
  };
  return pool.Any(t=>t.Id.Equals(id,StringComparison.Ordinal));
 }
 public static bool IsValidFont(string? font)=>FontFamilies.Contains(font??"",StringComparer.Ordinal);
 public static bool IsValidHex(string? hex)=>string.IsNullOrEmpty(hex)||HexColor.IsMatch(hex);

 public static SimAppearance Normalize(SimAppearance? raw)=>new(){
  Theme=string.IsNullOrWhiteSpace(raw?.Theme)?"":raw!.Theme.Trim(),
  FontFamily=string.IsNullOrWhiteSpace(raw?.FontFamily)?"mono":raw!.FontFamily.Trim(),
  FontSize=raw is {FontSize:>0}?raw.FontSize:13,
  AccentColor=string.IsNullOrWhiteSpace(raw?.AccentColor)?"":raw!.AccentColor.Trim(),
  ConsoleBackground=string.IsNullOrWhiteSpace(raw?.ConsoleBackground)?"":raw!.ConsoleBackground.Trim(),
  ConsoleText=string.IsNullOrWhiteSpace(raw?.ConsoleText)?"":raw!.ConsoleText.Trim()
 };

 public static List<string> Validate(SimAppearance? raw,string? kind=null){
  if(raw==null)return[];
  var errors=new List<string>();
  if(!IsValidTheme(raw.Theme,kind)){
   errors.Add(kind=="code"
    ?"هذا الثيم غير مخصص لمحاكي البرمجة. اختر أحد ثيمات البرمجة الخمسة المعتمدة."
    :kind=="terminal"
     ?"هذا الثيم غير مخصص لمحاكي الترمينال. اختر أحد ثيمات الترمينال الخمسة المعتمدة."
     :"معرّف الثيم غير معتمد في المنصة.");
  }
  if(!string.IsNullOrEmpty(raw.FontFamily)&&!IsValidFont(raw.FontFamily))errors.Add("نوع الخط غير معتمد. المتاح: mono, code, system, arabic, serif.");
  if(raw.FontSize!=0&&raw.FontSize is <12 or >20)errors.Add("حجم الخط يجب أن يكون بين 12 و20 بكسل.");
  if(!IsValidHex(raw.AccentColor))errors.Add("اللون الأساسي يجب أن يكون بصيغة Hex مثل #10bb9b.");
  if(!IsValidHex(raw.ConsoleBackground))errors.Add("لون خلفية المحاكي يجب أن يكون بصيغة Hex مثل #09121b.");
  if(!IsValidHex(raw.ConsoleText))errors.Add("لون نص المحاكي يجب أن يكون بصيغة Hex مثل #d2e4ea.");
  return errors;
 }
}

public static class UnifiedSimulationPackageRules {
 public const string TerminalType="RayatSecure-TerminalSim";
 public const string CodeType="RayatSecure-CodeSim";
 public const string TerminalExtension=".rayatterm";
 public const string CodeExtension=".rayatcode";
 public const string TerminalKind="terminal";
 public const string CodeKind="code";

 static readonly JsonSerializerOptions Strict=new(JsonSerializerDefaults.Web){
  MaxDepth=16,
  UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow,
  RespectNullableAnnotations=true
 };

 static readonly Regex VarKey=new("^[a-zA-Z][a-zA-Z0-9_]{0,47}$",RegexOptions.CultureInvariant);

 public static string NormalizeKind(string? kind)=>kind?.Trim().ToLowerInvariant() switch{
  "terminal" or "term" or "rayatterm" or ".rayatterm" => TerminalKind,
  "code" or "programming" or "rayatcode" or ".rayatcode" => CodeKind,
  _ => ""
 };

 public static List<string> ValidateVariables(List<SimVariable>? vars){
  if(vars==null)return[];
  var errors=new List<string>();
  if(vars.Count>32)errors.Add("الحد الأقصى للمتغيرات 32 متغيرًا.");
  var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var v in vars){
   if(v==null||!VarKey.IsMatch(v.Key??"")||!seen.Add(v.Key!))errors.Add("مفتاح متغير غير صالح أو مكرر.");
   else if((v.Label?.Length??0)>120||(v.Value?.Length??0)>500||(v.Description?.Length??0)>300||(v.Value?.Contains('\0')??false))errors.Add($"قيم المتغير {v.Key} تتجاوز الحد المسموح.");
   else if(v.Options!=null&&(v.Options.Count>20||v.Options.Any(o=>o==null||o.Length>500||o.Contains('\0'))))errors.Add($"خيارات المتغير {v.Key} تتجاوز الحد المسموح (حتى 20 خيارًا).");
  }
  return errors;
 }

 public static List<string> ValidateVariants(List<SimVariant>? variants){
  if(variants==null)return[];
  var errors=new List<string>();
  if(variants.Count>20)errors.Add("الحد الأقصى للنماذج المتنوعة (variants) هو 20 نموذجًا.");
  foreach(var vr in variants){
   if(vr==null)continue;
   if((vr.Label?.Length??0)>80||(vr.Label?.Contains('\0')??false))errors.Add("عنوان أحد النماذج المتنوعة غير صالح.");
   if(vr.Values==null||vr.Values.Count>24)errors.Add("كل نموذج متنوع يقبل حتى 24 قيمة.");
   else foreach(var kv in vr.Values){
    if(!VarKey.IsMatch(kv.Key??"")||string.Equals(kv.Key,"FLAG",StringComparison.OrdinalIgnoreCase))errors.Add($"مفتاح غير صالح في نموذج متنوع: {kv.Key}");
    if(kv.Value==null||kv.Value.Length>4000||kv.Value.Contains('\0'))errors.Add($"قيمة غير صالحة للمفتاح {kv.Key} في نموذج متنوع.");
   }
  }
  return errors;
 }

 static void RejectDuplicateKeys(JsonElement e){
  if(e.ValueKind==JsonValueKind.Object){
   var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach(var p in e.EnumerateObject()){
    if(!seen.Add(p.Name))throw new DomainError("SIMULATION_PACKAGE_INVALID",$"حقل مكرر في ملف المحاكي: {p.Name}");
    RejectDuplicateKeys(p.Value);
   }
  }else if(e.ValueKind==JsonValueKind.Array){
   foreach(var item in e.EnumerateArray())RejectDuplicateKeys(item);
  }
 }

 static List<string> CleanTags(List<string>? tags){
  if(tags==null)return[];
  var result=new List<string>();
  foreach(var t in tags){
   if(t==null)continue;
   var trimmed=t.Trim();
   if(trimmed.Length is >0 and <=40&&!trimmed.Any(char.IsControl)&&!result.Contains(trimmed,StringComparer.OrdinalIgnoreCase))result.Add(trimmed);
   if(result.Count>=12)break;
  }
  return result;
 }

 /// <summary>Strict parse and validation of a single unified .rayatterm or .rayatcode JSON document.</summary>
 public static UnifiedImportPreview ParseAndValidate(string json,string? expectedKind=null){
  Rules.Require(!string.IsNullOrWhiteSpace(json)&&json.Length<=SimRules.DocumentLimit,"حجم ملف المحاكي خارج الحد المسموح (512KiB).","SIMULATION_PACKAGE_INVALID");
  var normalizedExpected=string.IsNullOrWhiteSpace(expectedKind)?null:NormalizeKind(expectedKind);
  if(!string.IsNullOrWhiteSpace(expectedKind)&&normalizedExpected=="")
   throw new DomainError("SIMULATION_PACKAGE_INVALID","نوع المحاكي المتوقع غير معروف. المسموح: terminal أو code.");

  JsonDocument doc;
  try{doc=JsonDocument.Parse(json,new JsonDocumentOptions{MaxDepth=16});}
  catch(JsonException){throw new DomainError("SIMULATION_PACKAGE_INVALID","صيغة JSON غير صالحة أو تالفة.");}

  using(doc){
   Rules.Require(doc.RootElement.ValueKind==JsonValueKind.Object,"جذر ملف المحاكي يجب أن يكون كائن JSON.","SIMULATION_PACKAGE_INVALID");
   RejectDuplicateKeys(doc.RootElement);
   var type=doc.RootElement.TryGetProperty("type",out var tp)&&tp.ValueKind==JsonValueKind.String?tp.GetString():"";
   var format=doc.RootElement.TryGetProperty("format",out var fp)&&fp.ValueKind==JsonValueKind.Number&&fp.TryGetInt32(out var fn)?fn:0;
   Rules.Require(format==2,"إصدار الحزمة الموحدة غير مدعوم. الإصدار المطلوب: 2.","SIMULATION_PACKAGE_INVALID");

   if(type==TerminalType){
    Rules.Require(normalizedExpected is null or TerminalKind,"هذا الملف محاكي ترمينال (.rayatterm) وليس محاكي برمجة (.rayatcode). استخدم قسم استيراد الترمينال.","SIMULATION_KIND_MISMATCH");
    UnifiedTerminalSimPackage pkg;
    try{pkg=doc.RootElement.Deserialize<UnifiedTerminalSimPackage>(Strict)??throw new JsonException();}
    catch(JsonException){throw new DomainError("SIMULATION_PACKAGE_INVALID","بنية ملف الترمينال (.rayatterm) غير مطابقة للقالب المعتمد.");}
    return ValidateTerminal(pkg);
   }

   if(type==CodeType){
    Rules.Require(normalizedExpected is null or CodeKind,"هذا الملف محاكي برمجة (.rayatcode) وليس محاكي ترمينال (.rayatterm). استخدم قسم استيراد البرمجة.","SIMULATION_KIND_MISMATCH");
    UnifiedCodeSimPackage pkg;
    try{pkg=doc.RootElement.Deserialize<UnifiedCodeSimPackage>(Strict)??throw new JsonException();}
    catch(JsonException){throw new DomainError("SIMULATION_PACKAGE_INVALID","بنية ملف البرمجة (.rayatcode) غير مطابقة للقالب المعتمد.");}
    return ValidateCode(pkg);
   }

   throw new DomainError("SIMULATION_PACKAGE_INVALID","نوع الحزمة غير معتمد. استخدم ملف .rayatterm للترمينال أو .rayatcode للبرمجة.");
  }
 }

 static UnifiedImportPreview ValidateTerminal(UnifiedTerminalSimPackage pkg){
  var errors=new List<string>();
  if(pkg.Kind!=TerminalKind)errors.Add("حقل kind داخل .rayatterm يجب أن يساوي terminal.");
  if(string.IsNullOrWhiteSpace(pkg.Name)||pkg.Name.Trim().Length is <2 or >120)errors.Add("اسم المحاكي يجب أن يكون من 2 إلى 120 محرفًا.");
  if(string.IsNullOrWhiteSpace(pkg.Version)||pkg.Version.Length>32)errors.Add("رقم الإصدار مطلوب (حتى 32 محرفًا).");
  if((pkg.Description?.Length??0)>4000)errors.Add("الوصف يتجاوز 4000 محرف.");
  if(pkg.Environment==null||pkg.App==null)errors.Add("ملف .rayatterm يجب أن يحتوي على environment و app معًا في ملف واحد.");
  else if(pkg.Environment.Engine==CodeSimulationEngine.Key||pkg.App.Engine==CodeSimulationEngine.Key)
   errors.Add("لا يمكن وضع محرك البرمجة (Code) داخل ملف ترمينال (.rayatterm). استخدم .rayatcode.");

  errors.AddRange(SimThemes.Validate(pkg.Appearance,TerminalKind));
  errors.AddRange(ValidateVariables(pkg.Variables));
  errors.AddRange(ValidateVariants(pkg.Variants));
  if(pkg.PassPercentage is <1 or >100)errors.Add("نسبة النجاح يجب أن تكون بين 1 و100.");

  var appearance=SimThemes.Normalize(pkg.Appearance);
  var tags=CleanTags(pkg.Tags);

  if(errors.Count>0)throw new DomainError("SIMULATION_PACKAGE_INVALID",string.Join("\n",errors));

  var env=pkg.Environment!;
  var app=pkg.App!;
  env.Appearance=appearance;
  var activity=new SimActivity{
   ButtonLabel="افتح المختبر",
   Minutes=20,
   ClockPolicy="Wall",
   AllowReset=true,
   MaxAttempts=1,
   PassPercentage=pkg.PassPercentage is >=1 and <=100?pkg.PassPercentage:100,
   Environment=env,
   App=app,
   Variables=pkg.Variables??[],
   Variants=pkg.Variants??[],
   DynamicReplacements=pkg.DynamicReplacements??[],
   AssistantReference=pkg.AssistantReference
  };
  var actErrors=SimRules.Validate(activity);
  if(actErrors.Count>0)throw new DomainError("SIMULATION_PACKAGE_INVALID",string.Join("\n",actErrors));

  var warnings=new List<string>();
  if(string.IsNullOrEmpty(appearance.Theme))warnings.Add("لا يحدد الملف ثيمًا افتراضيًا؛ يمكنك اختيار ثيم في الخطوة التالية.");

  return new UnifiedImportPreview(
   TerminalKind,
   TerminalExtension,
   TerminalType,
   pkg.Name.Trim(),
   pkg.Description?.Trim()??"",
   pkg.Version.Trim(),
   env.Engine,
   null,
   appearance,
   activity.Variables,
   [],
   activity.PassPercentage,
   tags,
   activity,
   app.Goals.Count,
   app.Goals.Sum(g=>g.Points),
   warnings
  );
 }

 static UnifiedImportPreview ValidateCode(UnifiedCodeSimPackage pkg){
  var errors=new List<string>();
  if(pkg.Kind!=CodeKind)errors.Add("حقل kind داخل .rayatcode يجب أن يساوي code.");
  if(string.IsNullOrWhiteSpace(pkg.Name)||pkg.Name.Trim().Length is <2 or >120)errors.Add("اسم محاكي البرمجة يجب أن يكون من 2 إلى 120 محرفًا.");
  if(string.IsNullOrWhiteSpace(pkg.Version)||pkg.Version.Length>32)errors.Add("رقم الإصدار مطلوب (حتى 32 محرفًا).");
  if((pkg.Description?.Length??0)>4000)errors.Add("الوصف يتجاوز 4000 محرف.");
  var lang=pkg.Language?.Trim().ToLowerInvariant()??"";
  if(!CodeSimulationEngine.IsAllowedLanguage(lang))errors.Add("لغة البرمجة غير مدعومة (المسموح: cpp أو python).");
  if(pkg.PassPercentage is <1 or >100)errors.Add("نسبة النجاح يجب أن تكون بين 1 و100.");
  if((pkg.StarterCode?.Length??0)>SimulationCodeComparison.MaxCharacters)errors.Add("كود البداية يتجاوز 4000 محرف.");
  if((pkg.ReferenceCode?.Length??0)>SimulationCodeComparison.MaxCharacters)errors.Add("الحل النموذجي يتجاوز 4000 محرف.");
  if(pkg.Goals==null||pkg.Goals.Count==0)errors.Add("أضف مهمة/هدف تقييم برمجي واحدًا على الأقل.");
  else if(pkg.Goals.Any(g=>g==null||g.Kind is not("CodeExecutes" or "CodeMatches")))
   errors.Add("أهداف محاكي البرمجة (.rayatcode) يجب أن تكون من نوع CodeExecutes أو CodeMatches فقط.");

  errors.AddRange(SimThemes.Validate(pkg.Appearance,CodeKind));
  errors.AddRange(ValidateVariables(pkg.Variables));
  errors.AddRange(ValidateVariants(pkg.Variants));
  errors.AddRange(SimSameLengthRenamer.Validate(pkg.RenameIdentifiers));

  if(errors.Count>0)throw new DomainError("SIMULATION_PACKAGE_INVALID",string.Join("\n",errors));

  var appearance=SimThemes.Normalize(pkg.Appearance);
  var keySlug=Regex.Replace(pkg.Name.ToLowerInvariant(),"[^a-z0-9]+","-").Trim('-');
  if(keySlug.Length<2)keySlug="code-sim-"+Guid.NewGuid().ToString("N")[..6];
  if(keySlug.Length>60)keySlug=keySlug[..60];
  var accent=pkg.Accent is "teal" or "violet" or "blue" or "amber" or "green"?pkg.Accent:"green";

  var env=new SimEnvironment{
   Format=1,
   Key=keySlug,
   Version=pkg.Version.Trim(),
   Name=pkg.Name.Trim(),
   Description=pkg.Description?.Trim()??"",
   Engine=CodeSimulationEngine.Key,
   EngineVersion="1",
   Hostname=string.IsNullOrWhiteSpace(pkg.Hostname)?"lab":pkg.Hostname.Trim(),
   Username="student",
   StartPath="/",
   Welcome=string.IsNullOrWhiteSpace(pkg.Welcome)?"اكتب البرنامج الكامل في المحرّر ثم اختبر حلك أو سلّمه.":pkg.Welcome.Trim(),
   Accent=accent,
   Language=lang,
   Reference=pkg.ReferenceCode??"",
   Commands=[],
   Appearance=appearance
  };
  var goals=pkg.Goals!.Select(g=>new SimGoal{
   Id=g.Id==Guid.Empty?Guid.NewGuid():g.Id,
   Title=g.Title,
   Kind=g.Kind,
   Points=g.Points,
   MinimumPercent=g.MinimumPercent,
   TestCases=g.TestCases??[]
  }).ToList();
  var app=new SimApp{
   Format=1,
   Key=keySlug+"-app",
   Version=pkg.Version.Trim(),
   Name=pkg.Name.Trim(),
   Engine=CodeSimulationEngine.Key,
   Instructions=pkg.Instructions??"",
   Code=pkg.StarterCode??"",
   Goals=goals
  };
  var activity=new SimActivity{
   ButtonLabel="افتح محرر الكود",
   Minutes=25,
   ClockPolicy="Wall",
   AllowReset=true,
   MaxAttempts=1,
   PassPercentage=pkg.PassPercentage is >=1 and <=100?pkg.PassPercentage:100,
   Environment=env,
   App=app,
   Variables=pkg.Variables??[],
   Variants=pkg.Variants??[],
   RenameIdentifiers=pkg.RenameIdentifiers??[],
   DynamicReplacements=pkg.DynamicReplacements??[],
   AssistantReference=pkg.AssistantReference
  };
  var actErrors=SimRules.Validate(activity);
  if(actErrors.Count>0)throw new DomainError("SIMULATION_PACKAGE_INVALID",string.Join("\n",actErrors));

  var warnings=new List<string>();
  if(string.IsNullOrEmpty(appearance.Theme))warnings.Add("لا يحدد الملف ثيمًا افتراضيًا؛ يمكنك اختيار ثيم في الخطوة التالية.");
  if(string.IsNullOrWhiteSpace(pkg.ReferenceCode)&&goals.Any(g=>g.Kind=="CodeMatches"))warnings.Add("يوجد هدف تطابق نصي لكن الحل النموذجي فارغ.");

  return new UnifiedImportPreview(
   CodeKind,
   CodeExtension,
   CodeType,
   pkg.Name.Trim(),
   pkg.Description?.Trim()??"",
   pkg.Version.Trim(),
   CodeSimulationEngine.Key,
   lang,
   appearance,
   activity.Variables,
   activity.RenameIdentifiers,
   activity.PassPercentage,
   CleanTags(pkg.Tags),
   activity,
   app.Goals.Count,
   app.Goals.Sum(g=>g.Points),
   warnings
  );
 }

 public static (string fileName,string contentType,string json) Export(SimActivity activity,string? description=null,List<string>? tags=null){
  var errors=SimRules.Validate(activity);
  Rules.Require(errors.Count==0,string.Join("\n",errors));
  var cleanTags=CleanTags(tags);
  var appearance=SimThemes.Normalize(activity.Environment.Appearance);

  if(activity.Environment.Engine==CodeSimulationEngine.Key){
   var pkg=new UnifiedCodeSimPackage{
    Version=activity.App.Version,
    Name=activity.App.Name,
    Description=description??activity.Environment.Description,
    Tags=cleanTags,
    Appearance=appearance,
    Variables=activity.Variables??[],
    Variants=activity.Variants??[],
    RenameIdentifiers=activity.RenameIdentifiers??[],
    DynamicReplacements=activity.DynamicReplacements??[],
    AssistantReference=activity.AssistantReference,
    Language=activity.Environment.Language,
    Hostname=activity.Environment.Hostname,
    Welcome=activity.Environment.Welcome,
    Accent=activity.Environment.Accent,
    StarterCode=activity.App.Code,
    ReferenceCode=activity.Environment.Reference,
    Instructions=activity.App.Instructions,
    PassPercentage=activity.PassPercentage is >=1 and <=100?activity.PassPercentage:100,
    Goals=activity.App.Goals
   };
   var slug=SafeFileName(pkg.Name,"code-simulation");
   return($"{slug}{CodeExtension}","application/json",Json.Write(pkg));
  }

  var envClone=Json.Read<SimEnvironment>(Json.Write(activity.Environment));
  envClone.Appearance=appearance;
  var termPkg=new UnifiedTerminalSimPackage{
   Version=activity.App.Version,
   Name=activity.App.Name,
   Description=description??activity.Environment.Description,
   Tags=cleanTags,
   Appearance=appearance,
   Variables=activity.Variables??[],
   Variants=activity.Variants??[],
   DynamicReplacements=activity.DynamicReplacements??[],
   AssistantReference=activity.AssistantReference,
   PassPercentage=activity.PassPercentage is >=1 and <=100?activity.PassPercentage:100,
   Environment=envClone,
   App=activity.App
  };
  var termSlug=SafeFileName(termPkg.Name,"terminal-simulation");
  return($"{termSlug}{TerminalExtension}","application/json",Json.Write(termPkg));
 }

 static string SafeFileName(string name,string fallback){
  var slug=Regex.Replace(name.ToLowerInvariant(),"[^a-z0-9_-]+","-").Trim('-');
  if(slug.Length<2)return fallback;
  return slug.Length>48?slug[..48]:slug;
 }

 public static string JsonSchema(string kind){
  var normalized=NormalizeKind(kind);
  Rules.Require(normalized is TerminalKind or CodeKind,"نوع القالب غير معروف. المسموح: terminal أو code.");
  if(normalized==CodeKind){
   return """
   {
     "$schema": "https://json-schema.org/draft/2020-12/schema",
     "title": "RayatSecure Code Simulator Package (.rayatcode)",
     "type": "object",
     "additionalProperties": false,
     "required": ["format", "type", "kind", "version", "name", "language", "instructions", "goals"],
     "properties": {
       "format": { "const": 2 },
       "type": { "const": "RayatSecure-CodeSim" },
       "kind": { "const": "code" },
       "version": { "type": "string", "minLength": 1, "maxLength": 32 },
       "name": { "type": "string", "minLength": 2, "maxLength": 120 },
       "description": { "type": "string", "maxLength": 4000 },
       "tags": { "type": "array", "maxItems": 12, "items": { "type": "string", "maxLength": 40 } },
       "language": { "enum": ["python", "cpp"] },
       "hostname": { "type": "string", "maxLength": 32 },
       "welcome": { "type": "string", "maxLength": 4000 },
       "accent": { "enum": ["teal", "blue", "violet", "amber", "green"] },
       "passPercentage": { "type": "number", "minimum": 1, "maximum": 100 },
       "starterCode": { "type": "string", "maxLength": 4000 },
       "referenceCode": { "type": "string", "maxLength": 4000 },
       "instructions": { "type": "string", "maxLength": 12000 },
       "appearance": {
         "type": "object",
         "additionalProperties": false,
         "properties": {
           "theme": { "enum": ["", "code-vscode-dark", "code-monokai", "code-dracula", "code-github-light", "code-nord"] },
           "fontFamily": { "enum": ["mono", "code", "system", "arabic", "serif"] },
           "fontSize": { "type": "integer", "minimum": 12, "maximum": 20 },
           "accentColor": { "type": "string", "pattern": "^($|#[0-9a-fA-F]{6})$" },
           "consoleBackground": { "type": "string", "pattern": "^($|#[0-9a-fA-F]{6})$" },
           "consoleText": { "type": "string", "pattern": "^($|#[0-9a-fA-F]{6})$" }
         }
       },
       "variables": {
         "type": "array",
         "maxItems": 32,
         "items": {
           "type": "object",
           "additionalProperties": false,
           "required": ["key", "value"],
           "properties": {
             "key": { "type": "string", "pattern": "^[a-zA-Z][a-zA-Z0-9_]{0,47}$" },
             "label": { "type": "string", "maxLength": 120 },
             "value": { "type": "string", "maxLength": 500 },
             "description": { "type": "string", "maxLength": 300 },
             "options": { "type": "array", "maxItems": 20, "items": { "type": "string", "maxLength": 500 } }
           }
         }
       },
       "variants": {
         "type": "array",
         "maxItems": 20,
         "items": {
           "type": "object",
           "additionalProperties": false,
           "properties": {
             "label": { "type": "string", "maxLength": 80 },
             "values": { "type": "object", "additionalProperties": { "type": "string", "maxLength": 4000 } }
           }
         }
       },
      "renameIdentifiers": {
        "type": "array",
        "maxItems": 32,
        "items": { "type": "string", "pattern": "^[A-Za-z_][A-Za-z0-9_]{0,47}$" }
      },
      "dynamicReplacements": {
        "type": "array",
        "maxItems": 32,
        "items": {
          "type": "object",
          "additionalProperties": false,
          "required": ["target", "kind"],
          "properties": {
            "target": { "type": "string", "minLength": 1, "maxLength": 64 },
            "kind": { "enum": ["auto", "identifier", "filename", "ip", "options"] },
            "options": { "type": "array", "maxItems": 32, "items": { "type": "string", "maxLength": 64 } }
          }
        }
      },
      "assistantReference": {
        "type": ["object", "null"],
        "additionalProperties": false,
        "required": ["title", "pages"],
        "properties": {
          "title": { "type": "string", "minLength": 1, "maxLength": 150 },
          "sourceName": { "type": "string", "maxLength": 160 },
          "sourceSha256": { "type": "string", "pattern": "^($|[a-fA-F0-9]{64})$" },
          "pages": {
            "type": "array",
            "minItems": 1,
            "maxItems": 100,
            "items": {
              "type": "object",
              "additionalProperties": false,
              "required": ["number", "text"],
              "properties": {
                "number": { "type": "integer", "minimum": 1, "maximum": 100 },
                "text": { "type": "string", "maxLength": 120000 }
              }
            }
          }
        }
      },
       "goals": {
         "type": "array",
         "minItems": 1,
         "maxItems": 30,
         "items": {
           "type": "object",
           "required": ["title", "kind"],
           "properties": {
             "id": { "type": "string", "format": "uuid" },
             "title": { "type": "string", "minLength": 1, "maxLength": 200 },
             "kind": { "enum": ["CodeExecutes", "CodeMatches"] },
             "points": { "type": "number", "minimum": 0 },
             "minimumPercent": { "type": "number", "minimum": 0, "maximum": 100 },
             "testCases": {
               "type": "array",
               "items": {
                 "type": "object",
                 "required": ["input", "expected"],
                 "properties": {
                   "input": { "type": "string", "maxLength": 2000 },
                   "expected": { "type": "string", "maxLength": 4000 }
                 }
               }
             }
           }
         }
       }
     }
   }
   """;
  }

  return """
  {
    "$schema": "https://json-schema.org/draft/2020-12/schema",
    "title": "RayatSecure Terminal & Network Simulator Package (.rayatterm)",
    "type": "object",
    "additionalProperties": false,
    "required": ["format", "type", "kind", "version", "name", "environment", "app"],
    "properties": {
      "format": { "const": 2 },
      "type": { "const": "RayatSecure-TerminalSim" },
      "kind": { "const": "terminal" },
      "version": { "type": "string", "minLength": 1, "maxLength": 32 },
      "name": { "type": "string", "minLength": 2, "maxLength": 120 },
      "description": { "type": "string", "maxLength": 4000 },
      "tags": { "type": "array", "maxItems": 12, "items": { "type": "string", "maxLength": 40 } },
      "appearance": {
        "type": "object",
        "additionalProperties": false,
        "properties": {
          "theme": { "enum": ["", "term-ubuntu-purple", "term-kali-cyber", "term-matrix-green", "term-solarized-dark", "term-powershell-blue"] },
          "fontFamily": { "enum": ["mono", "code", "system", "arabic", "serif"] },
          "fontSize": { "type": "integer", "minimum": 12, "maximum": 20 },
          "accentColor": { "type": "string", "pattern": "^($|#[0-9a-fA-F]{6})$" },
          "consoleBackground": { "type": "string", "pattern": "^($|#[0-9a-fA-F]{6})$" },
          "consoleText": { "type": "string", "pattern": "^($|#[0-9a-fA-F]{6})$" }
        }
      },
      "variables": {
        "type": "array",
        "maxItems": 32,
        "items": {
          "type": "object",
          "additionalProperties": false,
          "required": ["key", "value"],
          "properties": {
            "key": { "type": "string", "pattern": "^[a-zA-Z][a-zA-Z0-9_]{0,47}$" },
            "label": { "type": "string", "maxLength": 120 },
            "value": { "type": "string", "maxLength": 500 },
            "description": { "type": "string", "maxLength": 300 },
            "options": { "type": "array", "maxItems": 20, "items": { "type": "string", "maxLength": 500 } }
          }
        }
      },
      "variants": {
        "type": "array",
        "maxItems": 20,
        "items": {
          "type": "object",
          "additionalProperties": false,
          "properties": {
            "label": { "type": "string", "maxLength": 80 },
            "values": { "type": "object", "additionalProperties": { "type": "string", "maxLength": 4000 } }
          }
        }
      },
      "passPercentage": { "type": "number", "minimum": 1, "maximum": 100 },
      "dynamicReplacements": {
        "type": "array",
        "maxItems": 32,
        "items": {
          "type": "object",
          "additionalProperties": false,
          "required": ["target", "kind"],
          "properties": {
            "target": { "type": "string", "minLength": 1, "maxLength": 64 },
            "kind": { "enum": ["auto", "identifier", "filename", "ip", "options"] },
            "options": { "type": "array", "maxItems": 32, "items": { "type": "string", "maxLength": 64 } }
          }
        }
      },
      "assistantReference": {
        "type": ["object", "null"],
        "additionalProperties": false,
        "required": ["title", "pages"],
        "properties": {
          "title": { "type": "string", "minLength": 1, "maxLength": 150 },
          "sourceName": { "type": "string", "maxLength": 160 },
          "sourceSha256": { "type": "string", "pattern": "^($|[a-fA-F0-9]{64})$" },
          "pages": {
            "type": "array",
            "minItems": 1,
            "maxItems": 100,
            "items": {
              "type": "object",
              "additionalProperties": false,
              "required": ["number", "text"],
              "properties": {
                "number": { "type": "integer", "minimum": 1, "maximum": 100 },
                "text": { "type": "string", "maxLength": 120000 }
              }
            }
          }
        }
      },
      "environment": { "type": "object", "description": "SimEnvironment (engine MUST be Linux, Windows, Router, or Custom — never Code)." },
      "app": { "type": "object", "description": "SimApp (matching engine, instructions, and goals checklist)." }
    }
  }
  """;
 }
}

/// <summary>
/// Resolves per-student randomized variables (Options pools) and correlated Variant datasets
/// into a fresh cloned SimActivity snapshot when a new session opens.
/// Never touches {{FLAG}} and never mutates the saved library/lab template.
/// </summary>
public static class SimVariantPersonalizer {
 public static SimActivity Personalize(SimActivity template,int? seed=null){
  var hasOptions=template.Variables.Any(v=>v.Options.Count>0);
  var hasVariants=template.Variants.Count>0;
  var hasRename=template.RenameIdentifiers.Count>0;
  var hasDynamic=template.DynamicReplacements.Count>0;
  if(!hasOptions&&!hasVariants&&!hasRename&&!hasDynamic)return template;

  var clone=Json.Read<SimActivity>(Json.Write(template));
  var rng=seed.HasValue?new Random(seed.Value):null;
  int NextInt(int count)=>rng!=null?rng.Next(count):System.Security.Cryptography.RandomNumberGenerator.GetInt32(count);

  if(hasOptions||hasVariants){
   var map=new Dictionary<string,string>(StringComparer.Ordinal);
   foreach(var v in clone.Variables){
    if(string.Equals(v.Key,"FLAG",StringComparison.OrdinalIgnoreCase))continue;
    if(v.Options.Count>0){
     var chosen=v.Options[NextInt(v.Options.Count)];
     v.Value=chosen;
     map[v.Key]=chosen;
    }else if(!string.IsNullOrEmpty(v.Value)){
     map[v.Key]=v.Value;
    }
   }

   if(clone.Variants.Count>0){
    var chosen=clone.Variants[NextInt(clone.Variants.Count)];
    foreach(var kv in chosen.Values){
     if(string.Equals(kv.Key,"FLAG",StringComparison.OrdinalIgnoreCase))continue;
     map[kv.Key]=kv.Value;
     var existing=clone.Variables.FirstOrDefault(v=>string.Equals(v.Key,kv.Key,StringComparison.Ordinal));
     if(existing!=null)existing.Value=kv.Value;
    }
    clone.Variants=[chosen];
   }

   static string Apply(string? text,Dictionary<string,string> vars){
    if(string.IsNullOrEmpty(text))return text??"";
    var output=text;
    foreach(var kv in vars){
     output=output.Replace("{{"+kv.Key+"}}",kv.Value,StringComparison.Ordinal);
    }
    return output;
   }

   clone.App.Instructions=Apply(clone.App.Instructions,map);
   clone.App.Code=Apply(clone.App.Code,map);
   clone.Environment.Reference=Apply(clone.Environment.Reference,map);
   clone.Environment.Welcome=Apply(clone.Environment.Welcome,map);
   foreach(var g in clone.App.Goals){
    g.Title=Apply(g.Title,map);
    g.Expected=Apply(g.Expected,map);
    foreach(var tc in g.TestCases){
     tc.Input=Apply(tc.Input,map);
     tc.Expected=Apply(tc.Expected,map);
    }
   }
   foreach(var f in clone.Environment.Files){
    if(!f.Directory)f.Content=Apply(f.Content,map);
   }
  }

  if(hasRename){
   SimSameLengthRenamer.ApplyInPlace(clone,rng);
  }
  if(clone.DynamicReplacements.Count>0){
   SimDynamicPersonalizer.ApplyInPlace(clone,rng);
  }
  return clone;
 }
}

/// <summary>
/// Replaces author-designated identifier words in code &amp; instructions with readable
/// English identifiers of the EXACT same character length per student session, so
/// character-based CodeMatches grading stays mathematically fair across all students.
/// </summary>
public static class SimSameLengthRenamer {
 static readonly Regex IdentPattern=new("^[A-Za-z_][A-Za-z0-9_]{0,47}$",RegexOptions.Compiled);
 static readonly HashSet<string> Reserved=new(StringComparer.OrdinalIgnoreCase){
  // C++ keywords & common standard tokens
  "auto","bool","break","case","char","class","const","continue","default","do","double","else","enum","extern","false","float","for","goto","if","inline","int","long","main","namespace","new","nullptr","private","protected","public","return","short","signed","sizeof","static","string","struct","switch","template","this","true","typedef","typename","union","unsigned","using","void","volatile","while","std","cout","cin","cerr","endl","include","vector","map","set",
  // Python keywords & builtins
  "and","as","assert","async","await","def","del","elif","except","finally","from","global","import","in","is","lambda","nonlocal","none","not","or","pass","raise","try","with","yield","print","input","range","len","str","list","dict","tuple","self"
 };
 static readonly Dictionary<int,string[]> WordsByLength=new(){
  [1]=["a","b","c","d","k","m","n","p","q","r","s","t","v","w","x","y","z"],
  [2]=["id","ok","hi","lo","sz","pt","ix","no","nr","ct","vl","mx","mn"],
  [3]=["num","val","cnt","sum","avg","max","min","idx","key","tag","pos","row","col","len","res","tmp","ptr","msg","buf","out","raw","cur","top","end","age","day"],
  [4]=["item","node","host","port","link","data","info","mark","rank","rate","size","step","time","wait","flag","mode","code","text","line","word","user","name","role","zone","unit","load","ping","byte","char","core","gate","path","view","task","work","goal","cost","base","head","tail","list","pool","slot"],
  [5]=["nodes","hosts","links","ports","items","users","tasks","steps","count","total","score","grade","level","stage","phase","badge","value","index","limit","delay","timer","speed","width","depth","range","limit","state","check","valid","ready","alive","clean","bound","frame","queue","stack","chunk","block","bytes","chars","lines","words","field","entry","label","token","alert","probe","route","relay","layer","cache"],
  [6]=["active","status","secure","locked","loaded","online","verify","packet","socket","server","client","device","sensor","metric","result","output","buffer","stream","cursor","offset","length","height","weight","margin","radius","factor","signal","window","record","header","footer","folder","target","source","branch","switch","router","bridge","prefix","suffix","bucket","matrix","vector","module","handle","worker","reader","writer"],
  [7]=["latency","timeout","counter","average","maximum","minimum","summary","payload","message","channel","gateway","network","address","profile","session","attempt","browser","account","student","teacher","manager","monitor","service","process","request","handler","builder","scanner","checker","tracker","matcher","planner","adapter","wrapper","context","pattern","keyword","element","segment","section","cluster","backend","display","control","balance","quality","version","timeout"],
  [8]=["isSecure","isActive","isLocked","isLoaded","isOnline","isStable","isSynced","isMarked","isPassed","isClosed","isPublic","isRemote","nodeList","hostInfo","portName","linkRate","pingTime","taskItem","userRole","coreLoad","dataSize","byteRate","stepMode","codeText","flagNote","zoneName","ruleList","filePath","lineText","wordList","itemName","hostName","userCode","rankCode","tierCode"],
  [9]=["latencyMs","pingDelay","delayTime","waitTicks","timerSpan","rttMillis","hopMillis","lagMillis","gapMillis","nodeCount","hostTotal","linkTotal","userCount","itemCount","taskCount","stepCount","byteCount","lineCount","wordCount","portCount","loadLimit","coreTotal","frameRate","blockSize","chunkSize","queueSize","stackSize","cacheSize","isEnabled","isChecked","isTrusted","isAllowed","isHealthy","isRunning","isReadyOk","isVisible"],
  [10]=["nodesCount","hostsTotal","linksCount","portsCount","itemsCount","usersCount","tasksCount","stepsCount","usersTotal","itemsTotal","portsTotal","tasksTotal","frameCount","queueIndex","cacheIndex","chunkIndex","blockCount","bytesTotal","linesTotal","wordsTotal","devicesNum","serversNum","clientsNum","packetsNum","routersNum","socketsNum","latencyVal","timeoutSec","counterVal","summaryVal","sessionKey","gatewayRef","isVerified","firewallOn","tlsEnabled","isApproved"],
  [11]=["serversList","clientsList","devicesList","packetsList","socketsList","metricsList","recordsList","streamsList","averageLoad","maximumRate","minimumRate","latencyRate","responseSec","requestSize","payloadSize","messageText","channelName","gatewayName","networkZone","addressInfo","sessionCode","serviceName","processName","scannerMode","monitorMode","trackerCode","versionText","totalAmount"],
  [12]=["responseTime","transferTime","deliveryTime","intervalTime","durationTime","connectDelay","receiveDelay","serviceDelay","gatewayDelay","networkDelay","serversCount","clientsCount","devicesCount","packetsCount","socketsCount","recordsCount","streamsCount","metricsCount","averageValue","maximumValue","minimumValue","currentLevel","initialState","displayLabel","routingTable","storageLimit","sessionLimit","attemptLimit"]
 };
 static readonly string[] Stems=["node","host","port","link","item","user","task","step","data","info","time","rate","size","load","ping","zone","core","code","path","name","rank","tier","mark","role","mode","file","line","word","gate","pool","slot","unit","byte"];
 static readonly string[] Suffixes=["Val","Num","Ref","Idx","Len","Cap","Max","Min","Avg","Sum","Cnt","Key","Tag","Map","Set","Buf","Out","Row","Col","Ptr","Cfg","Opt","Msg","Err","Log"];

 public static List<string> Validate(List<string>? ids){
  if(ids==null)return[];
  var errors=new List<string>();
  if(ids.Count>32)errors.Add("الحد الأقصى لأسماء المتغيرات القابلة للتغيير هو 32 اسمًا.");
  var seen=new HashSet<string>(StringComparer.Ordinal);
  foreach(var id in ids){
   if(string.IsNullOrWhiteSpace(id)||!IdentPattern.IsMatch(id))errors.Add($"معرّف غير صالح لإعادة التسمية: {id}");
   else if(Reserved.Contains(id))errors.Add($"لا يمكن إعادة تسمية الكلمة المحجوزة: {id}");
   else if(!seen.Add(id))errors.Add($"المعرّف مكرر في قائمة إعادة التسمية: {id}");
  }
  return errors;
 }

 public static Dictionary<string,string> BuildMapping(IReadOnlyList<string> identifiers,Random? rng=null){
  int NextInt(int count)=>rng!=null?rng.Next(count):System.Security.Cryptography.RandomNumberGenerator.GetInt32(count);
  var used=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var id in identifiers)used.Add(id);
  var mapping=new Dictionary<string,string>(StringComparer.Ordinal);
  foreach(var orig in identifiers){
   var len=orig.Length;
   var upperStart=char.IsUpper(orig[0]);
   var candidates=new List<string>();
   if(WordsByLength.TryGetValue(len,out var exact)){
    foreach(var w in exact){
     var norm=MatchCase(w,upperStart);
     if(norm.Length==len&&!Reserved.Contains(norm)&&!used.Contains(norm))candidates.Add(norm);
    }
   }
   string chosen;
   if(candidates.Count>0){
    chosen=candidates[NextInt(candidates.Count)];
   }else{
    // Readable compound CamelCase builder matching exact target length.
    var stem=Stems[NextInt(Stems.Length)];
    var suf=Suffixes[NextInt(Suffixes.Length)];
    var raw=stem+suf;
    var guard=0;
    while(raw.Length<len&&guard++<12){
     raw+=Suffixes[NextInt(Suffixes.Length)];
    }
    var trimmed=raw[..len];
    if(char.IsDigit(trimmed[0]))trimmed='v'+trimmed[1..];
    trimmed=MatchCase(trimmed,upperStart);
    if(Reserved.Contains(trimmed)||used.Contains(trimmed)){
     var chars=trimmed.ToCharArray();
     for(int attempt=0;attempt<26;attempt++){
      chars[^1]=(char)('a'+((chars[^1]-'a'+attempt+1)%26));
      var cand=new string(chars);
      if(!Reserved.Contains(cand)&&!used.Contains(cand)){trimmed=cand;break;}
     }
    }
    chosen=trimmed;
   }
   used.Add(chosen);
   mapping[orig]=chosen;
  }
  return mapping;
 }

 static string MatchCase(string word,bool upperFirst){
  if(word.Length==0)return word;
  return (upperFirst?char.ToUpperInvariant(word[0]):char.ToLowerInvariant(word[0]))+word[1..];
 }

 public static string Apply(string? text,Dictionary<string,string> mapping){
  if(string.IsNullOrEmpty(text)||mapping.Count==0)return text??"";
  // Single-pass longest-first regex avoids any chaining / double-replacement bug.
  var keys=mapping.Keys.OrderByDescending(k=>k.Length).Select(Regex.Escape);
  var pattern=$"(?<![A-Za-z0-9_])(?:{string.Join('|',keys)})(?![A-Za-z0-9_])";
  return Regex.Replace(text,pattern,m=>mapping.TryGetValue(m.Value,out var rep)?rep:m.Value,RegexOptions.CultureInvariant);
 }

 public static void ApplyInPlace(SimActivity clone,Random? rng=null){
  if(clone.RenameIdentifiers.Count==0)return;
  var mapping=BuildMapping(clone.RenameIdentifiers,rng);
  clone.App.Code=Apply(clone.App.Code,mapping);
  clone.Environment.Reference=Apply(clone.Environment.Reference,mapping);
  clone.App.Instructions=Apply(clone.App.Instructions,mapping);
  clone.Environment.Welcome=Apply(clone.Environment.Welcome,mapping);
  foreach(var g in clone.App.Goals){
   g.Title=Apply(g.Title,mapping);
   g.Expected=Apply(g.Expected,mapping);
   foreach(var tc in g.TestCases){
    tc.Input=Apply(tc.Input,mapping);
    tc.Expected=Apply(tc.Expected,mapping);
   }
  }
 }
}

/// <summary>
/// Flexible per-student dynamic replacement engine supporting BOTH Code (.rayatcode) and Terminal (.rayatterm):
/// - identifier: readable same-length English identifier (avoids C++/Python keywords &amp; collisions)
/// - filename: safe virtual filename/folder replacement preserving file extension (.txt, .conf, .log, ...)
/// - ip: valid IPv4 replacement that shifts the 3rd octet identically across sibling IPs in the same /24 subnet
///   so Router interfaces, routes, and ping checks stay 100% consistent per student
/// - options: explicit author-supplied replacement pool
/// Uses single-pass longest-first regex so rules never chain or corrupt each other.
/// </summary>
public static class SimDynamicPersonalizer {
 static readonly Regex IdentRx=new("^[A-Za-z_][A-Za-z0-9_]{0,47}$",RegexOptions.Compiled);
 static readonly Regex FileNameRx=new(@"^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$",RegexOptions.Compiled);
 static readonly string[] FileStems=["report","audit","notes","trace","packet","record","output","backup","draft","ledger","summary","check","status","config","sample","alpha","bravo","delta","sigma","vault"];
 static readonly HashSet<string> Reserved=new(StringComparer.OrdinalIgnoreCase){
  "auto","bool","break","case","char","class","const","continue","default","do","double","else","enum","extern","false","float","for","goto","if","inline","int","long","main","namespace","new","nullptr","private","protected","public","return","short","signed","sizeof","static","string","struct","switch","template","this","true","typedef","typename","union","unsigned","using","void","volatile","while","std","cout","cin","cerr","endl","include","vector","map","set",
  "and","as","assert","async","await","def","del","elif","except","finally","from","global","import","in","is","lambda","nonlocal","none","not","or","pass","raise","try","with","yield","print","input","range","len","str","list","dict","tuple","self"
 };

 public static string ResolveKind(string target,string? explicitKind,IReadOnlyList<string> opts){
  var k=(explicitKind??"").Trim().ToLowerInvariant();
  if(k is "identifier" or "filename" or "ip" or "options")return k;
  if(opts.Count>0)return "options";
  if(SimRules.Ipv4(target))return "ip";
  if(target.Contains('.')&&FileNameRx.IsMatch(target)&&!target.Contains(".."))return "filename";
  if(IdentRx.IsMatch(target)&&!Reserved.Contains(target))return "identifier";
  return "token";
 }

 public static List<string> Validate(List<SimDynamicRule>? rules){
  if(rules==null)return[];
  var errors=new List<string>();
  if(rules.Count>32)errors.Add("الحد الأقصى لقواعد التبديل التلقائي هو 32 قاعدة.");
  var seen=new HashSet<string>(StringComparer.Ordinal);
  foreach(var r in rules){
   if(r==null){errors.Add("قاعدة تبديل فارغة غير صالحة.");continue;}
   var t=(r.Target??"").Trim();
   var rawKind=(r.Kind??"").Trim().ToLowerInvariant();
   if(string.IsNullOrEmpty(t)||t.Length>64||t.Contains('\0')){errors.Add($"النص الأصلي غير صالح: {r.Target}");continue;}
   if(t.Contains("{{FLAG",StringComparison.OrdinalIgnoreCase)){errors.Add("لا يمكن استخدام {{FLAG}} كهدف تبديل.");continue;}
   if(!seen.Add(t)){errors.Add($"النص الأصلي مكرر في قواعد التبديل: {t}");continue;}
   if(rawKind is not("" or "auto" or "identifier" or "filename" or "ip" or "options")){errors.Add($"نوع قاعدة التبديل غير مدعوم ({rawKind}) للعنصر: {t}");continue;}
   var opts=(r.Options??[]).Where(o=>!string.IsNullOrWhiteSpace(o)).Select(o=>o.Trim()).ToList();
   if(opts.Count>32){errors.Add($"الحد الأقصى لعدد البدائل هو 32 للعنصر: {t}");continue;}
   if(opts.Any(o=>o.Length>64||o.Contains('\0')||o.Contains("{{FLAG",StringComparison.OrdinalIgnoreCase))){errors.Add($"أحد البدائل غير صالح للعنصر: {t}");continue;}
   if(rawKind=="identifier"){
    if(!IdentRx.IsMatch(t)||Reserved.Contains(t))errors.Add($"اسم المتغير غير صالح أو كلمة محجوزة: {t}");
    if(opts.Any(o=>!IdentRx.IsMatch(o)||Reserved.Contains(o)))errors.Add($"أحد بدائل المتغير غير صالح أو كلمة محجوزة للعنصر: {t}");
   }else if(rawKind=="filename"){
    if(!FileNameRx.IsMatch(t)||t.Contains(".."))errors.Add($"اسم الملف غير صالح (بدون مسارات أو ..): {t}");
    if(opts.Any(o=>!FileNameRx.IsMatch(o)||o.Contains("..")))errors.Add($"أحد بدائل اسم الملف غير صالح للعنصر: {t}");
   }else if(rawKind=="ip"){
    if(!SimRules.Ipv4(t))errors.Add($"عنوان IPv4 الأصلي غير صالح: {t}");
    if(opts.Any(o=>!SimRules.Ipv4(o)))errors.Add($"أحد بدائل IPv4 غير صالح للعنصر: {t}");
   }else if(rawKind=="options"){
    if(opts.Count==0)errors.Add($"أضف بديلًا واحدًا على الأقل لقاعدة «نص/بدائل»: {t}");
   }
  }
  return errors;
 }

 public static Dictionary<string,string> BuildMapping(IReadOnlyList<SimDynamicRule> rules,Random? rng=null){
  int NextInt(int count)=>rng!=null?rng.Next(count):System.Security.Cryptography.RandomNumberGenerator.GetInt32(count);
  var mapping=new Dictionary<string,string>(StringComparer.Ordinal);
  var usedValues=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  var subnetShifts=new Dictionary<string,int>(StringComparer.Ordinal);
  var usedSubnets=new HashSet<string>(StringComparer.Ordinal);

  foreach(var r in rules){
   var t=(r.Target??"").Trim();
   if(t.Length==0)continue;
   usedValues.Add(t);
  }

  // Group identifier auto-generation (explicit or auto-detected) via SimSameLengthRenamer.
  var autoIdents=rules
   .Select(r=>{var t=(r.Target??"").Trim();var opts=(r.Options??[]).Where(o=>!string.IsNullOrWhiteSpace(o)).Select(o=>o.Trim()).ToList();return(t,kind:ResolveKind(t,r.Kind,opts),opts);})
   .Where(x=>x.t.Length>0&&x.kind=="identifier"&&x.opts.Count==0)
   .Select(x=>x.t)
   .Distinct(StringComparer.Ordinal)
   .ToList();
  if(autoIdents.Count>0){
   var autoMap=SimSameLengthRenamer.BuildMapping(autoIdents,rng);
   foreach(var kv in autoMap){
    mapping[kv.Key]=kv.Value;
    usedValues.Add(kv.Value);
   }
  }

  foreach(var r in rules){
   var t=(r.Target??"").Trim();
   if(t.Length==0||mapping.ContainsKey(t))continue;
   var opts=(r.Options??[]).Where(o=>!string.IsNullOrWhiteSpace(o)).Select(o=>o.Trim()).Distinct(StringComparer.Ordinal).ToList();
   var kind=ResolveKind(t,r.Kind,opts);

   string chosen;
   if(opts.Count>0){
    var pool=opts.Where(o=>!usedValues.Contains(o)||o.Equals(t,StringComparison.Ordinal)).ToList();
    if(pool.Count==0)pool=opts;
    chosen=pool[NextInt(pool.Count)];
   }else if(kind=="filename"){
    var dot=t.LastIndexOf('.');
    var ext=dot>0?t[dot..]:"";
    var stem=t;
    var guard=0;
    do{
     var baseWord=FileStems[NextInt(FileStems.Length)];
     var num=10+NextInt(89);
     stem=$"{baseWord}-{num}{ext}";
     guard++;
    }while(usedValues.Contains(stem)&&guard<40);
    chosen=stem;
   }else if(kind=="ip"&&SimRules.Ipv4(t)){
    var parts=t.Split('.');
    var prefix3=$"{parts[0]}.{parts[1]}.{parts[2]}";
    if(!subnetShifts.TryGetValue(prefix3,out var newThird)){
     var origThird=int.TryParse(parts[2],out var o3)?o3:10;
     var guard=0;
     do{
      newThird=10+NextInt(230); // 10..239 safe non-reserved octet range
      guard++;
     }while((newThird==origThird||usedSubnets.Contains($"{parts[0]}.{parts[1]}.{newThird}"))&&guard<60);
     subnetShifts[prefix3]=newThird;
     usedSubnets.Add($"{parts[0]}.{parts[1]}.{newThird}");
    }
    chosen=$"{parts[0]}.{parts[1]}.{newThird}.{parts[3]}";
   }else if(kind=="token"){
    var cand=t;
    var guard=0;
    do{
     cand=$"{t}-{10+NextInt(89)}";
     guard++;
    }while(usedValues.Contains(cand)&&guard<40);
    chosen=cand;
   }else{
    chosen=t;
   }
   usedValues.Add(chosen);
   mapping[t]=chosen;
  }
  return mapping;
 }

 public static string Apply(string? text,Dictionary<string,string> mapping){
  if(string.IsNullOrEmpty(text)||mapping.Count==0)return text??"";
  var ordered=mapping.Keys.OrderByDescending(k=>k.Length).ToList();
  var parts=new List<string>(ordered.Count);
  foreach(var k in ordered){
   var esc=Regex.Escape(k);
   if(SimRules.Ipv4(k))parts.Add($@"(?<![0-9.]){esc}(?![0-9.])");
   else if(IdentRx.IsMatch(k))parts.Add($@"(?<![A-Za-z0-9_]){esc}(?![A-Za-z0-9_])");
   else parts.Add($@"(?<![A-Za-z0-9_.-]){esc}(?![A-Za-z0-9_.-])");
  }
  var combined=string.Join('|',parts);
  return Regex.Replace(text,combined,m=>mapping.TryGetValue(m.Value,out var rep)?rep:m.Value,RegexOptions.CultureInvariant);
 }

 public static void ApplyInPlace(SimActivity clone,Random? rng=null){
  if(clone.DynamicReplacements.Count==0)return;
  var mapping=BuildMapping(clone.DynamicReplacements,rng);
  if(mapping.Count==0)return;
  // Also rewrite companion /24 network IDs (e.g. 10.10.10.0/24 -> 10.10.84.0/24) in routes & RouteExists goals
  var routeMapping=new Dictionary<string,string>(mapping,StringComparer.Ordinal);
  foreach(var kv in mapping){
   if(SimRules.Ipv4(kv.Key)&&SimRules.Ipv4(kv.Value)){
    var kp=kv.Key.Split('.');var vp=kv.Value.Split('.');
    var srcNet=$"{kp[0]}.{kp[1]}.{kp[2]}.0/24";
    var dstNet=$"{vp[0]}.{vp[1]}.{vp[2]}.0/24";
    routeMapping.TryAdd(srcNet,dstNet);
   }
  }
  var hasPathChange=clone.DynamicReplacements.Any(r=>{
   var t=(r.Target??"").Trim();
   var opts=(r.Options??[]).Where(o=>!string.IsNullOrWhiteSpace(o)).Select(o=>o.Trim()).ToList();
   var k=ResolveKind(t,r.Kind,opts);
   return k is "filename" or "options" or "token"||string.Equals(r.Kind,"auto",StringComparison.OrdinalIgnoreCase);
  });

  clone.App.Code=Apply(clone.App.Code,mapping);
  clone.Environment.Reference=Apply(clone.Environment.Reference,mapping);
  clone.App.Instructions=Apply(clone.App.Instructions,mapping);
  clone.Environment.Welcome=Apply(clone.Environment.Welcome,mapping);

  if(hasPathChange){
   clone.Environment.StartPath=Apply(clone.Environment.StartPath,mapping);
  }
  foreach(var f in clone.Environment.Files){
   if(hasPathChange)f.Path=Apply(f.Path,mapping);
   if(!f.Directory)f.Content=Apply(f.Content,mapping);
  }
  foreach(var d in clone.Environment.Devices){
   foreach(var p in d.Interfaces)p.Address=Apply(p.Address,mapping);
   foreach(var rt in d.Routes){
    rt.Destination=Apply(rt.Destination,routeMapping);
    rt.NextHop=Apply(rt.NextHop,mapping);
   }
  }
  foreach(var g in clone.App.Goals){
   g.Title=Apply(g.Title,mapping);
   if(g.Kind=="RouteExists")g.Path=Apply(g.Path,routeMapping);
   else if(hasPathChange)g.Path=Apply(g.Path,mapping);
   g.Expected=Apply(g.Expected,mapping);
   foreach(var tc in g.TestCases){
    tc.Input=Apply(tc.Input,mapping);
    tc.Expected=Apply(tc.Expected,mapping);
   }
  }
 }
}
