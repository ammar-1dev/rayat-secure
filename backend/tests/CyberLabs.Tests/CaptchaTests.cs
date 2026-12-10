using CyberLabs.Domain;
using Xunit;
namespace CyberLabs.Tests;

public class CaptchaTests
{
    [Theory]
    [InlineData("  ٢  ", "2")]
    [InlineData("۱۲۳۴۵۶۷۸۹۰", "1234567890")]
    [InlineData("٠١٢٣٤٥٦٧٨٩", "0123456789")]
    [InlineData("ＡｂＣ１２", "ABC12")]
    [InlineData(" a\t b\n C ", "A B C")]
    [InlineData("2 + 2", "2 + 2")]
    [InlineData("٤٫٥", "4٫5")]
    [InlineData("code_42{}", "CODE_42{}")]
    [InlineData("", "")]
    public void Normalize(string value, string expected) => Assert.Equal(expected, CaptchaRules.Normalize(value));
    [Fact] public void LongAnswerRejected() => Assert.Throws<DomainError>(() => CaptchaRules.Normalize(new string('a', 129)));
    [Fact] public void MaxLengthAllowed() => Assert.Equal(128, CaptchaRules.Normalize(new string('a', 128)).Length);
    [Theory]
    [InlineData("Login", true)]
    [InlineData("Register", true)]
    [InlineData("login", false)]
    [InlineData("Refresh", false)]
    [InlineData("", false)]
    public void Purposes(string value, bool expected) => Assert.Equal(expected, CaptchaRules.Purpose(value));
    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(3, false)]
    [InlineData(4, false)]
    [InlineData(5, false)]
    public void BoundSingleUse(int change, bool expected) { var now = DateTime.UtcNow; var c = new CaptchaChallenge { BindingHash = "browser-one", Purpose = "Login", Version = 3, ExpiresAt = now.AddSeconds(180) }; if (change == 1) c.ConsumedAt = now; if (change == 2) c.ExpiresAt = now; if (change == 3) c.BindingHash = "other"; if (change == 4) c.Purpose = "Register"; if (change == 5) c.Version = 2; Assert.Equal(expected, CaptchaRules.Usable(c, "browser-one", "Login", 3, now)); }
    [Fact] public void AbsoluteFamilyLimit() => Assert.Equal(TimeSpan.FromDays(7), CaptchaRules.FamilyExpiry(DateTime.UnixEpoch) - DateTime.UnixEpoch);
    [Fact] public void DefaultCannotEnableUnconfiguredBank() { Assert.False(new CaptchaSettings().Enabled); Assert.False(new CaptchaImage().Active); Assert.Null(new CaptchaImage().TestedAt); }
}
