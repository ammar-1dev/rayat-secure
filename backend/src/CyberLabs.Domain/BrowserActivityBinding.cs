namespace CyberLabs.Domain;

/// <summary>Pure lifecycle rules for an optional activity-to-browser binding.
/// The caller must load the binding from trusted server-side storage and compare
/// against the browser registration resolved on the server.</summary>
public static class BrowserActivityBinding
{
    public static bool IsActive(bool enabled, bool completed, DateTime? expiresAt, DateTime nowUtc) =>
        enabled && !completed && (!expiresAt.HasValue || nowUtc < expiresAt.Value);

    public static bool Allows(Guid? boundBrowserId, Guid? currentBrowserId) =>
        boundBrowserId.HasValue && currentBrowserId.HasValue && boundBrowserId.Value == currentBrowserId.Value;
}
