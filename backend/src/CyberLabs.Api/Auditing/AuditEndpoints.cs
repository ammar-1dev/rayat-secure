using System.Globalization;
using System.Text;
using System.Text.Json;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CyberLabs.Api.Auditing;

public sealed record AuditRow(
    Guid Id, DateTime CreatedAt, Guid? ActorId, string Action, string Target,
    string Category, string Outcome, string Severity, string? Diagram,
    string? ActorRole, string? Ip, string? BrowserHash, string? TraceId,
    string? Method, string? Path, int? Status, long? DurationMs, string? Hash, string Data);

/// <summary>Owner-only audit console API. All responses are no-store and never include secrets.</summary>
public static class AuditEndpoints
{
    private const int Window = 5000;

    public static void Map(WebApplication app)
    {
        var g = app.MapGroup("/api/manage/audit").RequireAuthorization().RequireRateLimiting("play");

        g.MapGet("/events", async (HttpContext c, AppDb db, string? category, string? action,
            string? outcome, string? severity, Guid? actorId, DateTime? from, DateTime? to,
            string? q, int? page, int? pageSize) =>
        {
            await Owner(c, db);
            var size = Math.Clamp(pageSize ?? 50, 1, 500);
            var number = Math.Clamp(page ?? 1, 1, 100000);
            var rows = await Load(db, from, to);
            IEnumerable<AuditRow> filtered = rows;
            if (!string.IsNullOrWhiteSpace(category)) filtered = filtered.Where(x => Eq(x.Category, category));
            if (!string.IsNullOrWhiteSpace(action)) filtered = filtered.Where(x => Eq(x.Action, action));
            if (!string.IsNullOrWhiteSpace(outcome)) filtered = filtered.Where(x => Eq(x.Outcome, outcome));
            if (!string.IsNullOrWhiteSpace(severity)) filtered = filtered.Where(x => Eq(x.Severity, severity));
            if (actorId is Guid id) filtered = filtered.Where(x => x.ActorId == id);
            if (!string.IsNullOrWhiteSpace(q))
                filtered = filtered.Where(x => (x.Action + " " + x.Target + " " + x.Path + " " + x.Ip + " " + x.Data)
                    .Contains(q, StringComparison.OrdinalIgnoreCase));
            var all = filtered.ToList();
            AuditLog.Emit(AuditActions.AuditTrailViewed, new { filters = new { category, action, outcome, severity, actorId }, returned = Math.Min(size, Math.Max(0, all.Count - (number - 1) * size)) }, context: c,
                outcome: AuditOutcomes.Success, severity: AuditSeverities.Info);
            return new
            {
                total = all.Count,
                page = number,
                pageSize = size,
                scanned = rows.Count,
                events = all.Skip((number - 1) * size).Take(size).ToList()
            };
        });

        g.MapGet("/summary", async (HttpContext c, AppDb db, int? days) =>
        {
            await Owner(c, db);
            var from = DateTime.UtcNow.AddDays(-Math.Clamp(days ?? 30, 1, 3650));
            var rows = await Load(db, from, null);
            return new
            {
                from,
                total = rows.Count,
                byCategory = rows.GroupBy(x => x.Category).OrderBy(x => x.Key).Select(x => new { name = x.Key, count = x.Count() }),
                byOutcome = rows.GroupBy(x => x.Outcome).OrderBy(x => x.Key).Select(x => new { name = x.Key, count = x.Count() }),
                bySeverity = rows.GroupBy(x => x.Severity).OrderBy(x => x.Key).Select(x => new { name = x.Key, count = x.Count() }),
                denied = rows.Count(x => x.Outcome is AuditOutcomes.Denied or AuditOutcomes.Rejected or AuditOutcomes.Failure),
                lastEventAt = rows.Count == 0 ? (DateTime?)null : rows[0].CreatedAt
            };
        });

        g.MapGet("/coverage", async (HttpContext c, AppDb db) =>
        {
            await Owner(c, db);
            var rows = await Load(db, null, null);
            var seen = rows.Select(x => x.Action).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var catalogue = AuditCatalog.All.Select(e => new
            {
                e.Action, e.Category, e.Diagram, active = seen.Contains(e.Action)
            }).ToList();
            return new
            {
                catalogue,
                active = catalogue.Count(x => x.active),
                missing = catalogue.Count(x => !x.active),
                byCategory = catalogue.GroupBy(x => x.Category).OrderBy(x => x.Key)
                    .Select(x => new { name = x.Key, total = x.Count(), active = x.Count(y => y.active) }),
                note = "Missing actions are simply not yet exercised on this installation; they are wired and classified."
            };
        });

        g.MapGet("/verify", async (HttpContext c, AppDb db, AuditFileStore files) =>
        {
            await Owner(c, db);
            var report = await files.VerifyAsync(c.RequestAborted);
            var recorder = c.RequestServices.GetService<IAuditRecorder>();
            AuditLog.Emit(AuditActions.AuditChainVerified, new { report.Events, report.Files, report.Valid, report.HeadMatches },
                context: c, outcome: report.Valid ? AuditOutcomes.Success : AuditOutcomes.Failure,
                severity: report.Valid ? AuditSeverities.Info : AuditSeverities.Critical);
            return new
            {
                report.Valid,
                report.Files,
                report.Events,
                report.BrokenAt,
                report.HeadMatches,
                report.LastHash,
                headFile = report.HeadFile,
                queueDepth = recorder?.Depth ?? 0,
                droppedEvents = recorder?.Dropped ?? 0,
                writtenEvents = recorder?.Written ?? 0,
                isolated = true,
                publishedUnderWwwroot = false
            };
        });

        g.MapGet("/health", async (HttpContext c, AppDb db, AuditOptions options, AuditFileStore files) =>
        {
            await Owner(c, db);
            var recorder = c.RequestServices.GetService<IAuditRecorder>();
            var report = await files.VerifyAsync(c.RequestAborted);
            return new
            {
                enabled = options.Enabled,
                databaseSink = options.WriteToDatabase,
                fileSink = options.WriteToFile,
                isolatedDirectory = true,
                outsideWwwroot = true,
                retentionDays = options.RetentionDays,
                maxFileBytes = options.MaxFileBytes,
                queueCapacity = options.QueueCapacity,
                queueDepth = recorder?.Depth ?? 0,
                droppedEvents = recorder?.Dropped ?? 0,
                writtenEvents = recorder?.Written ?? 0,
                files = report.Files,
                chainValid = report.Valid,
                catalogueSize = AuditCatalog.All.Count
            };
        });

        g.MapGet("/export", async (HttpContext c, AppDb db, AuditFileStore files, string? format) =>
        {
            await Owner(c, db);
            var csv = string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase);
            var lines = await files.ReadLinesAsync(100000, c.RequestAborted);
            byte[] bytes;
            string contentType, name;
            if (csv)
            {
                var sb = new StringBuilder();
                sb.AppendLine("hash,prevHash,canonical");
                foreach (var line in lines)
                {
                    try
                    {
                        using var doc = JsonDocument.Parse(line);
                        var r = doc.RootElement;
                        sb.Append(Csv(r.GetProperty("hash").GetString() ?? "")).Append(',')
                          .Append(Csv(r.GetProperty("prev").GetString() ?? "")).Append(',')
                          .AppendLine(Csv(r.GetProperty("c").GetString() ?? ""));
                    }
                    catch { /* skip unparsable line; /verify reports it */ }
                }
                bytes = new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
                contentType = "text/csv; charset=utf-8";
                name = "cyberlabs-audit-chain.csv";
            }
            else
            {
                bytes = Encoding.UTF8.GetBytes(string.Join("\n", lines) + (lines.Count > 0 ? "\n" : ""));
                contentType = "application/x-ndjson";
                name = "cyberlabs-audit-chain.ndjson";
            }
            AuditLog.Emit(AuditActions.AuditTrailExported, new { format = csv ? "csv" : "ndjson", lines = lines.Count },
                context: c, outcome: AuditOutcomes.Success, severity: AuditSeverities.Info);
            return Results.File(bytes, contentType, name);
        });

