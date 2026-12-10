using System.Text;
using System.Text.RegularExpressions;
namespace CyberLabs.Domain;
// Independent of teaching content, assessments, library files and coursework.
public sealed class CaptchaSettings { public int Id { get; set; } = 1; public bool Enabled { get; set; } public int Version { get; set; } }
public sealed class CaptchaImage : Entity { public string Title { get; set; } = ""; public string Answers { get; set; } = "[]"; public bool Active { get; set; } public DateTime? TestedAt { get; set; } public long Bytes { get; set; } }
public sealed class CaptchaChallenge : Entity { public Guid ImageId { get; set; } public string BindingHash { get; set; } = ""; public string Purpose { get; set; } = ""; public int Version { get; set; } public DateTime ExpiresAt { get; set; } public DateTime? ConsumedAt { get; set; } }
// Technical counters are not student activity. Explicit maintenance only; no automatic record deletion.
public sealed class AuthBudget { public string Key { get; set; } = ""; public DateTime WindowAt { get; set; } public int Count { get; set; } }
public static class CaptchaRules
{
    public const int MaxUpload = 512 * 1024, MaxImages = 200, LifetimeSeconds = 180;
    public static bool Purpose(string purpose) => purpose is "Login" or "Register";
    public static string Normalize(string value)
    {
        Rules.Require(value.Length <= 128, "حل الصورة طويل جدًا.", "CAPTCHA_INVALID");
        return Regex.Replace(new string(value.Normalize(NormalizationForm.FormKC).Select(c => c is >= '٠' and <= '٩' ? (char)('0' + c - '٠') : c is >= '۰' and <= '۹' ? (char)('0' + c - '۰') : c).ToArray()).Trim(), @"\s+", " ").ToUpperInvariant();
    }
    public static bool Usable(CaptchaChallenge c, string binding, string purpose, int version, DateTime now) => c.ConsumedAt == null && c.ExpiresAt > now && c.BindingHash == binding && c.Purpose == purpose && c.Version == version;
    public static DateTime FamilyExpiry(DateTime started) => started.AddDays(7);
}

public sealed class AuthAssistance : Entity { public Guid UserId {get;set;} public Guid IssuedBy {get;set;} [System.Text.Json.Serialization.JsonIgnore] public string TokenHash {get;set;}=""; public DateTime ExpiresAt {get;set;} public DateTime? ConsumedAt {get;set;} }
