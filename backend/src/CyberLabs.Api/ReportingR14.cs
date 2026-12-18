using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using CyberLabs.Domain;
namespace CyberLabs.Api;

public sealed class ReportRequestR14 {
 public string Dataset {get;set;}="students";
 public List<string> Columns {get;set;}=["fullName","universityId","username","program","year","groups"];
 public string Format {get;set;}="xlsx";
 public string Layout {get;set;}="combined";
 public string Title {get;set;}="";
 public string Institution {get;set;}="";
 public List<Guid> RoomIds {get;set;}=[];
 public List<Guid> GroupIds {get;set;}=[];
 public List<Guid> StudentIds {get;set;}=[];
 public List<Guid> LabIds {get;set;}=[];
 public string Search {get;set;}="";
 public string Program {get;set;}="";
 public int? Year {get;set;}
 public string StudentState {get;set;}="all";
 public string Outcome {get;set;}="all";
 public string Scope {get;set;}="all";
 public string RunState {get;set;}="all";
 public string RoomState {get;set;}="all";
 public string AttemptPolicy {get;set;}="all";
 public bool IncludeArchivedGroups {get;set;}
 public string FromDate {get;set;}="";
 public string ToDate {get;set;}="";
 public string SortBy {get;set;}="";
 public bool Descending {get;set;}
 public string Paper {get;set;}="A4";
 public bool Landscape {get;set;}=true;
 public Guid RequestId {get;set;}
}
public sealed record ReportColumnR14(string Key,string Label,string Type="text",bool AdminOnly=false);
public sealed record ReportDatasetR14(string Key,string Label,string Description,string DateMeaning,List<ReportColumnR14> Columns,string[] Defaults,bool Rooms=false,bool Groups=false,bool Students=false,bool Labs=false,bool People=false);
public sealed record ReportPersonR14(Guid Id,string FullName,string UniversityId,string Username,string Program,int Year,bool Active,string Approval,DateTime CreatedAt,string Email);
public sealed record ReportOptionR14(string Text,bool Selected,bool Correct,Guid? ImageAssetId);
public sealed record ReportQuestionR14(Guid Id,string Text,string Type,decimal Weight,decimal EarnedWeight,bool Correct,bool Answered,string VerdictSource,List<ReportOptionR14> Options,Guid? ImageAssetId);
public sealed record ReportAttemptR14(Guid Id,Guid RunId,Guid? RoomId,string Lab,string Room,string Section,int Number,DateTime CreatedAt,DateTime SubmittedAt,DateTime ExpiresAt,bool Passed,decimal Percentage,decimal AwardedPoints,decimal RunPoints,decimal LabPoints,int Warnings,List<ReportQuestionR14> Questions,List<string> Notes,string RoomCreator="");
public sealed class ReportStudentArchiveR14 {
 public Guid StudentId {get;set;}
 public Dictionary<string,string> Identity {get;set;}=[];
 public List<ReportAttemptR14> Attempts {get;set;}=[];
 public List<DetailedReportLab> Labs {get;set;}=[];
}
public sealed record ReportRoomContextR14(string Name,string Creator);
public sealed class ReportSnapshotR14 {
 public int Format {get;set;}=1;
 public DateTime SnapshotAt {get;set;}=DateTime.UtcNow;
 public string Title {get;set;}="";
 public string Institution {get;set;}="";
 public string Dataset {get;set;}="";
 public byte[] LogoPng {get;set;}=[];
 public List<ReportRoomContextR14> RoomContexts {get;set;}=[];
 public string Filters {get;set;}="";
 public List<ReportColumnR14> Columns {get;set;}=[];
 public List<Dictionary<string,string>> Rows {get;set;}=[];
 public List<ReportStudentArchiveR14> Students {get;set;}=[];
 public List<Guid> ScopeRooms {get;set;}=[];
 public bool RequiresAdmin {get;set;}
 public List<string> Notes {get;set;}=[];
 public int QuestionCount=>Students.Sum(s=>s.Attempts.Sum(a=>a.Questions.Count)+s.Labs.Sum(l=>l.Attempts.Sum(a=>a.Questions.Count)));
}
public static class ReportingR14 {
 public const int MaxRows=5000,MaxStudents=250,MaxQuestions=10000,MaxCharacters=4000000,MaxImageCount=64;
 public const long MaxFileBytes=64L*1024*1024,MaxSourceImageBytes=16L*1024*1024,MaxCacheBytes=512L*1024*1024;
 public static readonly TimeSpan Lifetime=TimeSpan.FromHours(6);
 static ReportColumnR14 C(string key,string label,string type="text",bool admin=false)=>new(key,label,type,admin);
 static readonly List<ReportColumnR14> Person=[C("fullName","اسم الطالب"),C("universityId","الرقم الجامعي"),C("username","اسم المستخدم"),C("program","البرنامج"),C("year","السنة","number"),C("active","حالة الحساب"),C("approval","الاعتماد"),C("email","البريد الإلكتروني","text",true),C("groups","المجموعات الحالية")];
 static List<ReportColumnR14> With(params ReportColumnR14[] extra)=>[..Person,..extra];
 public static readonly List<ReportDatasetR14> Datasets=[
  new("students","بيانات الطلاب","صف واحد لكل طالب، مع دمج المجموعات دون تكرار. لا كلمات مرور أو مفاتيح أو بيانات جلسات.","تاريخ إنشاء حساب الطالب",With(C("groupCount","عدد المجموعات","number"),C("createdAt","إنشاء الحساب UTC")),["fullName","universityId","username","program","year","groups"],true,true,true,false,true),
  new("groups","المجموعات","بيانات المجموعات ومالكها وأعداد الأعضاء؛ عرض المجموعة لا يمنح تعديلها.","آخر تحديث للمجموعة",[C("group","المجموعة"),C("owner","مالك المجموعة"),C("ownerRole","دور المالك"),C("members","عدد الأعضاء","number"),C("revision","الإصدار","number"),C("updatedAt","آخر تحديث UTC"),C("archived","الحالة")],["group","owner","members","revision","updatedAt"],false,true),
  new("memberships","أعضاء المجموعات","صف لكل علاقة طالب–مجموعة؛ التكرار بين مجموعات مختلفة مقصود، وليس تكرارًا داخل المجموعة.","آخر تحديث للمجموعة",With(C("group","المجموعة"),C("owner","مالك المجموعة"),C("revision","إصدار المجموعة","number")),["fullName","universityId","username","group","owner","program","year"],true,true,true,false,true),
  new("rooms","الغرف","الغرف المسموح لك بها، مع الجمهور المثبت والمجموعات بأسمائها المحفوظة وقت الاستهداف.","تاريخ إنشاء الغرفة",[C("room","الغرفة"),C("owner","مسؤول الغرفة"),C("status","حالة الغرفة"),C("targeted","المستهدفون","number"),C("joined","المنضمون","number"),C("labs","اللابات"),C("targetGroups","مجموعات الاستهداف المحفوظة"),C("startedAt","البدء UTC"),C("expiresAt","الانتهاء UTC"),C("closedAt","الإغلاق UTC"),C("createdAt","الإنشاء UTC")],["room","owner","status","targeted","joined","startedAt","expiresAt"],true,true),
  new("room-members","طلاب الغرف","من قائمة أعضاء الغرفة المثبتة، بما في ذلك من لم ينضم بعد؛ لا نعيد توسعتها من المجموعات الحالية.","تاريخ إنشاء الغرفة",With(C("room","الغرفة"),C("owner","مسؤول الغرفة"),C("joinedAt","الانضمام UTC"),C("invitation","طريقة الاستهداف"),C("targetGroups","مجموعات استهداف الغرفة المحفوظة")),["fullName","universityId","username","room","joinedAt","invitation"],true,true,true,false,true),
  new("results","نتائج التشغيلات","الدرجة المحفوظة للاب، منفصلة عن النسبة الخام لمحاولة اختبار واحدة. للدكتور غرفه فقط.","تاريخ بدء تشغيل اللاب",With(C("room","الغرفة"),C("lab","اللاب"),C("kind","نوع اللاب"),C("points","نقاط اللاب المحفوظة","number"),C("labPoints","حد نقاط اللاب","number"),C("status","حالة التشغيل"),C("reason","سبب الإكمال"),C("createdAt","البدء UTC"),C("finishedAt","التثبيت UTC"),C("attempts","عدد المحاولات","number"),C("warnings","وقائع المراقبة","number")),["fullName","universityId","username","room","lab","points","labPoints","status"],true,true,true,true,true),
  new("attempts","ملخص محاولات الاختبار","رقم كل محاولة ونسبتها الخام ونقاطها المثبتة؛ لا إعادة تصحيح أو تغيير درجات.","تاريخ تسليم المحاولة، أو إنشائها إن كانت جارية",With(C("room","الغرفة"),C("lab","اللاب"),C("section","القسم"),C("attempt","المحاولة","number"),C("percentage","النسبة الخام %","number"),C("awardedPoints","نقاط المحاولة المحفوظة","number"),C("points","نقاط اللاب المحفوظة","number"),C("status","حالة المحاولة"),C("submittedAt","التسليم UTC"),C("createdAt","البدء UTC"),C("expiresAt","الموعد UTC"),C("warnings","وقائع المراقبة","number")),["fullName","universityId","username","room","lab","section","attempt","percentage","awardedPoints","status"],true,true,true,true,true),
  new("student-detail","تقارير الطلاب التفصيلية","تقرير مستقل لكل طالب، للمختبرات المكتملة والأقسام والمحاولات المسلّمة مع اختيارات الطالب والإجابات الصحيحة.","تاريخ بدء المختبر",Person,["fullName","universityId","username","year"],true,true,true,true,true),
  new("exam-archive","أرشيف أوراق الاختبار","لكل طالب أسئلته وخياراته بترتيب اللقطة، وما اختاره والصواب والخطأ والنتيجة المسجلة. للمحاولات المسلّمة والتشغيلات المنتهية والغرف المغلقة فقط.","تاريخ تسليم المحاولة",Person,["fullName","universityId","username","program","year","groups"],true,true,true,true,true)
 ];
 public static void Staff(User u)=>Rules.Require(u.Active&&u.Approval=="Approved"&&u.Role is "Doctor" or "Admin" or "SuperAdmin","التقارير للمخولين من الإدارة والدكاترة فقط.","FORBIDDEN",403);
 public static bool IsAdmin(User u)=>u.Role is "Admin" or "SuperAdmin";
 public static ReportDatasetR14 Dataset(string key)=>Datasets.SingleOrDefault(x=>x.Key==key)??throw new DomainError("REPORT_DATASET","اختر جدول تقارير معتمدًا؛ لا تصدير لجداول قاعدة البيانات الداخلية.");
 public static IReadOnlyList<ReportColumnR14> Columns(ReportRequestR14 x,User u){var available=Dataset(x.Dataset).Columns.Where(c=>!c.AdminOnly||IsAdmin(u)).ToDictionary(c=>c.Key);Rules.Require(x.Columns is {Count:>0 and <=24}&&x.Columns.Distinct().Count()==x.Columns.Count&&x.Columns.All(available.ContainsKey),"اختر أعمدة معتمدة دون تكرار؛ بعض الأعمدة للإدارة فقط.","REPORT_COLUMNS");return x.Columns.Select(k=>available[k]).ToList();}
 public static void Validate(ReportRequestR14 x,User u){
  Staff(u);var d=Dataset(x.Dataset);Columns(x,u);Rules.Require(x.Dataset is not ("exam-archive" or "student-detail")||x.Columns.Any(c=>c is "fullName" or "universityId" or "username"),"اختر حقل هوية واحدًا على الأقل لتمييز ورقة كل طالب: الاسم أو الرقم الجامعي أو اسم المستخدم.","REPORT_IDENTITY_REQUIRED");
  Rules.Require(x.Format is "pdf" or "xlsx"&&x.Layout is "combined" or "individual","الصيغ المتاحة PDF وExcel، والتنظيم ملف موحد أو ملفات طلاب داخل ZIP.","REPORT_FORMAT");
  Rules.Require(x.Layout=="combined"||x.Dataset is "exam-archive" or "student-detail","الملفات المستقلة لكل طالب تخص أرشيف الاختبار؛ الجداول العادية تصدر موحدة.");
  Rules.Require(x.Title!=null&&x.Title.Trim().Length<=160&&x.Institution!=null&&x.Institution.Trim().Length<=160&&!x.Title.Any(char.IsControl)&&!x.Institution.Any(char.IsControl),"العنوان والجهة حتى160محرفًا دون محارف تحكم.");
  foreach(var ids in new[]{x.RoomIds,x.GroupIds,x.StudentIds,x.LabIds})Rules.Require(ids!=null&&ids.Count<=250&&ids.All(id=>id!=Guid.Empty)&&ids.Distinct().Count()==ids.Count,"اختيار المعرفات غير صالح أو مكرر.");
  Rules.Require(x.RoomIds.Count<=50&&x.GroupIds.Count<=50&&x.LabIds.Count<=50,"اختر حتى50غرفة أو مجموعة أو لاب في التقرير.");
  Rules.Require((d.Rooms||x.RoomIds.Count==0)&&(d.Groups||x.GroupIds.Count==0)&&(d.Students||x.StudentIds.Count==0)&&(d.Labs||x.LabIds.Count==0),"بعض الفلاتر لا تخص الجدول المختار.","REPORT_FILTER");
  Rules.Require(x.Search!=null&&x.Search.Length<=100&&!x.Search.Any(char.IsControl)&&x.Program is "" or "Bachelor" or "Diploma"&&(!x.Year.HasValue||x.Year is >=1 and <=4)&&x.StudentState is "all" or "active" or "inactive","البحث أو البرنامج أو السنة أو حالة الطالب غير صالحة.");
  Rules.Require(d.People||x.Program==""&&!x.Year.HasValue&&x.StudentState=="all","فلتر هوية الطالب لا يخص هذا الجدول.");
  Rules.Require(x.Outcome is "all" or "passed" or "failed"&&x.RunState is "all" or "finished" or "ongoing"&&x.RoomState is "all" or "Draft" or "Active" or "Closed" or "Expired"&&x.AttemptPolicy is "all" or "latest","اختيار الحالة أو المحاولات غير صالح.");
  Rules.Require(x.Scope is "all" or "rooms" or "general"&&(x.Scope=="all"||x.Dataset is "results" or "attempts" or "exam-archive" or "student-detail"),"نطاق النتائج غير صالح.");Rules.Require(x.Scope!="general"||IsAdmin(u),"التعلم العام للإدارة؛ تقارير الدكتور تخص غرفه فقط.","FORBIDDEN",403);Rules.Require(x.Scope!="general"||x.RoomIds.Count==0,"نطاق التعلم العام لا يقبل تحديد غرف.");
  Rules.Require(x.Outcome=="all"||x.Dataset is "attempts" or "exam-archive","نتيجة المحاولة تخص جدول المحاولات والأرشيف.");
  Rules.Require(x.RunState=="all"||x.Dataset=="results","حالة التشغيل تخص النتائج.");Rules.Require(x.RoomState=="all"||x.Dataset=="rooms","حالة الغرفة تخص جدول الغرف.");
  Rules.Require(x.AttemptPolicy=="all"||x.Dataset is "attempts" or "exam-archive","سياسة آخر محاولة تخص المحاولات والأرشيف.");
  Rules.Require(!x.IncludeArchivedGroups||x.Dataset is "groups" or "memberships","المجموعات المؤرشفة متاحة في جدولي المجموعات وأعضائها فقط.");
  var from=Date(x.FromDate);var to=Date(x.ToDate);Rules.Require(from==null||to==null||from<=to,"تاريخ البداية بعد النهاية.");
  Rules.Require(x.Paper is "A4" or "A3"&&(x.SortBy==""||x.Columns.Contains(x.SortBy)),"المقاس أو عمود الترتيب غير صالح.");
  Rules.Require(x.Format!="pdf"||x.Dataset is "exam-archive" or "student-detail"||x.Columns.Count+(x.Dataset is "rooms" or "room-members" or "results" or "attempts"?1:0)<=(x.Paper=="A3"?16:10),"للوضوح: حتى10أعمدة في PDF A4 أو16فيA3؛ اختر Excel للأعمدة الأكثر.","REPORT_PDF_COLUMNS");
 }
 public static DateTime? Date(string? value){if(value=="")return null;Rules.Require(value!=null&&DateTime.TryParseExact(value,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var _),"التاريخ بصيغة yyyy-MM-dd وبتوقيت UTC.");var date=DateTime.ParseExact(value!,"yyyy-MM-dd",CultureInfo.InvariantCulture);Rules.Require(date.Year is >=2000 and <=9998,"التاريخ خارج النطاق.");return DateTime.SpecifyKind(date,DateTimeKind.Utc);}
 public static string Utc(DateTime? d)=>d?.ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss 'UTC'",CultureInfo.InvariantCulture)??"—";
 public static string N(decimal n)=>n.ToString("0.##",CultureInfo.InvariantCulture);
 public static string RoomStatus(Room r,DateTime now)=>r.Status=="Active"&&r.ExpiresAt<=now?"Expired":r.Status;
 public static string Status(string s)=>s switch{"Active"=>"نشطة","Draft"=>"مسودة","Closed"=>"مغلقة","Expired"=>"منتهية","Approved"=>"معتمد","Pending"=>"قيد المراجعة","Rejected"=>"مرفوض","Completed"=>"مكتمل","Early"=>"تسليم مبكر","Exam"=>"اختبار","Mixed"=>"تعلم متكامل","SuperAdmin"=>"مالك","Admin"=>"إدارة","Doctor"=>"دكتور",_=>s};
 public static string ProgramName(string s)=>s switch{"Bachelor"=>"بكالوريوس","Diploma"=>"دبلوم",_=>s};
 public static string XmlText(string? value){var b=new StringBuilder();foreach(var rune in (value??"").EnumerateRunes())if(rune.Value is 9 or 10 or 13||rune.Value>=32&&rune.Value<=0x10ffff&&rune.Value is not (0xfffe or 0xffff))b.Append(rune.ToString());return b.ToString();}
 public static string SheetName(string? value,int index){var text=Regex.Replace(XmlText(value),@"[\\/\[\]*?:'\p{Cf}]"," ").Trim();if(text.Length==0)text="طالب";var suffix="-"+index.ToString("D3",CultureInfo.InvariantCulture);var max=31-suffix.Length;if(text.Length>max){text=text[..max];if(char.IsHighSurrogate(text[^1]))text=text[..^1];}return text+suffix;}
 public static void Bound(ReportSnapshotR14 s){
  Rules.Require(s.Rows.Count<=MaxRows&&s.Students.Count<=MaxStudents&&s.QuestionCount<=MaxQuestions,"تجاوز التقرير حدود الصفوف/الطلاب/الأسئلة؛ قسّمه بالمجموعات أو اللاب أو التاريخ.","REPORT_TOO_LARGE",422);
  long chars=s.Rows.Sum(r=>r.Values.Sum(x=>(long)x.Length));foreach(var student in s.Students){foreach(var a in student.Attempts)foreach(var q in a.Questions)chars+=q.Text.Length+q.Options.Sum(o=>o.Text.Length);foreach(var lab in student.Labs){chars+=lab.Name.Length+lab.Room.Length;foreach(var module in lab.Modules){chars+=module.Title.Length;foreach(var section in module.Sections){chars+=section.Title.Length;foreach(var item in section.Items)chars+=item.Label.Length;}}foreach(var a in lab.Attempts)foreach(var q in a.Questions)chars+=q.Text.Length+q.Options.Sum(o=>o.Text.Length);}}
  Rules.Require(chars<=MaxCharacters&&s.Rows.SelectMany(r=>r.Values).All(x=>x.Length<=32767),"النص أكبر من حدود التقرير أو خليةExcel؛ قلّل نطاق التصدير أو أزل العمود الطويل.","REPORT_TOO_LARGE",422);
 }
 public static List<ReportQuestionR14> Questions(Attempt attempt,IReadOnlyList<AssessmentAnswer> facts,List<string> notes){
  var qs=Json.Read<List<Question>>(attempt.Questions);var answers=Json.Read<Dictionary<Guid,List<Guid>>>(attempt.Answers);Rules.Require(qs.Count<=200&&qs.Select(q=>q.Id).Distinct().Count()==qs.Count,"لقطة أسئلة محفوظة غير متسقة.","REPORT_SNAPSHOT_INVALID",409);LearningService.ValidateAnswers(qs,answers);
  var result=new List<ReportQuestionR14>();var evidence=Json.Read<AttemptArchiveEvidence>(attempt.ArchiveEvidence);var recorded=evidence.Version==1&&evidence.ScoreRecorded?evidence.Questions:[];Rules.Require(recorded.Select(q=>q.QuestionId).Distinct().Count()==recorded.Count,"سجل درجات أسئلة مكرر.","REPORT_SNAPSHOT_INVALID",409);if(recorded.Count>0)Rules.Require(recorded.Count==qs.Count&&recorded.All(g=>qs.Any(q=>q.Id==g.QuestionId&&q.Weight==g.PossibleRaw)&&g.EarnedRaw==(g.Correct?g.PossibleRaw:0)),"سجل درجات أسئلة غير متسق.","REPORT_SNAPSHOT_INVALID",409);
  foreach(var q in qs){Rules.Require(q.Weight>0&&q.Options.Count is >=2 and <=12&&q.Options.Any(o=>o.Correct)&&q.Options.Select(o=>o.Id).Distinct().Count()==q.Options.Count,"لقطة خيارات محفوظة غير متسقة.","REPORT_SNAPSHOT_INVALID",409);var selected=answers.GetValueOrDefault(q.Id,[]);var computed=selected.Order().SequenceEqual(q.Options.Where(o=>o.Correct).Select(o=>o.Id).Order());var fact=facts.SingleOrDefault(f=>f.QuestionId==q.Id);var grade=recorded.SingleOrDefault(g=>g.QuestionId==q.Id);var correct=grade?.Correct??fact?.Correct??computed;
   if(fact!=null&&(fact.Correct!=computed||fact.Correct!=correct||fact.Text!=q.Text||fact.Weight!=q.Weight||!Json.Read<List<Guid>>(fact.Selected).Order().SequenceEqual(selected.Order())))notes.Add("تنبيه مطابقة: يوجد اختلاف بين واقعة التصحيح ولقطة سؤال. عُرضت الصحة المسجلة دون تغيير النتيجة؛ راجع المصدر.");
   result.Add(new(q.Id,q.Text,q.Type,q.Weight,grade?.EarnedRaw??(correct?q.Weight:0),correct,selected.Count>0,grade!=null?"درجة السؤال الخام المسجلة عند التسليم":fact==null?"الدرجة الخام من مطابقة اللقطة القديمة؛ لا واقعة تفصيلية":"درجة خام من واقعة التصحيح ووزن السؤال المحفوظين",q.Options.Select(o=>new ReportOptionR14(o.Text,selected.Contains(o.Id),o.Correct,o.ImageAssetId)).ToList(),q.ImageAssetId));
  }if(result.Count>0&&Math.Round(100*result.Sum(q=>q.EarnedWeight)/result.Sum(q=>q.Weight),2)!=attempt.Percentage)notes.Add("النسبة المحفوظة لا تطابق مجموع الدرجات الخام من التفاصيل؛ أُبقيت النسبة الأصلية دون إعادة تصحيح. راجع السجل المؤسسي.");return result;
 }
}
