using System.Text.Json;
using System.Text.Json.Serialization;

namespace CyberLabs.Api.Auditing;

/// <summary>
/// A single immutable audit fact. Everything stored here is deliberately safe to retain:
/// identifiers, hashes, addresses, status codes and timings only. No password, token,
/// cookie value, captcha answer, flag or answer key is ever copied into an event.
/// </summary>
public sealed class AuditEvent
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public DateTimeOffset At { get; init; } = DateTimeOffset.UtcNow;

    public string Category { get; init; } = AuditCategories.System;
    public string Action { get; init; } = "Unknown";
    public string Outcome { get; init; } = AuditOutcomes.Info;
    public string Severity { get; init; } = AuditSeverities.Info;

    public Guid? ActorId { get; init; }
    public string? ActorRole { get; init; }
    public string Target { get; init; } = "";
    public string Ip { get; init; } = "unknown";
    public string? BrowserHash { get; init; }
    public string? TraceId { get; init; }
    public string? Method { get; init; }
    public string Path { get; init; } = "";
    public int? Status { get; init; }
    public long? DurationMs { get; init; }

    /// <summary>Sanitized, size-bounded JSON produced by <see cref="AuditSanitizer"/>.</summary>
    public string Data { get; init; } = "{}";

    /// <summary>SHA-256 of the previous line; the chain makes deletion or editing detectable.</summary>
    public string PrevHash { get; set; } = AuditChain.Genesis;
    public string Hash { get; set; } = "";

    /// <summary>Diagram reference from the architecture atlas (D03 … D15), for audit reviewers.</summary>
    [JsonIgnore]
    public string Diagram { get; init; } = "";

    /// <summary>Deterministic payload covered by the hash chain.</summary>
    public string Canonical() => JsonSerializer.Serialize(new
    {
        id = Id,
        at = At.ToString("O"),
        category = Category,
        action = Action,
        outcome = Outcome,
        severity = Severity,
        actorId = ActorId?.ToString(),
        actorRole = ActorRole,
        target = Target,
        ip = Ip,
        browserHash = BrowserHash,
        traceId = TraceId,
        method = Method,
        path = Path,
        status = Status,
        durationMs = DurationMs,
        data = Data
    }, AuditChain.Json);
}

public static class AuditCategories
{
    public const string Authentication = "Authentication";
    public const string Assessment = "Assessment";
    public const string Authoring = "Authoring";
    public const string Coursework = "Coursework";
    public const string Resources = "Resources";
    public const string Backup = "Backup";
    public const string AccessControl = "AccessControl";
    public const string Operations = "Operations";
    public const string System = "System";

    public static readonly string[] All =
    [
        Authentication, Assessment, Authoring, Coursework, Resources, Backup,
        AccessControl, Operations, System
    ];
}

public static class AuditOutcomes
{
    public const string Success = "Success";
    public const string Failure = "Failure";
    public const string Denied = "Denied";
    public const string Rejected = "Rejected";
    public const string Error = "Error";
    public const string Info = "Info";
}

public static class AuditSeverities
{
    public const string Info = "Info";
    public const string Warning = "Warning";
    public const string Critical = "Critical";
}

/// <summary>Structured envelope stored in the existing append-only "Audits" table (no schema change).</summary>
public sealed class AuditEnvelope
{
    public const int Version = 2;
    public const string Marker = "\"v\":2";

    public int v { get; set; } = Version;
    public string cat { get; set; } = "";
    public string outcome { get; set; } = "";
    public string severity { get; set; } = "";
    public string? actorRole { get; set; }
    public string? ip { get; set; }
    public string? browserHash { get; set; }
    public string? traceId { get; set; }
    public string? method { get; set; }
    public string? path { get; set; }
    public int? status { get; set; }
    public long? durationMs { get; set; }
    public string? hash { get; set; }
    public string? diagram { get; set; }
    public string data { get; set; } = "{}";
}

public sealed record AuditDescriptor(
    bool ShouldAudit,
    string Category,
    string Action,
    string Severity,
    string Outcome,
    string Diagram,
    bool AlwaysAudit = false);

public sealed record AuditChainReport(
    int Files,
    int Events,
    bool Valid,
    string? BrokenAt,
    string? HeadFile,
    bool HeadMatches,
    string LastHash);
