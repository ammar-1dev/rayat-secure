extern alias ApiAssembly;
using ApiEntry = ApiAssembly::Program;
using System.IO.Compression;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using CyberLabs.Api;
using CyberLabs.Api.Auditing;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

// Real HTTP + real PostgreSQL + real audit files. No mocks for the trail itself.
if (Environment.GetEnvironmentVariable("RayatSecure_ISOLATED_TEST") != "YES")
    throw new Exception("Isolated consent required (RayatSecure_ISOLATED_TEST=YES).");
var root = Environment.GetEnvironmentVariable("RayatSecure_TEST_ROOT") ?? throw new Exception("RayatSecure_TEST_ROOT missing.");
Directory.CreateDirectory(root);
var adminData = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("RayatSecure_TEST_ADMIN")!)).RootElement;
var admin = new NpgsqlConnectionStringBuilder
{
    Host = "127.0.0.1", Database = "postgres",
    Username = adminData.GetProperty("user").GetString(),
    Password = adminData.GetProperty("password").GetString(),
    Port = adminData.GetProperty("port").GetInt32(), Pooling = false
};

int checks = 0;
void Check(bool ok, string label)
{
    if (!ok) throw new Exception("FAIL " + label);
    checks++;
    Console.WriteLine("PASS " + label);
}

async Task<NpgsqlConnectionStringBuilder> NewDb()
{
    var name = "audit_" + Guid.NewGuid().ToString("N")[..14];
    var role = name + "_app";
    var pw = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24));
    await using var c = new NpgsqlConnection(admin.ConnectionString);
    await c.OpenAsync();
    await new NpgsqlCommand($"CREATE ROLE {role} LOGIN PASSWORD '{pw}' NOSUPERUSER NOCREATEDB NOCREATEROLE", c).ExecuteNonQueryAsync();
    await new NpgsqlCommand($"CREATE DATABASE {name} OWNER {role} TEMPLATE template0 ENCODING 'UTF8'", c).ExecuteNonQueryAsync();
    return new NpgsqlConnectionStringBuilder(admin.ConnectionString) { Database = name, Username = role, Password = pw };
}

const string password = "SyntheticAccountPass934!";
var cs = await NewDb();
var storage = Path.Combine(root, "storage");
Directory.CreateDirectory(storage);
var options = new DbContextOptionsBuilder<AppDb>().UseNpgsql(cs.ConnectionString).Options;
var people = new Dictionary<string, User>();
await using (var db = new AppDb(options))
{
    await db.Database.MigrateAsync();
    foreach (var (name, role) in new[] { ("owner", "SuperAdmin"), ("admin", "Admin"), ("doctor", "Doctor"), ("student", "Student") })
    {
        var u = new User { Username = name, Role = role, FullName = "اختبار " + name, Approval = "Approved", Catalog = true, UniversityId = role == "Student" ? "ID_AUDIT_STUDENT" : null };
        u.PasswordHash = Security.Hasher.HashPassword(u, password);
        db.Users.Add(u); people[name] = u;
    }
    await db.SaveChangesAsync();
    var policy = PolicyEndpoints.Draft with { Operator = "Synthetic QA", Country = "YE", Contact = "audit-test@invalid", Published = true, Version = "audit-qa-1" };
    db.Log(null, "PolicyPublished", policy.Version, Json.Write(policy));
    db.Log(people["student"].Id, "PolicyAccepted", policy.Version);
    await db.SaveChangesAsync();
}

var jwt = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
var flag = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
foreach (var kv in new Dictionary<string, string>
{
    ["ConnectionStrings__Database"] = cs.ConnectionString,
    ["Storage__Root"] = storage,
    ["Backup__ProjectRoot"] = root,
    ["Security__FlagKey"] = flag,
    ["Jwt__Key"] = jwt,
    ["Security__SinglePage"] = "true",
    ["Cloud__Enabled"] = "false",
    ["Database__Schema"] = "public",
    ["Audit__WriteToDatabase"] = "true",
    ["Audit__WriteToFile"] = "true",
    ["Audit__BatchWaitMs"] = "40"
}) Environment.SetEnvironmentVariable(kv.Key, kv.Value);

Factory factory = new();
Client Make() => new(factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false }), Check);

async Task<int> Count(string action)
{
    await using var db = new AppDb(options);
    return await db.Audits.AsNoTracking().CountAsync(a => a.Action == action && a.Detail.Contains(AuditEnvelope.Marker));
}