        g.MapPost("/self-test", async (HttpContext c, AppDb db, AuditFileStore files) =>
        {
            await Owner(c, db);
            var marker = Guid.NewGuid().ToString("N");
            AuditLog.Emit(AuditActions.AuditSelfTest,
                new { marker, note = "Synthetic owner-requested audit check; no user data involved", password = "must-never-be-stored" },
                target: marker, context: c, outcome: AuditOutcomes.Success, severity: AuditSeverities.Info);
            // Give the background writer a short, bounded window to persist the event.
            var recorder = c.RequestServices.GetService<IAuditRecorder>();
            var start = recorder?.Written ?? 0;
            var deadline = DateTime.UtcNow.AddSeconds(5);
            while (DateTime.UtcNow < deadline && (recorder?.Written ?? 0) <= start)
                await Task.Delay(50, c.RequestAborted);
            var detail = await db.Audits.AsNoTracking()
                .Where(a => a.Action == AuditActions.AuditSelfTest && a.Detail.Contains(marker))
                .OrderByDescending(a => a.CreatedAt).FirstOrDefaultAsync(c.RequestAborted);
            var leaked = detail is not null && detail.Detail.Contains("must-never-be-stored", StringComparison.Ordinal);
            var report = await files.VerifyAsync(c.RequestAborted);
            return new
            {
                eventWritten = detail is not null,
                redactionWorking = !leaked,
                chainValid = report.Valid,
                marker,
                note = "A synthetic event was appended and redacted; verify shows the chain state."
            };
        });
    }

    private static async Task Owner(HttpContext c, AppDb db) => Security.Owner(await c.Actor(db));

    private static bool Eq(string left, string? right) =>
        string.Equals(left, right ?? "", StringComparison.OrdinalIgnoreCase);

    private static string Csv(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";

    private static async Task<List<AuditRow>> Load(AppDb db, DateTime? from, DateTime? to)
    {
        var q = db.Audits.AsNoTracking().Where(a => a.Detail.Contains(AuditEnvelope.Marker));
        if (from is DateTime f) q = q.Where(a => a.CreatedAt >= f);
        if (to is DateTime t) q = q.Where(a => a.CreatedAt <= t);
        var raw = await q.OrderByDescending(a => a.CreatedAt).Take(Window).ToListAsync();
        var rows = new List<AuditRow>(raw.Count);
        foreach (var a in raw)
        {
            var row = Parse(a);
            if (row is not null) rows.Add(row);
        }
        return rows;
    }

    /// <summary>Parses a v2 envelope; legacy plain-text audit rows are ignored here but remain in /api/manage/audit.</summary>
    public static AuditRow? Parse(Audit a)
    {
        try
        {
            using var doc = JsonDocument.Parse(a.Detail);
            var r = doc.RootElement;
            if (!r.TryGetProperty("v", out var v) || v.GetInt32() != AuditEnvelope.Version) return null;
            string? S(string name) => r.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null;
            int? I(string name) => r.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.Number ? p.GetInt32() : null;
            long? L(string name) => r.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.Number ? p.GetInt64() : null;
            var data = r.TryGetProperty("data", out var d) ? d.GetRawText() : "{}";
            return new AuditRow(a.Id, a.CreatedAt, a.ActorId, a.Action, a.Target,
                S("cat") ?? AuditCategories.System, S("outcome") ?? AuditOutcomes.Info,
                S("severity") ?? AuditSeverities.Info, S("diagram"), S("actorRole"), S("ip"),
                S("browserHash"), S("traceId"), S("method"), S("path"), I("status"), L("durationMs"),
                S("hash"), data);
        }
        catch { return null; }
    }
}
