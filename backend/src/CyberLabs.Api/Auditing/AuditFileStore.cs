using System.Globalization;
using System.Text;
using System.Text.Json;

namespace CyberLabs.Api.Auditing;

/// <summary>
/// Append-only NDJSON audit trail outside wwwroot. Every line carries the hash of the
/// previous line, so editing, deleting or truncating events is detectable by /api/manage/audit/verify.
/// A small head file records the last hash to detect truncation of the tail.
/// </summary>
public sealed class AuditFileStore
{
    private readonly AuditOptions options;
    private readonly ILogger<AuditFileStore> log;
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly string headPath;

    public string Directory => options.ResolvedDirectory;

    public AuditFileStore(AuditOptions options, ILogger<AuditFileStore> log)
    {
        this.options = options;
        this.log = log;
        headPath = Path.Combine(Directory, "head.json");
        Ensure();
    }

    public void Ensure()
    {
        System.IO.Directory.CreateDirectory(Directory);
        if (!OperatingSystem.IsWindows())
        {
            try { File.SetUnixFileMode(Directory,
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute); }
            catch (Exception e) { log.LogWarning(e, "Could not tighten audit directory permissions."); }
        }
        // A marker that makes an accidentally exposed directory obvious during review.
        var notice = Path.Combine(Directory, "README-DO-NOT-PUBLISH.txt");
        if (!File.Exists(notice))
            File.WriteAllText(notice,
                "CyberLabs audit trail — private, append-only, outside wwwroot.\r\n" +
                "Do not copy into a public folder. Verify with /api/manage/audit/verify.\r\n",
                new UTF8Encoding(false));
    }

    private IEnumerable<string> Files() => System.IO.Directory.Exists(Directory)
        ? System.IO.Directory.GetFiles(Directory, "audit-*.ndjson").OrderBy(SortKey, StringComparer.Ordinal)
        : [];

    // Zero-padded rotation index keeps chronological order identical to lexical order,
    // including files written by an older build (audit-YYYYMMDD.ndjson).
    private static string SortKey(string path)
    {
        var parts = Path.GetFileNameWithoutExtension(path).Split('-');
        var date = parts.Length > 1 ? parts[1] : "00000000";
        var index = parts.Length > 2 && int.TryParse(parts[2], out var n) ? n + 1 : 0;
        return $"{date}-{index:000000}";
    }

    private string TodayFile()
    {
        var stamp = DateTime.UtcNow.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        var index = 0;
        var candidate = Path.Combine(Directory, $"audit-{stamp}-{index:000}.ndjson");
        while (File.Exists(candidate) && new FileInfo(candidate).Length >= options.MaxFileBytes)
        {
            index++;
            candidate = Path.Combine(Directory, $"audit-{stamp}-{index:000}.ndjson");
        }
        return candidate;
    }

    private static string? LastLine(string path)
    {
        string? last = null;
        foreach (var line in File.ReadLines(path)) if (!string.IsNullOrWhiteSpace(line)) last = line;
        return last;
    }

    private string LastHash()
    {
        var files = Files().ToList();
        if (files.Count == 0) return AuditChain.Genesis;
        var line = LastLine(files[^1]);
        if (line is null) return AuditChain.Genesis;
        try
        {
            using var doc = JsonDocument.Parse(line);
            return doc.RootElement.GetProperty("hash").GetString() ?? AuditChain.Genesis;
        }
        catch { return AuditChain.Genesis; }
    }

    private sealed class Head
    {
        public string last { get; set; } = AuditChain.Genesis;
        public long events { get; set; }
        public string updatedAt { get; set; } = "";
    }

    private Head ReadHead()
    {
        try
        {
            if (!File.Exists(headPath)) return new Head { last = LastHash(), events = CountLines() };
            return JsonSerializer.Deserialize<Head>(File.ReadAllText(headPath)) ?? new Head();
        }
        catch { return new Head { last = LastHash(), events = CountLines() }; }
    }

    private long CountLines()
    {
        long n = 0;
        foreach (var f in Files()) n += File.ReadLines(f).Count(l => !string.IsNullOrWhiteSpace(l));
        return n;
    }