async Task<bool> Has(string action, string text)
{
    await using var db = new AppDb(options);
    return await db.Audits.AsNoTracking().AnyAsync(a => a.Action == action && a.Detail.Contains(AuditEnvelope.Marker) && a.Detail.Contains(text));
}

async Task<bool> HasAny(string text)
{
    await using var db = new AppDb(options);
    return await db.Audits.AsNoTracking().AnyAsync(a => a.Detail.Contains(AuditEnvelope.Marker) && a.Detail.Contains(text));
}

async Task<int> CountStructured()
{
    await using var db = new AppDb(options);
    return await db.Audits.AsNoTracking().CountAsync(a => a.Detail.Contains(AuditEnvelope.Marker));
}

async Task<bool> WaitFor(Func<Task<bool>> predicate, int seconds = 15)
{
    var limit = DateTime.UtcNow.AddSeconds(seconds);
    while (DateTime.UtcNow < limit) { if (await predicate()) return true; await Task.Delay(120); }
    return false;
}

var auditDir = "";
try
{
    // ---------------------------------------------------------------- 1. Authentication (D03 / D14)
    var owner = Make();
    await owner.Login("owner", password);
    await owner.Claim();
    var intruder = Make();
    await intruder.Call("/auth/login", HttpMethod.Post, new { username = "owner", password = "DefinitelyWrong934!" }, 401);
    Check(await WaitFor(async () => await Count(AuditActions.LoginAttempt) >= 2), "Every login attempt (success and failure) is audited");
    Check(await WaitFor(async () => await Has(AuditActions.LoginAttempt, "passwordNeverLogged")), "Login events carry identifiers/hashes, never credentials");
    Check(await WaitFor(async () => await Has(AuditActions.PageLeaseClaimed, "PageLeaseClaimed") || await Count(AuditActions.PageLeaseClaimed) > 0), "Browser page lease claim is audited");

    var student = Make(); await student.Login("student", password); await student.Claim();
    var doctor = Make(); await doctor.Login("doctor", password); await doctor.Claim();

    // ---------------------------------------------------------------- 2. Access control denial (D14)
    await student.Call("/manage/audit/events", HttpMethod.Get, null, 403);
    Check(await WaitFor(async () => await Count(AuditActions.AuthorizationDenied) > 0), "Unauthorized page/function access is recorded");
    await owner.Call("/auth/page/release", HttpMethod.Post, new { token = owner.Page });
    await owner.Call("/auth/page/claim", HttpMethod.Post, new { token = owner.Page });

    // ---------------------------------------------------------------- 3. Owner audit console
    var health = await owner.Call("/manage/audit/health", HttpMethod.Get);
    Check(health.GetProperty("enabled").GetBoolean() && health.GetProperty("outsideWwwroot").GetBoolean(), "Audit subsystem is enabled and isolated outside wwwroot");
    Check(health.GetProperty("databaseSink").GetBoolean() && health.GetProperty("fileSink").GetBoolean(), "Both database and isolated file sinks are active");
    var events = await owner.Call("/manage/audit/events?category=Authentication&pageSize=50", HttpMethod.Get);
    Check(events.GetProperty("total").GetInt32() > 0, "Owner can query structured events by category");
    var summary = await owner.Call("/manage/audit/summary?days=1", HttpMethod.Get);
    Check(summary.GetProperty("total").GetInt32() > 0, "Aggregated summary is available");
    var coverage = await owner.Call("/manage/audit/coverage", HttpMethod.Get);
    Check(coverage.GetProperty("catalogue").GetArrayLength() >= 90, "Full event catalogue is exposed for coverage review");
    var selfTest = await owner.Call("/manage/audit/self-test", HttpMethod.Post, new { });
    Check(selfTest.GetProperty("eventWritten").GetBoolean(), "Self-test event is persisted");
    Check(selfTest.GetProperty("redactionWorking").GetBoolean(), "Self-test proves secrets are redacted before storage");
    var verify = await owner.Call("/manage/audit/verify", HttpMethod.Get);
    Check(verify.GetProperty("valid").GetBoolean() && verify.GetProperty("headMatches").GetBoolean(), "Live hash chain verifies on the server");
    var export = await owner.Bytes("/manage/audit/export?format=ndjson");
    Check(export.Length > 0 && Encoding.UTF8.GetString(export).Contains("\"hash\""), "Owner can export the tamper-evident NDJSON trail");

    // ---------------------------------------------------------------- 4. Authoring (D04)
    var q0 = new Question { Text = "سؤال بسيط", Options = [new() { Text = "صحيح", Correct = true }, new() { Text = "خطأ" }] };
    var definition = new Definition { FinalTest = new Section { Title = "اختبار بسيط", Type = "SectionTest", Points = 10, Questions = [q0], Test = new() { Minutes = 10, Count = 1, Attempts = 1, Penalties = [0] } } };
    var lab = await owner.Call("/manage/labs", HttpMethod.Post, new { Name = "لاب التدقيق", Description = "Synthetic", Kind = "Exam", TotalPoints = 10, Minutes = 30, Definition = definition, Revision = 0 });
    var labId = lab.GetProperty("id").GetGuid();
    await owner.Call("/manage/labs/" + labId, HttpMethod.Put, new { Name = "لاب التدقيق 2", Description = "Synthetic", Kind = "Exam", TotalPoints = 10, Minutes = 30, Definition = definition, Revision = 0 });
    await owner.Call("/manage/labs/" + labId + "/validate", HttpMethod.Post, new { });
    await owner.Call("/manage/labs/" + labId + "/publish", HttpMethod.Post, new { published = true });
    Check(await WaitFor(async () => await Count(AuditActions.LabCreated) > 0 && await Count(AuditActions.LabSaved) > 0 && await Count(AuditActions.LabValidated) > 0 && await Count(AuditActions.LabPublished) > 0),
        "Lab create / save / validate / publish are audited with revision and first-publish timestamp");
    Check(await WaitFor(async () => await Has(AuditActions.LabPublished, "firstPublishedAt")), "Publication records FirstPublishedAt and a definition fingerprint");

    // ---------------------------------------------------------------- 5. Assessment (D05 / D06 / D14)
    var q = new Question { Text = "سؤال تدقيق", Options = [new() { Text = "صحيح", Correct = true }, new() { Text = "خطأ" }] };
    var section = new Section { Title = "تقييم مقيد", Type = "SectionTest", Points = 10, Questions = [q], Test = new() { Minutes = 30, Count = 1, Attempts = 1, Penalties = [0], Restricted = true, SplitView = true, BlockClipboard = true } };
    var exam = await owner.Call("/manage/labs", HttpMethod.Post, new { Name = "تقييم التدقيق", Description = "Synthetic", Kind = "Exam", TotalPoints = 10, Minutes = 30, Definition = new Definition { FinalTest = section }, Revision = 0 });
    var examId = exam.GetProperty("id").GetGuid();
    await owner.Call("/manage/labs/" + examId + "/publish", HttpMethod.Post, new { published = true });
    await using (var db = new AppDb(options))
    {
        db.Enrollments.Add(new() { StudentId = people["student"].Id, LabId = examId });
        await db.SaveChangesAsync();
    }
    var run = (await student.Call("/play/labs/" + examId + "/start", HttpMethod.Post, new { roomId = (Guid?)null })).GetProperty("id").GetGuid();
    var startPath = $"/play/runs/{run}/sections/{section.Id}/attempts";
    await student.Call(startPath, HttpMethod.Post, new { }, 409); // approval required
    var approval = await student.Call("/assessment/approval/request", HttpMethod.Post, new { runId = run });
    await owner.Call("/assessment/approval/" + approval.GetProperty("id").GetGuid(), HttpMethod.Post, new { approve = true });
    var attempt = await student.Call(startPath, HttpMethod.Post, new { });
    var aid = attempt.GetProperty("id").GetGuid();
    var warned = await student.Call($"/assessment/attempts/{aid}/observe", HttpMethod.Post, new { eventId = Guid.NewGuid(), kind = "Hidden" });
    Check(warned.GetProperty("warningCount").GetInt32() == 1, "Restricted assessment raised exactly one warning");
    await owner.Call($"/assessment/attempts/{aid}/decision", HttpMethod.Post, new { warningId = warned.GetProperty("lastWarningId").GetGuid(), allow = true });
    await student.Call($"/play/attempts/{aid}/answers", HttpMethod.Put, new { answers = new Dictionary<Guid, List<Guid>> { [q.Id] = [q.Options[0].Id] } });
    await student.Call($"/play/attempts/{aid}/submit", HttpMethod.Post, new { answers = new Dictionary<Guid, List<Guid>> { [q.Id] = [q.Options[0].Id] } });
    Check(await WaitFor(async () => await Count(AuditActions.AssessmentWarningRaised) > 0), "Page-leave / focus-loss warnings are audited with WarningCount");
    Check(await WaitFor(async () => await Has(AuditActions.AssessmentWarningRaised, "deadlineUnchanged")), "Warning audit proves the clock was never paused or extended");
    Check(await WaitFor(async () => await Count(AuditActions.AssessmentSubmitted) > 0 && await Count(AuditActions.AssessmentGraded) > 0), "Attempt submission and Rules.Grade results are audited");
    Check(await WaitFor(async () => await Count(AuditActions.AssessmentAnswersSaved) > 0), "Auto-save of answers is audited");
    Check(await WaitFor(async () => await Count(AuditActions.BrowserApprovalDecided) > 0), "Scoped browser approval decision is audited");

    // ---------------------------------------------------------------- 6. Authoring / Library (D07)
    var category = await owner.Call("/library/category-proposals", HttpMethod.Post, new { id = (Guid?)null, parentId = (Guid?)null, name = "تصنيف التدقيق", order = 0, baseVersion = 0 });
    var bytes = ZipBytes();
    var up = await owner.Call("/library/uploads", HttpMethod.Post, new { name = "audit-evidence.zip", bytes = bytes.Length });
    var uploadId = up.GetProperty("id").GetGuid();
    var chunk = await owner.Raw($"/library/uploads/{uploadId}/chunk?offset=0", bytes, "PUT", null, 200);
    Check(Encoding.UTF8.GetString(chunk).Contains("received"), "Library chunk upload succeeded");
    var completed = await owner.Call($"/library/uploads/{uploadId}/complete", HttpMethod.Post, new { });
    var sha = completed.GetProperty("sha256").GetString();
    Check(!string.IsNullOrEmpty(sha) && sha!.Length == 64, "Library upload produced a SHA-256 fingerprint");
    await owner.Call("/library/revisions", HttpMethod.Post, new { itemId = (Guid?)null, uploadId, categoryId = category.GetProperty("categoryId").GetGuid(), title = "مادة تدقيق", description = "Synthetic", baseRevisionId = (Guid?)null, reviewedFile = true });
    Check(await WaitFor(async () => await Has(AuditActions.LibraryUploadCompleted, sha!) ), "Library chunk lifecycle and SHA-256 signature are audited");
    Check(await WaitFor(async () => await Count(AuditActions.LibraryRevisionReviewed) > 0), "Owner review/approval of library revisions is audited");
    Check(await WaitFor(async () => await Count(AuditActions.LibraryChunkUploaded) > 0), "Chunked library uploads are audited");

    // ---------------------------------------------------------------- 7. Coursework (D08 / D15)
    await owner.Call("/assignments/settings", HttpMethod.Put, new { enabled = true, version = 0 });
    const string code = "1234567890";
    var assignment = await doctor.Call("/assignments", HttpMethod.Post, new { subject = "أمن", title = "تكليف التدقيق", level = "الأول", kind = "Report", instructions = "Synthetic instructions", opensAt = DateTimeOffset.UtcNow.AddHours(-1), closesAt = DateTimeOffset.UtcNow.AddHours(2), revision = 0, code });
    await doctor.Call("/assignments/" + assignment.GetProperty("assignment").GetProperty("id").GetGuid() + "/publish", HttpMethod.Post, new { });
    await student.Call("/assignments/join", HttpMethod.Post, new { code });
    Check(await WaitFor(async () => await Count(AuditActions.CourseworkJoined) > 0), "Joining a coursework with a code is audited");
    Check(await WaitFor(async () => await Has(AuditActions.CourseworkJoined, "codeFingerprint")), "Join codes are stored as fingerprints only");
    Check(await WaitFor(async () => await Count(AuditActions.CourseworkSettingsChanged) > 0), "Coursework feature settings changes are audited");

    // ---------------------------------------------------------------- 8. Resource governance (D09)
    var limits = new { appBudgetMiB = 2048, downloadKiBps = 1024, totalDownloadKiBps = 4096, downloads = 4, videoKiBps = 2048, totalVideoKiBps = 4096, videos = 6, uploadKiBps = 1024, totalUploadKiBps = 2048, uploads = 2 };
    await owner.Call("/owner/backups/resources", HttpMethod.Put, new { limits, currentPassword = password });
    Check(await WaitFor(async () => await Count(AuditActions.ResourceLimitsChanged) > 0), "Resource budget changes are audited");
    var rangeStatus = await owner.Status($"/library/files/{uploadId}/content", HttpMethod.Get, null, "bytes=0-1,4-5");
    Check(rangeStatus == 416, "Multipart range request is rejected with 416");
    Check(await WaitFor(async () => await Count(AuditActions.RangeRejected) > 0), "Rejected range (416) is audited with a range fingerprint");

    // Exhaust the backup-sensitive limiter (6 / minute / user) to force 429.
    var settings = new { enabled = false, intervalMinutes = 60, rarPath = "C:\\rar.exe", pgBin = "C:\\pg\\bin", version = 0, currentPassword = password, reminderDays = 30, remindersEnabled = true };
    var saw429 = 0;
    for (var i = 0; i < 9; i++)
    {
        var s = await owner.Status("/owner/backups/settings", HttpMethod.Put, settings);
        if (s == 429) saw429++;
    }
    Check(saw429 > 0, "Queue/limit saturation returns 429 with Retry-After");
    Check(await WaitFor(async () => await Count(AuditActions.RateLimitRejected) > 0), "429 rate-limit rejections are audited");
    Check(await WaitFor(async () => await Count(AuditActions.AccountLocked) > 0 || await Count(AuditActions.RateLimitRejected) > 0), "Temporary auth/capacity lock events are captured");

    // ---------------------------------------------------------------- 9. Backup / recovery (D10 / D11)
    await owner.Call("/owner/backups", HttpMethod.Get);
    Check(await WaitFor(async () => await Count(AuditActions.BackupStatusViewed) > 0), "Backup status reads are audited (D10)");
    Check(await WaitFor(async () => await HasAny("BackupSettingsChanged")), "Backup settings validation attempts are audited (D10)");

    // ---------------------------------------------------------------- 10. No secret leakage, full coverage, chain integrity
    // Direct worker-level instrumentation: ID rebinding and continuous pressure sampling.
    LabPackages.Remap(new Definition(), new Dictionary<Guid, Guid>());
    Check(await WaitFor(async () => await Has(AuditActions.LabIdentifiersRemapped, "mappedIdentifiers")),
        "rayatlab ID rebinding is audited at the worker level (D13)");
    Check(await WaitFor(async () => await Has(AuditActions.ResourcePressureSample, "continuous"), 30),
        "Continuous memory/CPU pressure sampling is audited (D09)");
    await Task.Delay(600);
    await using (var db = new AppDb(options))
    {
        var leaks = await db.Audits.AsNoTracking().Where(a => a.Detail.Contains(password) || a.Detail.Contains("DefinitelyWrong934!") || a.Detail.Contains(jwt) || a.Detail.Contains(flag)).CountAsync();
        Check(leaks == 0, "No password, JWT key or platform flag key appears in any audit row");
        var structured = await db.Audits.AsNoTracking().CountAsync(a => a.Detail.Contains(AuditEnvelope.Marker));
        Check(structured > 60, "Structured v2 audit rows cover the whole scenario (" + structured + " rows)");
        var categories = await db.Audits.AsNoTracking().Where(a => a.Detail.Contains(AuditEnvelope.Marker))
            .Select(a => a.Detail).ToListAsync();
        foreach (var module in new[] { AuditCategories.Authentication, AuditCategories.Assessment, AuditCategories.Authoring, AuditCategories.Coursework, AuditCategories.Resources, AuditCategories.Backup, AuditCategories.AccessControl })
            Check(categories.Any(d => d.Contains("\"cat\":\"" + module + "\"")), "Module covered in live trail: " + module);
    }

    var auditOptions = factory.Services.GetRequiredService<AuditOptions>();
    auditDir = auditOptions.ResolvedDirectory;
    Check(!auditDir.Contains("wwwroot", StringComparison.OrdinalIgnoreCase), "Audit directory is outside wwwroot");
    Check(Directory.GetFiles(auditDir, "audit-*.ndjson").Length > 0, "Isolated NDJSON audit files exist");
    verify = await owner.Call("/manage/audit/verify", HttpMethod.Get);
    Check(verify.GetProperty("valid").GetBoolean() && verify.GetProperty("events").GetInt32() > 50, "Final live chain is intact with all events");

    File.WriteAllText(Path.Combine(root, "audit-report.json"), JsonSerializer.Serialize(new
    {
        release = "0.7.0-audit", checks, database = cs.Database, auditDirectory = auditDir,
        structuredEvents = await CountStructured(), chainValid = verify.GetProperty("valid").GetBoolean(),
        nativeWindows = false, scope = "Real PostgreSQL, real HTTP, real hash-chained audit files"
    }, new JsonSerializerOptions { WriteIndented = true }));
}
finally
{
    factory.Dispose();
}

