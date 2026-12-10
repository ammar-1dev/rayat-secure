using System.Text.Json;

namespace CyberLabs.Api.Studio;

/// <summary>
/// Small, isolated, file-backed state for the Content Studio. Deliberately NOT a new EF
/// table: the 0.7 database schema stays byte-for-byte compatible with existing installations
/// and with backup/restore. All files live under &lt;root&gt;/.local/studio, outside wwwroot.
/// </summary>
public sealed class StudioStore
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public StudioStore(IConfiguration cfg, IWebHostEnvironment env)
    {
        // في السحابة: حالة الاستوديو تعيش على القرص الدائم (DataRoot) مثل النسخ والتدقيق.
        var projectRoot = cfg["Studio:Root"] ?? cfg["Backup:ProjectRoot"]
            ?? (CyberLabs.Api.CloudDeployment.Enabled(cfg)
                ? CyberLabs.Infrastructure.DeploymentSettings.DataRoot(cfg)
                : Path.GetFullPath(Path.Combine(env.ContentRootPath, "..")));
        Root = Path.GetFullPath(Path.Combine(projectRoot, ".local", "studio"));
        var web = Path.GetFullPath(env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot"));
        if (Root.StartsWith(web, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Studio state must never live inside wwwroot.");
        Directory.CreateDirectory(Root);
        try { if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(Root, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute); } catch { }
    }

    public string Root { get; }

    private string PathFor(string key)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Length > 120 ||
            key.Any(ch => !char.IsLetterOrDigit(ch) && ch is not ('-' or '_' or '.')))
            throw new ArgumentException("Invalid studio state key.");
        return Path.Combine(Root, key + ".json");
    }

    public async Task<T?> Read<T>(string key) where T : class
    {
        var path = PathFor(key);
        await gate.WaitAsync();
        try
        {
            if (!File.Exists(path)) return null;
            return JsonSerializer.Deserialize<T>(await File.ReadAllTextAsync(path), JsonOptions);
        }
        catch (JsonException) { return null; }
        finally { gate.Release(); }
    }

    public async Task Write<T>(string key, T value) where T : class
    {
        var path = PathFor(key);
        await gate.WaitAsync();
        try
        {
            var temp = path + ".tmp";
            await File.WriteAllTextAsync(temp, JsonSerializer.Serialize(value, JsonOptions));
            File.Move(temp, path, true);
        }
        finally { gate.Release(); }
    }

    public async Task<MaintenanceState> Maintenance() =>
        await Read<MaintenanceState>("maintenance") ?? new MaintenanceState();

    public async Task<StudioSettings> Settings() =>
        await Read<StudioSettings>("settings") ?? new StudioSettings();

    // ---- lab version history -------------------------------------------------
    private string VersionDir(Guid labId) => Path.Combine(Root, "versions", labId.ToString("N"));

    public async Task SaveVersion(Guid labId, int revision, Guid actorId, string definitionJson)
    {
        var dir = VersionDir(labId);
        Directory.CreateDirectory(dir);
        var entry = new StudioVersion(revision, DateTime.UtcNow, actorId, definitionJson);
        var path = Path.Combine(dir, revision.ToString("D6") + ".json");
        await gate.WaitAsync();
        try
        {
            if (!File.Exists(path)) await File.WriteAllTextAsync(path, JsonSerializer.Serialize(entry, JsonOptions));
            foreach (var old in Directory.EnumerateFiles(dir, "*.json")
                         .OrderByDescending(x => x, StringComparer.Ordinal).Skip(30))
                try { File.Delete(old); } catch { }
        }
        finally { gate.Release(); }
    }

    public async Task<IReadOnlyList<StudioVersionInfo>> Versions(Guid labId)
    {
        var dir = VersionDir(labId);
        if (!Directory.Exists(dir)) return [];
        var list = new List<StudioVersionInfo>();
        await gate.WaitAsync();
        try
        {
            foreach (var file in Directory.EnumerateFiles(dir, "*.json").OrderByDescending(x => x, StringComparer.Ordinal))
            {
                try
                {
                    var v = JsonSerializer.Deserialize<StudioVersion>(await File.ReadAllTextAsync(file), JsonOptions);
                    if (v is not null) list.Add(new StudioVersionInfo(v.Revision, v.SavedAtUtc, v.ActorId, v.Definition.Length));
                }
                catch (JsonException) { }
                catch (IOException) { }
            }
        }
        finally { gate.Release(); }
        return list;
    }

    public async Task<string?> Version(Guid labId, int revision)
    {
        var path = Path.Combine(VersionDir(labId), revision.ToString("D6") + ".json");
        await gate.WaitAsync();
        try
        {
            if (!File.Exists(path)) return null;
            var v = JsonSerializer.Deserialize<StudioVersion>(await File.ReadAllTextAsync(path), JsonOptions);
            return v?.Definition;
        }
        catch (JsonException) { return null; }
        finally { gate.Release(); }
    }
}

public sealed class MaintenanceState
{
    public bool Enabled { get; set; }
    public bool BlockRegistration { get; set; } = true;
    public bool BlockPublishing { get; set; } = true;
    public string Message { get; set; } = "المنصة في وضع الصيانة؛ القراءة متاحة والحفظ مؤقتًا متوقف.";
    public Guid UpdatedBy { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class StudioSettings
{
    public string PlatformName { get; set; } = "RayatSecure";
    public string Tagline { get; set; } = "تعلّم الأمن السيبراني بالممارسة";
    public string Accent { get; set; } = "#147d75";
    public string Footer { get; set; } = "RayatSecure • تعلّم. طبّق. تقدّم.";
    public bool NotificationsEnabled { get; set; } = true;
    public Dictionary<string, bool> NotificationTypes { get; set; } = new()
    {
        ["Deadline"] = true, ["Grade"] = true, ["Achievement"] = true,
        ["Library"] = true, ["Lab"] = true, ["Security"] = true
    };
    public string Roadmap { get; set; } = "";
}

public sealed record StudioVersion(int Revision, DateTime SavedAtUtc, Guid ActorId, string Definition);
public sealed record StudioVersionInfo(int Revision, DateTime SavedAtUtc, Guid ActorId, int Bytes);
