using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CyberLabs.Api.Studio;

public sealed record LabMeta(Guid Id, string Name, string Description, string Kind,
    decimal TotalPoints, DateTime CreatedAtUtc, Definition Definition)
{
    public string Difficulty => Definition.Difficulty;
    public IReadOnlyList<string> Skills => Definition.Skills;
    public string? CoverUrl => Definition.CoverAssetId is Guid id ? "/api/assets/" + id + "/content" : null;
}

/// <summary>
/// Suggestions #1, #2, #4, #5 — learning paths, a real Skill Matrix, certificates and
/// mistake-driven review. All values are derived from existing 0.7 tables and the editable
/// jsonb definition, so no schema change and no duplicated grade book.
/// </summary>
public static class Skills
{
    private static Definition Safe(string json)
    {
        try { return Json.Read<Definition>(json) ?? new Definition(); }
        catch { return new Definition(); }
    }

    public static async Task<List<LabMeta>> PublishedLabs(AppDb db)
    {
        var rows = await db.Labs.AsNoTracking()
            .Where(l => l.Published && !l.Archived && l.RoomId == null)
            .Select(l => new { l.Id, l.Name, l.Description, l.Kind, l.TotalPoints, l.Definition, l.CreatedAt })
            .ToListAsync();
        var result=rows.Select(r => new LabMeta(r.Id, r.Name, r.Description, r.Kind,
            r.TotalPoints, r.CreatedAt, Safe(r.Definition))).ToList();
        var ids=result.Select(l=>l.Id).ToArray();var overrides=await db.AssessmentReviewPolicies.AsNoTracking().Where(p=>ids.Contains(p.LabId)).ToListAsync();
        var map=overrides.ToDictionary(p=>(p.LabId,p.SectionId),p=>p.AllowAnswerReview);
        foreach(var lab in result)foreach(var section in lab.Definition.Sections())if(map.TryGetValue((lab.Id,section.Id),out var allowed))section.Test.AllowAnswerReview=allowed;
        return result;
    }

    private static string Level(double p) => p >= 70 ? "متقدم" : p >= 35 ? "متوسط" : "مبتدئ";

    public static async Task<object> Matrix(Guid userId, AppDb db)
    {
        var labs = await PublishedLabs(db);
        var names = labs.SelectMany(l => l.Skills).Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
        if (names.Count == 0) names = ["أساسيات الأمن السيبراني"];

        var runs = await db.Runs.AsNoTracking().Where(r => r.StudentId == userId)
            .Select(r => new { r.LabId, r.FinishedAt, r.Points }).ToListAsync();
        var finished = runs.Where(r => r.FinishedAt != null).Select(r => r.LabId).ToHashSet();
        var percentages = await (from a in db.Attempts.AsNoTracking()
                                 join r in db.Runs.AsNoTracking() on a.RunId equals r.Id
                                 where r.StudentId == userId && a.SubmittedAt != null
                                 select new { r.LabId, a.Percentage }).ToListAsync();

        var rows = names.Select(name =>
        {
            var related = labs.Where(l => l.Skills.Any(s => string.Equals(s, name, StringComparison.OrdinalIgnoreCase))).ToList();
            var ids = related.Select(l => l.Id).ToHashSet();
            var done = ids.Count == 0 ? 0 : finished.Count(id => ids.Contains(id));
            var scores = percentages.Where(p => ids.Contains(p.LabId)).Select(p => (double)p.Percentage).ToList();
            var exam = scores.Count == 0 ? 0 : scores.Average();
            var progress = Math.Round(Math.Min(100, (related.Count == 0 ? 0 : 100.0 * done / related.Count) * 0.6 + exam * 0.4), 1);
            return new
            {
                name,
                level = Level(progress),
                progress,
                completedLabs = done,
                totalLabs = related.Count,
                averageExam = Math.Round(exam, 1),
                labs = related.Select(l => new { l.Id, l.Name, l.Difficulty }).Take(8).ToList()
            };
        }).ToList();

        return new
        {
            studentId = userId,
            overall = rows.Count == 0 ? 0 : Math.Round(rows.Average(x => x.progress), 1),
            skills = rows,
            generatedAtUtc = DateTime.UtcNow
        };
    }

