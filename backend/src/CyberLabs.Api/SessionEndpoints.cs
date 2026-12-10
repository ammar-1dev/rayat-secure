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
        g.MapPost("/{family:guid}/revoke", async (Guid family, PasswordDto x, AppDb db, HttpContext c, IConfiguration cfg) => { var u = await c.Actor(db); await CaptchaEndpoints.Budget(db, cfg, "revoke-sessions:" + u.Id, 5); Rules.Require(x.CurrentPassword.Length <= 128 && Security.Hasher.VerifyHashedPassword(u, u.PasswordHash, x.CurrentPassword) != PasswordVerificationResult.Failed, "كلمة المرور الحالية غير صحيحة.", "REAUTH_REQUIRED", 403); await using var tx = await db.Database.BeginTransactionAsync(); await db.Lock(family); Rules.Require(await db.Sessions.AnyAsync(s => s.UserId == u.Id && s.Family == family), "الجلسة غير متاحة.", "NOT_FOUND", 404); await db.Sessions.Where(s => s.UserId == u.Id && s.Family == family).ExecuteUpdateAsync(p => p.SetProperty(s => s.Revoked, true)); AuditLog.Emit(AuditActions.SessionRevoked,new{sessionFamily=family,scope="own",reauthenticated=true},target:family.ToString(),context:c,outcome:AuditOutcomes.Success,severity:AuditSeverities.Warning);db.Log(u.Id, "OwnSessionRevoked", family); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(); });
    }
}
