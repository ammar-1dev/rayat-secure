using System.Text.Json;
using CyberLabs.Api.Auditing;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CyberLabs.Api.Studio;

/// <summary>
/// Suggestions #6 and #10 — doctor analytics and a platform operations centre.
/// Both are read-only projections over existing 0.7 tables and the audit trail.
/// </summary>
public static class Analytics
{
    public static async Task<object> Doctor(AppDb db)
    {
        var attempts = await (from a in db.Attempts.AsNoTracking()
                              join r in db.Runs.AsNoTracking() on a.RunId equals r.Id
                              where a.SubmittedAt != null
                              select new
                              {
                                  a.Id, a.RunId, a.SectionId, a.Percentage, a.Passed,
                                  a.WarningCount, a.SubmittedAt, a.CreatedAt,
                                  r.StudentId, r.LabId, r.RoomId
                              }).Take(20000).ToListAsync();

        var labs = await db.Labs.AsNoTracking().Select(l => new { l.Id, l.Name }).ToListAsync();
        var labName = labs.ToDictionary(l => l.Id, l => l.Name);
        var students = await db.Users.AsNoTracking().Where(u => u.Role == "Student")
            .Select(u => new { u.Id, u.FullName, u.Username }).ToListAsync();
        var studentName = students.ToDictionary(s => s.Id, s => string.IsNullOrWhiteSpace(s.FullName) ? s.Username : s.FullName);

        var hardest = await db.AssessmentAnswers.AsNoTracking()
            .GroupBy(a => new { a.QuestionId, a.Text })
            .Select(g => new { g.Key.QuestionId, g.Key.Text, total = g.Count(), correct = g.Count(a => a.Correct) })
            .OrderBy(x => (double)x.correct / x.total).ThenByDescending(x => x.total)
            .Take(12).ToListAsync();

        var slowest = attempts.Where(a => a.SubmittedAt != null)
            .GroupBy(a => new { a.LabId, a.SectionId })
            .Select(g => new
            {
                g.Key.LabId,
                lab = labName.TryGetValue(g.Key.LabId, out var n) ? n : "لاب محذوف",
                sectionId = g.Key.SectionId,
                averageMinutes = Math.Round(g.Average(x => ((DateTime)x.SubmittedAt! - x.CreatedAt).TotalMinutes), 1),
                attempts = g.Count()
            }).OrderByDescending(x => x.averageMinutes).Take(12).ToList();

        var runs = await db.Runs.AsNoTracking().Select(r => new { r.LabId, r.FinishedAt, r.Points })
            .Take(20000).ToListAsync();
        var completion = runs.GroupBy(r => r.LabId).Select(g => new
        {
            labId = g.Key,
            lab = labName.TryGetValue(g.Key, out var n) ? n : "لاب محذوف",
            started = g.Count(),
            completed = g.Count(x => x.FinishedAt != null),
            rate = Math.Round(100.0 * g.Count(x => x.FinishedAt != null) / g.Count(), 1),
            averagePoints = Math.Round((double)g.Average(x => x.Points), 1)
        }).OrderBy(x => x.rate).Take(20).ToList();

        var support = attempts.GroupBy(a => a.StudentId).Select(g => new
        {
            studentId = g.Key,
            student = studentName.TryGetValue(g.Key, out var n) ? n : "طالب محذوف",
            average = Math.Round(g.Average(x => (double)x.Percentage), 1),
            failed = g.Count(x => !x.Passed),
            warnings = g.Sum(x => x.WarningCount)
        }).Where(x => x.average < 60 || x.warnings > 0).OrderBy(x => x.average).Take(20).ToList();

        var rooms = attempts.Where(a => a.RoomId != null).GroupBy(a => a.RoomId).Select(g => new
        {
            roomId = g.Key,
            attempts = g.Count(),
            average = Math.Round(g.Average(x => (double)x.Percentage), 1),
            passed = g.Count(x => x.Passed)
        }).ToList();

        var trend = attempts.Where(a => a.SubmittedAt != null)
            .GroupBy(a => new { week = a.SubmittedAt!.Value.AddDays(-(int)a.SubmittedAt.Value.DayOfWeek).Date })
            .Select(g => new { week = g.Key.week, attempts = g.Count(), average = Math.Round(g.Average(x => (double)x.Percentage), 1) })
            .OrderBy(x => x.week).TakeLast(12).ToList();

        return new
        {
            summary = new
            {
                attempts = attempts.Count,
                passed = attempts.Count(a => a.Passed),
                average = attempts.Count == 0 ? 0 : Math.Round(attempts.Average(a => (double)a.Percentage), 1),
                labs = labs.Count,
                activeStudents = attempts.Select(a => a.StudentId).Distinct().Count(),
                needSupport = support.Count
            },
            hardest, slowest, completion, support, rooms, trend,
            exports = new[] { "/api/manage/reports/excel", "/api/manage/reports/pdf" },
            generatedAtUtc = DateTime.UtcNow
        };
    }