    public static async Task<object> Review(Guid userId, AppDb db)
    {
        var wrong = await (from a in db.AssessmentAnswers.AsNoTracking()
                           join attempt in db.Attempts.AsNoTracking() on a.AttemptId equals attempt.Id
                           join run in db.Runs.AsNoTracking() on attempt.RunId equals run.Id
                           where run.StudentId == userId && !a.Correct
                           select new { a.QuestionId, run.LabId, attempt.SectionId, a.AttemptId })
            .Take(1000).ToListAsync();
        var labs = await PublishedLabs(db);
        var byId = labs.ToDictionary(l => l.Id);
        // A disabled review must not reappear through the separate skills error-review page.
        var grouped = wrong.Where(x => byId.TryGetValue(x.LabId, out var source) && ExperienceEndpoints.AnswerReviewAllowed(source.Definition,x.SectionId))
            .GroupBy(x => x.QuestionId).OrderByDescending(g => g.Count()).Take(20).ToList();
        var items = new List<object>();
        foreach (var g in grouped)
        {
            var first = g.First();
            if (!byId.TryGetValue(first.LabId, out var lab)) continue;
            var section = lab.Definition.Sections().FirstOrDefault(s => s.Id == first.SectionId);
            var question = section?.Questions.FirstOrDefault(q => q.Id == g.Key);
            var skill = lab.Skills.FirstOrDefault() ?? "أساسيات الأمن السيبراني";
            var practice = labs.Where(l => l.Skills.Any(s => string.Equals(s, skill, StringComparison.OrdinalIgnoreCase)) && l.Id != lab.Id)
                .Take(3).Select(l => new { l.Id, l.Name, url = "/labs/" + l.Id }).ToList();
            items.Add(new
            {
                skill,
                labId = lab.Id,
                labName = lab.Name,
                questionId = g.Key,
                question = question?.Text ?? "سؤال محذوف من المسودة الحالية",
                // Never reveal the correct option or its id: exam secrecy is preserved.
                guidance = question?.Guidance ?? "",
                wrongCount = g.Count(),
                steps = new[]
                {
                    "راجع شرح المهارة في اللاب الأصلي",
                    "شاهد مثالًا تطبيقيًا من المكتبة",
                    "حل سؤالًا تدريبيًا مشابهًا",
                    "نفّذ تحدٍّ صغيرًا",
                    "أعد تقييم المهارة من اختبار لاحق"
                },
                suggestedLabs = practice
            });
        }
        return new { studentId = userId, items, generatedAtUtc = DateTime.UtcNow };
    }

    public static async Task<object> Recommend(Guid userId, AppDb db)
    {
        var labs = await PublishedLabs(db);
        var runs = await db.Runs.AsNoTracking().Where(r => r.StudentId == userId && r.FinishedAt != null)
            .Select(r => r.LabId).ToListAsync();
        var done = runs.ToHashSet();
        var scores = await (from a in db.Attempts.AsNoTracking()
                            join r in db.Runs.AsNoTracking() on a.RunId equals r.Id
                            where r.StudentId == userId && a.SubmittedAt != null
                            select (double?)a.Percentage).ToListAsync();
        var average = scores.Count == 0 ? 0 : Math.Round(scores.Average() ?? 0, 1);
        var level = Level(average);
        var rank = new Dictionary<string, int> { ["Beginner"] = 0, ["Intermediate"] = 1, ["Advanced"] = 2 };
        var target = rank[level == "مبتدئ" ? "Beginner" : level == "متوسط" ? "Intermediate" : "Advanced"];

        var next = labs.Where(l => !done.Contains(l.Id))
            .Select(l => new
            {
                l,
                ready = l.Definition.Prerequisites.All(p => done.Contains(p)),
                order = Math.Abs((rank.TryGetValue(l.Difficulty, out var v) ? v : 0) - target)
            })
            .OrderBy(x => x.ready ? 0 : 1).ThenBy(x => x.order).ThenBy(x => x.l.CreatedAtUtc)
            .Select(x => new
            {
                labId = x.l.Id,
                name = x.l.Name,
                difficulty = x.l.Difficulty,
                skills = x.l.Skills,
                coverUrl = x.l.CoverUrl,
                prerequisitesMet = x.ready,
                missing = x.l.Definition.Prerequisites.Where(p => !done.Contains(p)).ToList(),
                reason = x.ready ? "مناسب لمستواك الحالي" : "أكمل المتطلبات السابقة أولًا",
                url = "/labs/" + x.l.Id
            }).Take(20).ToList();

        return new { studentId = userId, level, averageExam = average, completed = done.Count, next };
    }

