using System.Text;
using System.Text.RegularExpressions;
namespace CyberLabs.Domain;

public class NotificationCategory : Entity {
 public Guid? OwnerId { get; set; }
 public string Name { get; set; } = "";
 public string NormalizedName { get; set; } = "";
 public string Icon { get; set; } = "note";
 public bool Active { get; set; } = true;
 public int Revision { get; set; } = 1;
}
/// <summary>Manual messages are immutable after send and cannot impersonate automatic platform events.</summary>
public class ManualNotification : Entity {
 public Guid SenderId { get; set; }
 public Guid CategoryId { get; set; }
 public Guid AudienceId { get; set; }
 public Guid RequestId { get; set; }
 public string RequestFingerprint { get; set; } = "";
 public string CategoryName { get; set; } = "";
 public string Icon { get; set; } = "note";
 public string Title { get; set; } = "";
 public string Body { get; set; } = "";
 public string ReplyKind { get; set; } = "None";
 public string Options { get; set; } = "[]";
}
public class ManualNotificationRecipient {
 public Guid NotificationId { get; set; }
 public Guid StudentId { get; set; }
 public DateTime? ReadAt { get; set; }
 public DateTime? RespondedAt { get; set; }
 public string SelectedOptions { get; set; } = "[]";
 public string ReplyText { get; set; } = "";
}
public record NotificationChoice(Guid Id, string Text);
public record NotificationReply(List<Guid>? SelectedOptionIds, string? Text, bool ConfirmFinal = false);
public record ValidatedNotificationReply(List<Guid> SelectedOptionIds, string Text);

public static class InteractiveNotificationRules {
 public static readonly string[] ReplyKinds = ["None", "TrueFalse", "SingleChoice", "MultipleChoice", "FreeText"];
 // "system" is deliberately not available to manual senders.
 public static readonly string[] Icons = ["note", "task", "important", "message", "calendar"];
 public static string Text(string? value, int min, int max, string label) {
  var text = (value ?? "").Normalize(NormalizationForm.FormKC).Trim();
  Rules.Require(text.Length >= min && text.Length <= max && !text.Any(c => char.IsControl(c) && c is not ('\n' or '\r' or '\t')), label + " غير صالح أو يتجاوز الطول المسموح.", "INVALID_NOTIFICATION");
  return text;
 }
 public static string CategoryName(string? value) => Regex.Replace(Text(value, 2, 60, "اسم النوع"), @"\s+", " ");
 public static List<string> ValidateOptions(string kind, List<string>? values) {
  Rules.Require(ReplyKinds.Contains(kind), "نوع الرد غير صالح.", "INVALID_NOTIFICATION");
  var options = values ?? [];
  if (kind is not ("SingleChoice" or "MultipleChoice")) {
   Rules.Require(options.Count == 0, "خيارات هذا النوع يحددها النظام أو لا يحتاج خيارات.", "INVALID_NOTIFICATION");
   return kind == "TrueFalse" ? ["صح", "خطأ"] : [];
  }
  Rules.Require(options.Count is >= 2 and <= 10, "أدخل من خيارين إلى10 خيارات.", "INVALID_NOTIFICATION");
  var normalized = options.Select(x => Regex.Replace(Text(x, 1, 200, "الخيار"), @"\s+", " ")).ToList();
  Rules.Require(normalized.Select(x => x.ToUpperInvariant()).Distinct().Count() == normalized.Count, "نصوص الخيارات مكررة.", "INVALID_NOTIFICATION");
  return normalized;
 }
 public static ValidatedNotificationReply ValidateReply(ManualNotification message, NotificationReply reply) {
  Rules.Require(message.ReplyKind != "None", "هذا الإشعار لا يطلب ردًا.", "REPLY_NOT_REQUESTED", 409);
  Rules.Require(reply.ConfirmFinal, "أكد إرسال الرد النهائي؛ لن يمكنك تغييره.", "FINAL_CONFIRMATION_REQUIRED");
  var ids = reply.SelectedOptionIds ?? [];
  Rules.Require(ids.Count <= 10 && !ids.Contains(Guid.Empty) && ids.Distinct().Count() == ids.Count, "اختيارات الرد غير صالحة.", "INVALID_REPLY");
  if (message.ReplyKind == "FreeText") {
   Rules.Require(ids.Count == 0, "الرد النصي لا يقبل معرفات خيارات.", "INVALID_REPLY");
   return new([], Text(reply.Text, 1, 5000, "الرد"));
  }
  Rules.Require(message.ReplyKind is "TrueFalse" or "SingleChoice" or "MultipleChoice", "نوع الرد غير صالح.", "INVALID_REPLY");
  var options = Json.Read<List<NotificationChoice>>(message.Options);
  Rules.Require(string.IsNullOrWhiteSpace(reply.Text) && ids.All(id => options.Any(x => x.Id == id)), "لا ترسل نصًا أو خيارات من خارج هذا الإشعار.", "INVALID_REPLY");
  Rules.Require(message.ReplyKind == "MultipleChoice" ? ids.Count >= 1 : ids.Count == 1, message.ReplyKind == "MultipleChoice" ? "اختر خيارًا واحدًا على الأقل." : "اختر إجابة واحدة فقط.", "INVALID_REPLY");
  return new(ids.Order().ToList(), "");
 }
 public static bool SameReply(ManualNotificationRecipient previous, ValidatedNotificationReply reply) => previous.ReplyText == reply.Text && Json.Read<List<Guid>>(previous.SelectedOptions).Order().SequenceEqual(reply.SelectedOptionIds.Order());
}
