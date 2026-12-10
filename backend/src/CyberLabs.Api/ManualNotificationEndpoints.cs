using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using CyberLabs.Api.Studio;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;

public record NotificationCategoryDto(string Name, string Icon, bool Active = true, int Revision = 0);
public record SendNotificationDto(Guid CategoryId, string Title, string Body, string ReplyKind, List<string>? Options, TargetingRequest? Targeting, Guid RequestId);
public static class ManualNotificationEndpoints {
 static object? ReplyView(ManualNotificationRecipient? r) => r?.RespondedAt == null ? null : new { selectedOptionIds = Json.Read<List<Guid>>(r.SelectedOptions), text = r.ReplyText, submittedAt = r.RespondedAt, final = true };
 static object Message(ManualNotification n, string senderName, ManualNotificationRecipient? recipient = null) => new {
  n.Id, source = "manual", type = n.CategoryName, n.Icon, n.Title, n.Body, n.ReplyKind,
  options = Json.Read<List<NotificationChoice>>(n.Options), at = n.CreatedAt, senderName,
  readAt = recipient?.ReadAt, reply = ReplyView(recipient)
 };
 static async Task<ManualNotification> Find(Guid id, AppDb db) => await db.ManualNotifications.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id) ?? throw new DomainError("NOT_FOUND", "الإشعار غير متاح.", 404);
 static async Task<ManualNotification> Owned(Guid id, User actor, AppDb db) {
  StudentGroupRules.Staff(actor); var message = await Find(id, db);
  var sender = await db.Users.AsNoTracking().SingleAsync(x => x.Id == message.SenderId);
  Rules.Require(StudentGroupRules.CanManage(actor, sender), "الإشعار غير متاح.", "NOT_FOUND", 404); return message;
 }
 static bool CategoryManager(User actor, Guid? ownerId, string ownerRole) => ownerId == null ? actor.Role is "Admin" or "SuperAdmin" : StudentGroupRules.CanManage(actor, new User { Id = ownerId.Value, Role = ownerRole });
 static async Task Enabled(StudioStore store) => Rules.Require((await store.Settings()).NotificationsEnabled, "الإشعارات متوقفة من المالك؛ السجلات والردود السابقة محفوظة.", "NOTIFICATIONS_DISABLED", 403);
 static async Task ApplyCategory(NotificationCategory category, NotificationCategoryDto request, AppDb db) {
  var name = InteractiveNotificationRules.CategoryName(request.Name); var normalized = name.ToUpperInvariant();
  Rules.Require(InteractiveNotificationRules.Icons.Contains(request.Icon), "اختر أيقونة يدوية من القائمة؛ رمز النظام محجوز للإشعارات التلقائية.", "INVALID_NOTIFICATION");
  Rules.Require(!request.Active || !await db.NotificationCategories.AnyAsync(x => x.Id != category.Id && x.Active && x.NormalizedName == normalized), "يوجد نوع نشط بهذا الاسم.", "CATEGORY_EXISTS", 409);
  category.Name = name; category.NormalizedName = normalized; category.Icon = request.Icon; category.Active = request.Active;
 }
 public static void Map(WebApplication app) {
  var g = app.MapGroup("/api/manual-notifications").RequireAuthorization().RequireRateLimiting("play").AddEndpointFilter<PolicyFilter>();
  g.MapGet("/types", async (AppDb db, HttpContext c, bool? includeInactive) => {
   var actor = await c.Actor(db); StudentGroupRules.Staff(actor);
   var rows = await (from category in db.NotificationCategories.AsNoTracking() join owner in db.Users.AsNoTracking() on category.OwnerId equals (Guid?)owner.Id into owners from owner in owners.DefaultIfEmpty() where category.Active || includeInactive == true orderby category.Name select new { category.Id, category.Name, category.Icon, category.Active, category.Revision, category.OwnerId, ownerRole = owner == null ? "" : owner.Role }).ToListAsync();
   return new { items = rows.Select(x => new { x.Id, x.Name, x.Icon, x.Active, x.Revision, builtIn = x.OwnerId == null, canManage = CategoryManager(actor, x.OwnerId, x.ownerRole) }), icons = InteractiveNotificationRules.Icons };
  });
  g.MapPost("/types", async (NotificationCategoryDto request, AppDb db, HttpContext c) => {
   var actor = await c.Actor(db); StudentGroupRules.Staff(actor);
   await using var tx = await db.Database.BeginTransactionAsync(); await db.Lock(StudentGroupEndpoints.MutationLock);
   Rules.Require(await db.NotificationCategories.CountAsync(x => x.OwnerId == actor.Id && x.Active) < 50, "لديك50 نوعًا نشطًا؛ أرشف نوعًا قبل إضافة آخر.");
   var category = new NotificationCategory { OwnerId = actor.Id }; await ApplyCategory(category, request, db);
   db.NotificationCategories.Add(category); db.Log(actor.Id, "NotificationCategoryChanged", category.Id, "Created manual category"); await db.SaveChangesAsync(); await tx.CommitAsync();
   return new { category.Id, category.Name, category.Icon, category.Active, category.Revision };
  });
  g.MapPut("/types/{id:guid}", async (Guid id, NotificationCategoryDto request, AppDb db, HttpContext c) => {
   var actor = await c.Actor(db); StudentGroupRules.Staff(actor);
   await using var tx = await db.Database.BeginTransactionAsync(); await db.Lock(StudentGroupEndpoints.MutationLock);
   var category = await db.NotificationCategories.SingleOrDefaultAsync(x => x.Id == id) ?? throw new DomainError("NOT_FOUND", "النوع غير موجود.", 404);
   var role = category.OwnerId is Guid ownerId ? await db.Users.Where(x => x.Id == ownerId).Select(x => x.Role).SingleAsync() : "";
   Rules.Require(CategoryManager(actor, category.OwnerId, role), "لا تملك تعديل هذا النوع.", "FORBIDDEN", 403);
   Rules.Require(request.Revision == category.Revision, "تغير النوع؛ حدّث القائمة.", "REVISION_CONFLICT", 409);
   await ApplyCategory(category, request, db); category.Revision++; db.Log(actor.Id, "NotificationCategoryChanged", id, Json.Write(new { category.Active, category.Revision, previousMessagesUnchanged = true })); await db.SaveChangesAsync(); await tx.CommitAsync();
   return new { category.Id, category.Name, category.Icon, category.Active, category.Revision };
  });
  g.MapGet("/inbox", async (AppDb db, HttpContext c, StudioStore store, int? page) => {
   var actor = await c.Actor(db); Security.Student(actor);
   var query = from recipient in db.ManualNotificationRecipients.AsNoTracking() join message in db.ManualNotifications.AsNoTracking() on recipient.NotificationId equals message.Id join sender in db.Users.AsNoTracking() on message.SenderId equals sender.Id where recipient.StudentId == actor.Id select new { message, recipient, senderName = sender.FullName };
   var total = await query.CountAsync(); var unread = await query.CountAsync(x => x.recipient.ReadAt == null);
   var rows = await query.OrderByDescending(x => x.message.CreatedAt).ThenBy(x => x.message.Id).Skip((Math.Clamp(page ?? 1, 1, 100000) - 1) * 20).Take(20).ToListAsync();
   return new { total, unread, enabled = (await store.Settings()).NotificationsEnabled, items = rows.Select(x => Message(x.message, x.senderName, x.recipient)) };
  });
  g.MapGet("/sent", async (AppDb db, HttpContext c, int? page) => {
   var actor = await c.Actor(db); StudentGroupRules.Staff(actor);
   var query = from message in db.ManualNotifications.AsNoTracking() join sender in db.Users.AsNoTracking() on message.SenderId equals sender.Id where actor.Role == "SuperAdmin" || message.SenderId == actor.Id || actor.Role == "Admin" && sender.Role == "Doctor" select new { message, senderName = sender.FullName };
   var total = await query.CountAsync();
   var rows = await query.OrderByDescending(x => x.message.CreatedAt).ThenBy(x => x.message.Id).Skip((Math.Clamp(page ?? 1, 1, 100000) - 1) * 20).Take(20).Select(x => new { x.message.Id, x.message.Title, category = x.message.CategoryName, x.message.Icon, x.message.ReplyKind, at = x.message.CreatedAt, x.senderName, recipients = db.ManualNotificationRecipients.Count(r => r.NotificationId == x.message.Id), responses = db.ManualNotificationRecipients.Count(r => r.NotificationId == x.message.Id && r.RespondedAt != null) }).ToListAsync();
   return new { total, items = rows };
  });
  g.MapPost("", async (SendNotificationDto request, AppDb db, HttpContext c, StudioStore store) => {
   var actor = await c.Actor(db); StudentGroupRules.Staff(actor); await Enabled(store);
   Rules.Require(request.RequestId != Guid.Empty && request.CategoryId != Guid.Empty && request.Targeting != null, "بيانات الإرسال والاستهداف ناقصة.", "INVALID_NOTIFICATION");
   var title = InteractiveNotificationRules.Text(request.Title, 2, 160, "العنوان"); var body = InteractiveNotificationRules.Text(request.Body, 1, 12000, "المحتوى");
   var options = InteractiveNotificationRules.ValidateOptions(request.ReplyKind, request.Options); var target = request.Targeting!;
   Rules.Require((target.GroupIds?.Count ?? 0) <= TargetingService.MaximumGroups && (target.StudentIds?.Count ?? 0) <= StudentGroupRules.MaximumStudents && (target.GroupRevisions?.Count ?? 0) <= TargetingService.MaximumGroups, "قائمة الاستهداف تتجاوز الحدود.", "INVALID_TARGETING");
   var fingerprint = Security.Hash(Json.Write(new { request.CategoryId, title, body, request.ReplyKind, options, groups = (target.GroupIds ?? []).Distinct().Order(), students = (target.StudentIds ?? []).Distinct().Order(), revisions = target.GroupRevisions?.OrderBy(x => x.Key) }));
   await using var tx = await db.Database.BeginTransactionAsync(); await db.Lock(actor.Id);
   var previous = await db.ManualNotifications.AsNoTracking().SingleOrDefaultAsync(x => x.SenderId == actor.Id && x.RequestId == request.RequestId);
   if (previous != null) { Rules.Require(previous.RequestFingerprint == fingerprint, "معرف الإرسال استُخدم لمحتوى مختلف؛ افتح رسالة جديدة.", "IDEMPOTENCY_CONFLICT", 409); await tx.CommitAsync(); return new { previous.Id, sent = true, replay = true }; }
   var resolved = await TargetingService.Resolve(target, actor, db, true);
   var category = await db.NotificationCategories.AsNoTracking().SingleOrDefaultAsync(x => x.Id == request.CategoryId && x.Active) ?? throw new DomainError("CATEGORY_UNAVAILABLE", "نوع الرسالة غير متاح؛ حدّث القائمة.", 409);
   var audience = await TargetingService.Save(resolved, actor, "Notification", db, freeze: true);
   var message = new ManualNotification { SenderId = actor.Id, CategoryId = category.Id, AudienceId = audience.Id, RequestId = request.RequestId, RequestFingerprint = fingerprint, CategoryName = category.Name, Icon = category.Icon, Title = title, Body = body, ReplyKind = request.ReplyKind, Options = Json.Write(options.Select(x => new NotificationChoice(Guid.NewGuid(), x)).ToList()) };
   db.ManualNotifications.Add(message); db.ManualNotificationRecipients.AddRange(resolved.All.Select(id => new ManualNotificationRecipient { NotificationId = message.Id, StudentId = id }));
   db.Log(actor.Id, "ManualNotificationSent", message.Id, Json.Write(new { recipients = resolved.All.Count, groups = resolved.Groups.Count, message.ReplyKind, immutableSnapshot = true }));
   await db.SaveChangesAsync(); await tx.CommitAsync(); return new { message.Id, sent = true, replay = false };
  });
  g.MapGet("/{id:guid}", async (Guid id, AppDb db, HttpContext c) => {
   var actor = await c.Actor(db);
   if (actor.Role == "Student") {
    Security.Student(actor); var recipient = await db.ManualNotificationRecipients.AsNoTracking().SingleOrDefaultAsync(x => x.NotificationId == id && x.StudentId == actor.Id) ?? throw new DomainError("NOT_FOUND", "الإشعار غير متاح.", 404);
    var message = await Find(id, db); var senderName = await db.Users.Where(x => x.Id == message.SenderId).Select(x => x.FullName).SingleAsync();
    return Results.Ok(new { message = Message(message, senderName, recipient) });
   }
   var owned = await Owned(id, actor, db); var name = await db.Users.Where(x => x.Id == owned.SenderId).Select(x => x.FullName).SingleAsync();
   return Results.Ok(new { message = Message(owned, name), audience = await TargetingService.View(owned.AudienceId, actor, db) });
  });
  g.MapGet("/{id:guid}/responses", async (Guid id, AppDb db, HttpContext c, int? page, string? status, string? search) => {
   var actor = await c.Actor(db); await Owned(id, actor, db);
   Rules.Require(status is null or "" or "all" or "responded" or "pending", "مرشح الردود غير صالح.");
   var all = db.ManualNotificationRecipients.AsNoTracking().Where(x => x.NotificationId == id);
   var targetTotal = await all.CountAsync(); var responseCount = await all.CountAsync(x => x.RespondedAt != null);
   if (status == "responded") all = all.Where(x => x.RespondedAt != null); if (status == "pending") all = all.Where(x => x.RespondedAt == null);
   var query = from recipient in all join user in db.Users.AsNoTracking() on recipient.StudentId equals user.Id select new { recipient, user.Id, user.FullName, user.Username, user.UniversityId };
   if (!string.IsNullOrWhiteSpace(search)) { var term = search.Trim(); Rules.Require(term.Length <= 100, "عبارة البحث طويلة."); query = query.Where(x => x.FullName.Contains(term) || x.Username.Contains(term) || x.UniversityId != null && x.UniversityId.Contains(term)); }
   var total = await query.CountAsync(); var rows = await query.OrderBy(x => x.Username).ThenBy(x => x.Id).Skip((Math.Clamp(page ?? 1, 1, 100000) - 1) * 30).Take(30).ToListAsync();
   return new { total, targetTotal, responseCount, items = rows.Select(x => new { x.Id, x.FullName, x.Username, x.UniversityId, x.recipient.ReadAt, reply = ReplyView(x.recipient) }) };
  });
  g.MapPost("/{id:guid}/read", async (Guid id, AppDb db, HttpContext c) => {
   var actor = await c.Actor(db); Security.Student(actor);
   Rules.Require(await db.ManualNotificationRecipients.AnyAsync(x => x.NotificationId == id && x.StudentId == actor.Id), "الإشعار غير متاح.", "NOT_FOUND", 404);
   await db.ManualNotificationRecipients.Where(x => x.NotificationId == id && x.StudentId == actor.Id && x.ReadAt == null).ExecuteUpdateAsync(p => p.SetProperty(x => x.ReadAt, DateTime.UtcNow));
   return Results.Ok();
  });
  g.MapPost("/{id:guid}/reply", async (Guid id, NotificationReply request, AppDb db, HttpContext c, StudioStore store) => {
   var actor = await c.Actor(db); Security.Student(actor);
   await using var tx = await db.Database.BeginTransactionAsync(); await db.Lock(id);
   var recipient = await db.ManualNotificationRecipients.SingleOrDefaultAsync(x => x.NotificationId == id && x.StudentId == actor.Id) ?? throw new DomainError("NOT_FOUND", "الإشعار غير متاح.", 404);
   var message = await Find(id, db); var reply = InteractiveNotificationRules.ValidateReply(message, request);
   if (recipient.RespondedAt != null) { Rules.Require(InteractiveNotificationRules.SameReply(recipient, reply), "أُرسل ردك النهائي مسبقًا ولا يمكن تغييره.", "REPLY_ALREADY_SUBMITTED", 409); await tx.CommitAsync(); return Results.Ok(ReplyView(recipient)); }
   await Enabled(store);
   recipient.ReadAt ??= DateTime.UtcNow; recipient.RespondedAt = DateTime.UtcNow; recipient.SelectedOptions = Json.Write(reply.SelectedOptionIds); recipient.ReplyText = reply.Text;
   db.Log(actor.Id, "ManualNotificationReplied", id, Json.Write(new { message.ReplyKind, final = true }));
   await db.SaveChangesAsync();
   // Return PostgreSQL's stored timestamp precision, not the pre-roundtrip .NET
   // ticks. An identical network retry must return the exact same final receipt.
   await db.Entry(recipient).ReloadAsync();
   await tx.CommitAsync(); return Results.Ok(ReplyView(recipient));
  });
 }
}
