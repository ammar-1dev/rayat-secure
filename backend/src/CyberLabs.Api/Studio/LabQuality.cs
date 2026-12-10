using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CyberLabs.Api.Studio;

public sealed record QualityCheck(string Key, string Title, string Status, string Message, string Detail);

/// <summary>
/// D07 / suggestion #7 — "فحص جاهزية المختبر قبل النشر". One structured report that
/// an author can act on before pressing publish. It never changes data.
/// </summary>
public static class LabQuality
{
    public static async Task<QualityReport> Report(Lab lab, AppDb db)
    {
        var d = Json.Read<Definition>(lab.Definition);
        var checks = new List<QualityCheck>();
        void Add(string key, string title, bool ok, string good, string bad, bool blocking = true, string detail = "")
            => checks.Add(new QualityCheck(key, title, ok ? "ok" : blocking ? "error" : "warning",
                ok ? good : bad, detail));

        // 1 — publish rules (the authoritative blocker)
        var errors = Rules.Validate(lab, d, true);
        Add("publish-rules", "قواعد النشر الأساسية", errors.Count == 0,
            "كل قواعد النشر مستوفاة.", string.Join(" · ", errors.Take(6)),
            detail: errors.Count > 6 ? $"و {errors.Count - 6} ملاحظة أخرى" : "");

        // 2 — point budget
        var budgets = PointBudgets.Inspect(lab, d);
        var unbalanced = budgets.Where(x => x.Used != x.Allowed).ToList();
        Add("points", "إعدادات النقاط", unbalanced.Count == 0,
            "ميزانية النقاط متوازنة في كل الوحدات والأقسام.",
            string.Join(" · ", unbalanced.Take(4).Select(x => x.Message)),
            detail: $"{budgets.Count} صف ميزانية");

        // 3 — time distribution
        var warnings = ContentRules.Warnings(lab, d);
        var minutes = d.Sections().Sum(s => s.ExpectedMinutes +
            (s.Type == "SectionTest" ? s.Test.Minutes : 0) + s.Blocks.Sum(b => b.DurationSeconds) / 60);
        Add("time", "توزيع الوقت", warnings.Length == 0,
            $"الزمن التفصيلي {Math.Round(minutes, 1)} دقيقة ضمن مدة اللاب {lab.Minutes} دقيقة.",
            string.Join(" · ", warnings), blocking: false,
            detail: "تنبيه لا يمنع النشر");

        // 4 — questions and answer keys
        var testSections = d.Sections().Where(s => s.Type == "SectionTest").ToList();
        var badQuestions = testSections.SelectMany(s => s.Questions)
            .Where(q => q.Options.Count < 2 || q.Options.Count(o => o.Correct) == 0 ||
                        string.IsNullOrWhiteSpace(q.Text)).ToList();
        var bankShort = testSections.Where(s => s.Test.Count > s.Questions.Count).ToList();
        Add("questions", "بنك الأسئلة والإجابات المعتمدة", badQuestions.Count == 0 && bankShort.Count == 0,
            $"{testSections.Sum(s => s.Questions.Count)} سؤالًا صالحًا في {testSections.Count} اختبار.",
            $"أسئلة ناقصة: {badQuestions.Count} · بنوك أصغر من المطلوب: {bankShort.Count}");

        // 5 — files / images actually exist
        var ids = d.Sections().SelectMany(s => s.Blocks.Where(b => b.AssetId != null)
                .Select(b => b.AssetId!.Value)
                .Concat(s.TaskVariants.Where(v => v.AssetId != Guid.Empty).Select(v => v.AssetId))
                .Concat(s.TemplateAssetId is Guid t ? [t] : []))
            .Concat(d.ImageAssets()).Distinct().ToList();
        var found = ids.Count == 0 ? 0 :
            await db.Assets.CountAsync(a => ids.Contains(a.Id) && a.LabId == lab.Id && !a.Deleted);
        Add("files", "ملفات الأقسام والصور", found == ids.Count,
            ids.Count == 0 ? "لا توجد ملفات مرتبطة." : $"كل الملفات والصور ({ids.Count}) موجودة وتتبع اللاب.",
            $"ناقص {ids.Count - found} ملف/صورة من أصل {ids.Count}؛ ارفعها أو أزل الارتباط.");

        // 6 — section sequence
        var afterFinal = d.Modules.SelectMany(m => m.Sections).LastOrDefault()?.Type == "SectionTest" && d.FinalTest != null;
        Add("sequence", "تسلسل الأقسام", !afterFinal,
            "الاختبار النهائي في موضعه الصحيح ولا يتبعه قسم.",
            "يوجد اختبار في نهاية وحدة يتبعه اختبار نهائي؛ راجع التسلسل.");
        Add("attempts", "إعدادات المحاولات والنجاح",
            testSections.All(s => s.Test.Attempts >= 1 && s.Test.Penalties.Count == s.Test.Attempts &&
                                  s.Test.PassPercentage > 0 && s.Test.PassPercentage <= 100),
            "المحاولات والخصومات ونسبة النجاح متسقة.",
            "إعدادات المحاولات أو الخصومات أو نسبة النجاح غير متسقة.");

        // 7 — content completeness (non-blocking)
        var emptyExplanation = d.Sections().Where(s => s.Type == "Explanation" &&
            !RichTextContent.HasText(s.Content) && s.Blocks.Count == 0).ToList();
        var missingFlags = d.Sections().Where(s => s.Type == "Task" && s.TaskMode == "Static" &&
            s.FlagHash.Length != 64).ToList();
        Add("content", "اكتمال عناصر المحتوى", emptyExplanation.Count == 0 && missingFlags.Count == 0,
            "كل أقسام الشرح والمهام مكتملة.",
            $"أقسام شرح فارغة: {emptyExplanation.Count} · مهام بلا علم: {missingFlags.Count}");

        // 8 — discoverability metadata (non-blocking, this is the new editable layer)
        Add("metadata", "الصورة والمهارات والمستوى", d.CoverAssetId != null && d.Skills.Count > 0,
            "صورة الغلاف والمهارات ومستوى اللاب مضبوطة.",
            "أضف صورة غلاف ومهارة واحدة على الأقل لتظهر في مسارات التعلّم.",
            blocking: false);

        var blockingCount = checks.Count(x => x.Status == "error");
        var warningCount = checks.Count(x => x.Status == "warning");
        var score = (int)Math.Round(100.0 * checks.Count(x => x.Status == "ok") / Math.Max(1, checks.Count));
        return new QualityReport(lab.Id, blockingCount == 0, score, blockingCount, warningCount,
            checks, DateTime.UtcNow);
    }
}

public sealed record QualityReport(
    Guid LabId, bool Ready, int Score, int Errors, int Warnings,
    IReadOnlyList<QualityCheck> Checks, DateTime GeneratedAtUtc);
