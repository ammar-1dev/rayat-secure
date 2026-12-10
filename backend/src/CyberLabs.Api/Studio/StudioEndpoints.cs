using System.Text.Json;
using CyberLabs.Api.Auditing;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CyberLabs.Api.Studio;

/// <summary>
/// The single HTTP surface for the Content Studio release. Every route is read-only
/// unless it explicitly changes editable content, and every mutation is audited.
/// </summary>
public static class StudioEndpoints
{
    public static void Map(WebApplication app)
    {
        WelcomeVideos.Map(app);
        // ---- safe maintenance gate (suggestion "وضع الصيانة الآمن") --------------
        UseStudioMaintenance(app);

        var g = app.MapGroup("/api/studio").RequireAuthorization().RequireRateLimiting("play");
        g.MapGet("/settings", async (StudioStore store) => Branding(await store.Settings())).AllowAnonymous();
        g.MapGet("/maintenance", async (StudioStore store) => new
        {
            (await store.Maintenance()).Enabled,
            (await store.Maintenance()).Message
        });
        g.MapGet("/roadmap", async (StudioStore store) => Roadmap(await store.Settings()));
        g.MapGet("/entities", async (HttpContext c, AppDb db) =>
        {
            var u = await c.Actor(db);
            return Entities(u);
        });

        var manage = app.MapGroup("/api/manage/studio").RequireAuthorization().RequireRateLimiting("play");
        manage.MapGet("/settings", async (HttpContext c, AppDb db, StudioStore store) =>
        {
            Security.Owner(await c.Actor(db));
            return await store.Settings();
        });
        manage.MapPut("/settings", async (StudioSettings x, HttpContext c, AppDb db, StudioStore store) =>
        {
            var u = await c.Actor(db); Security.Owner(u);
            Rules.Require(x.PlatformName.Length is >= 2 and <= 80, "اسم المنصة غير صالح.");
            Rules.Require(x.Tagline.Length <= 200 && x.Footer.Length <= 300, "النصوص التعريفية طويلة.");
            Rules.Require(System.Text.RegularExpressions.Regex.IsMatch(x.Accent??"", "^#[0-9A-Fa-f]{6}$"), "اكتب لونًا سداسيًا مثل #147D75.");
            Rules.Require(x.NotificationTypes.Count <= 20, "إعدادات الإشعارات غير صالحة.");
            await store.Write("settings", x);
            AuditLog.Emit(AuditActions.StudioSettingsChanged,
                new { platformName = x.PlatformName, notifications = x.NotificationsEnabled, secretsNeverLogged = true },
                target: "studio", context: c, outcome: AuditOutcomes.Success);
            return x;
        });
        manage.MapGet("/maintenance", async (HttpContext c, AppDb db, StudioStore store) =>
        {
            Security.Owner(await c.Actor(db));
            return await store.Maintenance();
        });
        manage.MapPut("/maintenance", async (MaintenanceState x, HttpContext c, AppDb db, StudioStore store) =>
        {
            var u = await c.Actor(db); Security.Owner(u);
            x.UpdatedBy = u.Id; x.UpdatedAtUtc = DateTime.UtcNow;
            x.Message = string.IsNullOrWhiteSpace(x.Message)
                ? "المنصة في وضع الصيانة؛ القراءة متاحة وبعض الكتابات متوقفة." : x.Message[..Math.Min(300, x.Message.Length)];
            await store.Write("maintenance", x);
            AuditLog.Emit(AuditActions.MaintenanceToggled,
                new { enabled = x.Enabled, blockRegistration = x.BlockRegistration, blockPublishing = x.BlockPublishing },
                target: "studio", context: c, outcome: AuditOutcomes.Success,
                severity: x.Enabled ? AuditSeverities.Warning : AuditSeverities.Info);
            return x;
        });

        // ---- #7 pre-publish quality report -------------------------------------
        app.MapGet("/api/manage/labs/{id:guid}/quality", async (Guid id, HttpContext c, AppDb db) =>
        {
            var u = await c.Actor(db); Security.Admin(u);
            var l = await CatalogEndpoints.Find(db, id);
            var report = await LabQuality.Report(l, db);
            AuditLog.Emit(AuditActions.LabQualityChecked,
                new { labId = id, ready = report.Ready, score = report.Score, errors = report.Errors },
                target: id.ToString(), context: c,
                outcome: report.Ready ? AuditOutcomes.Success : AuditOutcomes.Rejected);
            return report;
        }).RequireAuthorization().RequireRateLimiting("play");

        // ---- lab version history (suggestion "إصدارات المختبرات") --------------
        app.MapGet("/api/manage/labs/{id:guid}/versions", async (Guid id, HttpContext c, AppDb db, StudioStore store) =>
        {
            var u = await c.Actor(db); Security.Admin(u);
            await CatalogEndpoints.Find(db, id);
            return await store.Versions(id);
        }).RequireAuthorization().RequireRateLimiting("play");

        app.MapPost("/api/manage/labs/{id:guid}/versions", async (Guid id, HttpContext c, AppDb db, StudioStore store) =>
        {
            var u = await c.Actor(db); Security.Admin(u);
            var l = await CatalogEndpoints.Find(db, id);
            await store.SaveVersion(id, l.Revision, u.Id, l.Definition);
            AuditLog.Emit(AuditActions.LabVersionSaved, new { labId = id, revision = l.Revision },
                target: id.ToString(), context: c);
            return await store.Versions(id);
        }).RequireAuthorization().RequireRateLimiting("play");

        app.MapPost("/api/manage/labs/{id:guid}/versions/{revision:int}/restore",
            async (Guid id, int revision, HttpContext c, AppDb db, StudioStore store, IConfiguration cfg) =>
            {
                var u = await c.Actor(db);
                await using var tx = await db.Database.BeginTransactionAsync();
                await db.Lock(id);
                var l = await CatalogEndpoints.Find(db, id);
                await CatalogEndpoints.Editable(u, l, db);
                var json = await store.Version(id, revision)
                    ?? throw new DomainError("NOT_FOUND", "إصدار اللاب غير موجود.", 404);
                var d = Json.Read<Definition>(json);
                var errors = Rules.Validate(l, d, false, allowIncompleteBudget: true);
                Rules.Require(errors.Count == 0, string.Join("\n", errors));
                await ContentAuthoring.Prepare(l, d, db, cfg);
                l.Definition = Json.Write(d); l.Revision++;
                db.Log(u.Id, "LabVersionRestored", id);
                AuditLog.Emit(AuditActions.LabVersionRestored,
                    new { labId = id, fromRevision = revision, toRevision = l.Revision },
                    target: id.ToString(), context: c, outcome: AuditOutcomes.Success);
                await db.SaveChangesAsync(); await tx.CommitAsync();
                return ContentAuthoring.Full(l);
            }).RequireAuthorization().RequireRateLimiting("play");

        // ---- #1/#2/#4/#5 skills, review, recommendation, certificates ----------
        app.MapGet("/api/skills/matrix", async (HttpContext c, AppDb db) =>
        {
            var u = await c.Actor(db); Security.Student(u);
            AuditLog.Emit(AuditActions.SkillMatrixViewed, new { studentId = u.Id }, context: c);
            return await Skills.Matrix(u.Id, db);
        }).RequireAuthorization().RequireRateLimiting("play");

        app.MapGet("/api/skills/review", async (HttpContext c, AppDb db) =>
        {
            var u = await c.Actor(db); Security.Student(u);
            AuditLog.Emit(AuditActions.ErrorReviewViewed, new { studentId = u.Id, answerKeyNeverLogged = true }, context: c);
            return await Skills.Review(u.Id, db);
        }).RequireAuthorization().RequireRateLimiting("play");

        app.MapGet("/api/skills/recommend", async (HttpContext c, AppDb db) =>
        {
            var u = await c.Actor(db); Security.Student(u);
            AuditLog.Emit(AuditActions.PathRecommended, new { studentId = u.Id }, context: c);
            return await Skills.Recommend(u.Id, db);
        }).RequireAuthorization().RequireRateLimiting("play");

        app.MapGet("/api/certificates/me", async (HttpContext c, AppDb db, IConfiguration cfg) =>
        {
            var u = await c.Actor(db); Security.Student(u);
            return await Skills.Certificates(u.Id, db, cfg);
        }).RequireAuthorization().RequireRateLimiting("play");

        // Public verification: no authentication, no secrets, no answer keys.
        app.MapGet("/api/certificates/verify/{number}", async (string number, AppDb db, IConfiguration cfg, HttpContext c) =>
        {
            var result = await Skills.Verify(number, db, cfg);
            AuditLog.Emit(AuditActions.CertificateVerified,
                new { valid = result is not null, numberFingerprint = AuditSanitizer.Fingerprint(number) },
                target: "certificate", context: c,
                outcome: result is null ? AuditOutcomes.Rejected : AuditOutcomes.Success);
            return result is null
                ? Results.Json(new { valid = false, message = "رقم الشهادة غير صالح أو لم يستوفِ المسار بعد." }, statusCode: 404)
                : Results.Ok(result);
        }).AllowAnonymous().RequireRateLimiting("play");

        // ---- #6 doctor analytics / #10 operations centre ------------------------
        app.MapGet("/api/manage/analytics", async (HttpContext c, AppDb db) =>
        {
            var u = await c.Actor(db);
            Rules.Require(u.Role is "Admin" or "SuperAdmin" or "Doctor", "لوحة التحليلات للدكاترة والإدارة.", "FORBIDDEN", 403);
            AuditLog.Emit(AuditActions.AnalyticsViewed, new { role = u.Role }, context: c);
            return await Analytics.Doctor(db);
        }).RequireAuthorization().RequireRateLimiting("play");

        app.MapGet("/api/manage/ops", async (HttpContext c, AppDb db, AuditOptions options, AuditFileStore files) =>
        {
            Security.Owner(await c.Actor(db));
            AuditLog.Emit(AuditActions.OpsViewed, new { }, context: c);
            return await Analytics.Operations(db, options, files);
        }).RequireAuthorization().RequireRateLimiting("play");

        // ---- #8 smart notification centre ---------------------------------------
        app.MapGet("/api/notifications", async (HttpContext c, AppDb db, StudioStore store) =>
        {
            var u = await c.Actor(db);
            var settings = await store.Settings();
            AuditLog.Emit(AuditActions.NotificationsViewed, new { role = u.Role }, context: c);
            return await Notifications.Build(u, db, settings);
        }).RequireAuthorization().RequireRateLimiting("play");

        // ---- #12 unified lab workspace ------------------------------------------
        app.MapGet("/api/workspace/{labId:guid}", async (Guid labId, HttpContext c, AppDb db) =>
        {
            var u = await c.Actor(db); Security.Student(u);
            var l = await db.Labs.AsNoTracking().SingleOrDefaultAsync(x => x.Id == labId && x.Published && !x.Archived)
                ?? throw new DomainError("NOT_FOUND", "اللاب غير متاح.", 404);
            var d = Json.Read<Definition>(l.Definition);
            var run = await db.Runs.AsNoTracking().Where(r => r.StudentId == u.Id && r.LabId == labId && r.RoomId == null)
                .OrderByDescending(r => r.CreatedAt).FirstOrDefaultAsync();
            var attempts = run is null ? [] : await db.Attempts.AsNoTracking()
                .Where(a => a.RunId == run.Id).OrderBy(a => a.Number)
                .Select(a => new { a.Id, a.SectionId, a.Number, a.SubmittedAt, a.Passed, a.Percentage, a.SavedAnswers, a.LastSavedAt })
                .ToListAsync();
            var completed = WorkspaceProgress.Completed(run);
            var started = run is null ? new HashSet<Guid>() : (await db.RunItems.AsNoTracking().Where(i=>i.RunId==run.Id).Select(i=>i.SectionId).ToListAsync()).Concat(attempts.Select(a=>a.SectionId)).ToHashSet();
            var assets = await db.Assets.AsNoTracking()
                .Where(a => a.LabId == labId && !a.Deleted && a.Purpose != "TaskZip" && a.Purpose != "TaskTemplate" && a.Purpose != ReferenceRules.Pdf && a.Purpose != ReferenceRules.Learning && a.Purpose != ReferenceRules.Grading)
                .Select(a => new { a.Id, a.Name, a.Purpose, url = "/api/assets/" + a.Id + "/content" })
                .OrderBy(a=>a.Id).Take(50).ToListAsync();
            AuditLog.Emit(AuditActions.WorkspaceOpened, new { labId, runId = run?.Id }, context: c);
            return new
            {
                lab = new
                {
                    l.Id, l.Name, l.Description, l.Kind, l.TotalPoints, l.Minutes,
                    coverUrl = d.CoverAssetId is Guid cover ? "/api/assets/" + cover + "/content" : null,
                    objectives = d.Objectives, tools = d.Tools, difficulty = d.Difficulty, skills = d.Skills
                },
                sections = d.Sections().Select(s => new
                {
                    s.Id, s.Title, s.Type, s.Points, s.ExpectedMinutes, status=WorkspaceProgress.State(run,s.Id,completed,started),
                    imageUrl = s.ImageAssetId is Guid si ? "/api/assets/" + si + "/content" : null
                }).ToList(),
                resources = assets,
                progress = new
                {
                    runId = run?.Id,
                    points = run?.Points ?? 0,
                    finishedAt = run?.FinishedAt,
                    resume = run?.Progress ?? "{}",
                    completedTasks = d.Sections().Count(s=>completed.Contains(s.Id)),
                    tasks = d.Sections().Count(),
                    completedSectionIds = completed,
                    completionReason = run?.CompletionReason,
                    lastSavedAt = attempts.Where(a => a.LastSavedAt != null).Select(a => a.LastSavedAt).Max()
                },
                attempts,
                submitUrl = "/labs/" + labId
            };
        }).RequireAuthorization().RequireRateLimiting("play");

        app.MapGet("/api/workspace/{labId:guid}/notes", async (Guid labId, HttpContext c, AppDb db, StudioStore store) =>
        {
            var u = await c.Actor(db); Security.Student(u);
            return new { notes = await store.Read<WorkspaceNotes>(NotesKey(u.Id, labId)) ?? new WorkspaceNotes() };
        }).RequireAuthorization().RequireRateLimiting("play");

        app.MapPut("/api/workspace/{labId:guid}/notes", async (Guid labId, WorkspaceNotes x, HttpContext c, AppDb db, StudioStore store) =>
        {
            var u = await c.Actor(db); Security.Student(u);
            x.Text = (x.Text ?? "")[..Math.Min(8000, (x.Text ?? "").Length)];
            x.UpdatedAtUtc = DateTime.UtcNow;
            await store.Write(NotesKey(u.Id, labId), x);
            AuditLog.Emit(AuditActions.WorkspaceNotesSaved, new { labId, bytes = x.Text.Length }, context: c);
            return x;
        }).RequireAuthorization().RequireRateLimiting("play");
    }

