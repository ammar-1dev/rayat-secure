using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;

/// <summary>One authorization/validation/deduplication path for every audience consumer.
/// Call Resolve inside the consumer's transaction; group edits use the same lock.
/// Room persistence is adapted to its legacy roster tables; new consumers use TargetAudience.
/// </summary>
public static class TargetingService {
 public const int MaximumGroups = 50;
 public static async Task<ResolvedTargeting> Resolve(TargetingRequest request, User actor, AppDb db, bool requireRecipients = false) {
  StudentGroupRules.Staff(actor);
  if (db.Database.CurrentTransaction == null) throw new InvalidOperationException("Audience resolution requires the consumer transaction.");
  var direct = StudentGroupRules.Students(request.StudentIds ?? []);
  var requested = request.GroupIds ?? [];
  Rules.Require(requested.Count <= MaximumGroups && !requested.Contains(Guid.Empty), "اختر حتى50 مجموعة صالحة.", "INVALID_TARGETING");
  var ids = requested.Distinct().Order().ToList();
  if (request.GroupRevisions != null) Rules.Require(request.GroupRevisions.Count == ids.Count && request.GroupRevisions.Keys.All(ids.Contains), "نسخ المجموعات المختارة غير متسقة.", "INVALID_TARGETING");
  await db.Lock(StudentGroupEndpoints.MutationLock);
  var groups = await db.StudentGroups.AsNoTracking().Where(x => ids.Contains(x.Id) && x.DeletedAt == null).OrderBy(x => x.Id).ToListAsync();
  Rules.Require(groups.Count == ids.Count, "حُذفت إحدى المجموعات المختارة؛ حدّث اختيارك.", "GROUP_NOT_FOUND", 409);
  var members = await (from m in db.StudentGroupMembers.AsNoTracking() join u in db.Users.AsNoTracking() on m.StudentId equals u.Id where ids.Contains(m.GroupId) select new { m.GroupId, u.Id, available = u.Role == "Student" && u.Active && u.Approval == "Approved" }).ToListAsync();
  var all = direct.ToHashSet(); var snapshots = new List<TargetGroupSnapshot>();
  foreach (var group in groups) {
   if (request.GroupRevisions != null) Rules.Require(request.GroupRevisions[group.Id] == group.Revision, "تغيرت المجموعة «" + group.Name + "»؛ حدّث اختيارها ثم عاين القائمة مرة أخرى.", "GROUP_CHANGED", 409);
   var selected = members.Where(x => x.GroupId == group.Id).ToList();
   Rules.Require(selected.All(x => x.available), "تحتوي المجموعة «" + group.Name + "» طالبًا غير متاح؛ صحح عضويتها قبل الاستهداف.", "GROUP_STUDENTS_CHANGED", 409);
   all.UnionWith(selected.Select(x => x.Id));
   Rules.Require(all.Count <= StudentGroupRules.MaximumStudents, "مجموع الطلاب الفريدين يتجاوز1000.", "INVALID_TARGETING");
   snapshots.Add(new(group.Id, group.Name, group.Revision, selected.Count));
  }
  Rules.Require(await db.Users.CountAsync(x => all.Contains(x.Id) && x.Role == "Student" && x.Active && x.Approval == "Approved") == all.Count, "بعض الطلاب غير معتمدين أو غير نشطين؛ حدّث اختيارك.", "GROUP_STUDENTS_CHANGED", 409);
  Rules.Require(!requireRecipients || all.Count > 0, "اختر طالبًا واحدًا على الأقل مباشرة أو من مجموعة.", "EMPTY_AUDIENCE");
  return new(direct, all.Order().ToList(), snapshots);
 }
 public static async Task<TargetAudience> Save(ResolvedTargeting target, User actor, string context, AppDb db, Guid? existingId = null, bool freeze = false) {
  StudentGroupRules.Staff(actor);
  TargetAudience audience;
  if (existingId is Guid id) {
   audience = await db.TargetAudiences.SingleAsync(x => x.Id == id);
   Rules.Require(audience.OwnerId == actor.Id && audience.Context == context, "لا تملك تعديل قائمة المستهدفين.", "FORBIDDEN", 403);
   Rules.Require(audience.FrozenAt == null, "قائمة المستهدفين ثابتة بعد النشر أو الإرسال.", "AUDIENCE_LOCKED", 409);
   await db.TargetAudienceGroups.Where(x => x.AudienceId == id).ExecuteDeleteAsync();
   await db.TargetAudienceMembers.Where(x => x.AudienceId == id).ExecuteDeleteAsync();
  } else {
   audience = new() { OwnerId = actor.Id, Context = context };
   db.TargetAudiences.Add(audience);
  }
  audience.UpdatedAt = DateTime.UtcNow;
  if (freeze) audience.FrozenAt = audience.UpdatedAt;
  db.TargetAudienceGroups.AddRange(target.Groups.Select(x => new TargetAudienceGroup { AudienceId = audience.Id, GroupId = x.GroupId, Name = x.Name, Revision = x.Revision, Count = x.Count }));
  var direct = target.Direct.ToHashSet();
  db.TargetAudienceMembers.AddRange(target.All.Select(id => new TargetAudienceMember { AudienceId = audience.Id, StudentId = id, SelectedDirectly = direct.Contains(id) }));
  return audience;
 }
 public static async Task Freeze(Guid id, AppDb db) {
  var audience = await db.TargetAudiences.SingleAsync(x => x.Id == id);
  var ids = await db.TargetAudienceMembers.Where(x => x.AudienceId == id).Select(x => x.StudentId).ToListAsync();
  Rules.Require(ids.Count > 0 && await db.Users.CountAsync(x => ids.Contains(x.Id) && x.Role == "Student" && x.Active && x.Approval == "Approved") == ids.Count, "قائمة المستهدفين غير متاحة؛ صحح المسودة قبل نشرها.", "GROUP_STUDENTS_CHANGED", 409);
  audience.FrozenAt ??= DateTime.UtcNow;
 }
 // Never expose this object to a student: includes peers and group labels.
 public static async Task<object> View(Guid id, User actor, AppDb db) {
  StudentGroupRules.Staff(actor);
  var audience = await db.TargetAudiences.AsNoTracking().SingleAsync(x => x.Id == id);
  var owner = await db.Users.AsNoTracking().SingleAsync(x => x.Id == audience.OwnerId);
  Rules.Require(StudentGroupRules.CanManage(actor, owner), "قائمة المستهدفين غير متاحة.", "FORBIDDEN", 403);
  var groups = await db.TargetAudienceGroups.AsNoTracking().Where(x => x.AudienceId == id).OrderBy(x => x.Name).Select(x => new { x.GroupId, x.Name, x.Revision, x.Count }).ToListAsync();
  var students = await (from m in db.TargetAudienceMembers.AsNoTracking() join u in db.Users.AsNoTracking() on m.StudentId equals u.Id where m.AudienceId == id orderby u.Username select new { u.Id, u.FullName, u.Username, u.UniversityId, u.StudyProgram, u.AcademicYear, m.SelectedDirectly, available = u.Role == "Student" && u.Active && u.Approval == "Approved" }).ToListAsync();
  return new { audience.Id, audience.Context, audience.UpdatedAt, audience.FrozenAt, total = students.Count, groups, students };
 }
 public static async Task<object> Students(AppDb db, User actor, string? search, int? page, string? program, int? year) {
  StudentGroupRules.Staff(actor);
  var query = db.Users.AsNoTracking().Where(x => x.Role == "Student" && x.Active && x.Approval == "Approved");
  if (!string.IsNullOrWhiteSpace(search)) { var s = search.Trim(); Rules.Require(s.Length <= 100, "عبارة البحث طويلة."); var lower = s.ToLowerInvariant(); var upper = s.ToUpperInvariant(); query = query.Where(x => x.FullName.Contains(s) || x.Username.Contains(lower) || x.UniversityId != null && x.UniversityId.Contains(upper)); }
  if (!string.IsNullOrWhiteSpace(program)) { Rules.Require(program is "Bachelor" or "Diploma", "البرنامج غير صالح."); query = query.Where(x => x.StudyProgram == program); }
  if (year.HasValue) { Rules.Require(year is >= 1 and <= 4, "السنة غير صالحة."); query = query.Where(x => x.AcademicYear == year); }
  var total = await query.CountAsync();
  var items = await query.OrderBy(x => x.Username).ThenBy(x => x.Id).Skip((Math.Clamp(page ?? 1, 1, 100000) - 1) * 30).Take(30).Select(x => new { x.Id, x.FullName, x.Username, x.UniversityId, x.StudyProgram, x.AcademicYear }).ToListAsync();
  return new { total, items };
 }
 public static void Map(WebApplication app) {
  var g = app.MapGroup("/api/targeting").RequireAuthorization().RequireRateLimiting("play").AddEndpointFilter<PolicyFilter>();
  g.MapGet("/students", async (AppDb db, HttpContext c, string? search, int? page, string? program, int? year) => await Students(db, await c.Actor(db), search, page, program, year));
  g.MapPost("/preview", async (TargetingRequest request, AppDb db, HttpContext c) => {
   var actor = await c.Actor(db); StudentGroupRules.Staff(actor);
   await using var tx = await db.Database.BeginTransactionAsync();
   var resolved = await Resolve(request, actor, db);
   var direct = resolved.Direct.ToHashSet();
   var students = await db.Users.AsNoTracking().Where(x => resolved.All.Contains(x.Id)).OrderBy(x => x.Username).Select(x => new { x.Id, x.FullName, x.Username, x.UniversityId, selectedDirectly = direct.Contains(x.Id) }).ToListAsync();
   await tx.CommitAsync();
   return new { total = resolved.All.Count, directCount = resolved.Direct.Count, groups = resolved.Groups, students, previewOnly = true, snapshotSaved = false };
  });
 }
}
