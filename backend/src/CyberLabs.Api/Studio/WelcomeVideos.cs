using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CyberLabs.Api.Studio;

public sealed class WelcomeVideoSettings
{
    public string ActiveKey { get; set; } = "orbit";
    public long Revision { get; set; }
}
public sealed record WelcomeSelection(string Key, long Revision);
public sealed record WelcomeVideoView(string Key, string Title, string Url, double DurationSeconds, long Bytes, bool BuiltIn);

/// <summary>
/// Owner-managed welcome library. Files use the existing private MediaAsset vault/quota/
/// validation/backup pipeline, not arbitrary URLs or public uploads. ONLY the selected
/// welcome is intentionally public so it also works before page-lease/password/policy gates.
/// Unselected uploads remain private; no training asset can be selected here.
/// </summary>
public static class WelcomeVideos
{
    public const string Purpose = "WelcomeVideo";
    public const int MaxUploads = 20;
    public static readonly Guid SelectionLock = Guid.Parse("4d7f54d8-d170-4e8e-9ff2-86fe44273f92");
    public static readonly WelcomeVideoView Orbit = new("orbit", "الترحيب المداري", "/brand/welcome-orbit-silent.mp4", 20, 4527241, true);
    public static readonly WelcomeVideoView Kinetic = new("kinetic", "الترحيب الحركي", "/brand/welcome-kinetic-silent.mp4", 15, 2199767, true);
    public static Task<WelcomeVideoSettings?> Read(StudioStore store) => store.Read<WelcomeVideoSettings>("welcome");
    public static async Task<WelcomeVideoSettings> Load(StudioStore store) => await Read(store) ?? new();
    public static bool IsActive(Guid id, WelcomeVideoSettings settings) => Guid.TryParse(settings.ActiveKey, out var active) && id == active;
    public static bool IsWelcomeAsset(MediaAsset a) => a.Purpose == Purpose && a.LabId is null && !a.Deleted && a.Mime is "video/mp4" or "video/webm";
    public static string NormalizeKey(string key)
    {
        key = key.Trim().ToLowerInvariant();
        if (key is "orbit" or "kinetic") return key;
        Rules.Require(Guid.TryParse(key, out _), "اختر فيديو ترحيب من المكتبة.", "WELCOME_VIDEO_INVALID");
        return Guid.Parse(key).ToString();
    }
    private static WelcomeVideoView View(MediaAsset a, bool publicPlayback) => new(a.Id.ToString(), a.Name,
        publicPlayback ? "/api/auth/welcome/" + a.Id + "/content" : "/api/assets/" + a.Id + "/content",
        a.DurationSeconds, a.Bytes, false);

    public static async Task<WelcomeVideoView> Active(StudioStore store, AppDb db, FileVault vault)
    {
        var settings = await Load(store);
        if (settings.ActiveKey == "kinetic") return Kinetic;
        if (Guid.TryParse(settings.ActiveKey, out var id))
        {
            var asset = await db.Assets.AsNoTracking().SingleOrDefaultAsync(a => a.Id == id);
            if (asset is not null && IsWelcomeAsset(asset) && File.Exists(vault.FilePath(asset))) return View(asset, true);
        }
        // Missing/corrupt local state or a partial restore must not strand a login.
        return Orbit;
    }

    public static void Map(WebApplication app)
    {
        app.MapGet("/api/auth/welcome", async (StudioStore store, AppDb db, FileVault vault) =>
            await Active(store, db, vault)).AllowAnonymous().RequireRateLimiting("play");

        app.MapGet("/api/auth/welcome/{id:guid}/content", async (Guid id, StudioStore store, AppDb db, FileVault vault) =>
        {
            Rules.Require(IsActive(id, await Load(store)), "فيديو الترحيب غير متاح.", "NOT_FOUND", 404);
            var a = await db.Assets.AsNoTracking().SingleOrDefaultAsync(a => a.Id == id);
            Rules.Require(a is not null && IsWelcomeAsset(a), "فيديو الترحيب غير متاح.", "NOT_FOUND", 404);
            var path = vault.FilePath(a!);
            Rules.Require(File.Exists(path), "فيديو الترحيب غير متاح.", "NOT_FOUND", 404);
            return Results.File(path, a!.Mime, enableRangeProcessing: true);
        }).AllowAnonymous().RequireRateLimiting("play");

        var manage = app.MapGroup("/api/manage/studio/welcome").RequireAuthorization().RequireRateLimiting("play");
        manage.MapGet("", async (HttpContext c, AppDb db, StudioStore store) =>
        {
            Security.Owner(await c.Actor(db));
            var settings = await Load(store);
            var assets = await db.Assets.AsNoTracking().Where(a => a.Purpose == Purpose && a.LabId == null && !a.Deleted)
                .OrderByDescending(a => a.CreatedAt).Take(MaxUploads).ToListAsync();
            return new { settings.ActiveKey, settings.Revision, maxUploads = MaxUploads, maxBytes = MediaContent.VideoLimit,
                videos = new[] { Orbit, Kinetic }.Concat(assets.Select(a => View(a, false))) };
        });
        manage.MapPut("", async (WelcomeSelection selection, HttpContext c, AppDb db, StudioStore store, FileVault vault) =>
        {
            var u = await c.Actor(db); Security.Owner(u);
            var key = NormalizeKey(selection.Key);
            await using var tx = await db.Database.BeginTransactionAsync();
            await db.Lock(SelectionLock);
            var current = await Load(store);
            Rules.Require(selection.Revision == current.Revision, "تغيّر الاختيار من صفحة أخرى. أعد تحميل قائمة الفيديوهات ثم اختر مجددًا.", "WELCOME_CONFLICT", 409);
            if (Guid.TryParse(key, out var id))
            {
                var a = await db.Assets.AsNoTracking().SingleOrDefaultAsync(a => a.Id == id);
                Rules.Require(a is not null && IsWelcomeAsset(a) && File.Exists(vault.FilePath(a)),
                    "اختر فيديو ترحيب مرفوعًا ومتاحًا؛ لا يمكن استخدام ملفات اللابات أو رابط خارجي.", "WELCOME_VIDEO_INVALID");
            }
            var next = new WelcomeVideoSettings { ActiveKey = key, Revision = current.Revision + 1 };
            await store.Write("welcome", next);
            db.Log(u.Id, "WelcomeVideoSelected", key);
            await db.SaveChangesAsync(); await tx.CommitAsync();
            return next;
        });
    }
}
