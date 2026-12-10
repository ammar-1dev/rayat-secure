using System.Security.Claims;
using System.Text.Json.Nodes;
using System.Threading.Channels;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CyberLabs.Api.Auditing;

public interface IAuditRecorder
{
    bool Record(AuditEvent e);
    bool TryRead(out AuditEvent e);
    IAsyncEnumerable<AuditEvent> ReadAll(CancellationToken token);
    long Dropped { get; }
    long Written { get; }
    int Depth { get; }
    void MarkWritten(long count);
}

/// <summary>Non-blocking, bounded queue. Auditing must never delay or fail a user request.</summary>
public sealed class AuditRecorder : IAuditRecorder
{
    private readonly Channel<AuditEvent> channel;
    private readonly AuditOptions options;
    private long dropped;
    private long written;

    public AuditRecorder(AuditOptions options)
    {
        this.options = options;
        channel = Channel.CreateBounded<AuditEvent>(new BoundedChannelOptions(options.QueueCapacity)
        {
            FullMode = BoundedChannelFullMode.DropWrite,
            SingleReader = true,
            SingleWriter = false
        });
    }

    public long Dropped => Interlocked.Read(ref dropped);
    public long Written => Interlocked.Read(ref written);
    public int Depth => channel.Reader.CanCount ? channel.Reader.Count : 0;
    public void MarkWritten(long count) => Interlocked.Add(ref written, count);

    public bool Record(AuditEvent e)
    {
        if (e is null || !options.Enabled) return false;
        try
        {
            if (channel.Writer.TryWrite(e)) return true;
            Interlocked.Increment(ref dropped);
            return false;
        }
        catch { Interlocked.Increment(ref dropped); return false; }
    }

    public bool TryRead(out AuditEvent e) => channel.Reader.TryRead(out e!);
    public IAsyncEnumerable<AuditEvent> ReadAll(CancellationToken token) => channel.Reader.ReadAllAsync(token);
}

/// <summary>
/// Drains the queue into two independent sinks: the isolated hash-chained file trail and the
/// existing append-only "Audits" table (structured JSON in Detail, no schema change).
/// A database outage never loses the file record; a file failure never blocks the request.
/// </summary>
public sealed class AuditWriter(
    IAuditRecorder recorder,
    AuditFileStore files,
    IServiceScopeFactory scopes,
    ILogger<AuditWriter> log,
    AuditOptions options) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var batch = new List<AuditEvent>(options.BatchSize);
        try
        {
            await foreach (var e in recorder.ReadAll(stoppingToken))
            {
                batch.Add(e);
                while (batch.Count < options.BatchSize && recorder.TryRead(out var more)) batch.Add(more);
                if (batch.Count < options.BatchSize)
                {
                    try { await Task.Delay(options.BatchWaitMs, stoppingToken); } catch (OperationCanceledException) { }
                    while (batch.Count < options.BatchSize && recorder.TryRead(out var more)) batch.Add(more);
                }
                await PersistAsync(batch, stoppingToken);
                batch.Clear();
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { log.LogError(ex, "Audit writer stopped unexpectedly."); }
        if (batch.Count > 0)
        {
            try { await PersistAsync(batch, CancellationToken.None); } catch { }
        }
    }

    private async Task PersistAsync(List<AuditEvent> batch, CancellationToken ct)
    {
        if (batch.Count == 0) return;
        // Shutdown must not cancel a half-written audit batch: use a short independent grace
        // window so the hash chain and the append-only DB row stay consistent.
        using var grace = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var token = grace.Token;
        if (options.WriteToFile)
        {
            try { await files.AppendAsync(batch, token); }
            catch (OperationCanceledException) { }
            catch (Exception ex) { log.LogWarning(ex, "Audit file sink failed for {Count} events.", batch.Count); }
        }
        else
        {
            // Still seal the chain so database rows keep stable hashes.
            var previous = AuditChain.Genesis;
            foreach (var e in batch) { AuditChain.Seal(e, previous); previous = e.Hash; }
        }
        if (options.WriteToDatabase)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                foreach (var e in batch) db.Log(e.ActorId, e.Action, e.Target, Envelope(e));
                await db.SaveChangesAsync(token);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { log.LogWarning(ex, "Audit database sink failed for {Count} events; file trail remains authoritative.", batch.Count); }
        }
        recorder.MarkWritten(batch.Count);
    }

    public static string Envelope(AuditEvent e)
    {
        JsonNode? data;
        try { data = JsonNode.Parse(string.IsNullOrWhiteSpace(e.Data) ? "{}" : e.Data) ?? new JsonObject(); }
        catch { data = new JsonObject(); }
        var o = new JsonObject
        {
            ["v"] = AuditEnvelope.Version,
            ["cat"] = e.Category,
            ["outcome"] = e.Outcome,
            ["severity"] = e.Severity,
            ["actorRole"] = e.ActorRole,
            ["ip"] = e.Ip,
            ["browserHash"] = e.BrowserHash,
            ["traceId"] = e.TraceId,
            ["method"] = e.Method,
            ["path"] = e.Path,
            ["status"] = e.Status,
            ["durationMs"] = e.DurationMs,
            ["hash"] = e.Hash,
            ["diagram"] = e.Diagram,
            ["data"] = data
        };
        return o.ToJsonString();
    }
}

