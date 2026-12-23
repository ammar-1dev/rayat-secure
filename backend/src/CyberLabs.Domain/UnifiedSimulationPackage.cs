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
}

/// <summary>
/// Controls whether completing all required tasks reveals a per-session Flag
/// that the learner copies into the verification box inside the simulator to submit.
/// </summary>
public sealed class SimFlagConfig {
 public bool RevealOnTasksComplete {get;set;}
 public string Label {get;set;}="فلاغ التحقق";
 public string Hint {get;set;}="";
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
 public SimFlagConfig? FlagConfig {get;set;}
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
 public SimFlagConfig? FlagConfig {get;set;}
 public string Language {get;set;}="python";
 public string Hostname {get;set;}="lab";
 public string Welcome {get;set;}="اكتب البرنامج الكامل في المحرّر ثم اختبر حلك أو سلّمه.";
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
 SimFlagConfig FlagConfig,
 List<SimVariable> Variables,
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
  }
  return errors;
 }

 public static List<string> ValidateFlagConfig(SimFlagConfig? cfg){
  if(cfg==null)return[];
  var errors=new List<string>();
  if((cfg.Label?.Length??0)>80||(cfg.Label?.Contains('\0')??false))errors.Add("عنوان فلاغ التحقق يتجاوز 80 محرفًا.");
  if((cfg.Hint?.Length??0)>400||(cfg.Hint?.Contains('\0')??false))errors.Add("تلميح فلاغ التحقق يتجاوز 400 محرف.");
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
  errors.AddRange(ValidateFlagConfig(pkg.FlagConfig));

  var appearance=SimThemes.Normalize(pkg.Appearance);
  var flagConfig=new SimFlagConfig{
   RevealOnTasksComplete=pkg.FlagConfig?.RevealOnTasksComplete??false,
   Label=string.IsNullOrWhiteSpace(pkg.FlagConfig?.Label)?"فلاغ التحقق":pkg.FlagConfig!.Label.Trim(),
   Hint=pkg.FlagConfig?.Hint?.Trim()??""
  };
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
   Environment=env,
   App=app,
   Variables=pkg.Variables??[],
   FlagConfig=flagConfig
  };
  var actErrors=SimRules.Validate(activity);
  if(actErrors.Count>0)throw new DomainError("SIMULATION_PACKAGE_INVALID",string.Join("\n",actErrors));

  var warnings=new List<string>();
  if(string.IsNullOrEmpty(appearance.Theme))warnings.Add("لا يحدد الملف ثيمًا افتراضيًا؛ يمكنك اختيار ثيم في الخطوة التالية.");
  if(app.Goals.Any(g=>g.Kind=="Flag")&&!flagConfig.RevealOnTasksComplete)warnings.Add("يتضمن الملف هدف فلاغ تقليديًا يُستخرج من داخل البيئة/الطرفية.");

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
   flagConfig,
   activity.Variables,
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
  errors.AddRange(ValidateFlagConfig(pkg.FlagConfig));

  if(errors.Count>0)throw new DomainError("SIMULATION_PACKAGE_INVALID",string.Join("\n",errors));

  var appearance=SimThemes.Normalize(pkg.Appearance);
  var flagConfig=new SimFlagConfig{
   RevealOnTasksComplete=pkg.FlagConfig?.RevealOnTasksComplete??false,
   Label=string.IsNullOrWhiteSpace(pkg.FlagConfig?.Label)?"فلاغ التحقق":pkg.FlagConfig!.Label.Trim(),
   Hint=pkg.FlagConfig?.Hint?.Trim()??""
  };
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
   Environment=env,
   App=app,
   Variables=pkg.Variables??[],
   FlagConfig=flagConfig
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
   flagConfig,
   activity.Variables,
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
  var flagConfig=activity.FlagConfig??new SimFlagConfig();

  if(activity.Environment.Engine==CodeSimulationEngine.Key){
   var pkg=new UnifiedCodeSimPackage{
    Version=activity.App.Version,
    Name=activity.App.Name,
    Description=description??activity.Environment.Description,
    Tags=cleanTags,
    Appearance=appearance,
    Variables=activity.Variables??[],
    FlagConfig=flagConfig,
    Language=activity.Environment.Language,
    Hostname=activity.Environment.Hostname,
    Welcome=activity.Environment.Welcome,
    Accent=activity.Environment.Accent,
    StarterCode=activity.App.Code,
    ReferenceCode=activity.Environment.Reference,
    Instructions=activity.App.Instructions,
    PassPercentage=100,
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
   FlagConfig=flagConfig,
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
             "description": { "type": "string", "maxLength": 300 }
           }
         }
       },
       "flagConfig": {
         "type": "object",
         "additionalProperties": false,
         "properties": {
           "revealOnTasksComplete": { "type": "boolean" },
           "label": { "type": "string", "maxLength": 80 },
           "hint": { "type": "string", "maxLength": 400 }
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
            "description": { "type": "string", "maxLength": 300 }
          }
        }
      },
      "flagConfig": {
        "type": "object",
        "additionalProperties": false,
        "properties": {
          "revealOnTasksComplete": { "type": "boolean" },
          "label": { "type": "string", "maxLength": 80 },
          "hint": { "type": "string", "maxLength": 400 }
        }
      },
      "environment": { "type": "object", "description": "SimEnvironment (engine MUST be Linux, Windows, Router, or Custom — never Code)." },
      "app": { "type": "object", "description": "SimApp (matching engine, instructions, and goals checklist)." }
    }
  }
  """;
 }
}