    private static string NotesKey(Guid user, Guid lab) => "notes-" + user.ToString("N") + "-" + lab.ToString("N");

    private static object Branding(StudioSettings s) => new
    {
        s.PlatformName, s.Tagline, s.Accent, s.Footer, s.NotificationsEnabled
    };

    private static object Roadmap(StudioSettings s) => new
    {
        version = "0.8-content-studio",
        updatedAtUtc = DateTime.UtcNow,
        note = s.Roadmap,
        phases = new[]
        {
            new { phase = 1, name = "طبقة المحتوى القابلة للتحرير", state = "منفّذ", items = new[]{ "صورة غلاف اللاب أثناء الإنشاء", "صور الأسئلة والخيارات والأقسام", "استوديو تحرير موحّد", "إصدارات اللابات واستعادة نسخة" } },
            new { phase = 2, name = "الجودة والقياس", state = "منفّذ", items = new[]{ "فحص جاهزية اللاب قبل النشر", "لوحة تحليل الدكتور", "Skill Matrix", "مراجعة الأخطاء", "مسارات التعلّم الذكية" } },
            new { phase = 3, name = "التشغيل والتجربة", state = "منفّذ", items = new[]{ "مركز عمليات المنصة", "مركز إشعارات ذكي", "مساحة عمل موحّدة للّاب", "شهادات برقم فريد و QR وصفحة تحقق", "وضع الصيانة الآمن", "استعادة التقدم وسجل الطالب" } },
            new { phase = 4, name = "مؤجّل — يتطلب بنية خارجية", state = "مؤجّل", items = new[]{ "مختبرات عملية معزولة (Docker/حاويات محدودة الموارد)", "مساعد ذكي (مفتاح مزوّد AI مع صلاحيات مقيدة)" } }
        },
        deferred = new[]
        {
            new { name = "المختبرات المعزولة", requires = "Docker أو حاويات معزولة، حدود CPU/RAM/شبكة، إعادة ضبط بعد كل جلسة، عزل عن قاعدة الإنتاج", reason = "لا تُشغّل أدوات الطلاب على الخادم الرئيسي" },
            new { name = "المساعد الذكي", requires = "مفتاح مزوّد AI، سياسة عدم كشف الإجابات/الأعلام، صلاحية بشرية للنشر وتعديل الدرجات", reason = "يحتاج مزوّدًا خارجيًا وسياسة خصوصية" }
        }
    };

