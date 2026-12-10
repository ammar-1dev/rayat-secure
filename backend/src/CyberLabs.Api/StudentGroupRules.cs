using System.Text;
using System.Text.RegularExpressions;
using CyberLabs.Domain;
namespace CyberLabs.Api;

public static class StudentGroupRules {
 public const int MaximumStudents = 1000;
 public static int Rank(string role) => role switch { "SuperAdmin" => 3, "Admin" => 2, "Doctor" => 1, _ => 0 };
 public static bool CanManage(User actor, User owner) => Rank(actor.Role) > 0 && (actor.Role == "SuperAdmin" || actor.Id == owner.Id || actor.Role == "Admin" && owner.Role == "Doctor");
 // Viewing and selecting groups is available to all staff; editing remains hierarchical.
 public static bool CanUse(User actor, User owner) => Rank(actor.Role) > 0;
 public static bool CanGrant(User actor, User target) => (target.Role is "Doctor" or "Admin") && Rank(actor.Role) > Rank(target.Role);
 public static bool CanCreate(User actor, bool explicitlyEnabled) => actor.Role == "SuperAdmin" || Rank(actor.Role) > 0 && explicitlyEnabled;
 public static void Staff(User actor) => Rules.Require(Rank(actor.Role) > 0, "مجموعات الطلاب للإدارة والدكاترة فقط.", "FORBIDDEN", 403);
 public static string Name(string? value) {
  var name = Regex.Replace((value ?? "").Normalize(NormalizationForm.FormKC).Trim(), @"\s+", " ");
  Rules.Require(name.Length is >= 3 and <= 100 && !name.Any(char.IsControl), "اسم المجموعة من3 إلى100 حرف دون محارف تحكم.", "INVALID_GROUP");
  return name;
 }
 public static List<Guid> Students(List<Guid>? values) {
  Rules.Require(values != null && values.Count <= MaximumStudents && !values.Contains(Guid.Empty), "اختر حتى1000 طالب معتمد ونشط.", "INVALID_GROUP");
  return values!.Distinct().ToList();
 }
}
public record StudentGroupDto(string Name, List<Guid> StudentIds, int Revision = 0);
