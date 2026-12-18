using System.Security.Claims;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using CyberLabs.Api.Auditing;
namespace CyberLabs.Api;

public static class SessionEndpoints
{
    public static void Map(WebApplication app)
    {
        var g = app.MapGroup("/api/auth/sessions").RequireAuthorization().RequireRateLimiting("play");
        g.MapGet("", async (AppDb db, HttpContext c) => { var id = c.Id(); var currentId = Guid.Parse(c.User.FindFirstValue("session_id")!); var current = await db.Sessions.AsNoTracking().SingleAsync(s => s.Id == currentId); var active = await db.Sessions.AsNoTracking().Where(s => s.UserId == id && !s.Revoked && s.ExpiresAt > DateTime.UtcNow).OrderByDescending(s => s.CreatedAt).Select(s => new { s.Family, s.CreatedAt, s.ExpiresAt }).ToListAsync(); return active.GroupBy(s => s.Family).OrderByDescending(s => s.Key == current.Family).ThenByDescending(s => s.Max(x => x.CreatedAt)).Select(s => new { family = s.Key, current = s.Key == current.Family, lastRenewedAt = s.Max(x => x.CreatedAt), expiresAt = s.Max(x => x.ExpiresAt) }).Take(100); });
        // One family is one sign-in; token rotations remain in the same family.
        g.MapGet("/history", async (int? page, AppDb db, HttpContext c) => {
            var userId = c.Id();
            var currentId = Guid.Parse(c.User.FindFirstValue("session_id")!);
            var currentFamily = await db.Sessions.AsNoTracking().Where(s => s.Id == currentId && s.UserId == userId).Select(s => s.Family).SingleAsync();
            const int size = 20;
            var grouped = db.Sessions.AsNoTracking().Where(s => s.UserId == userId).GroupBy(s => s.Family)
                .Select(g => new { family = g.Key, signedInAt = g.Min(s => s.CreatedAt), lastRenewedAt = g.Max(s => s.CreatedAt), expiresAt = g.Max(s => s.ExpiresAt) });
            var total = await grouped.CountAsync();
            var pages = Math.Max(1, (int)Math.Ceiling(total / (double)size));
            var selectedPage = Math.Clamp(page ?? 1, 1, pages);
            var groups = await grouped.OrderByDescending(g => g.signedInAt).ThenBy(g => g.family).Skip((selectedPage - 1) * size).Take(size).ToListAsync();
            var families = groups.Select(x => x.family).ToArray();
            var entries = await db.Sessions.AsNoTracking().Where(s => s.UserId == userId && families.Contains(s.Family))
                .Select(s => new { s.Family, s.BrowserId, s.CreatedAt, s.ExpiresAt, s.Revoked }).ToListAsync();
            var now = DateTime.UtcNow;
            var items = groups.Select(g => {
                var familyEntries = entries.Where(s => s.Family == g.family).ToArray();
                var active = familyEntries.Any(s => !s.Revoked && s.ExpiresAt > now);
                var browserId = familyEntries.OrderBy(s => s.CreatedAt).Select(s => s.BrowserId).FirstOrDefault(id => id.HasValue);
                return new { g.family, browserId, g.signedInAt, g.lastRenewedAt, g.expiresAt, current = g.family == currentFamily && active, active, status = active ? "active" : g.expiresAt <= now ? "expired" : "ended" };
            });
            return Results.Ok(new { total, page = selectedPage, pageSize = size, pages, items });
        });
        g.MapPost("/{family:guid}/revoke", async (Guid family, PasswordDto x, AppDb db, HttpContext c, IConfiguration cfg) => { var u = await c.Actor(db); await CaptchaEndpoints.Budget(db, cfg, "revoke-sessions:" + u.Id, 5); Rules.Require(x.CurrentPassword.Length <= 128 && Security.Hasher.VerifyHashedPassword(u, u.PasswordHash, x.CurrentPassword) != PasswordVerificationResult.Failed, "كلمة المرور الحالية غير صحيحة.", "REAUTH_REQUIRED", 403); await using var tx = await db.Database.BeginTransactionAsync(); await db.Lock(family); Rules.Require(await db.Sessions.AnyAsync(s => s.UserId == u.Id && s.Family == family), "الجلسة غير متاحة.", "NOT_FOUND", 404); await db.Sessions.Where(s => s.UserId == u.Id && s.Family == family).ExecuteUpdateAsync(p => p.SetProperty(s => s.Revoked, true)); AuditLog.Emit(AuditActions.SessionRevoked,new{sessionFamily=family,scope="own",reauthenticated=true},target:family.ToString(),context:c,outcome:AuditOutcomes.Success,severity:AuditSeverities.Warning);db.Log(u.Id, "OwnSessionRevoked", family); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(); });
    }
}