/// <summary>
/// One-line instrumentation helper. Works from endpoints (HttpContext available) and from
/// background workers (ambient recorder registered at startup). Never throws.
/// </summary>
public static class AuditLog
{
    private static IAuditRecorder? ambient;
    private static ILogger? ambientLog;

    public static void Configure(IServiceProvider services)
    {
        ambient = services.GetService<IAuditRecorder>();
        ambientLog = services.GetService<ILoggerFactory>()?.CreateLogger("CyberLabs.Audit");
    }

    public static IAuditRecorder? Recorder => ambient;

    public static bool Emit(
        string action,
        object? data = null,
        string? target = null,
        HttpContext? context = null,
        Guid? actorId = null,
        string? actorRole = null,
        string? outcome = null,
        string? severity = null,
        int? status = null,
        string? category = null,
        long? durationMs = null)
    {
        try
        {
            var recorder = context is null ? ambient : context.RequestServices.GetService<IAuditRecorder>() ?? ambient;
            if (recorder is null) return false;
            var c = context;
            var path = c?.Request.Path.Value ?? "";
            var method = c?.Request.Method;
            Guid? actor = actorId;
            string? role = actorRole;
            string? browserHash = null;
            if (c is not null)
            {
                if (actor is null && Guid.TryParse(c.User?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) actor = id;
                role ??= c.User?.FindFirstValue(ClaimTypes.Role);
                try { browserHash = BrowserSecurity.Hash(c); } catch { }
            }
            var entry = AuditCatalog.Find(action);
            var e = new AuditEvent
            {
                Category = category ?? entry?.Category ?? AuditCategories.System,
                Action = action,
                Outcome = outcome ?? AuditOutcomes.Info,
                Severity = severity ?? AuditSeverities.Info,
                Diagram = entry?.Diagram ?? "",
                ActorId = actor,
                ActorRole = AuditSanitizer.Scalar("actorRole", role),
                Target = AuditSanitizer.Clip(target ?? AuditCatalog.TargetFrom(path)),
                Ip = AuditSanitizer.Ip(c?.Connection.RemoteIpAddress?.ToString()),
                BrowserHash = browserHash,
                TraceId = c?.TraceIdentifier,
                Method = method,
                Path = AuditSanitizer.Clip(path),
                Status = status ?? c?.Response.StatusCode,
                DurationMs = durationMs,
                Data = AuditSanitizer.Serialize(data)
            };
            return recorder.Record(e);
        }
        catch (Exception ex)
        {
            try { ambientLog?.LogWarning(ex, "Audit emit failed for {Action}.", action); } catch { }
            return false;
        }
    }
}

public static class AuditServiceCollectionExtensions
{
    public static IServiceCollection AddCyberLabsAuditing(this IServiceCollection services, IConfiguration cfg, IWebHostEnvironment env)
    {
        var options = AuditOptions.Resolve(cfg, env);
        services.AddSingleton(options);
        services.AddSingleton<AuditRecorder>();
        services.AddSingleton<IAuditRecorder>(sp => sp.GetRequiredService<AuditRecorder>());
        services.AddSingleton<AuditFileStore>();
        services.AddSingleton<AuditWriter>();
        services.AddHostedService(sp => sp.GetRequiredService<AuditWriter>());
        services.AddHostedService<AuditPressureMonitor>();
        return services;
    }
}
