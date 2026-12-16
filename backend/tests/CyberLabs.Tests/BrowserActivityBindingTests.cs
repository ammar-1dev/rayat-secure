using CyberLabs.Domain;
using Xunit;

namespace CyberLabs.Tests;

public class BrowserActivityBindingTests
{
    [Fact]
    public void Binding_is_active_only_until_completion_or_deadline()
    {
        var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        Assert.True(BrowserActivityBinding.IsActive(true, false, now.AddMinutes(1), now));
        Assert.True(BrowserActivityBinding.IsActive(true, false, null, now));
        Assert.False(BrowserActivityBinding.IsActive(false, false, now.AddMinutes(1), now));
        Assert.False(BrowserActivityBinding.IsActive(true, true, now.AddMinutes(1), now));
        Assert.False(BrowserActivityBinding.IsActive(true, false, now, now));
        Assert.False(BrowserActivityBinding.IsActive(true, false, now.AddSeconds(-1), now));
    }

    [Fact]
    public void Missing_or_different_browser_never_matches()
    {
        var browser = Guid.NewGuid();
        Assert.True(BrowserActivityBinding.Allows(browser, browser));
        Assert.False(BrowserActivityBinding.Allows(browser, Guid.NewGuid()));
        Assert.False(BrowserActivityBinding.Allows(browser, null));
        Assert.False(BrowserActivityBinding.Allows(null, browser));
        Assert.False(BrowserActivityBinding.Allows(null, null));
    }
}