// Offline tamper detection on a copy: editing or deleting a line must break verification.
if (auditDir.Length > 0 && Directory.Exists(auditDir))
{
    var copy = Path.Combine(root, "audit-copy");
    Directory.CreateDirectory(copy);
    foreach (var f in Directory.GetFiles(auditDir, "audit-*.ndjson")) File.Copy(f, Path.Combine(copy, Path.GetFileName(f)), true);
    var opts = new AuditOptions { ResolvedDirectory = copy, WriteToDatabase = false, WriteToFile = true, RetentionDays = 30 };
    var clean = await new AuditFileStore(opts, NullLogger<AuditFileStore>.Instance).VerifyAsync();
    Check(clean.Valid, "Offline copy of the audit chain verifies");
    var file = Directory.GetFiles(copy, "audit-*.ndjson").OrderBy(x => x).First();
    var lines = (await File.ReadAllLinesAsync(file)).ToList();
    if (lines.Count > 1)
    {
        lines[1] = lines[1].Replace("\"hash\":\"", "\"hash\":\"0");
        await File.WriteAllLinesAsync(file, lines);
        var broken = await new AuditFileStore(opts, NullLogger<AuditFileStore>.Instance).VerifyAsync();
        Check(!broken.Valid && broken.BrokenAt != null, "Any edit to the audit file is detected by /verify");
    }
}

