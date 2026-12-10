using System.Diagnostics;

namespace CyberLabs.Api.Auditing;

/// <summary>
/// Request-level safety net. It sits outside the error-handling middleware so it always sees
/// the real final status code (including 401/403/409/416/429/500 written by inner layers).
/// Successful high-frequency polls are skipped; their semantic events are emitted at the
/// domain layer instead, so the trail stays useful rather than noisy.
/// </summary>
public static class AuditMiddlewareExtensions
{
    public static WebApplication UseCyberLabsAudit(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            var clock = Stopwatch.StartNew();
            try { await next(); }
            finally
            {
                clock.Stop();
                try { Capture(context, clock.ElapsedMilliseconds); }
                catch { /* Auditing must never alter an HTTP response. */ }
            }
        });
        return app;
    }

    private static void Capture(HttpContext c, long elapsed)
    {
        var path = c.Request.Path.Value ?? "";
        var method = c.Request.Method;
        var status = c.Response.StatusCode;
        var descriptor = AuditCatalog.Classify(method, path, status);
        if (!descriptor.ShouldAudit) return;

        var code = c.Items.TryGetValue("auditCode", out var stored) ? stored as string : null;
        var classified = AuditCatalog.RouteForReport(method, path);
        var retryAfter = c.Response.Headers.RetryAfter.ToString();
        var range = c.Request.Headers.Range.ToString();

        var data = new
        {
            route = AuditSanitizer.Clip(path),
            errorCode = AuditSanitizer.Scalar("errorCode", code),
            originalAction = classified.Action,
            originalCategory = classified.Category,
            diagram = classified.Diagram,
            failed = status >= 400,
            retryAfter = AuditSanitizer.Scalar("retryAfter", string.IsNullOrEmpty(retryAfter) ? null : retryAfter),
            rangeFingerprint = string.IsNullOrEmpty(range) ? null : AuditSanitizer.Fingerprint(range),
            userAgent = AuditSanitizer.Scalar("userAgent", c.Request.Headers.UserAgent.ToString()),
            refererPresent = c.Request.Headers.Referer.Count > 0,
            contentLength = c.Response.ContentLength,
            query = AuditSanitizer.ReadData(AuditSanitizer.Serialize(
                c.Request.Query.ToDictionary(k => k.Key, v => v.ToString()))),
            responseKind = AuditSanitizer.Scalar("contentType", c.Response.ContentType)
        };

        AuditLog.Emit(descriptor.Action, data,
            target: AuditCatalog.TargetFrom(path),
            context: c,
            outcome: descriptor.Outcome,
            severity: descriptor.Severity,
            status: status,
            category: descriptor.Category,
            durationMs: elapsed);

        // A denied login/refresh is also a session-security event in its own right.
        if (status == 401 && (path.EndsWith("/login", StringComparison.OrdinalIgnoreCase)
                              || path.EndsWith("/refresh", StringComparison.OrdinalIgnoreCase)))
            AuditLog.Emit(AuditActions.AuthenticationDenied, new { code, path }, context: c,
                outcome: AuditOutcomes.Failure, severity: AuditSeverities.Warning, status: status,
                category: AuditCategories.Authentication);
    }
}
