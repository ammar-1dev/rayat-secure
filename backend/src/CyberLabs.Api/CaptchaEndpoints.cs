using System.Security.Cryptography;
using System.Text;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using CyberLabs.Api.Auditing;
namespace CyberLabs.Api;

public record CaptchaStartDto(string Purpose);
public record CaptchaProof(Guid Id, string Answer,string? AssistanceCode=null);
public record CaptchaSettingsDto(bool Enabled, int Version, string Password);
public record CaptchaEditDto(string Title, bool Active, List<string>? Answers = null);
public static class CaptchaEndpoints
{
    public static readonly Guid Gate = Guid.Parse("58b1fbf3-e105-48c8-9a80-25f81dc9e663");
    const string Cookie = "cyberlabs_captcha";
    static string Binding(HttpContext c, bool create = false) { var value = c.Request.Cookies[Cookie] ?? ""; if (value.Length != 64 || !value.All(Uri.IsHexDigit)) { if (!create) return ""; value = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)); c.Response.Cookies.Append(Cookie, value, new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Strict, Secure = !c.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment(), Path = "/api/auth", MaxAge = TimeSpan.FromHours(8), IsEssential = true }); } return Security.Hash(value); }
    static string AnswerHash(IConfiguration cfg, Guid image, string answer) => Security.HashFlag(cfg["Security:FlagKey"]!, "captcha-v1:" + image + ":" + CaptchaRules.Normalize(answer));
    static bool Correct(CaptchaImage image, string answer, IConfiguration cfg) { var hash = Encoding.ASCII.GetBytes(AnswerHash(cfg, image.Id, answer)); return Json.Read<List<string>>(image.Answers).Any(x => CryptographicOperations.FixedTimeEquals(hash, Encoding.ASCII.GetBytes(x))); }
    static void SetAnswers(CaptchaImage image, List<string> answers, IConfiguration cfg) { Rules.Require(answers.Count is >= 1 and <= 10 && answers.All(x => x != null && !string.IsNullOrWhiteSpace(x) && x.Length <= 128), "أدخل1–10 حلول قصيرة، كل حل في سطر."); image.Answers = Json.Write(answers.Select(a => AnswerHash(cfg, image.Id, a)).Distinct().ToList()); }
    static string FilePath(FileVault vault, Guid id) { Rules.Require(vault.IsPrivate, "مخزن الكابتشا يجب أن يكون خارج wwwroot.", "STORAGE_CONFIGURATION", 503); var dir = Path.Combine(vault.Root, "captcha"); Directory.CreateDirectory(dir); return Path.Combine(dir, id + ".webp"); }
    public static async Task Reauthenticate(User u, string password, AppDb db, IConfiguration cfg) { await Budget(db, cfg, "security-settings:" + u.Id, 5); Rules.Require(!string.IsNullOrEmpty(password) && password.Length <= 128 && Security.Hasher.VerifyHashedPassword(u, u.PasswordHash, password) != PasswordVerificationResult.Failed, "أكد كلمة مرور حساب المالك الحالية.", "REAUTH_REQUIRED", 403); }
    // Counters are hashed, bounded in time and shared across processes/restarts. A different IP cannot bypass the account budget.
    public static async Task Budget(AppDb db, IConfiguration cfg, string subject, int limit, int seconds = 60)
    {
        var key = Security.HashFlag(cfg["Security:FlagKey"]!, "auth-budget:" + subject); var gate = new Guid(Convert.FromHexString(key)[..16]);
        await using var tx = await db.Database.BeginTransactionAsync(); await db.Lock(gate); var now = DateTime.UtcNow; var state = await db.AuthBudgets.FindAsync(key); if (state == null) { state = new() { Key = key, WindowAt = now }; db.AuthBudgets.Add(state); }
        if (state.WindowAt.AddSeconds(seconds) <= now) { state.WindowAt = now; state.Count = 0; }
        state.Count++; await db.SaveChangesAsync(); await tx.CommitAsync(); if(state.Count>limit)AuditLog.Emit(AuditActions.AccountLocked,new{subjectFp=Security.Hash(subject),limit,windowSeconds=seconds,attempt=state.Count,note="Temporary authentication budget lock; no credential stored"},outcome:AuditOutcomes.Rejected,severity:AuditSeverities.Warning,status:429); if(state.Count>limit)throw new DomainError("AUTH_THROTTLED","محاولات كثيرة؛ انتظر انتهاء العداد قبل إعادة المحاولة.",429,state.WindowAt.AddSeconds(seconds));
    }
    // Consume BEFORE checking the password, committing even on a wrong solution/password. Never roll this back with registration.
    public static async Task Consume(AppDb db, HttpContext c, IConfiguration cfg, string purpose, CaptchaProof? proof,string? loginIdentity=null)
    {
        if(purpose=="Login"&&!string.IsNullOrWhiteSpace(proof?.AssistanceCode)){
          await AccessibleAuthentication.Consume(loginIdentity??"",proof.AssistanceCode.Trim(),db,c,cfg);return;
        }
        await using var tx = await db.Database.BeginTransactionAsync(); await db.Lock(Gate); var setting = await db.CaptchaSettings.SingleAsync(s => s.Id == 1); if (!setting.Enabled) { await tx.CommitAsync(); return; }
        Rules.Require(proof != null, "افتح مربع أنا لست روبوتًا وأدخل حل الصورة.", "CAPTCHA_REQUIRED", 400); await db.Lock(proof!.Id);
        var challenge = await db.CaptchaChallenges.SingleOrDefaultAsync(x => x.Id == proof.Id); var binding = Binding(c);
        Rules.Require(challenge != null && binding.Length > 0 && CaptchaRules.Usable(challenge, binding, purpose, setting.Version, DateTime.UtcNow), "انتهت الصورة أو استُخدمت؛ اطلب صورة جديدة.", "CAPTCHA_EXPIRED", 400);
        challenge!.ConsumedAt = DateTime.UtcNow; await db.SaveChangesAsync(); await tx.CommitAsync();
        var image = await db.CaptchaImages.SingleAsync(x => x.Id == challenge.ImageId);
        Rules.Require(image.Active && image.TestedAt != null && Correct(image, proof.Answer, cfg), "حل الصورة غير صحيح؛ حاول بصورة جديدة.", "CAPTCHA_INCORRECT", 400);AuditLog.Emit(AuditActions.CaptchaConsumed,new{purpose,challengeId=challenge.Id,imageId=challenge.ImageId,bindingFp=AuditSanitizer.Fingerprint(binding),consumedAt=challenge.ConsumedAt,answerNeverLogged=true},target:challenge.Id.ToString(),context:c,outcome:AuditOutcomes.Success,severity:AuditSeverities.Info);
    }
    public static void Map(WebApplication app)
    {
        var a = app.MapGroup("/api/auth/captcha").RequireRateLimiting("captcha");
        a.MapGet("/status", async (AppDb db) => { var x = await db.CaptchaSettings.AsNoTracking().SingleAsync(x => x.Id == 1); return new { x.Enabled, x.Version }; });
        a.MapPost("/challenge", async (CaptchaStartDto x, AppDb db, HttpContext c, IConfiguration cfg) =>
        {
            Rules.Require(CaptchaRules.Purpose(x.Purpose), "غرض التحقق غير صالح."); var binding = Binding(c, true); await Budget(db, cfg, "captcha:" + binding, 12);
            await using var tx = await db.Database.BeginTransactionAsync(); await db.Lock(Gate); var setting = await db.CaptchaSettings.SingleAsync(s => s.Id == 1); Rules.Require(setting.Enabled, "التحقق بالصورة غير مفعّل.", "CAPTCHA_DISABLED", 409);
            var ids = await db.CaptchaImages.Where(i => i.Active && i.TestedAt != null).Select(i => i.Id).ToListAsync(); Rules.Require(ids.Count > 0, "بنك الصور يحتاج مراجعة المالك؛ لا يمكن تجاوز التحقق.", "CAPTCHA_UNAVAILABLE", 503);
            var now = DateTime.UtcNow; await db.CaptchaChallenges.Where(v => v.BindingHash == binding && v.Purpose == x.Purpose && v.ConsumedAt == null).ExecuteUpdateAsync(p => p.SetProperty(v => v.ConsumedAt, now));
            var challenge = new CaptchaChallenge { ImageId = ids[RandomNumberGenerator.GetInt32(ids.Count)], Purpose = x.Purpose, BindingHash = binding, Version = setting.Version, ExpiresAt = now.AddSeconds(CaptchaRules.LifetimeSeconds) }; db.CaptchaChallenges.Add(challenge); await db.SaveChangesAsync(); await tx.CommitAsync(); return new { challenge.Id, challenge.ExpiresAt, imageUrl = "/api/auth/captcha/" + challenge.Id + "/image" };
        });
        a.MapGet("/{id:guid}/image", async (Guid id, AppDb db, HttpContext c, FileVault vault) => { var challenge = await db.CaptchaChallenges.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id); var binding = Binding(c); var setting = await db.CaptchaSettings.AsNoTracking().SingleAsync(s => s.Id == 1); Rules.Require(setting.Enabled && challenge != null && binding.Length > 0 && CaptchaRules.Usable(challenge, binding, challenge.Purpose, setting.Version, DateTime.UtcNow), "الصورة غير متاحة.", "NOT_FOUND", 404); var image = await db.CaptchaImages.AsNoTracking().SingleAsync(i => i.Id == challenge!.ImageId); Rules.Require(image.Active && image.TestedAt != null, "اطلب صورة جديدة.", "NOT_FOUND", 404); return Results.File(FilePath(vault, image.Id), "image/webp"); });
        var g = app.MapGroup("/api/owner/security").RequireAuthorization().RequireRateLimiting("play");
        g.AddEndpointFilter(async (ctx, next) => { Security.Owner(await ctx.HttpContext.Actor(ctx.HttpContext.RequestServices.GetRequiredService<AppDb>())); return await next(ctx); });
        g.MapGet("", async (AppDb db) => { var setting = await db.CaptchaSettings.AsNoTracking().SingleAsync(s => s.Id == 1); return new { setting.Enabled, setting.Version, images = await db.CaptchaImages.AsNoTracking().OrderByDescending(x => x.CreatedAt).Select(i => new { i.Id, i.Title, i.Active, i.TestedAt, i.Bytes }).ToListAsync(), expiredChallenges = await db.CaptchaChallenges.CountAsync(x => x.ExpiresAt < DateTime.UtcNow.AddDays(-1)), maxImages = CaptchaRules.MaxImages, maxUpload = CaptchaRules.MaxUpload }; });
        g.MapPut("/captcha", async (CaptchaSettingsDto x, AppDb db, HttpContext c, IConfiguration cfg) => { var u = await c.Actor(db); await Reauthenticate(u, x.Password, db, cfg); await using var tx = await db.Database.BeginTransactionAsync(); await db.Lock(Gate); var setting = await db.CaptchaSettings.SingleAsync(s => s.Id == 1); Rules.Require(setting.Version == x.Version, "تغير الإعداد؛ أعد تحميل الصفحة.", "REVISION_CONFLICT", 409); Rules.Require(!x.Enabled || await db.CaptchaImages.AnyAsync(i => i.Active && i.TestedAt != null), "أضف صورة واختبر حلها وفعّلها أولًا."); setting.Enabled = x.Enabled; setting.Version++; db.Log(u.Id, "CaptchaSettingChanged", 1, x.Enabled ? "Enabled" : "Disabled"); await db.SaveChangesAsync(); await tx.CommitAsync(); return new { setting.Enabled, setting.Version }; });
        g.MapPost("/images", async (HttpContext c, AppDb db, IConfiguration cfg, FileVault vault) =>
        {
            var u = await c.Actor(db); var form = await c.Request.ReadFormAsync(c.RequestAborted); var file = form.Files.GetFile("image"); Rules.Require(file != null && file.Length > 0 && file.Length <= CaptchaRules.MaxUpload, "الصورة حتى512KB.", "FILE_TOO_LARGE", 413); var ext = Path.GetExtension(file!.FileName).ToLowerInvariant(); Rules.Require(new[] { ".png", ".jpg", ".jpeg", ".webp" }.Contains(ext), "ارفع PNG أو JPEG أو WebP فقط.", "FILE_TYPE", 415);
            var image = new CaptchaImage { Title = form["title"].ToString().Trim() }; Rules.Require(image.Title.Length is >= 1 and <= 120, "اكتب اسمًا داخليًا للصورة حتى120 حرفًا."); SetAnswers(image, form["answers"].ToString().Split('\n').Select(s => s.Trim()).Where(s => s.Length > 0).ToList(), cfg);
            await using var tx = await db.Database.BeginTransactionAsync(); await db.Lock(Gate); Rules.Require(await db.CaptchaImages.CountAsync() < CaptchaRules.MaxImages, "بنك الصور وصل إلى200 صورة؛ عطّل غير المستخدم أو راجع سياسة الاحتفاظ."); var final = FilePath(vault, image.Id); var temp = final + ".upload";
            try { await using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { await file.CopyToAsync(stream, c.RequestAborted); } await MediaContent.NormalizeImage(temp, final, ext, c.RequestAborted, 1024, 512, 524288); image.Bytes = new FileInfo(final).Length; db.CaptchaImages.Add(image); db.Log(u.Id, "CaptchaImageCreated", image.Id); await db.SaveChangesAsync(); await tx.CommitAsync(); } catch { if (File.Exists(final)) CyberLabs.Infrastructure.BackupFileFence.Delete(final); throw; } finally { if (File.Exists(temp)) CyberLabs.Infrastructure.BackupFileFence.Delete(temp); }
            return new { image.Id, image.Title, image.Active, image.TestedAt };
        });
        // Owner image bytes use the ordinary bearer request; never expose the bank or hashes publicly.
        g.MapGet("/images/{id:guid}/image", async (Guid id, AppDb db, FileVault vault) => { Rules.Require(await db.CaptchaImages.AnyAsync(i => i.Id == id), "الصورة غير موجودة.", "NOT_FOUND", 404); return Results.File(FilePath(vault, id), "image/webp"); });
        g.MapPost("/images/{id:guid}/test", async (Guid id, CaptchaProof x, AppDb db, HttpContext c, IConfiguration cfg) => { var u = await c.Actor(db); await Budget(db, cfg, "captcha-test:" + u.Id, 20); await using var tx = await db.Database.BeginTransactionAsync(); await db.Lock(Gate); var image = await db.CaptchaImages.SingleOrDefaultAsync(i => i.Id == id) ?? throw new DomainError("NOT_FOUND", "الصورة غير موجودة.", 404); var correct = Correct(image, x.Answer, cfg); if (correct) { image.TestedAt = DateTime.UtcNow; db.Log(u.Id, "CaptchaImageTested", id); await db.SaveChangesAsync(); } await tx.CommitAsync(); return new { correct }; });
        g.MapPut("/images/{id:guid}", async (Guid id, CaptchaEditDto x, AppDb db, HttpContext c, IConfiguration cfg) =>
        {
            var u = await c.Actor(db); await using var tx = await db.Database.BeginTransactionAsync(); await db.Lock(Gate); var image = await db.CaptchaImages.SingleOrDefaultAsync(i => i.Id == id) ?? throw new DomainError("NOT_FOUND", "الصورة غير موجودة.", 404); Rules.Require(x.Title.Trim().Length is >= 1 and <= 120, "اسم الصورة مطلوب حتى120 حرفًا."); image.Title = x.Title.Trim(); if (x.Answers != null) { SetAnswers(image, x.Answers, cfg); image.TestedAt = null; image.Active = false; } else { Rules.Require(!x.Active || image.TestedAt != null, "اختبر حل الصورة قبل تفعيلها."); image.Active = x.Active; }
            var setting = await db.CaptchaSettings.SingleAsync(s => s.Id == 1); Rules.Require(!setting.Enabled || image.Active || await db.CaptchaImages.AnyAsync(i => i.Id != id && i.Active && i.TestedAt != null), "لا تعطّل آخر صورة جاهزة أثناء تشغيل الكابتشا؛ جهّز بديلًا أولًا."); setting.Version++; db.Log(u.Id, "CaptchaImageUpdated", id); await db.SaveChangesAsync(); await tx.CommitAsync(); return new { image.Id, image.Title, image.Active, image.TestedAt };
        });
        g.MapPost("/maintenance", async (PasswordDto x, AppDb db, HttpContext c, IConfiguration cfg) => { var u = await c.Actor(db); await Reauthenticate(u, x.CurrentPassword, db, cfg); await using var tx = await db.Database.BeginTransactionAsync(); await db.Lock(Gate); var cutoff = DateTime.UtcNow.AddDays(-1); var count = await db.CaptchaChallenges.Where(x => x.ExpiresAt < cutoff).ExecuteDeleteAsync(); var budgets = await db.AuthBudgets.Where(x => x.WindowAt < cutoff).ExecuteDeleteAsync();await db.AuthAssistances.Where(x=>x.ExpiresAt<cutoff).ExecuteDeleteAsync(); db.Log(u.Id, "ExpiredSecurityStatePurged", 1, Json.Write(new { count, budgets })); await db.SaveChangesAsync(); await tx.CommitAsync(); return new { count, budgets }; });
    }
}
