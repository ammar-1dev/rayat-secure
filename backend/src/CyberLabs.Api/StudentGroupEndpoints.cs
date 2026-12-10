using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;

public static class StudentGroupEndpoints {
 // Group writes and draft-room expansion use the same transactional lock. No group write touches a room.
 public static readonly Guid MutationLock = Guid.Parse("32e29a9f-7fd1-44bf-8a0f-1b5bcb2fb9d5");
 static async Task<(StudentGroup group, User owner)> Find(Guid id, AppDb db) {
  var group = await db.StudentGroups.SingleOrDefaultAsync(x => x.Id == id && x.DeletedAt == null) ?? throw new DomainError("NOT_FOUND", "المجموعة غير موجودة أو حُذفت.", 404);
  return (group, await db.Users.AsNoTracking().SingleAsync(x => x.Id == group.OwnerId));
 }
 static void Manage(User actor, User owner) => Rules.Require(StudentGroupRules.CanManage(actor, owner), "لا تملك تعديل مجموعة لمستخدم من مستواك أو أعلى منك.", "FORBIDDEN", 403);
 static async Task<List<Guid>> Validate(StudentGroupDto dto, StudentGroup group, AppDb db) {
  var name = StudentGroupRules.Name(dto.Name); var ids = StudentGroupRules.Students(dto.StudentIds); var normalized = name.ToUpperInvariant();
  Rules.Require(!await db.StudentGroups.AnyAsync(x => x.Id != group.Id && x.OwnerId == group.OwnerId && x.DeletedAt == null && x.NormalizedName == normalized), "لديك مجموعة بهذا الاسم؛ اختر اسمًا آخر.", "GROUP_NAME_EXISTS", 409);
  Rules.Require(await db.Users.CountAsync(x => ids.Contains(x.Id) && x.Role == "Student" && x.Active && x.Approval == "Approved") == ids.Count, "بعض الطلاب غير معتمدين أو غير نشطين؛ حدّث قائمة الطلاب.", "GROUP_STUDENTS_CHANGED", 409);
  group.Name = name; group.NormalizedName = normalized; group.UpdatedAt = DateTime.UtcNow; return ids;
 }
 public static void Map(WebApplication app) {
  var g = app.MapGroup("/api/student-groups").RequireAuthorization().RequireRateLimiting("play");
  g.MapGet("", async (AppDb db, HttpContext c, string? search, int? page) => {
   var actor = await c.Actor(db); StudentGroupRules.Staff(actor); c.Response.Headers.CacheControl = "no-store";
   var query = from cohort in db.StudentGroups.AsNoTracking() join owner in db.Users.AsNoTracking() on cohort.OwnerId equals owner.Id where cohort.DeletedAt == null select new { cohort, owner };
   if (!string.IsNullOrWhiteSpace(search)) { var term = search.Trim(); Rules.Require(term.Length <= 100, "عبارة البحث طويلة."); query = query.Where(x => x.cohort.Name.Contains(term)); }
   var total = await query.CountAsync(); var rows = await query.OrderByDescending(x => x.cohort.UpdatedAt).ThenBy(x => x.cohort.Id).Skip((Math.Clamp(page ?? 1, 1, 100000) - 1) * 12).Take(12).Select(x => new { x.cohort.Id, x.cohort.Name, x.cohort.Revision, x.cohort.UpdatedAt, x.cohort.OwnerId, ownerName = x.owner.FullName, ownerRole = x.owner.Role, count = db.StudentGroupMembers.Count(m => m.GroupId == x.cohort.Id) }).ToListAsync();
   return new { total, items = rows.Select(x => new { x.Id, x.Name, x.Revision, x.UpdatedAt, x.OwnerId, x.ownerName, x.ownerRole, x.count, canManage = StudentGroupRules.CanManage(actor, new User { Id = x.OwnerId, Role = x.ownerRole }) }) };
  });
  g.MapGet("/students", async (AppDb db, HttpContext c, string? search, int? page, string? program, int? year) => await TargetingService.Students(db, await c.Actor(db), search, page, program, year));
  g.MapGet("/{id:guid}", async (Guid id, AppDb db, HttpContext c) => {
   var actor = await c.Actor(db); StudentGroupRules.Staff(actor); var (group, owner) = await Find(id, db); Rules.Require(StudentGroupRules.CanUse(actor, owner), "غير مصرح بهذه المجموعة.", "FORBIDDEN", 403); c.Response.Headers.CacheControl = "no-store";
   var students = await db.StudentGroupMembers.Where(x => x.GroupId == id).Join(db.Users.AsNoTracking(), x => x.StudentId, u => u.Id, (x, u) => new { u.Id, u.FullName, u.Username, u.UniversityId, u.StudyProgram, u.AcademicYear, available = u.Active && u.Approval == "Approved" && u.Role == "Student" }).OrderBy(x => x.Username).ToListAsync();
   return new { group.Id, group.Name, group.Revision, group.OwnerId, ownerName = owner.FullName, ownerRole = owner.Role, canManage = StudentGroupRules.CanManage(actor, owner), students };
  });
  g.MapPost("", async (StudentGroupDto dto, AppDb db, HttpContext c) => {
   var actor = await c.Actor(db); StudentGroupRules.Staff(actor); await using var tx = await db.Database.BeginTransactionAsync(); await db.Lock(MutationLock); Rules.Require(await GroupPermissionEndpoints.CanCreate(actor, db), "إنشاء المجموعات يحتاج صلاحية صريحة من الإدارة الأعلى.", "GROUP_CREATE_FORBIDDEN", 403); var group = new StudentGroup { OwnerId = actor.Id }; var ids = await Validate(dto, group, db);
   db.StudentGroups.Add(group); db.StudentGroupMembers.AddRange(ids.Select(id => new StudentGroupMember { GroupId = group.Id, StudentId = id })); db.Log(actor.Id, "StudentGroupCreated", group.Id, Json.Write(new { count = ids.Count, group.Revision })); await db.SaveChangesAsync(); await tx.CommitAsync(); return new { group.Id, group.Name, group.Revision };
  });
  g.MapPut("/{id:guid}", async (Guid id, StudentGroupDto dto, AppDb db, HttpContext c) => {
   var actor = await c.Actor(db); StudentGroupRules.Staff(actor); await using var tx = await db.Database.BeginTransactionAsync(); await db.Lock(MutationLock); var (group, owner) = await Find(id, db); Manage(actor, owner); Rules.Require(dto.Revision == group.Revision, "تغيرت المجموعة في نافذة أخرى؛ أعد فتحها قبل الحفظ.", "GROUP_CHANGED", 409); var ids = await Validate(dto, group, db);
   group.Revision++; await db.StudentGroupMembers.Where(x => x.GroupId == id).ExecuteDeleteAsync(); db.StudentGroupMembers.AddRange(ids.Select(sid => new StudentGroupMember { GroupId = id, StudentId = sid })); db.Log(actor.Id, "StudentGroupUpdated", id, Json.Write(new { count = ids.Count, group.Revision, roomMembershipUnchanged = true })); await db.SaveChangesAsync(); await tx.CommitAsync(); return new { group.Id, group.Name, group.Revision };
  });
  g.MapDelete("/{id:guid}", async (Guid id, int revision, AppDb db, HttpContext c) => {
   var actor = await c.Actor(db); StudentGroupRules.Staff(actor); await using var tx = await db.Database.BeginTransactionAsync(); await db.Lock(MutationLock); var (group, owner) = await Find(id, db); Manage(actor, owner); Rules.Require(revision == group.Revision, "تغيرت المجموعة؛ حدّث القائمة قبل حذفها.", "GROUP_CHANGED", 409); group.DeletedAt = group.UpdatedAt = DateTime.UtcNow; group.Revision++;
   db.Log(actor.Id, "StudentGroupDeleted", id, "Archived; existing room rosters and results retained."); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok();
  });
 }
 public sealed record Expansion(List<Guid> Direct, List<Guid> All, List<RoomGroupSelection> Groups);
 public static async Task<Expansion> Expand(RoomDto dto, User actor, Guid roomId, AppDb db) {
  var resolved = await TargetingService.Resolve(new(dto.GroupIds, dto.StudentIds, dto.GroupRevisions), actor, db);
  return new(resolved.Direct, resolved.All, resolved.Groups.Select(x => new RoomGroupSelection { RoomId = roomId, GroupId = x.GroupId, GroupName = x.Name, GroupRevision = x.Revision, StudentCount = x.Count }).ToList());
 }
}