    public static async Task<object> Operations(AppDb db, AuditOptions options, AuditFileStore files)
    {
        var since = DateTime.UtcNow.AddDays(-1);
        var rows = await db.Audits.AsNoTracking().Where(a => a.CreatedAt >= since)
            .Select(a => new { a.Action, a.Detail, a.CreatedAt }).Take(20000).ToListAsync();
        var categories = new Dictionary<string, int>(StringComparer.Ordinal);
        var severities = new Dictionary<string, int>(StringComparer.Ordinal);
        var outcomes = new Dictionary<string, int>(StringComparer.Ordinal);
        var actions = new Dictionary<string, int>(StringComparer.Ordinal);
        var pressure = new List<object>();
        int failedLogins = 0, serverErrors = 0, denied = 0, rateLimited = 0;
        foreach (var row in rows)
        {
            if (!row.Detail.Contains(AuditEnvelope.Marker)) continue;
            void Bump(Dictionary<string, int> d, string k) { if (k.Length == 0) return; d[k] = d.TryGetValue(k, out var v) ? v + 1 : 1; }
            Bump(actions, row.Action);
            if (row.Action == AuditActions.LoginAttempt && row.Detail.Contains("\"outcome\":\"Failure\"")) failedLogins++;
            if (row.Action == AuditActions.ServerError) serverErrors++;
            if (row.Action is AuditActions.AuthorizationDenied or AuditActions.AuthenticationDenied) denied++;
            if (row.Action == AuditActions.RateLimitRejected) rateLimited++;
            try
            {
                using var doc = JsonDocument.Parse(row.Detail);
                var root = doc.RootElement;
                string Get(string n) => root.TryGetProperty(n, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() ?? "" : "";
                Bump(categories, Get("cat")); Bump(severities, Get("severity")); Bump(outcomes, Get("outcome"));
                if (row.Action == AuditActions.ResourcePressureSample && root.TryGetProperty("data", out var data))
                    pressure.Add(new
                    {
                        at = row.CreatedAt,
                        workingMiB = data.TryGetProperty("workingMiB", out var w) ? w.ToString() : "",
                        pressure = data.TryGetProperty("pressure", out var p2) ? p2.ToString() : "",
                        cpuFraction = data.TryGetProperty("cpuFraction", out var c) ? c.ToString() : ""
                    });
            }
            catch (JsonException) { }
        }

        var chain = await files.VerifyAsync();
        var auditFiles = Directory.Exists(options.ResolvedDirectory)
            ? Directory.GetFiles(options.ResolvedDirectory, "audit-*.ndjson").Length : 0;
        return new
        {
            generatedAtUtc = DateTime.UtcNow,
            health = new
            {
                database = await db.Database.CanConnectAsync(),
                auditChainValid = chain.Valid,
                auditEvents = chain.Events,
                auditFiles,
                auditDirectoryIsolated = !options.ResolvedDirectory.Contains("wwwroot", StringComparison.OrdinalIgnoreCase)
            },
            resources = new
            {
                workingMiB = ResourceBudget.WorkingBytes / 1048576L,
                managedHeapMiB = GC.GetTotalMemory(false) / 1048576L,
                pressure = Math.Round(ResourceBudget.Pressure, 3),
                cpuFraction = Math.Round(ResourceBudget.CpuFraction, 3),
                heavyActive = ResourceBudget.HeavyActive,
                processorCount = Environment.ProcessorCount
            },
            activeSessions = await db.Sessions.AsNoTracking().CountAsync(s => !s.Revoked && s.ExpiresAt > DateTime.UtcNow),
            activeUsers = await db.Users.AsNoTracking().CountAsync(u => u.Active),
            loginFailuresLast24h = failedLogins,
            serverErrorsLast24h = serverErrors,
            deniedLast24h = denied,
            rateLimitedLast24h = rateLimited,
            categories, severities, outcomes, actions,
            pressureSamples = pressure.TakeLast(20).ToList()
        };
    }
}