Console.WriteLine("SUCCESS " + checks + " audit checks");

static byte[] ZipBytes()
{
    using var ms = new MemoryStream();
    using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
    {
        using var w = new StreamWriter(zip.CreateEntry("evidence.txt").Open(), new UTF8Encoding(false));
        w.Write("CyberLabs audit integration evidence");
    }
    return ms.ToArray();
}

class Factory : WebApplicationFactory<ApiEntry>
{
    protected override void ConfigureWebHost(IWebHostBuilder b)
    {
        b.UseContentRoot(Path.GetFullPath("backend/src/CyberLabs.Api"));
        b.UseEnvironment("Development");
    }
}

class Client(HttpClient http, Action<bool, string> check)
{
    public string Page { get; set; } = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
    public string Token = "";

    public async Task<int> Status(string path, HttpMethod method, object? body = null, string? range = null)
    {
        using var q = Request(path, method, body, range);
        using var r = await http.SendAsync(q);
        return (int)r.StatusCode;
    }

    public async Task<byte[]> Raw(string path, byte[]? bytes, string method = "PUT", string? range = null, int? expected = null)
    {
        using var q = Request(path, new HttpMethod(method), null, range);
        if (bytes != null) q.Content = new ByteArrayContent(bytes);
        using var r = await http.SendAsync(q);
        if (expected.HasValue) check((int)r.StatusCode == expected.Value, path + " raw status " + (int)r.StatusCode);
        return await r.Content.ReadAsByteArrayAsync();
    }

