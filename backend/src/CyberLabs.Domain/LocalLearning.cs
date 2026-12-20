using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace CyberLabs.Domain;

/// <summary>Optional, offline-only settings. Never a projection of private solutions.</summary>
public sealed class LocalAssistantSettings {
 public bool Enabled { get; set; }
 public List<LocalReferenceLink> References { get; set; } = [];
 public List<LocalAssistantFaq> Faqs { get; set; } = [];
 public List<LocalSynonym> Synonyms { get; set; } = [];
}
public sealed class LocalReferenceLink {
 public Guid AssetId { get; set; }
 public Guid? SourcePdfAssetId { get; set; }
 public string Title { get; set; } = "";
 public string Purpose { get; set; } = ReferenceRules.Learning;
 public List<Guid> SectionIds { get; set; } = [];
}
public sealed class LocalAssistantFaq {
 public Guid Id { get; set; } = Guid.NewGuid();
 public string Question { get; set; } = "";
 public List<string> Aliases { get; set; } = [];
 public string Answer { get; set; } = "";
 public List<Guid> SectionIds { get; set; } = [];
}
public sealed class LocalSynonym {
 public string Term { get; set; } = "";
 public List<string> Alternatives { get; set; } = [];
}
public sealed class ReferencePayload {
 public int Format { get; set; } = 1;
 public string Purpose { get; set; } = ReferenceRules.Learning;
 public string SourceName { get; set; } = "";
 public string SourceSha256 { get; set; } = "";
 public List<ReferencePage> Pages { get; set; } = [];
}
public sealed class ReferencePage {
 public int Number { get; set; } = 1;
 public string Text { get; set; } = "";
}
public static class ReferenceRules {
 public const string Pdf = "ReferencePdf", Learning = "LearningReference", Grading = "GradingReference";
 public const int MaxPages = 100, MaxCharacters = 200000, MaxReferences = 4;
 public const long PdfBytes = 10L * 1024 * 1024, PayloadBytes = 2L * 1024 * 1024;
 public static bool IsPrivate(string purpose) => purpose is Pdf or Learning or Grading;
 public static IEnumerable<LocalReferenceLink> SimulationReferences(Definition d) => d.Sections().SelectMany(s => s.Blocks.Select(b => b.Simulation).Append(s.Simulation)).Where(a => a?.ExternalAssistantReference != null).Select(a => a!.ExternalAssistantReference!);
 public static IEnumerable<Guid> Assets(Definition d) => (d.Assistant?.References ?? []).Concat(SimulationReferences(d)).SelectMany(r => r.SourcePdfAssetId is Guid pdf ? new[] { r.AssetId, pdf } : new[] { r.AssetId }).Concat(d.Sections().SelectMany(s=>s.Practice).Where(p=>p.Rubric?.ReferenceAssetId!=null).Select(p=>p.Rubric!.ReferenceAssetId!.Value)).Distinct();
 public static void ValidatePayload(ReferencePayload p) {
  Rules.Require(p.Format == 1 && p.Purpose is Learning or Grading, "صيغة مرجع غير مدعومة.");
  Rules.Require(p.SourceName.Length <= 160 && (p.SourceSha256.Length == 0 || Regex.IsMatch(p.SourceSha256, "^[a-fA-F0-9]{64}$")), "بيانات مصدر المرجع غير صالحة.");
  Rules.Require(p.Pages.Count is > 0 and <= MaxPages && p.Pages.All(x => x.Number is > 0 and <= MaxPages && x.Text.Length <= MaxCharacters) && p.Pages.Select(x => x.Number).Distinct().Count() == p.Pages.Count, "صفحات المرجع غير صالحة؛ الحد 100 صفحة دون تكرار.");
  Rules.Require(p.Pages.Sum(x => (long)x.Text.Length) <= MaxCharacters && p.Pages.Any(x=>!string.IsNullOrWhiteSpace(x.Text)), "المرجع فارغ أو يتجاوز 200 ألف محرف. PDF المصوّر يحتاج نصًا مُجهزًا، ولا يُجرى OCR تلقائيًا.");
 }
 public static IEnumerable<string> Validate(Definition d, bool publish) {
  var a=d.Assistant; if(a is null)yield break;
  if(a.References.Count>MaxReferences)yield return "الحد أربعة مراجع لكل لاب؛ قسّم المراجع الكبيرة.";
  if(a.References.Select(r=>r.AssetId).Distinct().Count()!=a.References.Count)yield return "لا تكرر ربط المرجع داخل اللاب.";
  var sections=d.Sections().Select(s=>s.Id).ToHashSet();
  foreach(var r in a.References){
   if(r.AssetId==Guid.Empty||r.Title.Trim().Length is <1 or >160||r.Purpose is not(Learning or Grading)||r.SectionIds.Count>200||r.SectionIds.Distinct().Count()!=r.SectionIds.Count||r.SectionIds.Any(id=>!sections.Contains(id)))yield return "عنوان المرجع أو نوعه أو نطاق أقسامه غير صالح.";
  }
  if(a.Faqs.Count>30||a.Faqs.Select(f=>f.Id).Distinct().Count()!=a.Faqs.Count)yield return "الحد 30 إجابة معتمدة بمعرّفات فريدة.";
  foreach(var f in a.Faqs)if(f.Id==Guid.Empty||f.Question.Length>500||f.Answer.Length>4000||(publish&&(f.Question.Trim().Length<2||f.Answer.Trim().Length<1))||f.Aliases.Count>12||f.Aliases.Any(x=>x.Length>500||(publish&&x.Trim().Length<2))||f.SectionIds.Any(id=>!sections.Contains(id)))yield return "الإجابة المعتمدة أو نطاقها غير صالح.";
  if(a.Synonyms.Count>40||a.Synonyms.Any(x=>x.Term.Length>80||(publish&&x.Term.Trim().Length<2)||x.Alternatives.Count>8||(publish&&x.Alternatives.Count<1)||x.Alternatives.Any(y=>y.Length>80||(publish&&y.Trim().Length<2))))yield return "المترادفات: حتى 40 مجموعة، و1–8 بدائل قصيرة لكل مصطلح.";
  if(publish&&a.Enabled&&!a.References.Any(r=>r.Purpose==Learning)&&a.Faqs.Count==0)yield return "أضف مرجعًا تعليميًا معتمدًا أو إجابة معتمدة قبل تفعيل المساعد.";
 }
}
public sealed class ShortAnswerRubric {
 public string ModelAnswer { get; set; } = "";
 public Guid? ReferenceAssetId { get; set; }
 public int? ReferencePage { get; set; }
 public decimal Threshold { get; set; } = 50;
 public int MaxAttempts { get; set; } = 5;
 public int MaxCharacters { get; set; } = 2000;
 public List<RubricCriterion> Criteria { get; set; } = [];
 public List<string> ForbiddenPhrases { get; set; } = [];
}
public sealed class RubricCriterion {
 public Guid Id { get; set; } = Guid.NewGuid();
 public string Label { get; set; } = "";
 public decimal Weight { get; set; } = 1;
 public List<string> Aliases { get; set; } = [];
 public bool Required { get; set; }
 public bool Exact { get; set; }
 public bool RejectNegation { get; set; } = true;
}
public sealed record CriterionMatch(Guid Id, bool Matched, bool Negated, string Method);
public sealed record RubricResult(bool Passed, decimal Percentage, string Reason, IReadOnlyList<CriterionMatch> Criteria, string Algorithm = "RayatSecure-Rubric-1");
public static class LocalText {
 static readonly Regex Word = new(@"[\p{L}\p{N}]+(?:[-_:/][\p{L}\p{N}]+)*", RegexOptions.Compiled|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(100));
 public static string Normalize(string text, bool caseSensitive=false) {
  var b=new StringBuilder(text.Length);
  foreach(var c in text.Normalize(NormalizationForm.FormKC)) {
   var cat=char.GetUnicodeCategory(c);
   if(cat is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark or UnicodeCategory.Format||c=='ـ')continue;
   var n=c switch{'أ' or 'إ' or 'آ' or 'ٱ'=>'ا','ى'=>'ي',_=>c};
   b.Append(caseSensitive?n:char.ToLowerInvariant(n));
  }
  var normalized=b.ToString();return caseSensitive?normalized:normalized.Replace("n't"," not").Replace("n’t"," not");
 }
 public static string[] Tokens(string text)=>Word.Matches(Normalize(text)).Select(m=>m.Value).Take(4096).ToArray();
 public static string SearchTerm(string x) {
  // Conservative Arabic clitic handling is retrieval-only; never used to award grades.
  if(x.Length>=6&&(x.StartsWith("وال")||x.StartsWith("بال")||x.StartsWith("فال")||x.StartsWith("كال")))return x[3..];
  if(x.Length>=5&&x.StartsWith("ال"))return x[2..];
  return x;
 }
 public static string[] SearchTokens(string text)=>Tokens(text).Select(SearchTerm).Where(x=>x.Length>1).ToArray();
}
/// <summary>Auditable weighted criterion matching, NOT general semantic understanding.</summary>
public static class RubricGrader {
 static readonly HashSet<string> Negators=["لا","لم","لن","ليس","ليست","غير","بدون","عدم","بلا","not","no","never","without","cannot","dont","doesnt","isnt"];
 static bool IsNegator(string token)=>Negators.Contains(token)||(token.Length>2&&(token[0]=='و'||token[0]=='ف')&&Negators.Contains(token[1..]));
 static bool Equivalent(string actual,string expected)=>actual==expected||(expected.Length>=4&&expected[0]>='ء'&&expected[0]<='ي'&&(actual=="و"+expected||actual=="ف"+expected));
 static readonly Regex Clauses=new(@"[.!?؟؛;\n\r]+",RegexOptions.Compiled,TimeSpan.FromMilliseconds(100));
 public static IEnumerable<string> Validate(ShortAnswerRubric r,bool publish=true) {
  if(r.Threshold is <=0 or >100||r.Threshold!=Math.Round(r.Threshold,2))yield return "حد القبول أكبر من صفر وحتى100 بمنزلتين عشريتين.";
  if(r.MaxAttempts is <1 or >20||r.MaxCharacters is <20 or >4000)yield return "المحاولات 1–20، وحد الإجابة 20–4000 محرف.";
  if(r.ModelAnswer.Length>20000||(publish&&r.ModelAnswer.Trim().Length==0))yield return "أدخل نموذج حل نصيًا حتى20 ألف محرف؛ يمكن نسخه من معاينة PDF الخاص.";
  if(r.ReferencePage.HasValue&&r.ReferencePage is <1 or >100)yield return "صفحة نموذج الحل غير صالحة.";
  if(r.Criteria.Count>20||(publish&&r.Criteria.Count==0)||r.Criteria.Select(x=>x.Id).Distinct().Count()!=r.Criteria.Count)yield return "حدد 1–20 عنصر تصحيح بمعرّفات فريدة.";
  foreach(var c in r.Criteria)if(c.Id==Guid.Empty||c.Label.Trim().Length is <1 or >160||c.Weight is <=0 or >10000||c.Weight!=Math.Round(c.Weight,2)||(c.Aliases.Count>12||(publish&&c.Aliases.Count<1))||c.Aliases.Any(x=>x.Length>300||(publish&&(x.Trim().Length<2||LocalText.Tokens(x).Length==0))))yield return "العنصر يحتاج عنوانًا ووزنًا موجبًا و1–12 صيغة مقبولة من2–300 محرف.";
  if(r.ForbiddenPhrases.Count>20||r.ForbiddenPhrases.Any(x=>x.Length>300||(publish&&x.Trim().Length<2)))yield return "العبارات المرفوضة: حتى20 عبارة من2–300 محرف.";
 }
 static (bool positive,bool negative) Find(string answer,string phrase,bool exact,bool guard) {
  bool positive=false,negative=false;
  if(exact){
   // Technical literals preserve case, punctuation and switches. Word boundaries block substring tricks.
   var at=0;while((at=answer.IndexOf(phrase,at,StringComparison.Ordinal))>=0){
    var end=at+phrase.Length;
    bool boundary=(at==0||!char.IsLetterOrDigit(answer[at-1]))&&(end==answer.Length||!char.IsLetterOrDigit(answer[end]));
    if(boundary){var prefix=LocalText.Tokens(Clauses.Split(answer[..at]).Last()).TakeLast(4);var suffix=LocalText.Tokens(Clauses.Split(answer[end..]).First()).Take(3);if(guard&&(prefix.Any(IsNegator)||suffix.Any(IsNegator)))negative=true;else positive=true;}at=Math.Max(end,at+1);
   }return(positive,negative);
  }
  var target=LocalText.Tokens(phrase);if(target.Length==0)return(false,false);
  foreach(var clause in Clauses.Split(answer)){
   var tokens=LocalText.Tokens(clause);
   for(int start=0;start<tokens.Length;start++){
    if(!Equivalent(tokens[start],target[0]))continue;int last=start,matched=1;bool unexpectedNegation=false;
    for(int t=start+1;t<tokens.Length&&matched<target.Length&&t-start<target.Length+4;t++){
     if(Equivalent(tokens[t],target[matched])){matched++;last=t;}
     else if(IsNegator(tokens[t]))unexpectedNegation=true;
    }
    if(matched!=target.Length)continue;
    // Do not bridge arbitrary sentences or allow a keyword list to satisfy a long phrase.
    if(last-start+1>target.Length+Math.Min(3,target.Length))continue;
    bool neg=guard&&(unexpectedNegation||tokens.Skip(Math.Max(0,start-4)).Take(Math.Min(start,4)).Any(IsNegator)||tokens.Skip(last+1).Take(3).Any(IsNegator));
    if(neg)negative=true;else positive=true;
   }
  }
  return(positive,negative);
 }
 public static RubricResult Grade(ShortAnswerRubric rubric,string answer) {
  Rules.Require(answer.Trim().Length>0&&answer.Length<=rubric.MaxCharacters,"اكتب إجابة ضمن الحد المسموح.");
  Rules.Require(!Validate(rubric).Any(),"معايير السؤال غير مكتملة.","RUBRIC_INVALID",409);
  bool forbidden=rubric.ForbiddenPhrases.Any(p=>Find(answer,p,false,false).positive);
  var matches=new List<CriterionMatch>();decimal matchedWeight=0,total=rubric.Criteria.Sum(x=>x.Weight);bool requiredMissing=false,conflict=false;
  foreach(var c in rubric.Criteria){
   bool good=false,bad=false;foreach(var alias in c.Aliases){var m=Find(answer,alias,c.Exact,c.RejectNegation);good|=m.positive;bad|=m.negative;}
   // Any contradictory/negated occurrence conservatively blocks this criterion and automatic acceptance.
   bool accepted=good&&!bad;conflict|=bad;if(accepted)matchedWeight+=c.Weight;if(c.Required&&!accepted)requiredMissing=true;
   matches.Add(new(c.Id,accepted,bad,c.Exact?"ExactLiteral":"OrderedTokens"));
  }
  var raw=100*matchedWeight/total;bool passed=raw>=rubric.Threshold&&!requiredMissing&&!conflict&&!forbidden;
  return new(passed,Math.Round(raw,2),forbidden?"Forbidden":conflict?"PolarityConflict":requiredMissing?"RequiredMissing":passed?"Accepted":"BelowThreshold",matches);
 }
}
