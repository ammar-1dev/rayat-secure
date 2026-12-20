namespace CyberLabs.Domain;
public class ContentBlock {
 public SimActivity? Simulation {get;set;}
 public int RequiredWatchPercent {get;set;}=100;
 public List<FocusItem> FocusItems {get;set;}=[]; public string Tone {get;set;}="Note";
 public Guid Id {get;set;}=Guid.NewGuid(); public string Kind {get;set;}="Text"; public string Title {get;set;}=""; public string TitleEn {get;set;}=""; public string Text {get;set;}=""; public string TextEn {get;set;}=""; public Guid? AssetId {get;set;} public decimal Points {get;set;} public double DurationSeconds {get;set;} public List<Checkpoint> Checkpoints {get;set;}=[];
}
public class Checkpoint { public Guid Id {get;set;}=Guid.NewGuid(); public double Seconds {get;set;} public decimal Points {get;set;} public Question Question {get;set;}=new(); }
public class PracticeQuestion { public string Type {get;set;}="Exact"; public ShortAnswerRubric? Rubric {get;set;} public Guid Id {get;set;}=Guid.NewGuid(); public string Text {get;set;}=""; public string Hint {get;set;}=""; public decimal Points {get;set;} public List<string> AnswerHashes {get;set;}=[]; public List<string>? AcceptedAnswers {get;set;} }
public class MediaAsset:Entity { public Guid? SimulationPackageId {get;set;} public Guid OwnerId {get;set;} public Guid? LabId {get;set;} public string Purpose {get;set;}="Image"; public string Name {get;set;}=""; public string Mime {get;set;}=""; public long Bytes {get;set;} public string Sha256 {get;set;}=""; public string StorageKey {get;set;}=""; public string ScanEngine {get;set;}=""; public DateTime? ScannedAt {get;set;} public DateTime? ValidatedAt {get;set;} public double DurationSeconds {get;set;} public bool Deleted {get;set;} }
public class ProfileBackground:Entity { public string Name {get;set;}=""; public Guid AssetId {get;set;} public bool Active {get;set;}=true; public int Order {get;set;} }
public class RunItem:Entity { public Guid RunId {get;set;} public Guid SectionId {get;set;} public Guid ItemId {get;set;} public string Kind {get;set;}=""; public decimal Points {get;set;} }
public class VideoProgress:Entity { public Guid RunId {get;set;} public Guid BlockId {get;set;} public Guid Nonce {get;set;}=Guid.NewGuid(); public double VerifiedSeconds {get;set;} public double Position {get;set;} public DateTime LastHeartbeatAt {get;set;}=DateTime.UtcNow; }
public class PracticeResponse:Entity { public Guid RunId {get;set;} public Guid ItemId {get;set;} public int Tries {get;set;} public bool Correct {get;set;} public string LastWrongHash {get;set;}=""; }
public class TaskAssignment:Entity { public bool FlagContentOnly {get;set;} public string? FlagPrefix {get;set;} public string FlagsJson {get;set;}="[]"; public string TargetUrl {get;set;}=""; public Guid RunId {get;set;} public Guid SectionId {get;set;} public Guid? TemplateAssetId {get;set;} public string FlagHash {get;set;}=""; public string Artifact {get;set;}=""; public string Sha256 {get;set;}=""; public string FileName {get;set;}="challenge.txt"; }
public class AssessmentAnswer:Entity { public Guid AttemptId {get;set;} public Guid QuestionId {get;set;} public string Text {get;set;}=""; public bool Correct {get;set;} public decimal Weight {get;set;} public string Selected {get;set;}="[]"; }
public class LearningEvent:Entity { public Guid StudentId {get;set;} public Guid RunId {get;set;} public string Key {get;set;}=""; public string Kind {get;set;}=""; public string Evidence {get;set;}="{}"; public DateTime? ProcessedAt {get;set;} }
public class AchievementJob:Entity { public string Status {get;set;}="Pending"; public int Processed {get;set;} public int Total {get;set;} public DateTime? FinishedAt {get;set;} }
public static class ContentRules {
 public static double WatchTarget(ContentBlock b)=>b.DurationSeconds*b.RequiredWatchPercent/100d;
 public static bool ReadingItemsRequired(ContentBlock b)=>b.Kind is "Checklist" or "Steps" or "Reveal" or "Accordion";
 public static bool CheckpointQuestionValid(Question q)=>q.Type is "TrueFalse" or "SingleChoice" or "MultipleChoice" && q.Text.Trim().Length is >0 and <=4000 && q.Options.Count is >=2 and <=12 && q.Options.All(o=>o.Text.Trim().Length is >0 and <=1000 && o.Id!=Guid.Empty) && q.Options.Select(o=>o.Id).Distinct().Count()==q.Options.Count && q.Options.Count(o=>o.Correct)>0 && (q.Type=="MultipleChoice"||q.Options.Count(o=>o.Correct)==1) && (q.Type!="TrueFalse"||q.Options.Count==2);
 public static bool CheckpointCorrect(Question q,List<Guid> selected){Rules.Require(selected.Count>0&&selected.Count<=q.Options.Count&&selected.Distinct().Count()==selected.Count&&selected.All(id=>q.Options.Any(o=>o.Id==id)),"اختر إجابات من خيارات سؤال الفيديو دون تكرار.");Rules.Require(q.Type=="MultipleChoice"||selected.Count==1,"هذا السؤال يتطلب إجابة واحدة.");return selected.Order().SequenceEqual(q.Options.Where(o=>o.Correct).Select(o=>o.Id).Order());}
 public static decimal CorePoints(Section s)=>s.Points-s.Practice.Sum(p=>p.Points);
 public static IEnumerable<string> Validate(Lab lab,Definition d,bool publish,bool allowIncompleteBudget=false){
 var errors=new List<string>();void Check(bool ok,string message){if(!ok)errors.Add(message);}
 var ids=new List<Guid>();
 foreach(var s in d.Sections()){
 errors.AddRange(ManagedRules.Validate(s,publish));ids.AddRange(s.Flags.Select(f=>f.Id));ids.AddRange(s.TaskVariants.SelectMany(v=>v.Flags.Select(f=>f.Id)));ids.AddRange(s.Managed.Choices.SelectMany(c=>c.Flags.Select(f=>f.Id)));
 ids.Add(s.Id);ids.AddRange(s.Clarifications.Select(x=>x.Id)); Check(s.Clarifications.Count<=50,$"القسم «{s.Title}»: الحد 50 سؤالًا توضيحيًا."); Check(s.Type!="SectionTest"||s.Clarifications.Count==0,"لا تضع توضيحات تكشف الحل داخل الاختبار."); foreach(var x in s.Clarifications) Check(x.Question.Trim().Length is >0 and <=4000 && x.Answer.Length<=50000 && RichTextContent.HasText(x.Answer) && x.Cost>=0 && x.Cost<=s.Points && x.Cost==Math.Round(x.Cost,2),$"القسم «{s.Title}» / التوضيح «{x.Question}»: يلزم سؤال وحل وتكلفة بين0 ونقاط القسم بمنزلتين عشريتين.");ids.AddRange(s.Questions.Select(q=>q.Id));ids.AddRange(s.Practice.Select(p=>p.Id));
 Check(s.Points==Math.Round(s.Points,2)&&s.Points<=100000,"نقاط القسم: منزلتان عشريتان كحد أقصى.");
 Check(s.ExpectedMinutes is >=0 and <=1440,"الوقت التقديري غير صالح.");Check(s.Practice.Count<=50&&s.Blocks.Count<=50,"الحد 50 كتلة أو سؤال تدريب لكل قسم.");
 Check(lab.Kind!="Exam"||s.Practice.Count==0,"أسئلة التدريب ليست ضمن Exam.");Check(s.Type=="Explanation"||s.Blocks.Count==0,"كتل الشرح متاحة في قسم الشرح فقط.");
 if(!allowIncompleteBudget){var usage=s.Practice.Sum(p=>p.Points)+s.Blocks.Sum(b=>b.Points+b.Checkpoints.Sum(c=>c.Points));Check(usage<=s.Points,$"القسم «{s.Title}»: المسموح {s.Points}؛ الموزع {usage}؛ التجاوز {Math.Max(0,usage-s.Points)} نقطة.");}
 if(s.Type=="Task"&&s.TaskMode=="LinkPool"){
 Check(s.TaskVariants.Count<=50&&s.TaskVariants.Select(v=>v.Id).Distinct().Count()==s.TaskVariants.Count,"الحد 50 رابطًا بمعرفات مختلفة.");
 Check(s.TaskVariants.All(v=>v.Url.Length==0||LinkSafety.Valid(v.Url)),"الرابط يجب أن يكون HTTP/HTTPS بلا اسم مستخدم أو كلمة مرور.");
 if(publish)Check(s.TaskVariants.Count>0&&s.TaskVariants.All(v=>LinkSafety.Valid(v.Url)&&(v.FlagHash.Length==64||v.Flags.Count>0)),"أضف رابطًا صالحًا وفلاغًا لكل رابط.");
 }
 if(s.Type=="Task"&&s.TaskMode=="ZipPool"){
 Check(s.TaskVariants.Count<=50,"الحد 50 ملف ZIP للمهمة.");
 Check(s.TaskVariants.Select(v=>v.Id).Distinct().Count()==s.TaskVariants.Count&&s.TaskVariants.Where(v=>v.AssetId!=Guid.Empty).Select(v=>v.AssetId).Distinct().Count()==s.TaskVariants.Count(v=>v.AssetId!=Guid.Empty),"ملفات المهمة أو معرفاتها مكررة.");
 if(publish)Check(s.TaskVariants.Count>=1&&s.TaskVariants.All(v=>v.AssetId!=Guid.Empty&&(v.FlagHash.Length==64||v.Flags.Count>0)),"أضف ملف ZIP واحدًا على الأقل وفلاغًا لكل ملف.");
 }
 if(s.Type=="Task"){Check(FlagHints.Valid(s.FlagHint)&&s.TaskVariants.All(v=>FlagHints.Valid(v.FlagHint)),"قالب الفلاغ: بادئة وأقواس ونجوم وفواصل فقط؛ لا تكتب أحرف الحل أو أرقامه.");Check(s.TaskMode is "Static" or "Personalized" or "ZipPool" or "LinkPool" or "ManagedEnvironment","نوع توزيع المهمة غير صالح.");if(publish&&s.TaskMode=="Personalized")Check(s.TemplateAssetId!=null,"ارفع قالب ملف المهمة المخصصة.");}
 foreach(var p in s.Practice){Check(p.Text.Trim().Length is >0 and <=4000&&p.Hint.Length<=2000&&p.Points>=0&&p.Points==Math.Round(p.Points,2),"سؤال التدريب أو نقاطه غير صالح.");Check(p.Type is "Exact" or "Rubric","نوع السؤال النصي غير صالح."); if(p.Type=="Rubric"){Check(s.Type is not("SectionTest" or "Practical"),"السؤال النصي بمعايير متاح داخل محتوى التعلم، لا الاختبار المقيد.");Check(p.Rubric!=null,"أضف معايير السؤال النصي.");if(p.Rubric!=null)errors.AddRange(RubricGrader.Validate(p.Rubric,publish));}else{Check(p.Rubric==null,"معايير التصحيح تخص نوع Rubric فقط.");if(publish)Check(p.AnswerHashes.Count is >=1 and <=20&&p.AnswerHashes.All(h=>h.Length==64),"حدد الإجابات المقبولة للتدريب.");}}
 foreach(var b in s.Blocks){ids.Add(b.Id);Check(b.Kind is "Text" or "Image" or "Video" or "Simulation" || FocusContent.IsFocus(b.Kind),"نوع كتلة غير صالح.");Check(b.Points>=0&&b.Points==Math.Round(b.Points,2)&&b.Text.Length<=50000&&b.Title.Length<=160,"نقاط/محتوى الكتلة غير صالح.");if(FocusContent.IsFocus(b.Kind)){ids.AddRange(b.FocusItems.Select(i=>i.Id));errors.AddRange(FocusContent.Validate(b,publish,s.Title));}else if(b.FocusItems.Count!=0)Check(false,"نقاط التركيز تخص عناصر التركيز فقط.");if(b.Kind=="Simulation"){errors.AddRange(SimRules.Validate(b.Simulation));if(b.Simulation?.External!=null&&!b.Simulation.FlagFreeTraining)errors.Add("التدريب بالمحاكاة الخارجية يجب أن يكون بلا فلاغات.");}if(b.Kind!="Simulation"&&b.Simulation!=null)Check(false,"إعداد المحاكاة يخص نشاط المحاكاة فقط.");if(publish&&b.Kind!="Simulation"&&!FocusContent.IsFocus(b.Kind))Check(b.Kind=="Text"?RichTextContent.HasText(b.Text):b.AssetId!=null,"الكتلة تحتاج نصًا أو ملفًا.");Check(b.Kind=="Video"||b.Checkpoints.Count==0,"أسئلة الفيديو للفيديو فقط.");Check(b.Checkpoints.Count<=50,"الحد 50 سؤال فيديو للفيديو.");
 if(b.Kind=="Video")Check(b.RequiredWatchPercent is >=1 and <=100,"نسبة مشاهدة الفيديو يجب أن تكون بين1و100.");
 if(b.Kind=="Video"&&publish)Check(b.Checkpoints.All(c=>c.Seconds<=WatchTarget(b)+.001),$"الفيديو «{b.Title}»: يوجد سؤال بعد حد المشاهدة {b.RequiredWatchPercent}%. انقل السؤال أو ارفع الحد قبل النشر.");
 if(b.Kind=="Video"&&publish)Check(b.DurationSeconds>0&&b.DurationSeconds<=7200,"مدة الفيديو غير صالحة أو لم تُستخرج من الملف.");
 Check(b.Checkpoints.Select(c=>c.Seconds).Distinct().Count()==b.Checkpoints.Count,"لا تضع نقطتي تفتيش في الوقت نفسه.");
 foreach(var c in b.Checkpoints){ids.Add(c.Id);Check(c.Seconds>0&&c.Seconds<b.DurationSeconds&&c.Points>=0&&c.Points==Math.Round(c.Points,2),$"القسم «{s.Title}» / الفيديو «{b.Title}»: التفتيش عند {c.Seconds}ث ونقاطه {c.Points}؛ يجب أن يكون الوقت أكبر من 0 وأقل من مدة الفيديو {b.DurationSeconds}ث والنقاط غير سالبة بمنزلتين عشريتين.");Check(CheckpointQuestionValid(c.Question),$"القسم «{s.Title}» / الفيديو «{b.Title}» / التفتيش عند {c.Seconds} ثانية: تحقق من نوع السؤال والخيارات والإجابات الصحيحة.");}
 }
 foreach(var q in s.Questions){var correct=q.Options.Count(o=>o.Correct);Check(q.OptionsToShow==0||(q.OptionsToShow>=Math.Max(2,correct)&&q.OptionsToShow<=q.Options.Count),"عدد الخيارات المعروضة يجب أن يتسع للصحيحة وألا يتجاوز البنك.");}
 }
 Check(ids.All(id=>id!=Guid.Empty)&&ids.Distinct().Count()==ids.Count,"معرّفات العناصر يجب أن تكون فريدة داخل اللاب وغير فارغة.");return errors;
 }
 public static string[] Warnings(Lab l,Definition d){var minutes=d.Sections().Sum(s=>s.ExpectedMinutes+(s.Type=="SectionTest"?s.Test.Minutes:0)+s.Blocks.Sum(b=>b.DurationSeconds)/60);return minutes>l.Minutes?["مجموع الزمن التفصيلي يتجاوز المدة التقديرية للّاب؛ هذا تنبيه لا يمنع النشر."]:[];}
 public static double AdvanceVideo(VideoProgress v,double position,double duration,double? checkpoint,DateTime now){
 var elapsed=Math.Max(0,(now-v.LastHeartbeatAt).TotalSeconds);var allowance=Math.Min(12,elapsed*1.1);Rules.Require(double.IsFinite(position)&&position>=0&&position<=duration+.5,"موضع الفيديو غير صالح.");
 /* 17.4.58 — سباق عند سؤال الفيديو:
    العميل يُوقف الفيديو تمامًا عند ثانية السؤال ثم يرسل نبضة فورية بالموضع نفسه.
    كان «سماح التقدم» مشتقًا من الزمن المنقضي منذ آخر نبضة فقط؛ ولو جاءت النبضة
    بعد أقل من نصف ثانية من سابقة كان السماح ~0 بينما الموضع تقدم خطوة طبيعية،
    فترفض VIDEO_SEEK_BLOCKED وتبقى VerifiedSeconds أقل من ثانية السؤال -> كل إجابة
    تُرفض بـ CHECKPOINT_NOT_REACHED («شاهد حتى سؤال الفيديو أولًا») مهما اختار الطالب.
    الحل: الوصول إلى ثانية السؤال بالضبط حالة معروفة خادميًا (جدار لا يمكن تجاوزه)
    تُثبَّت ما دام الفارق عن آخر مشاهدة متحققة داخل نافذة النبضة (2.5s) — فلا يفتح
    ذلك باب القفز من البداية إلى السؤال، ولا يترك الطالب عالقًا أمام سؤال لا يُقبل. */
 var nearCheckpoint=checkpoint.HasValue&&position>=checkpoint.Value-.5&&position<=checkpoint.Value+.5&&checkpoint.Value-v.VerifiedSeconds<=2.5;
 if(!nearCheckpoint)Rules.Require(position<=v.VerifiedSeconds+allowance+.05,"تقدم المشاهدة أسرع من الزمن المسموح.","VIDEO_SEEK_BLOCKED",409);
 if(checkpoint.HasValue)Rules.Require(position<=checkpoint.Value+.5,"أجب عن سؤال الفيديو قبل المتابعة.","CHECKPOINT_REQUIRED",409);
 var verified=Math.Min(position,Math.Min(duration,v.VerifiedSeconds+allowance));if(checkpoint.HasValue)verified=Math.Min(verified,checkpoint.Value);
 if(nearCheckpoint&&checkpoint.HasValue)verified=checkpoint.Value;   /* بلوغ حائط السؤال يثبت الموضع — بحد أقصى فارق النبضة وليس قفزًا حرًا */
 return Math.Max(v.VerifiedSeconds,verified);
 }
}

public class Clarification { public Guid Id {get;set;}=Guid.NewGuid(); public string Question {get;set;}=""; public string Answer {get;set;}=""; public decimal Cost {get;set;} }

public static class RichTextContent {
 public static bool HasText(string value){if(!value.StartsWith("RayatSecureRT1:"))return !string.IsNullOrWhiteSpace(value);try{using var doc=System.Text.Json.JsonDocument.Parse(value["RayatSecureRT1:".Length..]);if(doc.RootElement.ValueKind!=System.Text.Json.JsonValueKind.Array)return false;return doc.RootElement.EnumerateArray().Any(b=>b.TryGetProperty("runs",out var runs)&&runs.ValueKind==System.Text.Json.JsonValueKind.Array&&runs.EnumerateArray().Any(r=>r.TryGetProperty("text",out var text)&&text.ValueKind==System.Text.Json.JsonValueKind.String&&!string.IsNullOrWhiteSpace(text.GetString())));}catch{return false;}}
}