    private static object Entities(User u)
    {
        var admin = u.Role is "Admin" or "SuperAdmin";
        var owner = u.Role == "SuperAdmin";
        var all = new[]
        {
            new { key="labs", title="اللابات والاختبارات", group="المحتوى", edit="/admin/labs", api="/api/manage/labs", roles=new[]{"Admin","SuperAdmin"}, fields=new[]{"الاسم","الوصف","النوع","النقاط","المدة","صورة الغلاف","المستوى","المهارات","المتطلبات","الأهداف","الأدوات","الوحدات","الأقسام","الأسئلة","الخيارات","الكتل","الأعلام"} },
            new { key="builder", title="محرّر المحتوى الكامل", group="المحتوى", edit="/builder/:id", api="/api/manage/labs/:id", roles=new[]{"Admin","SuperAdmin"}, fields=new[]{"كل حقول التعريف JSON","الصور","النقاط","الوقت","الترتيب","المعاينة"} },
            new { key="taxonomy", title="المسارات والتصنيفات", group="المحتوى", edit="/admin/taxonomy", api="/api/manage/collections", roles=new[]{"Admin","SuperAdmin"}, fields=new[]{"الاسم","الوصف","النوع","الحالة","ربط اللابات"} },
            new { key="library", title="المكتبة وطلبات المراجعة", group="المحتوى", edit="/library/manage", api="/api/library", roles=new[]{"Admin","SuperAdmin","Doctor"}, fields=new[]{"الفئات","الرفع المجزّأ","البصمة","المراجعة","الاعتماد"} },
            new { key="achievements", title="الإنجازات والشارات", group="المحتوى", edit="/admin/achievements", api="/api/manage/achievements", roles=new[]{"Admin","SuperAdmin"}, fields=new[]{"الاسم","القاعدة","الحد","الشارة","التفعيل"} },
            new { key="backgrounds", title="الخلفيات", group="الواجهة", edit="/admin/backgrounds", api="/api/manage/backgrounds", roles=new[]{"Admin","SuperAdmin"}, fields=new[]{"الصورة","الاسم","الترتيب","التفعيل"} },
            new { key="policy", title="السياسة والحقوق", group="الواجهة", edit="/owner/policy", api="/api/manage/policy", roles=new[]{"SuperAdmin"}, fields=new[]{"النص","الإصدار","النشر"} },
            new { key="branding", title="الهوية والنصوص", group="الواجهة", edit="/studio/settings", api="/api/manage/studio/settings", roles=new[]{"SuperAdmin"}, fields=new[]{"اسم المنصة","الشعار النصي","اللون","التذييل","الإشعارات","خارطة الطريق"} },
            new { key="users", title="الحسابات والموافقات", group="الإدارة", edit="/admin/users", api="/api/manage/users", roles=new[]{"Admin","SuperAdmin"}, fields=new[]{"الدور","الاعتماد","التفعيل","صلاحية الكتالوج"} },
            new { key="rooms", title="الغرف التنافسية", group="الإدارة", edit="/rooms", api="/api/rooms", roles=new[]{"Admin","SuperAdmin","Doctor"}, fields=new[]{"الاسم","الحالة","الوقت","الرمز","اللابات"} },
            new { key="coursework", title="التكاليف الجامعية", group="الإدارة", edit="/assignments", api="/api/assignments", roles=new[]{"Doctor"}, fields=new[]{"الإعدادات","الرمز","النافذة","التسليمات","التصدير"} },
            new { key="resources", title="حدود الموارد", group="التشغيل", edit="/owner/resources", api="/api/owner/backups/resources", roles=new[]{"SuperAdmin"}, fields=new[]{"الذاكرة","التحميلات","الرفع","الفيديو"} },
            new { key="backups", title="النسخ والاستعادة", group="التشغيل", edit="/owner/backups", api="/api/owner/backups", roles=new[]{"SuperAdmin"}, fields=new[]{"الجدولة","الأدوات","التشفير","الاحتفاظ"} },
            new { key="audit", title="سجل التدقيق", group="التشغيل", edit="/owner/audit", api="/api/manage/audit/events", roles=new[]{"SuperAdmin"}, fields=new[]{"الأحداث","التحقق","التصدير","الصحة"} },
            new { key="maintenance", title="وضع الصيانة", group="التشغيل", edit="/studio/maintenance", api="/api/manage/studio/maintenance", roles=new[]{"SuperAdmin"}, fields=new[]{"التفعيل","منع التسجيل","منع النشر","الرسالة"} }
        };
        return all.Where(x => x.roles.Any(r => r == u.Role) || (owner && true) || (admin && x.roles.Contains("Admin"))).ToList();
    }

