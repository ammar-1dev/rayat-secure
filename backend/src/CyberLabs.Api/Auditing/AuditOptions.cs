namespace CyberLabs.Api.Auditing;

/// <summary>
/// Configuration for the isolated audit trail. The default directory is deliberately
/// outside wwwroot and outside the public static-file middleware.
/// </summary>
public sealed class AuditOptions
{
    public bool Enabled { get; set; } = true;
    public bool WriteToDatabase { get; set; } = true;
    public bool WriteToFile { get; set; } = true;
    public string? Directory { get; set; }
    public int RetentionDays { get; set; } = 365;
    public long MaxFileBytes { get; set; } = 64L * 1024 * 1024;
    public int QueueCapacity { get; set; } = 20000;
    public int BatchSize { get; set; } = 100;
    public int BatchWaitMs { get; set; } = 200;

    /// <summary>Resolved, absolute, validated directory.</summary>
    public string ResolvedDirectory { get; set; } = "";

    public static AuditOptions Resolve(IConfiguration cfg, IWebHostEnvironment env)
    {
        var o = new AuditOptions();
        cfg.GetSection("Audit").Bind(o);
        // في السحابة: سجلات التدقيق على القرص الدائم (DataRoot) لا جذر الحاوية.
        var root = cfg["Audit:Root"]
                   ?? cfg["Backup:ProjectRoot"]
                   ?? (CyberLabs.Api.CloudDeployment.Enabled(cfg)
                       ? CyberLabs.Infrastructure.DeploymentSettings.DataRoot(cfg)
                       : Path.GetFullPath(Path.Combine(env.ContentRootPath, "..")));
        var configured = o.Directory;
        var dir = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(root, ".local", "audit")
            : Path.IsPathRooted(configured) ? configured : Path.Combine(root, configured);
        o.ResolvedDirectory = Path.GetFullPath(dir);

        var webRoot = Path.GetFullPath(env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot"));
        if (o.ResolvedDirectory.StartsWith(webRoot, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                "Audit:Directory must be outside wwwroot; audit logs must never be publicly downloadable.");
        if (o.RetentionDays is < 1 or > 3650) o.RetentionDays = 365;
        if (o.MaxFileBytes is < 1024 * 1024 or > 1024L * 1024 * 1024) o.MaxFileBytes = 64L * 1024 * 1024;
        if (o.QueueCapacity is < 100 or > 200000) o.QueueCapacity = 20000;
        if (o.BatchSize is < 1 or > 1000) o.BatchSize = 100;
        if (o.BatchWaitMs is < 10 or > 5000) o.BatchWaitMs = 200;
        return o;
    }
}
