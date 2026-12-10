using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;

public record GroupPermissionDto(bool CanCreate, int Revision);
public static class GroupPermissionEndpoints {
 public static async Task<bool> CanCreate(User actor, AppDb db) => StudentGroupRules.CanCreate(actor, await db.GroupCreationPermissions.AnyAsync(x => x.UserId == actor.Id && x.Enabled));
 static void Delegator(User actor) => Rules.Require(actor.Role is "Admin" or "SuperAdmin", "منح الصلاحيات للإدارة الأعلى فقط.", "FORBIDDEN", 403);
 public static void Map(WebApplication app) {
  app.MapGet("/api/student-groups/permissions", async (AppDb db, HttpContext c) => {
   var actor = await c.Actor(db); StudentGroupRules.Staff(actor);
   return new { canCreate = await CanCreate(actor, db), canDelegate = actor.Role is "Admin" or "SuperAdmin", visibility = "AllStaff", editing = "OwnerHierarchy", rootAuthority = actor.Role == "SuperAdmin" };
  }).RequireAuthorization().RequireRateLimiting("play");
  var g = app.MapGroup("/api/student-group-permissions").RequireAuthorization().RequireRateLimiting("play").AddEndpointFilter<PolicyFilter>();
  g.MapGet("", async (AppDb db, HttpContext c, string? search, int? page) => {
   var actor = await c.Actor(db); Delegator(actor);
   var users = db.Users.AsNoTracking().Where(x => x.Role == "Doctor" || actor.Role == "SuperAdmin" && x.Role == "Admin");
   if (!string.IsNullOrWhiteSpace(search)) { var term = search.Trim(); Rules.Require(term.Length <= 100, "عبارة البحث طويلة."); users = users.Where(x => x.FullName.Contains(term) || x.Username.Contains(term)); }
   var total = await users.CountAsync();
   var rows = await (from user in users join permission in db.GroupCreationPermissions.AsNoTracking() on user.Id equals permission.UserId into ps from permission in ps.DefaultIfEmpty() orderby user.Role, user.Username select new { user.Id, user.FullName, user.Username, user.Role, available = user.Active && user.Approval == "Approved", canCreate = permission != null && permission.Enabled, revision = permission == null ? 0 : permission.Revision }).Skip((Math.Clamp(page ?? 1, 1, 100000) - 1) * 30).Take(30).ToListAsync();
   return new { total, items = rows };
  });
  g.MapPut("/{id:guid}", async (Guid id, GroupPermissionDto request, AppDb db, HttpContext c) => {
   var actor = await c.Actor(db); Delegator(actor);
   await using var tx = await db.Database.BeginTransactionAsync(); await db.Lock(StudentGroupEndpoints.MutationLock);
   var target = await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id) ?? throw new DomainError("NOT_FOUND", "الحساب غير موجود.", 404);
   Rules.Require(StudentGroupRules.CanGrant(actor, target), "لا تمنح صلاحية لنفسك أو لمستخدم من رتبتك أو أعلى أو لطالب.", "FORBIDDEN", 403);
   Rules.Require(!request.CanCreate || target.Active && target.Approval == "Approved", "الحساب غير نشط أو غير معتمد.", "ACCOUNT_UNAVAILABLE", 409);
   var permission = await db.GroupCreationPermissions.SingleOrDefaultAsync(x => x.UserId == id);
   Rules.Require(request.Revision == (permission?.Revision ?? 0), "تغيرت الصلاحية؛ حدّث القائمة قبل تعديلها.", "REVISION_CONFLICT", 409);
   if (permission == null) { permission = new() { UserId = id }; db.GroupCreationPermissions.Add(permission); }
   else permission.Revision++;
   permission.Enabled = request.CanCreate; permission.ChangedById = actor.Id; permission.UpdatedAt = DateTime.UtcNow;
   db.Log(actor.Id, "GroupCreationPermissionChanged", id, Json.Write(new { enabled = permission.Enabled, permission.Revision, existingGroupsRetained = true }));
   await db.SaveChangesAsync(); await tx.CommitAsync();
   return new { canCreate = permission.Enabled, permission.Revision };
  });
 }
}
