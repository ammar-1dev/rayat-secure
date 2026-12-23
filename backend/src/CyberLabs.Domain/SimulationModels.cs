using System.Net;
using System.Text.RegularExpressions;
namespace CyberLabs.Domain;

// Declarative content only. Documents never contain executable plugin code or host paths.
public class SimEnvironment {
 public int Format {get;set;}=1;
 public string Key {get;set;}="my-environment";
 public string Version {get;set;}="1.0.0";
 public string Name {get;set;}="بيئة جديدة";
 public string Description {get;set;}="";
 public string Engine {get;set;}="Linux";
 public string EngineVersion {get;set;}="1";
 public string Hostname {get;set;}="rayat";
 public string Username {get;set;}="student";
 public string StartPath {get;set;}="/home/student";
 public string Welcome {get;set;}="RayatSecure simulation · isolated educational environment";
 public string Accent {get;set;}="teal";
 public List<string> Commands {get;set;}=[];
 public List<SimFile> Files {get;set;}=[];
 public List<SimDevice> Devices {get;set;}=[];
 public List<SimLink> Links {get;set;}=[];
 /// <summary>Custom engine only: the author's own command catalog. Data, never code.</summary>
 public List<SimCommand> Catalog {get;set;}=[];
 /// <summary>Custom engine only: per-student flags. Empty means a flag-less monitoring lab.</summary>
 public List<SimFlag> Flags {get;set;}=[];
 /// <summary>Reveal the flag only after this many earned points (0 = reveal immediately).</summary>
 public decimal UnlockPoints {get;set;}
 /// <summary>Custom/Arduino: virtual components drawn on the wiring diagram.</summary>
 public List<SimComponent> Components {get;set;}=[];
 /// <summary>Which board skin the UI draws: arduino / esp32. Empty = plain declarative terminal.</summary>
 public string Board {get;set;}="";
 /// <summary>Code engine: programming language used for execution grading (cpp/python). Data only.</summary>
 public string Language {get;set;}="cpp";
 /// <summary>Code engine: hidden model solution used for the CodeMatches text-comparison goal. Never sent to students.</summary>
 public string Reference {get;set;}="";
 /// <summary>Optional per-simulation visual theme, font family, font size, and color overrides.</summary>
 public SimAppearance? Appearance {get;set;}
}
public class SimFile {public string Path {get;set;}="";public string Content {get;set;}="";public bool Directory {get;set;} public string Permissions {get;set;}="644";}
public class SimDevice {public string Name {get;set;}="R1";public List<SimPort> Interfaces {get;set;}=[];public List<SimRoute> Routes {get;set;}=[];}
public class SimPort {public string Name {get;set;}="GigabitEthernet0/0";public string Address {get;set;}="";public bool Up {get;set;}}
public class SimRoute {public string Destination {get;set;}="";public string NextHop {get;set;}="";}
public class SimLink {public string From {get;set;}="";public string FromPort {get;set;}="";public string To {get;set;}="";public string ToPort {get;set;}="";}
public class SimApp {
 public int Format {get;set;}=1;public string Key {get;set;}="my-app";public string Version {get;set;}="1.0.0";public string Name {get;set;}="تطبيق جديد";public string Engine {get;set;}="Linux";
 public string Instructions {get;set;}=""; public List<SimGoal> Goals {get;set;}=[];
 /// <summary>Code engine: the starter code shown in the single editor (max 4000 chars).</summary>
 public string Code {get;set;}="";
}
public class SimGoal {
 public Guid Id {get;set;}=Guid.NewGuid();public string Title {get;set;}="هدف جديد";public string Kind {get;set;}="FileExists";public string Path {get;set;}="";public string Expected {get;set;}="";public string Device {get;set;}="";public string Port {get;set;}="";public string Flag {get;set;}="";
 /// <summary>Custom engine: points this goal contributes toward the unlock threshold.</summary>
 public decimal Points {get;set;}
 /// <summary>Code engine: text-comparison threshold (percent) for the CodeMatches goal.</summary>
 public decimal MinimumPercent {get;set;}
 /// <summary>Code engine: functional test cases for the CodeExecutes goal.</summary>
 public List<SimTestCase> TestCases {get;set;}=[];
}
/// <summary>Code engine: one functional test case (stdin input and expected stdout).</summary>
public class SimTestCase {public string Input {get;set;}="";public string Expected {get;set;}="";}
/// <summary>Code engine: outcome of executing student code against the test cases.</summary>
public class CodeExecutionResult {
 public bool Compiled {get;set;}
 public bool Executed {get;set;}
 public int ExitCode {get;set;}
 public string Stdout {get;set;}="";
 public string Stderr {get;set;}="";
 public string Error {get;set;}="";
 public List<SimTestCaseOutcome> Cases {get;set;}=[];
 public int CasesPassed {get;set;}
 public int CasesTotal {get;set;}
 public decimal Percentage {get;set;}
}
/// <summary>Code engine: one test case outcome.</summary>
public class SimTestCaseOutcome {public string Input {get;set;}="";public string Expected {get;set;}="";public string Actual {get;set;}="";public bool Passed {get;set;}public string Reason {get;set;}="";}
/// <summary>Per-student dynamic replacement rule for Code (same-length variables) and Terminal (filenames, IPs, custom words).</summary>
public class SimDynamicRule {
 public string Target {get;set;}="";
 /// <summary>auto | identifier | filename | ip | options</summary>
 public string Kind {get;set;}="auto";
 /// <summary>Optional author-supplied replacement values. Empty = smart auto-generation per student.</summary>
 public List<string> Options {get;set;}=[];
}
/// <summary>Self-contained AI reference document embedded directly inside unified .rayatterm / .rayatcode packages.</summary>
public class SimEmbeddedReference {
 public const int MaxCharacters=120000;
 public string Title {get;set;}="";
 public string SourceName {get;set;}="";
 public string SourceSha256 {get;set;}="";
 public List<ReferencePage> Pages {get;set;}=[];
 public static List<string> Validate(SimEmbeddedReference? r){
  if(r==null)return[];
  var errors=new List<string>();
  if(string.IsNullOrWhiteSpace(r.Title)||r.Title.Trim().Length>150)errors.Add("عنوان ملف مرجع الذكاء الاصطناعي يجب أن يكون بين 1 و150 محرفًا.");
  if((r.SourceName?.Length??0)>160)errors.Add("اسم ملف مصدر المرجع طويل جدًا.");
  if(!string.IsNullOrEmpty(r.SourceSha256)&&!Regex.IsMatch(r.SourceSha256,"^[a-fA-F0-9]{64}$"))errors.Add("بصمة مصدر المرجع غير صالحة.");
  if(r.Pages==null||r.Pages.Count is <1 or >ReferenceRules.MaxPages)errors.Add("صفحات ملف المرجع يجب أن تكون بين 1 و100 صفحة.");
  else{
   if(r.Pages.Any(p=>p==null||p.Number is <1 or >ReferenceRules.MaxPages||p.Text==null||p.Text.Length>MaxCharacters))errors.Add("إحدى صفحات ملف المرجع غير صالحة أو تتجاوز الحد.");
   else if(r.Pages.Select(p=>p.Number).Distinct().Count()!=r.Pages.Count)errors.Add("أرقام صفحات ملف المرجع مكررة.");
   else if(r.Pages.Sum(p=>(long)p.Text.Length)>MaxCharacters)errors.Add($"إجمالي نص ملف المرجع المدمج يتجاوز {MaxCharacters:N0} محرف.");
   else if(!r.Pages.Any(p=>!string.IsNullOrWhiteSpace(p.Text)))errors.Add("ملف مرجع الذكاء الاصطناعي فارغ.");
  }
  return errors;
 }
}
public class SimActivity {
 public ExternalSimulationPackage? External {get;set;}
 public LocalReferenceLink? ExternalAssistantReference {get;set;}
 /// <summary>Embedded AI reference file carried directly inside the .rayatterm / .rayatcode package.</summary>
 public SimEmbeddedReference? AssistantReference {get;set;}
 public bool ExternalAssistantEnabled {get;set;}
 public bool FlagFreeTraining {get;set;}
 // Existing simulations and older snapshots retain the historical 100% training threshold.
 public decimal ExternalTrainingPassPercentage {get;set;}=100;
 public string ButtonLabel {get;set;}="افتح اللاب";public SimEnvironment Environment {get;set;}=new();public SimApp App {get;set;}=new();
 public int Minutes {get;set;}=20;public string ClockPolicy {get;set;}="Wall";public bool AllowReset {get;set;}=true;public int MaxAttempts {get;set;}=1;
 public List<SimVariable> Variables {get;set;}=[];
 public List<SimVariant> Variants {get;set;}=[];
 /// <summary>Optional identifiers/words in code &amp; instructions auto-renamed per student to readable same-length identifiers.</summary>
 public List<string> RenameIdentifiers {get;set;}=[];
 /// <summary>Flexible per-student replacement rules (same-length identifiers, filenames preserving extension, subnet-safe IPv4, custom options).</summary>
 public List<SimDynamicRule> DynamicReplacements {get;set;}=[];
 public decimal PassPercentage {get;set;}=100;
 /// <summary>When true, manual Submit is blocked until the student reaches PassPercentage (timed exam auto-submit still fires on timeout).</summary>
 public bool RequireCompletion {get;set;}
 /// <summary>Inline Lab simulation controls (mirrored from TestSettings for Practical sections).</summary>
 public bool BlockClipboard {get;set;}
 public bool BindBrowser {get;set;}
 public bool Restricted {get;set;}
 public bool AllowAnswerReview {get;set;}=true;
 public bool AwardFlagOnSuccess {get;set;}
 public int CooldownMinutes {get;set;}
 public List<int> Penalties {get;set;}=[];
}
public class SimulationPackage:Entity {public string? LibraryProfile {get;set;} public bool Shared {get;set;}public Guid OwnerId {get;set;}public string Kind {get;set;}="Environment";public string Name {get;set;}="";public string Engine {get;set;}="Linux";public string Version {get;set;}="1.0.0";public string Document {get;set;}="{}";public int Revision {get;set;}public bool Active {get;set;}=true;public string Mode {get;set;}="Training";}
public class SimulationSession:Entity {
 public Guid OwnerId {get;set;}public Guid? RunId {get;set;}public Guid SectionId {get;set;}public Guid ActivityId {get;set;}public Guid? AttemptId {get;set;}public int Number {get;set;}=1;
 public bool Preview {get;set;}public string Specification {get;set;}="{}";public string State {get;set;}="{}";public string Status {get;set;}="Paused";public DateTime? Deadline {get;set;}
 public DateTime? ActiveSince {get;set;}public DateTime? LeaseUntil {get;set;}public string ClientKey {get;set;}="";public double UsedSeconds {get;set;}public int Revision {get;set;}public Guid? LastRequestId {get;set;}public DateTime? NextCheckAt {get;set;}public DateTime? SubmittedAt {get;set;}public decimal Percentage {get;set;}public bool Passed {get;set;}
}
/// <summary>Bounded, timestamped activity record. Legacy sessions have no reconstructed history.</summary>
public class SimulationEvent:Entity {public Guid SessionId {get;set;}public int Sequence {get;set;}public string Kind {get;set;}="";public string Input {get;set;}="";public string Output {get;set;}="";}
public class SimTranscript {public string Input {get;set;}="";public string Output {get;set;}="";public string Prompt {get;set;}="";}
public class SimState {
 public Dictionary<string,string> ExternalValues {get;set;}=new(StringComparer.Ordinal);
 public ExternalSimulationGrade? ExternalGrade {get;set;}
 /// <summary>Code engine: result of the last functional execution (outcome, exit code, stdout/stderr, per-case outcome).</summary>
 public CodeExecutionResult? CodeResult {get;set;}
 public string RewardFlag {get;set;}="";
 public List<SimFile> Files {get;set;}=[];public string Cwd {get;set;}="/";public string Flag {get;set;}="";public string SubmittedFlag {get;set;}="";
 /// <summary>Custom engine: per-flag injected values (key → value).</summary>
 public Dictionary<string,string> Flags {get;set;}=new(StringComparer.OrdinalIgnoreCase);
 /// <summary>Custom engine: flag keys already solved this attempt (multi-flag submission).</summary>
 public List<string> Solved {get;set;}=[];
 /// <summary>Custom engine: points earned so far, and whether the reveal threshold was crossed.</summary>
 public decimal Earned {get;set;} public bool Unlocked {get;set;}
 /// <summary>Arduino engine: the line-by-line sketch, compile/upload state and virtual board.</summary>
 public List<string> Sketch {get;set;}=[]; public bool Compiled {get;set;} public bool Uploaded {get;set;}
 public List<SimComponent> Components {get;set;}=[];
 /// <summary>Goal ids already credited, so one command cannot award points twice.</summary>
 public List<Guid> Awarded {get;set;}=[];
 /// <summary>Arduino: last value printed by the board's serial monitor (the revealed flag).</summary>
 public string SerialOut {get;set;}="";
 public List<SimDevice> Devices {get;set;}=[];public string Device {get;set;}="";public string Mode {get;set;}="user";public string Interface {get;set;}="";
 public List<SimTranscript> Transcript {get;set;}=[];
 public string PreviousCwd {get;set;}="";
 public Dictionary<string,string> Env {get;set;}=new(StringComparer.Ordinal);
 /// <summary>Code engine: the student's submitted source (max 4000 chars).</summary>
 public string Code {get;set;}="";
 /// <summary>Code engine: revision of the last saved code (optimistic concurrency).</summary>
 public int Revision {get;set;}
 /// <summary>Optional bound browser device id for inline Lab simulations with BindBrowser/Restricted enabled.</summary>
 public Guid? BoundBrowserId {get;set;}
}
public static class SimRules {
 public const int DocumentLimit=512*1024;
 public static readonly string[] LinuxCommands=["help","pwd","ls","ll","cd","cat","tac","nl","head","tail","less","more","mkdir","touch","echo","printf","cp","mv","rm","rmdir","grep","wc","find","chmod","stat","file","tree","sort","uniq","cut","tee","date","whoami","id","groups","uname","hostname","env","printenv","export","which","man","base64","md5sum","sha256sum","strings","ps","ss","netstat","ifconfig","ip","ping","nmap","traceroute","dig","nslookup","arp","route","df","free","uptime","curl","wget","sudo","nano","vi","vim","clear","history","exit"];
 public static readonly string[] WindowsCommands=["help","dir","ls","cd","pwd","type","cat","mkdir","md","touch","echo","copy","cp","move","mv","del","rm","rmdir","rd","chmod","tree","more","head","tail","findstr","wc","sort","whoami","hostname","ver","systeminfo","ipconfig","netstat","tasklist","ping","cls","clear","history","notepad","edit","Get-ChildItem","Get-Content","Set-Content","Add-Content","New-Item","Set-Location","Get-Location","Copy-Item","Move-Item","Remove-Item","Test-Path","Write-Output","Select-String","Get-Process","Get-NetIPAddress","Get-History","Get-Help","Clear-Host","exit"];
 public static readonly string[] RouterCommands=["help","enable","disable","configure","interface","ip","no","shutdown","show","ping","traceroute","do","write","copy","exit","end","clear","history"];
 public static string[] Commands(string engine)=>SimulationAdapters.Find(engine)?.Commands.ToArray()??[];
 /// <summary>Custom engine: the author's catalog plus the builtins.</summary>
 public static string[] Commands(SimEnvironment e)=>e.Engine==CustomEngine.Key
   ? e.Catalog.Select(c=>c.Name).Concat(CustomEngine.Builtins).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
   : Commands(e.Engine);
 static bool Text(string? value,int max,int min=0)=>value!=null&&value.Length>=min&&value.Length<=max&&!value.Contains('\0');
 static bool Key(string? value)=>value!=null&&Regex.IsMatch(value,"^[a-z0-9][a-z0-9._-]{1,63}$");
 public static List<string> Validate(SimEnvironment? e){
  var errors=new List<string>();void C(bool ok,string msg){if(!ok)errors.Add(msg);}
  if(e==null)return["اختر أو أنشئ البيئة المحاكية."];
  C(e.Format==1&&(e.Engine==CustomEngine.Key||SimulationAdapters.Find(e.Engine)?.Version==e.EngineVersion)&&(e.Engine==CodeSimulationEngine.Key||Commands(e).Length>0),"محرك المحاكاة أو إصداره غير مدعوم.");
  C(Key(e.Key)&&Text(e.Version,32,1)&&Text(e.Name,120,2)&&Text(e.Description,4000),"هوية البيئة أو اسمها/إصدارها غير صالح.");
  C(Text(e.Hostname,32,1)&&Regex.IsMatch(e.Hostname??"","^[a-zA-Z0-9_-]+$")&&Text(e.Username,32,1)&&Regex.IsMatch(e.Username??"","^[a-zA-Z0-9_-]+$"),"اسم المستخدم أو المضيف غير صالح.");
  C(Text(e.StartPath,240,1)&&Text(e.Welcome,4000)&&e.Accent is "teal" or "violet" or "blue" or "amber" or "green","المظهر أو مجلد البداية غير صالح.");
  if(e.Files==null||e.Commands==null||e.Devices==null||e.Links==null)return errors.Concat(["قوائم البيئة مطلوبة."]).ToList();
  if(e.Files.Any(f=>f==null||f.Path==null||f.Content==null||f.Permissions==null)||e.Commands.Any(c=>c==null)||e.Devices.Any(d=>d==null||d.Name==null||d.Interfaces==null||d.Routes==null||d.Interfaces.Any(p=>p==null||p.Name==null||p.Address==null)||d.Routes.Any(r=>r==null||r.Destination==null||r.NextHop==null))||e.Links.Any(l=>l==null||l.From==null||l.To==null||l.FromPort==null||l.ToPort==null))return errors.Concat(["حقول ملفات/أجهزة البيئة غير مكتملة."]).ToList();
  C(e.Engine==CodeSimulationEngine.Key
    ? e.Commands.Count<=120&&e.Commands.Distinct(StringComparer.OrdinalIgnoreCase).Count()==e.Commands.Count
    : e.Engine==CustomEngine.Key
      ? e.Commands.Count<=120&&e.Commands.Distinct(StringComparer.OrdinalIgnoreCase).Count()==e.Commands.Count
      : e.Commands.Count is >0 and <=120&&e.Commands.Distinct(StringComparer.OrdinalIgnoreCase).Count()==e.Commands.Count&&e.Commands.All(c=>Commands(e.Engine).Contains(c,StringComparer.OrdinalIgnoreCase))
   ,"اختر أوامر من القدرات المدعومة للمحرك فقط.");
  C(e.Files.Count<=200&&e.Files.All(f=>f!=null&&Text(f.Path,240,1)&&Text(f.Content,32768)&&Regex.IsMatch(f.Permissions??"","^[0-7]{3}$"))&&e.Files.Sum(f=>f?.Content?.Length??0)<=180000,"حدود الملفات:200 ملف/مجلد،32KiB للنص،180 ألف محرف إجمالًا، وصلاحيات من ثلاث خانات.");
  try{var paths=e.Files.Select(f=>SimulationEngine.PathOf(f.Path,"/",e.Engine)).ToList();C(paths.All(p=>p!="/")&&paths.Distinct().Count()==paths.Count,"مسارات الملفات مكررة بعد توحيدها أو تشير إلى الجذر.");var start=SimulationEngine.PathOf(e.StartPath,"/",e.Engine);foreach(var f in e.Files.Where(f=>!f.Directory)){var path=SimulationEngine.PathOf(f.Path,"/",e.Engine);C(!paths.Any(p=>p.StartsWith(path+"/"))&&start!=path&&!start.StartsWith(path+"/"),"ملف مستخدم كأنه مجلد أو مجلد بداية.");}}catch(DomainError ex){errors.Add(ex.Message);}
  C(e.Devices.Count<=16&&e.Links.Count<=32,"حد الشبكة16 جهازًا و32 رابطًا.");
  C(e.Devices.All(d=>d!=null&&Text(d.Name,32,1)&&Regex.IsMatch(d.Name??"","^[a-zA-Z0-9_-]+$")&&d.Interfaces!=null&&d.Interfaces.Count is >0 and <=16&&d.Interfaces.All(p=>p!=null&&Text(p.Name,50,1)&&Regex.IsMatch(p.Name??"","^[a-zA-Z][a-zA-Z0-9/-]+$")&&(p.Address==""||Cidr(p.Address)))&&d.Interfaces.Select(p=>p.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count()==d.Interfaces.Count&&d.Routes!=null&&d.Routes.Count<=32&&d.Routes.All(r=>r!=null&&Cidr(r.Destination)&&Ipv4(r.NextHop))),"أجهزة الشبكة أو الواجهات أو المسارات غير صالحة.");
  C(e.Devices.Select(d=>d.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count()==e.Devices.Count,"أسماء الأجهزة مكررة.");
  C(e.Engine!="Router"||e.Devices.Count>0,"أضف جهاز راوتر واحدًا على الأقل.");
  C(e.Links.All(l=>l!=null&&l.From!=l.To&&e.Devices.Any(d=>d.Name==l.From&&d.Interfaces.Any(p=>p.Name==l.FromPort))&&e.Devices.Any(d=>d.Name==l.To&&d.Interfaces.Any(p=>p.Name==l.ToPort))),"رابط شبكة يشير إلى جهاز/واجهة غير موجودة.");
  if(e.Engine==CustomEngine.Key)ValidateCatalog(e,errors);
  errors.AddRange(SimThemes.Validate(e.Appearance));
  return errors;
 }
 /// <summary>Custom engine: any number of commands and any number of flags, all declared by the author.</summary>
 static void ValidateCatalog(SimEnvironment e,List<string> errors){
  void C(bool ok,string msg){if(!ok)errors.Add(msg);}
  C(e.Catalog!=null&&e.Flags!=null,"قوائم المحرك المرن مطلوبة.");
  if(e.Catalog==null||e.Flags==null)return;
  C(e.Catalog.Count<=200,"الحد 200 أمر في المحاكاة المرنة.");
  C(e.Catalog.All(c=>c!=null&&Text(c.Name,64,1)&&Regex.IsMatch(c.Name,"^[a-zA-Z][a-zA-Z0-9._-]*$")),"أسماء الأوامر: حروف وأرقام ونقطة/شرطة، تبدأ بحرف، حتى 64 محرفًا.");
  C(e.Catalog.Select(c=>c.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count()==e.Catalog.Count,"أسماء الأوامر مكررة.");
  C(e.Catalog.All(c=>!CustomEngine.Builtins.Contains(c.Name,StringComparer.OrdinalIgnoreCase)),"الأوامر help/clear/cls/history محجوزة تلقائيًا؛ لا تعرّفها.");
  C(e.Catalog.All(c=>Text(c.Description,200)&&Text(c.Output,16000)&&c.Arity is >=0 and <=8&&Text(c.ArgPattern,200)),"حقول الأمر (الوصف/الخرج/المعاملات) خارج الحدود.");
  C(e.Catalog.Where(c=>c.ArgPattern.Length>0).All(c=>SafeRegex(c.ArgPattern)),"صيغة معاملات غير صالحة.");
  C(e.Flags.Count<=20,"الحد 20 فلاغًا للمحاكاة.");
  C(e.Flags.Select(f=>f.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count()==e.Flags.Count&&e.Flags.All(f=>Text(f.Key,32,1)&&Regex.IsMatch(f.Key,"^[A-Z][A-Z0-9_]{0,31}$")),"مفتاح الفلاغ: حروف كبيرة وأرقام وشرطة سفلية، فريد، يبدأ بحرف.");
  C(e.Flags.All(f=>Text(f.Title,160,1)&&Text(f.Hint,400)&&Text(f.FilePath,240,1)),"عنوان الفلاغ أو تلميحه أو مساره غير صالح.");
 }
 static bool SafeRegex(string pattern){
  try{_=new Regex(pattern,RegexOptions.CultureInvariant|RegexOptions.NonBacktracking,TimeSpan.FromMilliseconds(50));return true;}catch(ArgumentException){return false;}
 }
 public static List<string> Validate(SimApp? a){
  if(a==null)return["اختر أو أنشئ التطبيق المرتبط بالبيئة."];
  var errors=new List<string>();
  if(a.Format!=1||!Key(a.Key)||!Text(a.Name,120,2)||!Text(a.Version,32,1)||!Text(a.Instructions,12000)||(a.Engine!=CodeSimulationEngine.Key&&Commands(a.Engine).Length==0))errors.Add("بيانات التطبيق أو المحرك غير صالحة.");
  if(a.Goals!=null&&a.Goals.Any(g=>g==null||g.Title==null||g.Kind==null||g.Path==null||g.Expected==null||g.Device==null||g.Port==null))return errors.Concat(["حقول أهداف التطبيق غير مكتملة."]).ToList();
  if(a.Goals==null||a.Goals.Count>30||(a.Engine!=CustomEngine.Key&&a.Goals.Count<1)||a.Goals.Any(g=>g==null||g.Id==Guid.Empty||!Text(g.Title,200,1)||!Text(g.Path,240)||!Text(g.Expected,4000)||!Text(g.Device,32)||!Text(g.Port,50)||g.Kind is not("FileExists" or "FileContains" or "FileEquals" or "Permission" or "Flag" or "RouterAddress" or "RouterUp" or "RouteExists" or "CommandUsed" or "CommandCount" or "Compiled" or "Uploaded" or "PinState" or "SketchHas" or "Points" or "CodeExecutes" or "CodeMatches")))errors.Add("أضف1–30 هدفًا صالحًا.");
  else {if(a.Goals.Any(g=>SimulationAdapters.Find(a.Engine)?.GoalKinds.Contains(g.Kind)!=true))errors.Add("نوع هدف غير مدعوم لهذا المحرك.");if(a.Goals.Select(g=>g.Id).Distinct().Count()!=a.Goals.Count)errors.Add("معرفات الأهداف مكررة.");foreach(var g in a.Goals){if(g.Kind.StartsWith("File")||g.Kind=="Permission"){if(g.Path.Length==0)errors.Add("مسار الملف مطلوب للهدف.");if(a.Engine=="Router")errors.Add("أهداف الملفات ليست لمحرك الراوترات.");}if(g.Kind=="Permission"&&!Regex.IsMatch(g.Expected,"^[0-7]{3}$"))errors.Add("صلاحية الهدف ثلاث خانات ثمانية.");
   if(a.Engine==CustomEngine.Key){
    if(g.Kind=="Flag"){
     if(a.Goals.Count(x=>x.Kind=="Flag")>1&&a.Goals.Any(x=>x.Kind=="Flag"&&x.Flag.Length==0))errors.Add("عند وجود عدة أهداف فلاغ، حدّد مفتاح كل فلاغ.");
    }else if(g.Kind=="CommandUsed"){if(g.Expected.Length==0)errors.Add("هدف CommandUsed يطلب نص الأمر.");}
    else if(g.Kind=="CommandCount"){if(!int.TryParse(g.Expected,out var n)||n<1||n>10000)errors.Add("هدف CommandCount يطلب عددًا موجبًا من الأوامر.");}
    else if(g.Kind is not("Compiled" or "Uploaded" or "PinState" or "SketchHas" or "Points"))errors.Add("نوع هدف غير مدعوم للمحرك المرن: "+g.Kind);
   }if(g.Kind is "RouterAddress" or "RouterUp" or "RouteExists"){if(a.Engine!="Router"||g.Device.Length==0)errors.Add("حدد جهاز هدف الشبكة.");if(g.Kind=="RouterAddress"&&!Cidr(g.Expected)||g.Kind=="RouteExists"&&(!Cidr(g.Path)||!Ipv4(g.Expected)))errors.Add("عنوان/مسار الهدف غير صالح.");}}}
  return errors;
 }
 public static List<string> Validate(SimActivity? a){
  if(a==null)return["اضبط نشاط المحاكاة."];
  if(a.External!=null){
   var externalErrors=new List<string>();
   try{ExternalSimulationPackageReader.Validate(a.External);}catch(FormatException){externalErrors.Add("حزمة المحاكاة الخارجية غير صالحة.");}
   if(!Text(a.ButtonLabel,80,1)||a.Minutes is <1 or >1440||a.MaxAttempts is <1 or >10||a.ClockPolicy is not("Wall" or "Active"))externalErrors.Add("مدة المحاكاة أو محاولاتها أو سياسة الوقت غير صحيحة.");
   if(a.ExternalTrainingPassPercentage is <1 or >100||decimal.Round(a.ExternalTrainingPassPercentage,2)!=a.ExternalTrainingPassPercentage)externalErrors.Add("نسبة نجاح التدريب الخارجي يجب أن تكون من 1 إلى 100 بمنزلتين عشريتين كحد أقصى.");
   if(Json.Write(a).Length>DocumentLimit)externalErrors.Add("تعريف النشاط أكبر من512KiB.");
   return externalErrors;
  }
  var es=Validate(a.Environment).Concat(Validate(a.App)).ToList();
  if(!Text(a.ButtonLabel,80,1)||a.Minutes is <1 or >1440||a.MaxAttempts is <1 or >10||a.ClockPolicy is not("Wall" or "Active"))es.Add("مدة المحاكاة أو محاولاتها أو سياسة الوقت غير صحيحة.");
  if(a.FlagFreeTraining){
   if(a.App?.Goals?.Any(g=>g.Kind=="Flag")==true||a.Environment?.Flags?.Count>0||Json.Write(a.Environment).Contains("{{FLAG",StringComparison.OrdinalIgnoreCase))
    es.Add("التدريب بلا فلاغات: أزل أهداف الفلاغ ومواضع حقنه من محتوى المحاكي قبل الحفظ.");
  }
  if(a.Environment?.Engine!=a.App?.Engine)es.Add("التطبيق والبيئة يحتاجان المحرك نفسه.");
  if(es.Count==0&&a.App!.Goals.Any(g=>(g.Kind is "RouterAddress" or "RouterUp" or "RouteExists")&&!a.Environment!.Devices.Any(d=>d.Name==g.Device&&(g.Kind=="RouteExists"||d.Interfaces.Any(p=>p.Name==g.Port)))))es.Add("هدف يشير إلى جهاز أو منفذ غير موجود.");
  if(es.Count==0&&a.Environment?.Engine==CustomEngine.Key&&a.App!.Goals.Any(g=>g.Kind=="Flag"&&!a.Environment!.Flags.Any(f=>f.Key.Equals(g.Flag,StringComparison.OrdinalIgnoreCase))))es.Add("هدف فلاغ يشير إلى مفتاح غير معرّف في البيئة.");
  if(es.Count==0&&a.Environment?.Engine==CodeSimulationEngine.Key)
  {
   if(!CodeSimulationEngine.IsAllowedLanguage(a.Environment.Language))es.Add("لغة البرمجة غير مسموحة (مسموحة: cpp، python).");
   if((a.App?.Code?.Length??0)>SimulationCodeComparison.MaxCharacters)es.Add("كود البداية كبير جدًا.");
   if(a.App!.Goals.Any(g=>g.Kind!="CodeExecutes"&&g.Kind!="CodeMatches"))es.Add("نوع هدف غير مدعوم في محاكاة البرمجة.");
   var executeGoals=a.App.Goals.Where(g=>g.Kind=="CodeExecutes").ToList();
   foreach(var g in executeGoals)
   {
    if(g.TestCases.Count==0)es.Add("يجب إضافة حالة اختبار واحدة على الأقل لهدف التنفيذ.");
    foreach(var t in g.TestCases)if(t.Expected.Length>4000)es.Add("المخرجات المتوقعة طويلة جدًا.");
   }
   if(executeGoals.Count==0&&!a.App.Goals.Any(g=>g.Kind=="CodeMatches"))es.Add("أضف هدف مقارنة نصية (CodeMatches) أو تنفيذ واحدًا على الأقل.");
   foreach(var g in a.App.Goals.Where(g=>g.Kind=="CodeMatches"))if(g.MinimumPercent<0||g.MinimumPercent>100)es.Add("نسبة التطابق يجب أن تكون بين 0 و100.");
  }
  if(es.Count==0&&Json.Write(a).Length>DocumentLimit)es.Add("تعريف النشاط أكبر من512KiB.");
  es.AddRange(UnifiedSimulationPackageRules.ValidateVariables(a.Variables));
  es.AddRange(UnifiedSimulationPackageRules.ValidateVariants(a.Variants));
  es.AddRange(SimSameLengthRenamer.Validate(a.RenameIdentifiers));
  es.AddRange(SimDynamicPersonalizer.Validate(a.DynamicReplacements));
  es.AddRange(SimEmbeddedReference.Validate(a.AssistantReference));
  if(a.PassPercentage is <1 or >100)es.Add("نسبة النجاح يجب أن تكون بين 1 و100.");
  if(a.CooldownMinutes is <0 or >1440)es.Add("انتظار المحاولة التالية يجب أن يكون بين 0 و1440 دقيقة.");
  if(a.Penalties!=null&&a.Penalties.Any(p=>p is <0 or >90))es.Add("خصومات المحاولات يجب أن تكون بين 0 و90%.");
  return es;
 }
 public static bool Ipv4(string? s)=>IPAddress.TryParse(s,out var ip)&&ip.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork;
 public static bool Cidr(string? s){var parts=(s??"").Split('/');return parts.Length==2&&Ipv4(parts[0])&&int.TryParse(parts[1],out var p)&&p is >=0 and <=32;}
}

public static class SimClock {
 public const int LeaseSeconds=25;
 public static void Settle(SimulationSession s,SimActivity a,DateTime now){
  if(s.ActiveSince is DateTime active){var end=s.LeaseUntil is DateTime lease&&lease<now?lease:now;if(end>active)s.UsedSeconds+=Math.Max(0,(end-active).TotalSeconds);s.ActiveSince=s.LeaseUntil>now&&s.Status=="Open"?now:null;}
  if(s.Status is "Submitted" or "Expired"){s.ActiveSince=null;return;}
  if(Remaining(s,a,now)<=0){s.Status="Expired";s.LeaseUntil=null;s.ActiveSince=null;}
  else if(s.LeaseUntil<=now)s.Status="Paused";
 }
 public static double Remaining(SimulationSession s,SimActivity a,DateTime now){
  if(s.Status=="Expired")return 0;if(s.SubmittedAt is DateTime submitted)now=submitted;
  var used=s.UsedSeconds;if(s.ActiveSince is DateTime active){var end=s.LeaseUntil is DateTime lease&&lease<now?lease:now;used+=Math.Max(0,(end-active).TotalSeconds);}
  var remaining=a.ClockPolicy=="Wall"?(s.CreatedAt.AddMinutes(a.Minutes)-now).TotalSeconds:a.Minutes*60-used;
  if(s.Deadline is DateTime deadline)remaining=Math.Min(remaining,(deadline-now).TotalSeconds);
  return Math.Max(0,remaining);
 }
 public static void Renew(SimulationSession s,SimActivity a,string client,DateTime now){
  Settle(s,a,now);Rules.Require(s.Status is not("Expired" or "Submitted"),"انتهى الوقت المسموح لك أو سُلّمت الجلسة.","SIMULATION_CLOSED",409);
  Rules.Require(s.LeaseUntil==null||s.LeaseUntil<=now||s.ClientKey==client,"المحاكي مفتوح في نافذة أخرى. أغلقها أو انتظر25 ثانية بعد انقطاعها.","SIMULATION_IN_USE",409);
  s.ClientKey=client;s.LeaseUntil=now.AddSeconds(LeaseSeconds);s.ActiveSince=now;s.Status="Open";
 }
 public static void Pause(SimulationSession s,SimActivity a,DateTime now){Settle(s,a,now);s.LeaseUntil=null;s.ActiveSince=null;if(s.Status=="Open")s.Status="Paused";}
}