    // ---- certificates (#4): deterministic, signed, no new table ----------------
    private static string Sign(Guid user, Guid path, string flagKey)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(flagKey));
        var digest = hmac.ComputeHash(Encoding.UTF8.GetBytes("RayatSecure-CERT|" + user.ToString("N") + "|" + path.ToString("N")));
        return Convert.ToHexString(digest).ToLowerInvariant()[..12];
    }

    public static string Number(Guid user, Guid path, string flagKey) =>
        "RayatSecure-" + user.ToString("N") + path.ToString("N") + "-" + Sign(user, path, flagKey);

    public static readonly Regex NumberPattern =
        new("^RayatSecure-([0-9a-fA-F]{32})([0-9a-fA-F]{32})-([0-9a-fA-F]{12})$", RegexOptions.Compiled);

    public static async Task<object> Certificates(Guid userId, AppDb db, IConfiguration cfg)
    {
        var flagKey = cfg["Security:FlagKey"] ?? "";
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId);
        var paths = await db.Collections.AsNoTracking().Where(c => c.Kind == "Path" && c.Active)
            .Select(c => new { c.Id, c.Name, c.Description }).ToListAsync();
        var links = await db.CollectionLabs.AsNoTracking().ToListAsync();
        var finished = await db.Runs.AsNoTracking().Where(r => r.StudentId == userId && r.FinishedAt != null)
            .Select(r => new { r.LabId, r.FinishedAt }).ToListAsync();
        var finishedIds = finished.Select(f => f.LabId).ToHashSet();
        var labs = await PublishedLabs(db);
        var byId = labs.ToDictionary(l => l.Id);
        var list = new List<object>();
        foreach (var path in paths)
        {
            var labIds = links.Where(x => x.CollectionId == path.Id).Select(x => x.LabId).Distinct().ToList();
            if (labIds.Count == 0 || !labIds.All(id => finishedIds.Contains(id))) continue;
            var issued = finished.Where(f => labIds.Contains(f.LabId) && f.FinishedAt != null)
                .Max(f => f.FinishedAt!.Value);
            var skills = labIds.Where(byId.ContainsKey).SelectMany(id => byId[id].Skills).Distinct().ToList();
            var number = Number(userId, path.Id, flagKey);
            list.Add(new
            {
                number,
                pathId = path.Id,
                pathName = path.Name,
                holder = user?.FullName ?? "",
                issuedAtUtc = issued,
                issuer = "RayatSecure / CyberLabs",
                skills,
                labCount = labIds.Count,
                verifyUrl = "/verify/" + number
            });
        }
        return new { studentId = userId, certificates = list, generatedAtUtc = DateTime.UtcNow };
    }

    public static async Task<object?> Verify(string number, AppDb db, IConfiguration cfg)
    {
        var m = NumberPattern.Match(number ?? "");
        if (!m.Success) return null;
        var user = Guid.Parse(m.Groups[1].Value);
        var path = Guid.Parse(m.Groups[2].Value);
        var expected = Sign(user, path, cfg["Security:FlagKey"] ?? "");
        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(m.Groups[3].Value.ToLowerInvariant())))
            return null;
        var holder = await db.Users.AsNoTracking().Where(u => u.Id == user)
            .Select(u => new { u.FullName, u.Username }).FirstOrDefaultAsync();
        var pathRow = await db.Collections.AsNoTracking().Where(c => c.Id == path && c.Kind == "Path")
            .Select(c => new { c.Name, c.Description }).FirstOrDefaultAsync();
        if (holder is null || pathRow is null) return null;
        var labIds = await db.CollectionLabs.AsNoTracking().Where(x => x.CollectionId == path)
            .Select(x => x.LabId).Distinct().ToListAsync();
        var finished = labIds.Count > 0 && await db.Runs.AsNoTracking()
            .CountAsync(r => r.StudentId == user && r.FinishedAt != null && labIds.Contains(r.LabId)) == labIds.Count;
        if (!finished) return null;
        var issued = await db.Runs.AsNoTracking()
            .Where(r => r.StudentId == user && r.FinishedAt != null && labIds.Contains(r.LabId))
            .MaxAsync(r => r.FinishedAt);
        var labs = await PublishedLabs(db);
        var skills = labIds.Where(id => labs.Any(l => l.Id == id))
            .SelectMany(id => labs.First(l => l.Id == id).Skills).Distinct().ToList();
        return new
        {
            valid = true,
            number,
            holder = holder.FullName,
            username = holder.Username,
            pathName = pathRow.Name,
            pathDescription = pathRow.Description,
            issuedAtUtc = issued,
            issuer = "RayatSecure / CyberLabs",
            skills,
            labCount = labIds.Count,
            verifiedAtUtc = DateTime.UtcNow
        };
    }
}