    private static void UseStudioMaintenance(WebApplication app)
    {
        var store = app.Services.GetRequiredService<StudioStore>();
        app.Use(async (c, next) =>
        {
            var state = await store.Maintenance();
            if (!state.Enabled) { await next(); return; }
            var path = c.Request.Path.Value ?? "";
            var registration = state.BlockRegistration && path == "/api/auth/register" && c.Request.Method == "POST";
            var publishing = state.BlockPublishing && c.Request.Method == "POST" &&
                (path.EndsWith("/publish", StringComparison.OrdinalIgnoreCase) ||
                 (path.StartsWith("/api/manage/labs", StringComparison.OrdinalIgnoreCase) && path.Length == "/api/manage/labs".Length));
            if (registration || publishing)
            {
                c.Response.StatusCode = 503;
                await c.Response.WriteAsJsonAsync(new { code = "MAINTENANCE", message = state.Message });
                return;
            }
            await next();
        });
    }
}

public sealed class WorkspaceNotes
{
    public string Text { get; set; } = "";
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>Suggestion #8 — event-driven notifications, derived (never duplicated) from live data.</summary>
public static class Notifications
{
    public static async Task<object> Build(User u, AppDb db, StudioSettings settings)
    {
        var items = new List<NotificationItem>();
        var now = DateTime.UtcNow;
        bool On(string type) => settings.NotificationsEnabled &&
            (!settings.NotificationTypes.TryGetValue(type, out var v) || v);
        void Add(string type, string id, string title, string body, DateTime at, string url, string severity = "info")
        {
            if (On(type)) items.Add(new NotificationItem(id, type, title, body, at, url, severity));
        }

        if (u.Role == "Student")
        {
            var joined = await db.CourseworkAccesses.AsNoTracking().Where(a => a.StudentId == u.Id)
                .Select(a => a.AssignmentId).ToListAsync();
            var deadlines = await db.Courseworks.AsNoTracking()
                .Where(x => joined.Contains(x.Id) && x.Status == "Published" && x.ClosesAt > now && x.ClosesAt < now.AddDays(3))
                .Select(x => new { x.Id, x.Title, x.ClosesAt }).Take(10).ToListAsync();
            foreach (var x in deadlines)
                Add("Deadline", "deadline-" + x.Id, "اقترب موعد تسليم", x.Title + " — ينتهي " + x.ClosesAt.ToString("yyyy-MM-dd HH:mm"),
                    x.ClosesAt.AddDays(-3), "/assignments/" + x.Id, "warning");

            var grades = await (from a in db.Attempts.AsNoTracking()
                                join r in db.Runs.AsNoTracking() on a.RunId equals r.Id
                                where r.StudentId == u.Id && a.SubmittedAt != null && a.SubmittedAt > now.AddDays(-7)
                                orderby a.SubmittedAt descending
                                select new { a.Id, a.Percentage, a.SubmittedAt, r.LabId }).Take(8).ToListAsync();
            foreach (var x in grades)
                Add("Grade", "grade-" + x.Id, "تم تقييم محاولة", "نتيجتك " + x.Percentage + "% — راجع التحليل والتوصيات.",
                    x.SubmittedAt ?? now, "/results/" + x.LabId);

            var awards = await (from w in db.Awards.AsNoTracking()
                                join a in db.Achievements.AsNoTracking() on w.AchievementId equals a.Id
                                where w.StudentId == u.Id && w.CreatedAt > now.AddDays(-30)
                                orderby w.CreatedAt descending
                                select new { w.Id, a.Name, w.CreatedAt }).Take(8).ToListAsync();
            foreach (var x in awards)
                Add("Achievement", "award-" + x.Id, "إنجاز جديد", x.Name, x.CreatedAt, "/achievements", "success");

            var newLabs = await db.Labs.AsNoTracking()
                .Where(l => l.Published && !l.Archived && l.RoomId == null && l.CreatedAt > now.AddDays(-7))
                .OrderByDescending(l => l.CreatedAt)
                .Select(l => new { l.Id, l.Name, l.CreatedAt }).Take(8).ToListAsync();
            foreach (var x in newLabs)
                Add("Lab", "lab-" + x.Id, "لاب جديد متاح", x.Name, x.CreatedAt, "/labs/" + x.Id);
        }

        var library = await db.LibraryRevisions.AsNoTracking()
            .Where(r => r.ReviewedAt != null && r.ReviewedAt > now.AddDays(-7))
            .OrderByDescending(r => r.ReviewedAt).Take(8)
            .Select(r => new { r.Id, r.Title, r.Status, r.ReviewedAt }).ToListAsync();
        foreach (var x in library)
            Add("Library", "library-" + x.Id, "تحديث في المكتبة", x.Title + " — " + x.Status,
                x.ReviewedAt ?? now, "/library");

        if (u.Role is "Admin" or "SuperAdmin" or "Doctor")
        {
            var pending = await db.LibraryRevisions.AsNoTracking().CountAsync(r => r.Status == "Pending");
            if (pending > 0) Add("Library", "pending-review", "مواد بانتظار المراجعة", pending + " مادة تحتاج اعتمادًا.", now, "/library/manage", "warning");
        }
        if (u.Role == "SuperAdmin")
        {
            var errors = await db.Audits.AsNoTracking().CountAsync(a => a.Action == AuditActions.ServerError && a.CreatedAt > now.AddDays(-1));
            if (errors > 0) Add("Security", "errors-24h", "أخطاء خادم خلال 24 ساعة", errors + " خطأ؛ راجع مركز العمليات.", now, "/ops", "warning");
        }

        return new
        {
            enabled = settings.NotificationsEnabled,
            types = settings.NotificationTypes,
            items = items.OrderByDescending(x => x.At).Take(40).ToList(),
            generatedAtUtc = now
        };
    }
}

public sealed record NotificationItem(string Id, string Type, string Title, string Body, DateTime At, string Url, string Severity, string Source = "system", string Icon = "system");
