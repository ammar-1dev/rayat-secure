using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace CyberLabs.Api.Auditing;

/// <summary>
/// Defence-in-depth redaction. Endpoints never hand request bodies to the audit pipeline,
/// but any free-form metadata that is attached to a semantic event still goes through here.
/// Sensitive values are replaced by a short, non-reversible SHA-256 fingerprint so that
/// two occurrences can be correlated without storing the secret itself.
/// </summary>
public static class AuditSanitizer
{
    public const int MaxStringLength = 512;
    public const int MaxJsonLength = 8192;
    public const int MaxDepth = 12;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // Exact names or unambiguous fragments: deliberately conservative.
    private static readonly string[] SecretKeys =
    [
        "password", "passwd", "passphrase", "confirm", "currentpassword", "newpassword",
        "token", "accesstoken", "refreshtoken", "jwt", "bearer", "authorization", "cookie",
        "secret", "privatekey", "apikey", "connectionstring", "credential", "otp", "pin",
        "captcha", "answer", "flag", "flaghash", "correct", "verificationsecret",
        "passwordhash", "authheader", "sessioncookie", "rawtoken", "page_token"
    ];

    private static readonly string[] ExactSecretKeys =
    [
        "key", "code", "proof", "signature", "hmac", "nonce", "salt", "seed"
    ];

    // Hash-like fields are exactly what an audit trail must retain. Do not mistake a
    // SHA-256 / fingerprint for a bearer token because both are long hex strings.
    private static readonly string[] HashKeyFragments =
    [
        "sha", "hash", "fingerprint", "digest", "checksum", "etag"
    ];

    private static bool IsHashKey(string? key) =>
        !string.IsNullOrEmpty(key) && HashKeyFragments.Any(f => key.ToLowerInvariant().Contains(f, StringComparison.Ordinal));

    private static readonly Regex TokenLike = new(
        @"^(?:eyJ[A-Za-z0-9_\-]{10,}\.[A-Za-z0-9_\-]{10,}\.[A-Za-z0-9_\-]{10,}|[A-Fa-f0-9]{64,}|[A-Za-z0-9+/]{80,}={0,2})$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static string Fingerprint(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes)[..16];
    }

    public static string Sha256Hex(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    public static string Clip(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        return value.Length <= MaxStringLength ? value : value[..MaxStringLength] + "…";
    }

    public static string Ip(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "unknown";
        var v = value.Trim();
        if (v.StartsWith("::ffff:", StringComparison.OrdinalIgnoreCase)) v = v[7..];
        if (v.Length > 64) v = v[..64];
        return v;
    }

    private static bool IsSecretKey(string? key)
    {
        if (string.IsNullOrEmpty(key)) return false;
        var k = key.ToLowerInvariant();
        if (ExactSecretKeys.Contains(k)) return true;
        return SecretKeys.Any(s => k.Contains(s, StringComparison.Ordinal));
    }

    /// <summary>Serialize arbitrary metadata into safe, bounded, JSON-valid text.</summary>
    public static string Serialize(object? data)
    {
        if (data is null) return "{}";
        JsonNode? node;
        try { node = data as JsonNode ?? JsonSerializer.SerializeToNode(data, Json); }
        catch { return "{\"redacted\":\"unserializable\"}"; }
        if (node is null) return "{}";
        JsonNode? safe;
        try { safe = Clean(node, null, 0); } catch { return "{\"redacted\":\"cleaning-failed\"}"; }
        string text;
        try { text = (safe ?? new JsonObject()).ToJsonString(Json); } catch { return "{\"redacted\":\"unserializable\"}"; }
        if (text.Length <= MaxJsonLength) return text;
        return "{\"redacted\":\"oversize\",\"bytes\":" + text.Length + ",\"fp\":\"" + Fingerprint(text) + "\"}";
    }

    /// <summary>Returns a detached, fully redacted copy; the input node is never mutated.</summary>
    private static JsonNode? Clean(JsonNode? node, string? key, int depth)
    {
        if (node is null) return null;
        if (depth > MaxDepth) return JsonValue.Create("[TRUNCATED]");
        if (IsSecretKey(key))
            return JsonValue.Create("[REDACTED:" + Fingerprint(node.ToJsonString(Json)) + "]");

        if (node is JsonObject obj)
        {
            var result = new JsonObject();
            foreach (var property in obj) result[property.Key] = Clean(property.Value, property.Key, depth + 1);
            return result;
        }
        if (node is JsonArray array)
        {
            var result = new JsonArray();
            foreach (var item in array) result.Add(Clean(item, key, depth + 1));
            return result;
        }
        if (node is JsonValue value && value.TryGetValue<string>(out var s))
        {
            if (TokenLike.IsMatch(s) && !IsHashKey(key)) return JsonValue.Create("[REDACTED:" + Fingerprint(s) + "]");
            if (s.Length > MaxStringLength) return JsonValue.Create(s[..MaxStringLength] + "…");
        }
        return node.DeepClone();
    }

    /// <summary>Safe scalar used by the middleware for header/claim-like values.</summary>
    public static string Scalar(string? key, string? value)
    {
        var s = Clip(value);
        if (s.Length == 0) return "";
        if (IsSecretKey(key) || TokenLike.IsMatch(s)) return "[REDACTED:" + Fingerprint(s) + "]";
        return s;
    }

    /// <summary>Parse an already-sanitized data string for display; never throws.</summary>
    public static string ReadData(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "{}";
        try { using var doc = JsonDocument.Parse(raw); return doc.RootElement.GetRawText(); }
        catch { return "{}"; }
    }
}

/// <summary>Tamper-evident SHA-256 hash chain over NDJSON audit lines.</summary>
public static class AuditChain
{
    public const string Genesis = "0000000000000000000000000000000000000000000000000000000000000000";
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string Compute(string previous, string canonical) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(previous + "\n" + canonical)));

    public static void Seal(AuditEvent e, string previous)
    {
        e.PrevHash = string.IsNullOrEmpty(previous) ? Genesis : previous;
        e.Hash = Compute(e.PrevHash, e.Canonical());
    }

    /// <summary>NDJSON line: canonical payload + link hashes. Verification never needs the CLR types.</summary>
    public static string Line(AuditEvent e) => JsonSerializer.Serialize(new
    {
        c = e.Canonical(),
        prev = e.PrevHash,
        hash = e.Hash
    }, Json);

    public static bool VerifyLine(string line, string expectedPrevious, out string hash, out string previous)
    {
        hash = ""; previous = "";
        try
        {
            using var doc = JsonDocument.Parse(line);
            var root = doc.RootElement;
            var canonical = root.GetProperty("c").GetString() ?? "";
            previous = root.GetProperty("prev").GetString() ?? "";
            hash = root.GetProperty("hash").GetString() ?? "";
            if (!string.Equals(previous, expectedPrevious, StringComparison.Ordinal)) return false;
            return string.Equals(hash, Compute(previous, canonical), StringComparison.OrdinalIgnoreCase);
        }
        catch { return false; }
    }
}