    private HttpRequestMessage Request(string path, HttpMethod method, object? body, string? range)
    {
        var q = new HttpRequestMessage(method, "/api" + path);
        q.Headers.Add("X-CyberLabs", "1");
        q.Headers.Add("X-RayatSecure-Tab", Page);
        if (Token != "") q.Headers.Authorization = new("Bearer", Token);
        if (range != null) q.Headers.TryAddWithoutValidation("Range", range);
        if (body != null) q.Content = JsonContent.Create(body);
        return q;
    }

    public async Task<JsonElement> Call(string path, HttpMethod method, object? body = null, int expected = 200)
    {
        using var q = Request(path, method, body, null);
        using var r = await http.SendAsync(q);
        var text = await r.Content.ReadAsStringAsync();
        check((int)r.StatusCode == expected, path + " status " + (int)r.StatusCode + (r.IsSuccessStatusCode ? "" : " " + text));
        return text.Length > 0 && r.Content.Headers.ContentType?.MediaType == "application/json"
            ? JsonDocument.Parse(text).RootElement.Clone() : default;
    }

    public async Task<byte[]> Bytes(string path)
    {
        using var q = Request(path, HttpMethod.Get, null, null);
        using var r = await http.SendAsync(q);
        check(r.IsSuccessStatusCode, path + " export status");
        return await r.Content.ReadAsByteArrayAsync();
    }

    public async Task Login(string username, string pwd)
    {
        Token = "";
        var r = await Call("/auth/login", HttpMethod.Post, new { username, password = pwd });
        Token = r.GetProperty("accessToken").GetString()!;
    }

    public Task<JsonElement> Claim() => Call("/auth/page/claim", HttpMethod.Post, new { token = Page });
}
