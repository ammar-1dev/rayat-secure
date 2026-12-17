using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
namespace CyberLabs.Domain;

public class TaskFlagObjective {
 public bool FlagContentOnly {get;set;}
 public Guid Id {get;set;}=Guid.NewGuid();
 public Guid CatalogSourceId {get;set;}
 public string Key {get;set;}="FLAG1";
 public string Title {get;set;}="فلاغ المرحلة";
 public string Question {get;set;}="";
 public decimal Points {get;set;}
 public bool Required {get;set;}=true;
 public string FlagHash {get;set;}="";
 public string FlagHint {get;set;}="";
 public string? NewFlag {get;set;}
}
public class ManagedTaskSettings {
 public List<Guid> TemplateIds {get;set;}=[];
 public bool Shared {get;set;}
 public List<CatalogTaskChoice> Choices {get;set;}=[];
 public int Minutes {get;set;}=120;
 public string Distribution {get;set;}="Balanced";
 public bool AllowReset {get;set;}=true;
 public int MaxResets {get;set;}=2;
}
public class ManagedTargetTemplate:Entity {
 public string Worker {get;set;}="";
 public string RemoteId {get;set;}="";
 public string Fingerprint {get;set;}="";
 public string Name {get;set;}="";
 public string Runtime {get;set;}="";
 public int MemoryMiB {get;set;}
 public string FlagKeys {get;set;}="[]";
 public string Ports {get;set;}="[]";
 public bool Active {get;set;}
 public DateTime VerifiedAt {get;set;}
}
public class ManagedLabSession:Entity {
 public string? FlagPrefix {get;set;}
 public Guid StudentId {get;set;}
 public Guid RunId {get;set;}
 public Guid SectionId {get;set;}
 public Guid TemplateId {get;set;}
 public Guid? CatalogExerciseId {get;set;}
 public string ExerciseSnapshot {get;set;}="{}";
 public string State {get;set;}="Queued";
 public int Minutes {get;set;}=120;
 public DateTime? ReadyAt {get;set;}
 public DateTime? ExpiresAt {get;set;}
 public DateTime? HardDeadline {get;set;}
 public DateTime UpdatedAt {get;set;}=DateTime.UtcNow;
 public string Detail {get;set;}="";
 public int Resets {get;set;}
 public int Revision {get;set;}
 public string RequestedAction {get;set;}="";
 public DateTime? ActionAt {get;set;}
}
public static partial class ManagedRules {
 public static bool Flexible(Section s)=>s.Flags.Count>0||s.TaskVariants.Any(v=>v.Flags.Count>0)||s.TaskMode=="ManagedEnvironment";
 public static bool FlagKey(string s)=>Regex.IsMatch(s,@"\A[A-Z][A-Z0-9_]{0,31}\z",RegexOptions.CultureInvariant);
 public static string PersonalFlag(string secret,Guid session,Guid flag,string? prefix=null)=>(prefix??"RayatSecure")+"{"+Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret),Encoding.UTF8.GetBytes("managed-r15:"+session.ToString("N")+":"+flag.ToString("N"))))[..32].ToLowerInvariant()+"}";
 public static bool EqualHash(string a,string b)=>a.Length==64&&b.Length==64&&CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(a),Encoding.ASCII.GetBytes(b));
 public static bool Complete(Section s,ISet<Guid> solved){
  if(s.Flags.Count==0)return false;
  return s.Flags.Where(f=>f.Required).All(f=>solved.Contains(f.Id))&&(s.MinimumFlags==0?s.Flags.Where(f=>f.Required).Any():s.Flags.Count(f=>solved.Contains(f.Id))>=s.MinimumFlags);
 }
 public static IEnumerable<string> Validate(Section s,bool publish){
  if(CatalogRules.Shared(s))return CatalogRules.Validate(s,publish);
  var es=new List<string>();void C(bool ok,string text){if(!ok)es.Add(text);}
  if(s.Type!="Task"){C(s.Flags.Count==0,"الفلاغات تخص المهمة فقط.");return es;}
  var lists=new List<List<TaskFlagObjective>>();
  if(s.Flags.Count>0||s.TaskMode=="ManagedEnvironment")lists.Add(s.Flags);
  lists.AddRange(s.TaskVariants.Where(v=>v.Flags.Count>0).Select(v=>v.Flags));
  foreach(var flags in lists){
   C(flags.Count<=20&&(!publish||flags.Count>0),"أضف من 1 إلى 20 فلاغًا للمهمة المرنة.");
   C(flags.All(f=>f.Id!=Guid.Empty)&&flags.Select(f=>f.Id).Distinct().Count()==flags.Count,"معرفات الفلاغات فارغة أو مكررة.");
   C(flags.All(f=>FlagKey(f.Key))&&flags.Select(f=>f.Key).Distinct().Count()==flags.Count,"مفتاح كل فلاغ: حروف إنجليزية كبيرة وأرقام وشرطة سفلية، فريد ويبدأ بحرف.");
   C(flags.All(f=>f.Title.Trim().Length is >0 and <=160&&f.Question.Length<=4000&&f.Points>=0&&f.Points==Math.Round(f.Points,2)&&FlagHints.Valid(f.FlagHint)),"تحقق من أسماء الفلاغات ونقاطها وتلميحاتها.");
   C(flags.Sum(f=>f.Points)==ContentRules.CorePoints(s)||!publish,"مجموع نقاط الفلاغات يجب أن يساوي ميزانية المهمة بعد التدريبات.");
   C(s.MinimumFlags>=0&&s.MinimumFlags<=flags.Count,"عدد الفلاغات اللازم للإكمال غير صالح.");
   C(!publish||flags.Any(f=>f.Required)||s.MinimumFlags>0,"حدد فلاغًا مطلوبًا أو عددًا موجبًا للإكمال.");
   if(publish&&s.TaskMode!="ManagedEnvironment")C(flags.All(f=>f.FlagHash.Length==64),"أدخل قيمة كل فلاغ ثابت قبل النشر.");
  }
  if(s.TaskMode is "LinkPool" or "ZipPool" && s.TaskVariants.Any(v=>v.Flags.Count>0))C(s.TaskVariants.All(v=>v.Flags.Count>0),"عند استخدام الفلاغات المرنة يجب تعريف قائمة فلاغات لكل هدف في المجموعة.");
  C(s.Flags.Count==0||s.TaskMode is "Static" or "ManagedEnvironment","ضع فلاغات مجموعة الروابط/ZIP في القالب المعني، لا في قائمة المهمة العامة.");
  if(s.TaskMode=="ManagedEnvironment"){
   C(s.Managed.Minutes is >=1 and <=1440&&s.Managed.MaxResets is >=0 and <=10,"مدة البيئة أو عدد إعادات الضبط غير صالح.");
   C(s.Managed.Distribution is "Random" or "Balanced","نوع توزيع البيئات غير صالح.");
   C(s.Managed.TemplateIds.Count<=30&&s.Managed.TemplateIds.All(id=>id!=Guid.Empty)&&s.Managed.TemplateIds.Distinct().Count()==s.Managed.TemplateIds.Count,"اختر حتى 30 قالبًا مختلفًا.");
   C(!publish||s.Managed.TemplateIds.Count>0,"اختر قالب بيئة واحدًا على الأقل.");
   C(s.TaskVariants.Count==0&&s.TemplateAssetId==null,"لا تجمع ملفات ZIP أو روابط ثابتة مع البيئة المُدارة في المهمة نفسها.");
  }
  return es;
 }
 public static bool Terminal(string state)=>state is "Expired" or "Stopped" or "Failed";
 public static DateTime Deadline(DateTime ready,int minutes,DateTime? hard)=>hard.HasValue&&hard.Value<ready.AddMinutes(minutes)?hard.Value:ready.AddMinutes(minutes);
}

// Only metadata crosses into the authoring UI. Paths, commands and control keys stay on the trusted worker.
public record AgentTemplateInfo(string Id,string Name,string Runtime,string Fingerprint,int MemoryMiB,string[] FlagKeys,int[] Ports,bool Web);
public record AgentStartRequest(Guid Id,string Template,string Fingerprint,Dictionary<string,string> Flags,int Minutes,DateTime? HardDeadline,int Revision);
public record AgentLeaseRequest(DateTime ReadyAt,DateTime ExpiresAt,int Revision);
public record AgentStatus(Guid Id,string State,string Detail,DateTime? ReadyAt,DateTime? ExpiresAt,string Target,int[] Ports,bool Web,int Revision);
public record AgentGrant(string Url,string Gateway,string CertificateSha256,string Token,string Target,int[] Ports,DateTime ExpiresAt);
public record AgentCommand(int Revision);

public record AgentGrantRequest(Guid Family);
public record AgentAuthorization(Guid[] Families);