    private void WriteHead(string hash, long events)
    {
        var tmp = headPath + ".tmp";
        var text = JsonSerializer.Serialize(new Head
        {
            last = hash,
            events = events,
            updatedAt = DateTimeOffset.UtcNow.ToString("O")
        });
        File.WriteAllText(tmp, text, new UTF8Encoding(false));
        File.Move(tmp, headPath, true);
    }

    /// <summary>Seal and append a batch. Returns the number of lines written.</summary>
    public async Task<int> AppendAsync(IReadOnlyList<AuditEvent> events, CancellationToken ct = default)
    {
        if (events.Count == 0) return 0;
        await gate.WaitAsync(ct);
        try
        {
            var previous = LastHash();
            var lines = new List<string>(events.Count);
            foreach (var e in events)
            {
                AuditChain.Seal(e, previous);
                lines.Add(AuditChain.Line(e));
                previous = e.Hash;
            }
            var file = TodayFile();
            await using (var stream = new FileStream(file, FileMode.Append, FileAccess.Write, FileShare.Read, 65536, true))
            await using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
            {
                foreach (var line in lines) await writer.WriteLineAsync(line);
                await writer.FlushAsync();
                await stream.FlushAsync(ct);
            }
            if (!OperatingSystem.IsWindows())
            {
                try { File.SetUnixFileMode(file, UnixFileMode.UserRead | UnixFileMode.UserWrite); } catch { }
            }
            var head = ReadHead();
            WriteHead(previous, Math.Max(0, head.events) + lines.Count);
            return lines.Count;
        }
        finally { gate.Release(); }
    }

    public async Task<IReadOnlyList<string>> ReadLinesAsync(int max = 10000, CancellationToken ct = default)
    {
        await gate.WaitAsync(ct);
        try
        {
            var result = new List<string>();
            foreach (var file in Files().Reverse())
            {
                foreach (var line in File.ReadLines(file).Reverse())
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    result.Add(line);
                    if (result.Count >= max) return result;
                }
            }
            return result;
        }
        finally { gate.Release(); }
    }

    /// <summary>Recompute the whole chain from disk. Detects edited lines, removed lines and tail truncation.</summary>
    public async Task<AuditChainReport> VerifyAsync(CancellationToken ct = default)
    {
        await gate.WaitAsync(ct);
        try
        {
            var files = Files().ToList();
            var previous = AuditChain.Genesis;
            var count = 0;
            string? broken = null;
            foreach (var file in files)
            {
                var lineNo = 0;
                foreach (var line in File.ReadLines(file))
                {
                    lineNo++;
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    count++;
                    if (!AuditChain.VerifyLine(line, previous, out var hash, out _))
                    {
                        broken ??= $"{Path.GetFileName(file)}:{lineNo}";
                        // keep scanning to report the total number of events
                        try
                        {
                            using var doc = JsonDocument.Parse(line);
                            previous = doc.RootElement.GetProperty("hash").GetString() ?? previous;
                        }
                        catch { }
                        continue;
                    }
                    previous = hash;
                }
            }
            var head = ReadHead();
            var headMatches = count == 0
                ? head.last == AuditChain.Genesis
                : string.Equals(head.last, previous, StringComparison.OrdinalIgnoreCase);
            return new AuditChainReport(files.Count, count, broken is null && headMatches,
                broken, files.Count == 0 ? null : Path.GetFileName(files[^1]), headMatches, previous);
        }
        finally { gate.Release(); }
    }

    public async Task<int> PurgeAsync(CancellationToken ct = default)
    {
        await gate.WaitAsync(ct);
        try
        {
            var cutoff = DateTime.UtcNow.AddDays(-options.RetentionDays);
            var removed = 0;
            foreach (var file in Files())
            {
                var name = Path.GetFileNameWithoutExtension(file);
                var stamp = name.Split('-').ElementAtOrDefault(1);
                if (stamp is null || !DateTime.TryParseExact(stamp[..Math.Min(8, stamp.Length)], "yyyyMMdd",
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)) continue;
                if (date >= cutoff) continue;
                try { File.Delete(file); removed++; }
                catch (Exception e) { log.LogWarning(e, "Could not purge old audit file."); }
            }
            return removed;
        }
        finally { gate.Release(); }
    }
}
