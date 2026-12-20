using System.Text.Json;
namespace CyberLabs.Domain;
public static class Json { public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web); public static string Write<T>(T x)=>JsonSerializer.Serialize(x,Options); public static T Read<T>(string x)=>JsonSerializer.Deserialize<T>(x,Options)!; }
public class Entity { public Guid Id {get;set;}=Guid.NewGuid(); public DateTime CreatedAt {get;set;}=DateTime.UtcNow; }
public class User:Entity { public string? Email {get;set;} public Guid? AvatarAssetId {get;set;} public Guid? BackgroundId {get;set;} public string Username {get;set;}=""; public string FullName {get;set;}=""; public string? UniversityId {get;set;} public int AcademicYear {get;set;}=1; public string StudyProgram {get;set;}="Bachelor"; public string PasswordHash {get;set;}=""; public string Role {get;set;}="Student"; public string Approval {get;set;}="Pending"; public bool Active {get;set;}=true; public bool Catalog {get;set;} public int AuthVersion {get;set;} public bool MustChangePassword {get;set;} }
public class Session:Entity { public Guid? BrowserId {get;set;}  public Guid UserId {get;set;} public Guid Family {get;set;}=Guid.NewGuid(); public string Hash {get;set;}=""; public DateTime ExpiresAt {get;set;} public bool Revoked {get;set;} }
public class Audit:Entity { public Guid? ActorId {get;set;} public string Action {get;set;}=""; public string Target {get;set;}=""; public string Detail {get;set;}=""; }
public class Lab:Entity { [System.Text.Json.Serialization.JsonIgnore] public string? VerificationSecret {get;set;}  public string Name {get;set;}=""; public string Description {get;set;}=""; public string Kind {get;set;}="Mixed"; public decimal TotalPoints {get;set;}=100; public int Minutes {get;set;}=30; public Guid CreatorId {get;set;} public bool Published {get;set;} public bool Archived {get;set;} public DateTime? FirstPublishedAt {get;set;} public string Definition {get;set;}="{}"; public int Revision {get;set;} public Guid? RoomId {get;set;} }
public class Collection:Entity { public string Kind {get;set;}="Path"; public string Name {get;set;}=""; public string Description {get;set;}=""; public bool Active {get;set;}=true; }
public class CollectionLab { public Guid CollectionId {get;set;} public Guid LabId {get;set;} }
public class Room:Entity { public int DurationMinutes {get;set;}=120; public string LabOrder {get;set;}="Free"; public bool BindBrowser {get;set;} public Guid DoctorId {get;set;} public string Name {get;set;}=""; public string Status {get;set;}="Draft"; public bool ShowTopThree {get;set;}=true; public string? CodeHash {get;set;} public DateTime? StartedAt {get;set;} public DateTime? ExpiresAt {get;set;} public DateTime? ClosedAt {get;set;} }
public class RoomLab { public Guid RoomId {get;set;} public Guid LabId {get;set;} public int Position {get;set;} }
public class Member { public Guid? BoundBrowserId {get;set;} public bool SelectedDirectly {get;set;}=true; public Guid RoomId {get;set;} public Guid StudentId {get;set;} public DateTime? JoinedAt {get;set;} }
public class Run:Entity { public string CompletionReason {get;set;}=""; public Guid StudentId {get;set;} public Guid LabId {get;set;} public Guid? RoomId {get;set;} public DateTime? FinishedAt {get;set;} public decimal Points {get;set;} public string Progress {get;set;}="{}"; }
public class Attempt:Entity { public bool? Timed {get;set;} public bool RequireAllAnswers {get;set;} [System.Text.Json.Serialization.JsonIgnore] public string ArchiveEvidence {get;set;}="{}"; public string ReviewQuestionIds {get;set;}="[]"; public Guid? CurrentQuestionId {get;set;} public bool TrackingLost{get;set;} public bool Restricted{get;set;} public bool SplitView{get;set;} public bool BlockClipboard{get;set;} public Guid? BrowserId{get;set;} public DateTime? TrackingAt{get;set;} public DateTime? HoldUntilUtc{get;set;} public string HoldDecision{get;set;}="None"; public Guid? LastWarningId{get;set;} public int WarningCount{get;set;}  public string SavedAnswers {get;set;}="{}"; public DateTime? LastSavedAt {get;set;} public Guid RunId {get;set;} public Guid SectionId {get;set;} public int Number {get;set;} public DateTime ExpiresAt {get;set;} public DateTime? SubmittedAt {get;set;} public string Questions {get;set;}="[]"; public string Answers {get;set;}="{}"; public bool Passed {get;set;} public decimal Percentage {get;set;} public decimal AwardedPoints {get;set;} }
public class Achievement:Entity { public string Scope {get;set;}="Platform"; public Guid? ScopeId {get;set;} public Guid? BadgeAssetId {get;set;} public string Name {get;set;}=""; public string Description {get;set;}=""; public string Rule {get;set;}="Labs"; public int Threshold {get;set;}=1; public bool Active {get;set;}=true; }
public class Award:Entity { public Guid StudentId {get;set;} public Guid AchievementId {get;set;} public string Evidence {get;set;}=""; }
public class IdentityRequest:Entity { public Guid StudentId {get;set;} public string UniversityId {get;set;}=""; public string StudyProgram {get;set;}="Bachelor"; public int AcademicYear {get;set;} public string Status {get;set;}="Pending"; }
/// <summary>
/// Editable lab metadata. Everything here is stored inside the existing jsonb
/// Labs.Definition column, so no database migration is needed for the Content Studio.
/// </summary>
public class Definition {
 public List<Module> Modules {get;set;}=[]; public Section? FinalTest {get;set;}
 public Guid? CoverAssetId {get;set;}
 public string Difficulty {get;set;}="Beginner";
 public List<string> Skills {get;set;}=[];
 public List<Guid> Prerequisites {get;set;}=[];
 public string Objectives {get;set;}="";
 public string Tools {get;set;}="";
 public string Notes {get;set;}="";
 public LocalAssistantSettings? Assistant {get;set;}
 public IEnumerable<Section> Sections()=>Modules.SelectMany(m=>m.Sections).Concat(FinalTest is null?[]:new[]{FinalTest});
 /// <summary>Every image reference in the lab, used for validation and read authorization.</summary>
 public IEnumerable<Guid> ImageAssets(){
  if(CoverAssetId is Guid cover)yield return cover;
  foreach(var s in Sections()){
   if(s.ImageAssetId is Guid si)yield return si;
   foreach(var q in s.Questions){
    if(q.ImageAssetId is Guid qi)yield return qi;
    foreach(var o in q.Options)if(o.ImageAssetId is Guid oi)yield return oi;
   }
  }
 }
}
public class Module { public Guid Id {get;set;}=Guid.NewGuid(); public string Name {get;set;}="وحدة جديدة"; public decimal Points {get;set;}=100; public List<Section> Sections {get;set;}=[]; }
public class TaskVariant { public bool FlagContentOnly {get;set;} public List<TaskFlagObjective> Flags {get;set;}=[]; public string FlagHint {get;set;}=""; public string Url {get;set;}=""; public Guid Id {get;set;}=Guid.NewGuid(); public Guid AssetId {get;set;} public string Name {get;set;}=""; public string Sha256 {get;set;}=""; public long Bytes {get;set;} public string FlagHash {get;set;}=""; public string? NewFlag {get;set;} public string? ExpectedSha256 {get;set;} }
public class Section { public List<TaskFlagObjective> Flags {get;set;}=[]; public int MinimumFlags {get;set;} public bool SequentialFlags {get;set;} public ManagedTaskSettings Managed {get;set;}=new(); public SimActivity? Simulation {get;set;} public string FlagHint {get;set;}=""; public Guid? ImageAssetId {get;set;} public List<TaskVariant> TaskVariants {get;set;}=[]; public List<Clarification> Clarifications {get;set;}=[]; public int ExpectedMinutes {get;set;} public List<ContentBlock> Blocks {get;set;}=[]; public List<PracticeQuestion> Practice {get;set;}=[]; public string TaskMode {get;set;}="Static"; public Guid? TemplateAssetId {get;set;} public string? NewFlag {get;set;} public Guid Id {get;set;}=Guid.NewGuid(); public string Title {get;set;}="قسم جديد"; public string TitleEn {get;set;}=""; public string Type {get;set;}="Explanation"; public decimal Points {get;set;}=10; public string Content {get;set;}=""; public string ContentEn {get;set;}=""; public string FlagHash {get;set;}=""; public TestSettings Test {get;set;}=new(); public List<Question> Questions {get;set;}=[]; }
public class TestSettings { public bool AwardFlagOnSuccess {get;set;} public bool? Timed {get;set;} public bool RequireAllAnswers {get;set;} public bool AllowAnswerReview {get;set;}=true; public bool BindBrowser {get;set;} public bool Restricted {get;set;} public bool SplitView {get;set;} public bool BlockClipboard {get;set;}  public int Minutes {get;set;}=15; public int Count {get;set;}=1; public int Attempts {get;set;}=3; public int CooldownMinutes {get;set;} public decimal PassPercentage {get;set;}=70; public List<int> Penalties {get;set;}=[0,10,20]; }
public class Question { public Guid? ImageAssetId {get;set;} public int OptionsToShow {get;set;} public Guid Id {get;set;}=Guid.NewGuid(); public string Text {get;set;}=""; public string TextAr {get;set;}=""; public string Type {get;set;}="SingleChoice"; public decimal Weight {get;set;}=1; public string Guidance {get;set;}=""; public List<Option> Options {get;set;}=[]; }
public class Option { public Guid? ImageAssetId {get;set;} public Guid Id {get;set;}=Guid.NewGuid(); public string Text {get;set;}=""; public string TextAr {get;set;}=""; public bool Correct {get;set;} }
public class DomainError(string code,string message,int status=400,DateTime? retryAt=null):Exception(message) { public DateTime? RetryAt {get;}=retryAt; public string Code {get;}=code; public int Status {get;}=status; }
public class Enrollment { public Guid StudentId {get;set;} public Guid LabId {get;set;} public DateTime EnrolledAt {get;set;}=DateTime.UtcNow; }
public static class Rules {
 public static void Require(bool yes,string message,string code="VALIDATION_ERROR",int status=400) { if(!yes)throw new DomainError(code,message,status); }
 public static void Password(string x)=>Require(x.Length is >=12 and <=128 && x.Any(char.IsUpper)&&x.Any(char.IsLower)&&x.Any(char.IsDigit),"كلمة المرور: 12–128 محرفًا، مع حرف كبير وصغير ورقم.");
 public static List<string> Validate(Lab lab, Definition d,bool publish,bool allowIncompleteBudget=false) {
 var errors=new List<string>(); void Check(bool v,string s){if(!v)errors.Add(s);}
 Check(lab.Name.Trim().Length is >=3 and <=160,"اسم اللاب من 3 إلى 160 محرفًا."); Check(lab.Description.Length<=4000,"الوصف طويل.");Check(lab.TotalPoints>0&&lab.TotalPoints<=100000,"النقاط خارج الحدود.");Check(lab.Minutes is >=1 and <=1440,"الوقت غير صحيح.");
 Check(lab.Kind is "Mixed" or "Exam","نوع اللاب غير صحيح."); Check(d.Modules.Count<=30,"الحد 30 وحدة.");
 if(lab.Kind=="Exam")Check(d.Modules.Count==0 && d.FinalTest!=null,"Exam يتطلب اختبارًا نهائيًا فقط.");
 if(publish&&lab.Kind=="Mixed")Check(d.Modules.Count>0,"أضف وحدة واحدة على الأقل.");
 Check(d.Modules.Select(x=>x.Id).Distinct().Count()==d.Modules.Count,"معرّفات الوحدات مكررة.");
 var secs=d.Sections().ToList();Check(secs.Count<=200,"الحد 200 قسم.");Check(secs.Select(s=>s.Id).Distinct().Count()==secs.Count,"معرّفات الأقسام مكررة.");
 if(d.FinalTest!=null)Check(d.FinalTest.Type is "SectionTest" or "Practical","النهائي يجب أن يكون اختبارًا.");
 foreach(var m in d.Modules){Check(m.Name.Trim().Length is >0 and <=160,"اسم الوحدة مطلوب.");Check(m.Points>=0,"نقاط الوحدة لا يمكن أن تكون سالبة."); if(publish)Check(m.Sections.Count>0,$"الوحدة «{m.Name}»: أضف قسمًا واحدًا على الأقل.");}
 if(!allowIncompleteBudget)errors.AddRange(PointBudgets.Inspect(lab,d).Where(x=>x.Used>x.Allowed||(publish&&x.Used!=x.Allowed)).Select(x=>x.Message));
 foreach(var s in secs){
 Check(s.Title.Trim().Length is >0 and <=160,"عنوان القسم مطلوب.");Check(s.Points>=0,"النقاط لا يمكن أن تكون سالبة.");Check(s.Content.Length<=50000,"المحتوى طويل جدًا."); Check(s.Type is "Explanation" or "SectionTest" or "Task" or "Practical","نوع القسم غير صحيح.");
 if(publish&&s.Type=="Explanation")Check(RichTextContent.HasText(s.Content)||s.Blocks.Count>0,"الشرح فارغ.");
 if(s.Type=="Task"&&publish&&s.TaskMode=="Static"&&s.Flags.Count==0)Check(s.FlagHash.Length==64,"أدخل علم المهمة.");
 if(s.Type is not("SectionTest" or "Practical"))continue;var t=s.Test;
 Check(t.Attempts is >=1 and <=10 && t.CooldownMinutes is >=0 and <=1440 && t.Minutes is >=1 and <=1440,"إعدادات المحاولات أو الوقت غير صحيحة.");
 Check(t.Penalties.Count==t.Attempts && t.Penalties.FirstOrDefault()==0 && t.Penalties.All(p=>p>=0&&p<=90) && t.Penalties.SequenceEqual(t.Penalties.Order()),"الخصومات: تبدأ بصفر، تصاعدية، 0–90، وعددها يساوي المحاولات.");
 Check(t.PassPercentage is >0 and <=100 && t.Count>0,"نسبة النجاح وعدد الأسئلة غير صحيحين.");
 if(s.Type=="Practical"){errors.AddRange(SimRules.Validate(s.Simulation));Check(s.Practice.Count==0&&s.Questions.Count==0&&s.Clarifications.Count==0,"التقييم العملي لا يجمع بنك أسئلة أو تدريبات أو توضيحات تكشف الحل.");continue;}
 if(publish)Check(t.Count<=s.Questions.Count,"بنك الأسئلة أصغر من العدد المطلوب.");Check(s.Questions.Count<=200,"الحد 200 سؤال لكل اختبار.");Check(s.Questions.Select(q=>q.Id).Distinct().Count()==s.Questions.Count,"معرّفات الأسئلة مكررة.");
 foreach(var q in s.Questions){Check(q.Text.Trim().Length is >0 and <=4000&&q.Weight>0&&q.Weight<=1000,"نص السؤال أو وزنه غير صحيح.");Check(q.Type is "TrueFalse" or "SingleChoice" or "MultipleChoice","نوع السؤال غير صحيح.");Check(q.Options.Count is >=2 and <=12&&q.Options.All(o=>o.Text.Trim().Length is >0 and <=1000),"أضف من 2 إلى 12 خيارًا غير فارغ.");Check(q.Options.Select(o=>o.Id).Distinct().Count()==q.Options.Count,"خيارات مكررة.");var n=q.Options.Count(o=>o.Correct);Check(n>0&&(q.Type=="MultipleChoice"||n==1),"حدّد الإجابات الصحيحة.");if(q.Type=="TrueFalse")Check(q.Options.Count==2,"صح/خطأ يتطلب خيارين.");}
 }
 errors.AddRange(ReferenceRules.Validate(d,publish));
 errors.AddRange(ContentRules.Validate(lab,d,publish,allowIncompleteBudget));
 return errors.Distinct().ToList();
 }
 public static (decimal percentage,decimal points,bool passed) Grade(Section s,List<Question> questions,Dictionary<Guid,List<Guid>> answers,int attempt,bool timedOut=false){
 decimal possible=questions.Sum(q=>q.Weight);Require(possible>0,"لا توجد أسئلة صالحة.");
 decimal score=questions.Where(q=>answers.TryGetValue(q.Id,out var a)&&a.Distinct().Order().SequenceEqual(q.Options.Where(o=>o.Correct).Select(o=>o.Id).Order())).Sum(q=>q.Weight);
 var percent=Math.Round(100*score/possible,2);var passed=!timedOut&&percent>=s.Test.PassPercentage;
 return(percent,passed?Math.Round(ContentRules.CorePoints(s)*(100-s.Test.Penalties[attempt-1])/100,2):0,passed);
 }
}
