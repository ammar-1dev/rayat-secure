using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;

public static class StudentGuideEndpoints {
 public const int CurrentVersion = 1;
 public static bool NeedsGuide(int completedVersion) => completedVersion < CurrentVersion;
 public static async Task RequireReady(User user, AppDb db) {
  var version = await db.StudentGuideStates.Where(x => x.UserId == user.Id).Select(x => x.CompletedVersion).SingleOrDefaultAsync();
  Rules.Require(!NeedsGuide(version), "افتح دليل المنصة المصوّر وأكمله قبل بدء أول اختبار؛ لم يبدأ مؤقت محاولة جديدة.", "STUDENT_GUIDE_REQUIRED", 409);
 }
 public static void Map(WebApplication app) {
  var g = app.MapGroup("/api/student-guide").RequireAuthorization().RequireRateLimiting("play").AddEndpointFilter<PolicyFilter>();
  g.MapGet("", async (AppDb db, HttpContext c) => {
   var user = await c.Actor(db); Security.Student(user); c.Response.Headers.CacheControl = "no-store";
   var state = await db.StudentGuideStates.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == user.Id);
   var active = await db.Attempts.AnyAsync(a => a.SubmittedAt == null && a.ExpiresAt > DateTime.UtcNow && db.Runs.Any(r => r.Id == a.RunId && r.StudentId == user.Id));
   return new { version = CurrentVersion, required = NeedsGuide(state?.CompletedVersion ?? 0), hasActiveAttempt = active, completedAt = state?.CompletedAt };
  });
  g.MapPost("/complete", async (GuideCompletion dto, AppDb db, HttpContext c) => {
   var user = await c.Actor(db); Security.Student(user); Rules.Require(dto.Version == CurrentVersion, "تغير إصدار الدليل؛ أعد فتحه.", "GUIDE_VERSION_CHANGED", 409);
   await using var tx = await db.Database.BeginTransactionAsync(); await db.Lock(user.Id); var state = await db.StudentGuideStates.SingleOrDefaultAsync(x => x.UserId == user.Id);
   if (state == null) { state = new StudentGuideState { UserId = user.Id, CompletedVersion = CurrentVersion, CompletedAt = DateTime.UtcNow }; db.StudentGuideStates.Add(state); db.Log(user.Id, "StudentGuideCompleted", user.Id, "Version1; acknowledgement only, not proof of understanding; no timer started."); }
   else if (NeedsGuide(state.CompletedVersion)) { state.CompletedVersion = CurrentVersion; state.CompletedAt = DateTime.UtcNow; }
   await db.SaveChangesAsync(); await tx.CommitAsync(); c.Response.Headers.CacheControl = "no-store"; return new { version = state.CompletedVersion, state.CompletedAt };
  });
 }
}
public record GuideCompletion(int Version);
