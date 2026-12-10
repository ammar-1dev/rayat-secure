using System.Reflection;
using System.Text.Json;
using CyberLabs.Api.Auditing;
using CyberLabs.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;

namespace CyberLabs.Tests;

/// <summary>Pure-logic tests for the logging &amp; auditing subsystem (no database required).</summary>
public class AuditTests
{
    private static AuditOptions Options(string dir) => new()
    {
        Enabled = true,
        WriteToDatabase = false,
        WriteToFile = true,
        ResolvedDirectory = dir,
        RetentionDays = 30,
        MaxFileBytes = 8L * 1024 * 1024
    };

    private static string TempDir()
    {
        var p = Path.Combine(Path.GetTempPath(), "rayat-audit-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(p);
        return p;
    }

    private static AuditEvent Event(string action, object? data = null) => new()
    {
        Action = action,
        Category = AuditCatalog.CategoryOf(action),
        Outcome = AuditOutcomes.Success,
        Severity = AuditSeverities.Info,
        ActorId = Guid.NewGuid(),
        Target = Guid.NewGuid().ToString(),
        Ip = "10.0.0.7",
        TraceId = "trace-1",
        Method = "POST",
        Path = "/api/auth/login",
        Status = 200,
        DurationMs = 12,
        Data = AuditSanitizer.Serialize(data)
    };

    // ---------------------------------------------------------------- catalogue
    [Fact]
    public void Catalogue_Covers_All_Six_Business_Modules()
    {
        string[] modules =
        [
            AuditCategories.Authentication, AuditCategories.Assessment, AuditCategories.Authoring,
            AuditCategories.Coursework, AuditCategories.Resources, AuditCategories.Backup
        ];
        foreach (var module in modules)
            Assert.Contains(AuditCatalog.All, e => e.Category == module && e.Diagram.Length > 0);
        Assert.True(AuditCatalog.All.Count >= 90);
    }

    [Fact]
    public void Catalogue_Has_Unique_Action_Names()
    {
        var names = AuditCatalog.All.Select(e => e.Action).ToList();
        Assert.Equal(names.Count, names.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Theory]
    // D03 / D14
    [InlineData("POST", "/api/auth/login", 200, true, AuditCategories.Authentication, AuditActions.LoginAttempt)]
    [InlineData("POST", "/api/auth/login", 401, true, AuditCategories.Authentication, AuditActions.LoginAttempt)]
    [InlineData("POST", "/api/auth/refresh", 200, true, AuditCategories.Authentication, AuditActions.SessionRefreshed)]
    [InlineData("POST", "/api/auth/page/claim", 200, true, AuditCategories.Authentication, AuditActions.PageLeaseClaimed)]
    [InlineData("POST", "/api/auth/captcha/challenge", 200, true, AuditCategories.Authentication, AuditActions.CaptchaChallengeIssued)]
    // D05 / D06 / D14
    [InlineData("POST", "/api/play/runs/3b1e6a10-1111-2222-3333-444444444444/sections/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee/attempts", 200, true, AuditCategories.Assessment, AuditActions.AssessmentAttemptStarted)]
    [InlineData("PUT", "/api/play/attempts/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee/answers", 200, true, AuditCategories.Assessment, AuditActions.AssessmentAnswersSaved)]
    [InlineData("POST", "/api/play/attempts/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee/submit", 200, true, AuditCategories.Assessment, AuditActions.AssessmentSubmitted)]
    [InlineData("POST", "/api/assessment/attempts/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee/decision", 200, true, AuditCategories.Assessment, AuditActions.AssessmentWarningDecision)]
    // D04 / D07 / D12 / D13
    [InlineData("PUT", "/api/manage/labs/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee", 200, true, AuditCategories.Authoring, AuditActions.LabSaved)]
    [InlineData("POST", "/api/manage/labs/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee/publish", 200, true, AuditCategories.Authoring, AuditActions.LabPublished)]
    [InlineData("PUT", "/api/library/uploads/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee/chunk", 200, true, AuditCategories.Authoring, AuditActions.LibraryChunkUploaded)]
    [InlineData("POST", "/api/lab-transfer/exports", 200, true, AuditCategories.Authoring, AuditActions.LabExportRequested)]
    // D08 / D15
    [InlineData("POST", "/api/assignments/join", 200, true, AuditCategories.Coursework, AuditActions.CourseworkJoined)]
    [InlineData("POST", "/api/assignments/uploads/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee/submit", 200, true, AuditCategories.Coursework, AuditActions.CourseworkSubmitted)]
    // D10 / D11
    [InlineData("POST", "/api/owner/backups/run", 202, true, AuditCategories.Backup, AuditActions.BackupRequested)]
    // Security / governance overrides
    [InlineData("GET", "/api/owner/backups/resources", 403, true, AuditCategories.AccessControl, AuditActions.AuthorizationDenied)]
    [InlineData("GET", "/api/assets/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee/content", 429, true, AuditCategories.Resources, AuditActions.RateLimitRejected)]
    [InlineData("GET", "/api/library/files/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee/content", 416, true, AuditCategories.Resources, AuditActions.RangeRejected)]
    [InlineData("POST", "/api/manage/labs", 500, true, AuditCategories.System, AuditActions.ServerError)]
    public void Classify_Maps_Routes_To_Modules(string method, string path, int status, bool audit, string category, string action)
    {
        var d = AuditCatalog.Classify(method, path, status);
        Assert.Equal(audit, d.ShouldAudit);
        Assert.Equal(category, d.Category);
        Assert.Equal(action, d.Action);
    }

    [Fact]
    public void Classify_Skips_Successful_High_Frequency_Polls_But_Not_Their_Failures()
    {
        Assert.False(AuditCatalog.Classify("POST", "/api/assessment/attempts/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee/observe", 200).ShouldAudit);
        Assert.True(AuditCatalog.Classify("POST", "/api/assessment/attempts/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee/observe", 409).ShouldAudit);
        Assert.False(AuditCatalog.Classify("GET", "/api/health", 200).ShouldAudit);
        Assert.False(AuditCatalog.Classify("GET", "/index.html", 200).ShouldAudit); // static files are not audited
    }

    [Fact]
    public void Classify_Audits_Sensitive_Reads()
    {
        Assert.True(AuditCatalog.Classify("GET", "/api/manage/audit/events", 200).ShouldAudit);
        Assert.True(AuditCatalog.Classify("GET", "/api/owner/backups", 200).ShouldAudit);
        Assert.True(AuditCatalog.Classify("GET", "/api/lab-transfer/jobs/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee/download", 200).ShouldAudit);
    }

    [Fact]
    public void TargetFrom_Extracts_First_Guid()
    {
        Assert.Equal("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
            AuditCatalog.TargetFrom("/api/play/attempts/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee/submit"));
        Assert.Equal("", AuditCatalog.TargetFrom("/api/auth/login"));
    }

    // ---------------------------------------------------------------- redaction
    [Fact]
    public void Sanitizer_Redacts_Every_Secret_And_Keeps_Ids()
    {
        var json = AuditSanitizer.Serialize(new
        {
            userId = Guid.NewGuid(),
            password = "SuperSecret934!",
            confirmPassword = "SuperSecret934!",
            accessToken = "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxIn0.signature-value-long",
            captcha = new { answer = "correct-captcha-answer", flag = "RAYAT{secret}" },
            answers = new[] { "A", "B" },
            sha256 = "ABCDEF0123456789",
            status = 200
        });
        Assert.DoesNotContain("SuperSecret934!", json);
        Assert.DoesNotContain("correct-captcha-answer", json);
        Assert.DoesNotContain("RAYAT{secret}", json);
        Assert.DoesNotContain("eyJhbGciOiJIUzI1NiJ9", json);
        Assert.Contains("REDACTED", json);
        Assert.Contains("\"sha256\"", json); // hashes are intentionally retained
        Assert.Contains("\"status\":200", json);
        using var doc = JsonDocument.Parse(json);
        Assert.Equal(200, doc.RootElement.GetProperty("status").GetInt32());
    }

    [Fact]
    public void Sanitizer_Redacts_Token_Like_Values_Even_Under_Innocent_Keys()
    {
        var jwt = "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxIn0.abcdefghijklmnopqrstuvwxyz123456";
        var json = AuditSanitizer.Serialize(new { note = jwt });
        Assert.DoesNotContain(jwt, json);
        Assert.Contains("REDACTED", json);
    }

    [Fact]
    public void Sanitizer_Bounds_Strings_And_Total_Size()
    {
        var longValue = new string('x', 20000);
        var json = AuditSanitizer.Serialize(new { description = longValue });
        Assert.True(json.Length <= AuditSanitizer.MaxStringLength + 256);
        Assert.DoesNotContain(new string('x', 1000), json);
        var huge = AuditSanitizer.Serialize(Enumerable.Range(0, 5000).Select(i => new { label = "item-" + i }).ToList());
        Assert.Contains("oversize", huge);
    }

    [Fact]
    public void Sanitizer_Keeps_Sha256_Fingerprints_But_Still_Redacts_Tokens()
    {
        var sha = new string('A', 64);
        var json = AuditSanitizer.Serialize(new { sha256 = sha, fileHash = sha, accessToken = sha, password = "p" });
        Assert.Contains(sha, json);                       // hash fields are evidence, not secrets
        Assert.Contains("\"sha256\"", json);
        Assert.Contains("REDACTED", json);
        Assert.DoesNotContain("\"password\":\"p\"", json);
    }

    [Fact]
    public void Sanitizer_Fingerprint_Is_Stable_And_Not_The_Value()
    {
        Assert.Equal(AuditSanitizer.Fingerprint("abc"), AuditSanitizer.Fingerprint("abc"));
        Assert.NotEqual(AuditSanitizer.Fingerprint("abc"), AuditSanitizer.Fingerprint("abd"));
        Assert.DoesNotContain("abc", AuditSanitizer.Fingerprint("abc"));
        Assert.Equal("unknown", AuditSanitizer.Ip(null));
        Assert.Equal("127.0.0.1", AuditSanitizer.Ip("::ffff:127.0.0.1"));
    }

    // ---------------------------------------------------------------- hash chain
    [Fact]
    public void Chain_Seals_And_Verifies_A_Sequence()
    {
        var events = Enumerable.Range(0, 25).Select(i => Event(AuditActions.LoginAttempt, new { n = i })).ToList();
        var previous = AuditChain.Genesis;
        var lines = new List<string>();
        foreach (var e in events)
        {
            AuditChain.Seal(e, previous);
            Assert.Equal(64, e.Hash.Length);
            lines.Add(AuditChain.Line(e));
            previous = e.Hash;
        }
        var check = AuditChain.Genesis;
        for (var i = 0; i < lines.Count; i++)
        {
            Assert.True(AuditChain.VerifyLine(lines[i], check, out var hash, out var prev), $"line {i}");
            Assert.Equal(check, prev);
            check = hash;
        }
    }

    [Fact]
    public void Chain_Detects_Edited_And_Deleted_Lines()
    {
        var a = Event(AuditActions.LoginAttempt, new { n = 1 });
        var b = Event(AuditActions.LoginAttempt, new { n = 2 });
        AuditChain.Seal(a, AuditChain.Genesis);
        AuditChain.Seal(b, a.Hash);
        var lineA = AuditChain.Line(a);
        var lineB = AuditChain.Line(b);
        // Choose a replacement byte that is guaranteed to differ from the original first
        // character (a hash beginning with '0' used to make this test flaky).
        var replacement = a.Hash[0] == '0' ? '1' : '0';
        var tampered = lineA.Replace("\"hash\":\"" + a.Hash, "\"hash\":\"" + replacement + a.Hash[1..]);
        Assert.NotEqual(lineA, tampered);
        Assert.False(AuditChain.VerifyLine(tampered, AuditChain.Genesis, out _, out _));
        Assert.False(AuditChain.VerifyLine(lineB, AuditChain.Genesis, out _, out _)); // deletion of a breaks b's link
    }

    // ---------------------------------------------------------------- file store
    [Fact]
    public async Task FileStore_Writes_An_Isolated_Valid_Chain()
    {
        var dir = TempDir();
        try
        {
            var store = new AuditFileStore(Options(dir), NullLogger<AuditFileStore>.Instance);
            var events = Enumerable.Range(0, 12).Select(i => Event(AuditActions.LoginAttempt, new { n = i })).ToList();
            Assert.Equal(12, await store.AppendAsync(events));
            var report = await store.VerifyAsync();
            Assert.True(report.Valid, report.BrokenAt);
            Assert.Equal(12, report.Events);
            Assert.True(report.HeadMatches);
            Assert.Single(Directory.GetFiles(dir, "audit-*.ndjson"));
            Assert.True(File.Exists(Path.Combine(dir, "README-DO-NOT-PUBLISH.txt")));
            var lines = await store.ReadLinesAsync();
            Assert.Equal(12, lines.Count);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task FileStore_Detects_Tampering_And_Truncation()
    {
        var dir = TempDir();
        try
        {
            var store = new AuditFileStore(Options(dir), NullLogger<AuditFileStore>.Instance);
            await store.AppendAsync(Enumerable.Range(0, 6).Select(i => Event(AuditActions.LoginAttempt, new { n = i })).ToList());
            var file = Directory.GetFiles(dir, "audit-*.ndjson").Single();
            var lines = (await File.ReadAllLinesAsync(file)).ToList();
            lines[2] = lines[2].Replace("\"hash\":\"", "\"hash\":\"0");
            await File.WriteAllLinesAsync(file, lines);
            var tampered = await store.VerifyAsync();
            Assert.False(tampered.Valid);
            Assert.NotNull(tampered.BrokenAt);

            // restore, then delete the tail: head.json still points at the removed hash
            var store2 = new AuditFileStore(Options(dir), NullLogger<AuditFileStore>.Instance);
            await File.WriteAllLinesAsync(file, lines.Take(lines.Count - 1));
            var truncated = await store2.VerifyAsync();
            Assert.False(truncated.Valid);
            Assert.False(truncated.HeadMatches);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task FileStore_Chain_Survives_Day_Rotation()
    {
        var dir = TempDir();
        try
        {
            var options = Options(dir);
            options.MaxFileBytes = 1024; // force rotation on the second batch
            var store = new AuditFileStore(options, NullLogger<AuditFileStore>.Instance);
            await store.AppendAsync(Enumerable.Range(0, 5).Select(i => Event(AuditActions.LoginAttempt, new { n = i })).ToList());
            await store.AppendAsync(Enumerable.Range(5, 5).Select(i => Event(AuditActions.LoginAttempt, new { n = i })).ToList());
            var report = await store.VerifyAsync();
            Assert.True(report.Valid, report.BrokenAt);
            Assert.Equal(10, report.Events);
        }
        finally { Directory.Delete(dir, true); }
    }

    // ---------------------------------------------------------------- DB envelope
    [Fact]
    public void Envelope_Round_Trips_Through_The_Owner_Query_Parser()
    {
        var e = Event(AuditActions.AssessmentWarningRaised, new { warningCount = 2, password = "must-not-leak" });
        AuditChain.Seal(e, AuditChain.Genesis);
        var detail = AuditWriter.Envelope(e);
        Assert.DoesNotContain("must-not-leak", detail);
        var row = AuditEndpoints.Parse(new Audit { Action = e.Action, Target = e.Target, Detail = detail, ActorId = e.ActorId });
        Assert.NotNull(row);
        Assert.Equal(AuditCategories.Assessment, row!.Category);
        Assert.Equal(AuditActions.AssessmentWarningRaised, row.Action);
        Assert.Equal(e.Hash, row.Hash);
        Assert.Equal("10.0.0.7", row.Ip);
        Assert.Equal(200, row.Status);
        Assert.Contains("REDACTED", row.Data);
    }

    [Fact]
    public void Envelope_Ignores_Legacy_Plain_Text_Audit_Rows()
    {
        Assert.Null(AuditEndpoints.Parse(new Audit { Action = "LabSaved", Target = "x", Detail = "Schedule updated; secrets omitted." }));
    }

    // ---------------------------------------------------------------- configuration
    private sealed class Env(string root) : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "CyberLabs.Api";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = Path.Combine(root, "wwwroot");
        public string ContentRootPath { get; set; } = root;
        public string EnvironmentName { get; set; } = "Production";
    }

    [Fact]
    public void Every_Declared_Action_Has_A_Catalog_Entry_And_Diagram()
    {
        var constants = typeof(AuditActions)
            .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue()!)
            .ToList();
        Assert.True(constants.Count >= 90, "Expected the full D03–D15 action taxonomy.");
        var known = AuditCatalog.All.Select(e => e.Action).ToHashSet(StringComparer.Ordinal);
        foreach (var action in constants)
        {
            Assert.Contains(action, known);
            Assert.False(string.IsNullOrWhiteSpace(AuditCatalog.DiagramOf(action)), action + " has no diagram reference");
            Assert.Contains(AuditCatalog.CategoryOf(action), AuditCategories.All);
        }
        Assert.Equal(known.Count, AuditCatalog.All.Select(e => e.Action).Distinct().Count());
    }

    [Fact]
    public void Options_Default_Directory_Is_Outside_Wwwroot()
    {
        var root = TempDir();
        try
        {
            Directory.CreateDirectory(Path.Combine(root, "wwwroot"));
            var cfg = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Backup:ProjectRoot"] = root
            }).Build();
            var o = AuditOptions.Resolve(cfg, new Env(root));
            Assert.Equal(Path.Combine(root, ".local", "audit"), o.ResolvedDirectory);
            Assert.DoesNotContain("wwwroot", o.ResolvedDirectory);
            Assert.True(o.Enabled);
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public void Options_Reject_A_Public_Wwwroot_Directory()
    {
        var root = TempDir();
        try
        {
            var cfg = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Audit:Directory"] = Path.Combine(root, "wwwroot", "logs")
            }).Build();
            Assert.Throws<InvalidOperationException>(() => AuditOptions.Resolve(cfg, new Env(root)));
        }
        finally { Directory.Delete(root, true); }
    }
}
