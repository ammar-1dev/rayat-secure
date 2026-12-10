using System.Text.RegularExpressions;

namespace CyberLabs.Api.Auditing;

/// <summary>
/// The audit event catalogue. Every action that can be emitted by the platform is declared
/// once here together with its module and the architecture-atlas diagram it belongs to.
/// The catalogue powers both request classification and the owner-facing coverage report.
/// </summary>
public static class AuditActions
{
    // D03 / D14 — Authentication and session security
    public const string LoginAttempt = "LoginAttempt";
    public const string RegistrationAttempt = "RegistrationAttempt";
    public const string SessionIssued = "SessionIssued";
    public const string SessionRefreshed = "SessionRefreshed";
    public const string SessionRevoked = "SessionRevoked";
    public const string PasswordChanged = "PasswordChanged";
    public const string PasswordReset = "PasswordReset";
    public const string AccountProvisioned = "AccountProvisioned";
    public const string UserUpdated = "UserUpdated";
    public const string IdentityReviewed = "IdentityReviewed";
    public const string PolicyAccepted = "PolicyAccepted";
    public const string PolicyPublished = "PolicyPublished";
    public const string CaptchaChallengeIssued = "CaptchaChallengeIssued";
    public const string CaptchaConsumed = "CaptchaConsumed";
    public const string CaptchaRejected = "CaptchaRejected";
    public const string AuthBudgetExceeded = "AuthBudgetExceeded";
    public const string AccountLocked = "AccountLocked";
    public const string PageLeaseClaimed = "PageLeaseClaimed";
    public const string PageLeaseReleased = "PageLeaseReleased";
    public const string PageLeaseDenied = "PageLeaseDenied";
    public const string SecuritySettingsChanged = "SecuritySettingsChanged";
    public const string CaptchaBankChanged = "CaptchaBankChanged";

    // D05 / D06 / D14 — Assessment and monitoring
    public const string AssessmentAttemptStarted = "AssessmentAttemptStarted";
    public const string AssessmentAnswersSaved = "AssessmentAnswersSaved";
    public const string AssessmentSubmitted = "AssessmentSubmitted";
    public const string AssessmentGraded = "AssessmentGraded";
    public const string AssessmentWarningRaised = "AssessmentWarningRaised";
    public const string AssessmentWarningDecision = "AssessmentWarningDecision";
    public const string AssessmentObservation = "AssessmentObservation";
    public const string AssessmentClipboardBlocked = "AssessmentClipboardBlocked";
    public const string AssessmentExpired = "AssessmentExpired";
    public const string AssessmentSubmitDenied = "AssessmentSubmitDenied";
    public const string BrowserApprovalRequested = "BrowserApprovalRequested";
    public const string BrowserApprovalDecided = "BrowserApprovalDecided";
    public const string AssessmentBrowserRebound = "AssessmentBrowserRebound";
    public const string AssessmentReservationReleased = "AssessmentReservationReleased";
    public const string AssessmentMonitorViewed = "AssessmentMonitorViewed";
    public const string LearningProgress = "LearningProgress";
    public const string StudentGroupViewed = "StudentGroupViewed";
    public const string StudentGroupCreated = "StudentGroupCreated";
    public const string StudentGroupUpdated = "StudentGroupUpdated";
    public const string StudentGroupDeleted = "StudentGroupDeleted";
    public const string StudentGuideViewed = "StudentGuideViewed";
    public const string StudentGuideCompleted = "StudentGuideCompleted";
    public const string GroupCreationPermissionChanged = "GroupCreationPermissionChanged";
    public const string TargetAudiencePreviewed = "TargetAudiencePreviewed";
    public const string NotificationCategoryChanged = "NotificationCategoryChanged";
    public const string ManualNotificationViewed = "ManualNotificationViewed";
    public const string ManualNotificationSent = "ManualNotificationSent";
    public const string ManualNotificationReplied = "ManualNotificationReplied";

    // D04 / D07 / D12 / D13 — Authoring, library, transfer
    public const string LabCreated = "LabCreated";
    public const string LabSaved = "LabSaved";
    public const string LabValidated = "LabValidated";
    public const string LabPublished = "LabPublished";
    public const string LabUnpublished = "LabUnpublished";
    public const string LabArchived = "LabArchived";
    public const string LabPreviewed = "LabPreviewed";
    public const string LibraryChunkUploaded = "LibraryChunkUploaded";
    public const string LibraryUploadCompleted = "LibraryUploadCompleted";
    public const string LibraryRevisionReviewed = "LibraryRevisionReviewed";
    public const string LibraryItemUnpublished = "LibraryItemUnpublished";
    public const string LabExportRequested = "LabExportRequested";
    public const string LabImportRequested = "LabImportRequested";
    public const string LabExported = "LabExported";
    public const string LabImportedDraft = "LabImportedDraft";
    public const string LabPackageChunkUploaded = "LabPackageChunkUploaded";
    public const string LabPackageDownloaded = "LabPackageDownloaded";
    public const string LabTransferFailed = "LabTransferFailed";
    public const string LabIdentifiersRemapped = "LabIdentifiersRemapped";
    public const string LabKeyFingerprintChecked = "LabKeyFingerprintChecked";
    public const string AssetUploaded = "AssetUploaded";
    public const string AssetDeleted = "AssetDeleted";
    public const string BackgroundChanged = "BackgroundChanged";

    // D08 / D15 — Coursework
    public const string CourseworkSettingsChanged = "CourseworkSettingsChanged";
    public const string CourseworkJoined = "CourseworkJoined";
    public const string CourseworkChunkUploaded = "CourseworkChunkUploaded";
    public const string CourseworkSubmitted = "CourseworkSubmitted";
    public const string CourseworkExportQueued = "CourseworkExportQueued";
    public const string CourseworkExportCompleted = "CourseworkExportCompleted";
    public const string CourseworkExportFailed = "CourseworkExportFailed";
    public const string CourseworkFileDownloaded = "CourseworkFileDownloaded";

    // D09 — Resource governance
    public const string ResourceLimitsChanged = "ResourceLimitsChanged";
    public const string TransferQueueRejected = "TransferQueueRejected";
    public const string RangeRejected = "RangeRejected";
    public const string HeavyOperationStarted = "HeavyOperationStarted";
    public const string HeavyOperationFinished = "HeavyOperationFinished";
    public const string ResourcePressureSample = "ResourcePressureSample";

    // D10 / D11 — Backup and recovery
    public const string BackupSettingsChanged = "BackupSettingsChanged";
    public const string BackupRequested = "BackupRequested";
    public const string BackupStatusViewed = "BackupStatusViewed";
    public const string BackupSnapshotTaken = "BackupSnapshotTaken";
    public const string BackupEncrypted = "BackupEncrypted";
    public const string BackupArchiveTested = "BackupArchiveTested";
    public const string BackupDownloaded = "BackupDownloaded";
    public const string RestoreRequested = "RestoreRequested";
    public const string RestoreValidated = "RestoreValidated";
    public const string RestoreCompleted = "RestoreCompleted";
    public const string RestoreFailed = "RestoreFailed";

    // Cross-cutting
    public const string AuthorizationDenied = "AuthorizationDenied";
    public const string AuthenticationDenied = "AuthenticationDenied";
    public const string RateLimitRejected = "RateLimitRejected";
    public const string RequestRejected = "RequestRejected";
    public const string ServerError = "ServerError";
    public const string ReportExported = "ReportExported";
    public const string ReportQueued = "ReportQueued";
    public const string ReportSnapshotReady = "ReportSnapshotReady";
    public const string ReportFailed = "ReportFailed";
    public const string ReportCancelled = "ReportCancelled";
    public const string ReportDownloaded = "ReportDownloaded";
    public const string ReportPreviewed = "ReportPreviewed";
    public const string ReportCatalogViewed = "ReportCatalogViewed";

    public const string AuditTrailViewed = "AuditTrailViewed";
    public const string AuditChainVerified = "AuditChainVerified";
    public const string AuditTrailExported = "AuditTrailExported";
    public const string AuditQueueOverflow = "AuditQueueOverflow";
    public const string AuditSelfTest = "AuditSelfTest";
    public const string ApiRequest = "ApiRequest";

    // 0.8 Content Studio — fully editable platform, images, analytics, skills
    public const string LabCoverChanged = "LabCoverChanged";
    public const string LabMetadataChanged = "LabMetadataChanged";
    public const string LabQualityChecked = "LabQualityChecked";
    public const string LabVersionSaved = "LabVersionSaved";
    public const string LabVersionRestored = "LabVersionRestored";
    public const string StudioSettingsChanged = "StudioSettingsChanged";
    public const string MaintenanceToggled = "MaintenanceToggled";
    public const string CertificateVerified = "CertificateVerified";
    public const string SkillMatrixViewed = "SkillMatrixViewed";
    public const string ErrorReviewViewed = "ErrorReviewViewed";
    public const string PathRecommended = "PathRecommended";
    public const string AnalyticsViewed = "AnalyticsViewed";
    public const string OpsViewed = "OpsViewed";
    public const string NotificationsViewed = "NotificationsViewed";
    public const string WorkspaceOpened = "WorkspaceOpened";
    public const string WorkspaceNotesSaved = "WorkspaceNotesSaved";
}

public sealed record CatalogEntry(string Action, string Category, string Diagram);

public static class AuditCatalog
{
    private static readonly CatalogEntry[] Entries =
    [
        // D03 / D14 — Authentication & sessions
        new(AuditActions.LoginAttempt, AuditCategories.Authentication, "D03,D14"),
        new(AuditActions.RegistrationAttempt, AuditCategories.Authentication, "D03"),
        new(AuditActions.SessionIssued, AuditCategories.Authentication, "D14"),
        new(AuditActions.SessionRefreshed, AuditCategories.Authentication, "D14"),
        new(AuditActions.SessionRevoked, AuditCategories.Authentication, "D14"),
        new(AuditActions.PasswordChanged, AuditCategories.Authentication, "D03"),
        new(AuditActions.PasswordReset, AuditCategories.Authentication, "D03"),
        new(AuditActions.AccountProvisioned, AuditCategories.Authentication, "D03"),
        new(AuditActions.UserUpdated, AuditCategories.Authentication, "D03"),
        new(AuditActions.IdentityReviewed, AuditCategories.Authentication, "D03"),
        new(AuditActions.PolicyAccepted, AuditCategories.Authentication, "D03"),
        new(AuditActions.PolicyPublished, AuditCategories.Authentication, "D03"),
        new(AuditActions.CaptchaChallengeIssued, AuditCategories.Authentication, "D14"),
        new(AuditActions.CaptchaConsumed, AuditCategories.Authentication, "D14"),
        new(AuditActions.CaptchaRejected, AuditCategories.Authentication, "D14"),
        new(AuditActions.AuthBudgetExceeded, AuditCategories.Authentication, "D14"),
        new(AuditActions.AccountLocked, AuditCategories.Authentication, "D14"),
        new(AuditActions.PageLeaseClaimed, AuditCategories.Authentication, "D14"),
        new(AuditActions.PageLeaseReleased, AuditCategories.Authentication, "D14"),
        new(AuditActions.PageLeaseDenied, AuditCategories.Authentication, "D14"),
        new(AuditActions.SecuritySettingsChanged, AuditCategories.Authentication, "D14"),
        new(AuditActions.CaptchaBankChanged, AuditCategories.Authentication, "D14"),

        // D05 / D06 / D14 — Assessment & monitoring
        new(AuditActions.AssessmentAttemptStarted, AuditCategories.Assessment, "D05,D14"),
        new(AuditActions.AssessmentAnswersSaved, AuditCategories.Assessment, "D05,D14"),
        new(AuditActions.AssessmentSubmitted, AuditCategories.Assessment, "D05,D14"),
        new(AuditActions.AssessmentGraded, AuditCategories.Assessment, "D05"),
        new(AuditActions.AssessmentWarningRaised, AuditCategories.Assessment, "D06,D14"),
        new(AuditActions.AssessmentWarningDecision, AuditCategories.Assessment, "D06,D14"),
        new(AuditActions.AssessmentObservation, AuditCategories.Assessment, "D06"),
        new(AuditActions.AssessmentClipboardBlocked, AuditCategories.Assessment, "D06"),
        new(AuditActions.AssessmentExpired, AuditCategories.Assessment, "D05"),
        new(AuditActions.AssessmentSubmitDenied, AuditCategories.Assessment, "D05"),
        new(AuditActions.BrowserApprovalRequested, AuditCategories.Assessment, "D14"),
        new(AuditActions.BrowserApprovalDecided, AuditCategories.Assessment, "D14"),
        new(AuditActions.AssessmentBrowserRebound, AuditCategories.Assessment, "D14"),
        new(AuditActions.AssessmentReservationReleased, AuditCategories.Assessment, "D14"),
        new(AuditActions.AssessmentMonitorViewed, AuditCategories.Assessment, "D14"),
        new(AuditActions.LearningProgress, AuditCategories.Assessment, "D05"),
        new(AuditActions.StudentGroupViewed, AuditCategories.Operations, "D05,D14"),
        new(AuditActions.StudentGroupCreated, AuditCategories.Operations, "D05,D14"),
        new(AuditActions.StudentGroupUpdated, AuditCategories.Operations, "D05,D14"),
        new(AuditActions.StudentGroupDeleted, AuditCategories.Operations, "D05,D14"),
        new(AuditActions.StudentGuideViewed, AuditCategories.Assessment, "D05"),
        new(AuditActions.StudentGuideCompleted, AuditCategories.Assessment, "D05"),
        new(AuditActions.GroupCreationPermissionChanged, AuditCategories.Operations, "D05,D14"),
        new(AuditActions.TargetAudiencePreviewed, AuditCategories.Operations, "D05,D14"),
        new(AuditActions.NotificationCategoryChanged, AuditCategories.Operations, "D10,D14"),
        new(AuditActions.ManualNotificationViewed, AuditCategories.Operations, "D10,D14"),
        new(AuditActions.ManualNotificationSent, AuditCategories.Operations, "D10,D14"),
        new(AuditActions.ManualNotificationReplied, AuditCategories.Operations, "D10,D14"),

        // D04 / D07 / D12 / D13 — Authoring & library
        new(AuditActions.LabCreated, AuditCategories.Authoring, "D04"),
        new(AuditActions.LabSaved, AuditCategories.Authoring, "D04"),
        new(AuditActions.LabValidated, AuditCategories.Authoring, "D04"),
        new(AuditActions.LabPublished, AuditCategories.Authoring, "D04"),
        new(AuditActions.LabUnpublished, AuditCategories.Authoring, "D04"),
        new(AuditActions.LabArchived, AuditCategories.Authoring, "D04"),
        new(AuditActions.LabPreviewed, AuditCategories.Authoring, "D04"),
        new(AuditActions.LibraryChunkUploaded, AuditCategories.Authoring, "D07"),
        new(AuditActions.LibraryUploadCompleted, AuditCategories.Authoring, "D07"),
        new(AuditActions.LibraryRevisionReviewed, AuditCategories.Authoring, "D07"),
        new(AuditActions.LibraryItemUnpublished, AuditCategories.Authoring, "D07"),
        new(AuditActions.LabExportRequested, AuditCategories.Authoring, "D12,D13"),
        new(AuditActions.LabImportRequested, AuditCategories.Authoring, "D12,D13"),
        new(AuditActions.LabExported, AuditCategories.Authoring, "D12"),
        new(AuditActions.LabImportedDraft, AuditCategories.Authoring, "D13"),
        new(AuditActions.LabPackageChunkUploaded, AuditCategories.Authoring, "D13"),
        new(AuditActions.LabPackageDownloaded, AuditCategories.Authoring, "D12"),
        new(AuditActions.LabTransferFailed, AuditCategories.Authoring, "D12,D13"),
        new(AuditActions.LabIdentifiersRemapped, AuditCategories.Authoring, "D13"),
        new(AuditActions.LabKeyFingerprintChecked, AuditCategories.Authoring, "D12,D13"),
        new(AuditActions.AssetUploaded, AuditCategories.Authoring, "D04"),
        new(AuditActions.AssetDeleted, AuditCategories.Authoring, "D04"),
        new(AuditActions.BackgroundChanged, AuditCategories.Authoring, "D04"),

        // D08 / D15 — Coursework
        new(AuditActions.CourseworkSettingsChanged, AuditCategories.Coursework, "D08"),
        new(AuditActions.CourseworkJoined, AuditCategories.Coursework, "D08,D15"),
        new(AuditActions.CourseworkChunkUploaded, AuditCategories.Coursework, "D15"),
        new(AuditActions.CourseworkSubmitted, AuditCategories.Coursework, "D08,D15"),
        new(AuditActions.CourseworkExportQueued, AuditCategories.Coursework, "D15"),
        new(AuditActions.CourseworkExportCompleted, AuditCategories.Coursework, "D15"),
        new(AuditActions.CourseworkExportFailed, AuditCategories.Coursework, "D15"),
        new(AuditActions.CourseworkFileDownloaded, AuditCategories.Coursework, "D15"),

        // D09 — Resources
        new(AuditActions.ResourceLimitsChanged, AuditCategories.Resources, "D09"),
        new(AuditActions.TransferQueueRejected, AuditCategories.Resources, "D09"),
        new(AuditActions.RangeRejected, AuditCategories.Resources, "D09"),
        new(AuditActions.HeavyOperationStarted, AuditCategories.Resources, "D09"),
        new(AuditActions.HeavyOperationFinished, AuditCategories.Resources, "D09"),
        new(AuditActions.ResourcePressureSample, AuditCategories.Resources, "D09"),

        // D10 / D11 — Backup & recovery
        new(AuditActions.BackupSettingsChanged, AuditCategories.Backup, "D10"),
        new(AuditActions.BackupRequested, AuditCategories.Backup, "D10"),
        new(AuditActions.BackupStatusViewed, AuditCategories.Backup, "D10"),
        new(AuditActions.BackupSnapshotTaken, AuditCategories.Backup, "D10"),
        new(AuditActions.BackupEncrypted, AuditCategories.Backup, "D10"),
        new(AuditActions.BackupArchiveTested, AuditCategories.Backup, "D11"),
        new(AuditActions.BackupDownloaded, AuditCategories.Backup, "D10"),
        new(AuditActions.RestoreRequested, AuditCategories.Backup, "D11"),
        new(AuditActions.RestoreValidated, AuditCategories.Backup, "D11"),
        new(AuditActions.RestoreCompleted, AuditCategories.Backup, "D11"),
        new(AuditActions.RestoreFailed, AuditCategories.Backup, "D11"),

        // Cross-cutting
        new(AuditActions.AuthorizationDenied, AuditCategories.AccessControl, "D14"),
        new(AuditActions.AuthenticationDenied, AuditCategories.AccessControl, "D03"),
        new(AuditActions.RateLimitRejected, AuditCategories.Resources, "D09"),
        new(AuditActions.RequestRejected, AuditCategories.AccessControl, "D14"),
        new(AuditActions.ServerError, AuditCategories.System, "D14"),
        new(AuditActions.ReportExported, AuditCategories.Operations, "D05"),
        new(AuditActions.ReportQueued, AuditCategories.Operations, "D05"),
        new(AuditActions.ReportSnapshotReady, AuditCategories.Operations, "D05"),
        new(AuditActions.ReportFailed, AuditCategories.Operations, "D05"),
        new(AuditActions.ReportCancelled, AuditCategories.Operations, "D05"),
        new(AuditActions.ReportDownloaded, AuditCategories.Operations, "D05"),
        new(AuditActions.ReportPreviewed, AuditCategories.Operations, "D05"),
        new(AuditActions.ReportCatalogViewed, AuditCategories.Operations, "D05"),

        new(AuditActions.AuditTrailViewed, AuditCategories.System, "D14"),
        new(AuditActions.AuditChainVerified, AuditCategories.System, "D14"),
        new(AuditActions.AuditTrailExported, AuditCategories.System, "D14"),
        new(AuditActions.AuditQueueOverflow, AuditCategories.System, "D14"),
        new(AuditActions.AuditSelfTest, AuditCategories.System, "D14"),
        new(AuditActions.ApiRequest, AuditCategories.Operations, "D14"),
        new(AuditActions.LabCoverChanged, AuditCategories.Authoring, "D04"),
        new(AuditActions.LabMetadataChanged, AuditCategories.Authoring, "D04"),
        new(AuditActions.LabQualityChecked, AuditCategories.Authoring, "D07"),
        new(AuditActions.LabVersionSaved, AuditCategories.Authoring, "D04"),
        new(AuditActions.LabVersionRestored, AuditCategories.Authoring, "D04"),
        new(AuditActions.StudioSettingsChanged, AuditCategories.Operations, "D10"),
        new(AuditActions.MaintenanceToggled, AuditCategories.Operations, "D10"),
        new(AuditActions.CertificateVerified, AuditCategories.Assessment, "D05"),
        new(AuditActions.SkillMatrixViewed, AuditCategories.Assessment, "D05"),
        new(AuditActions.ErrorReviewViewed, AuditCategories.Assessment, "D05"),
        new(AuditActions.PathRecommended, AuditCategories.Operations, "D03"),
        new(AuditActions.AnalyticsViewed, AuditCategories.Operations, "D06"),
        new(AuditActions.OpsViewed, AuditCategories.Operations, "D10"),
        new(AuditActions.NotificationsViewed, AuditCategories.Operations, "D10"),
        new(AuditActions.WorkspaceOpened, AuditCategories.Assessment, "D05"),
        new(AuditActions.WorkspaceNotesSaved, AuditCategories.Assessment, "D05")
    ];

    public static IReadOnlyList<CatalogEntry> All => Entries;

    public static CatalogEntry? Find(string action) =>
        Entries.FirstOrDefault(e => string.Equals(e.Action, action, StringComparison.OrdinalIgnoreCase));

    public static string CategoryOf(string action) => Find(action)?.Category ?? AuditCategories.System;
    public static string DiagramOf(string action) => Find(action)?.Diagram ?? "";

    /// <summary>Paths whose successful GET must still be recorded (exports, downloads, audit reads).</summary>
    private static readonly string[] AlwaysAuditPrefixes =
    [
        "/api/manage/audit", "/api/owner/backups", "/api/reports/", "/api/lab-transfer/jobs",
        "/api/library/files/", "/api/assignments/files/", "/api/rooms/", "/api/manage/labs"
    ];

    /// <summary>Successful high-frequency polling requests are covered by semantic events instead.</summary>
    private static bool IsHighFrequencySuccess(string path, string method, int status)
    {
        if (status >= 400) return false;
        if (path.EndsWith("/observe", StringComparison.OrdinalIgnoreCase) && method == "POST") return true;
        if (path.EndsWith("/heartbeat", StringComparison.OrdinalIgnoreCase)) return true;
        if (path.EndsWith("/claim", StringComparison.OrdinalIgnoreCase) && method == "POST") return false; // leases are security-relevant
        if (method=="GET"&&Regex.IsMatch(path,@"^/api/reporting/jobs/[0-9a-fA-F-]{36}$")) return true;
        if (path == "/api/health") return true;
        if (path == "/api/auth/captcha/status") return true;
        return false;
    }

    private static bool Starts(string path, string prefix) => path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    private static bool Ends(string path, string suffix) => path.EndsWith(suffix, StringComparison.OrdinalIgnoreCase);

    private static (string Category, string Action, string Diagram) Route(string path, string method)
    {
        if (Starts(path, "/api/student-group-permissions"))
            return (AuditCategories.Operations, AuditActions.GroupCreationPermissionChanged, "D05,D14");
        if (Starts(path, "/api/targeting"))
            return (AuditCategories.Operations, AuditActions.TargetAudiencePreviewed, "D05,D14");
        if (Starts(path, "/api/manual-notifications"))
            return (AuditCategories.Operations, Starts(path,"/api/manual-notifications/types") && method != "GET" ? AuditActions.NotificationCategoryChanged : Ends(path,"/reply") ? AuditActions.ManualNotificationReplied : method == "POST" && !Ends(path,"/read") ? AuditActions.ManualNotificationSent : AuditActions.ManualNotificationViewed, "D10,D14");
        if (Starts(path, "/api/student-groups"))
            return (AuditCategories.Operations, method == "POST" ? AuditActions.StudentGroupCreated : method == "PUT" ? AuditActions.StudentGroupUpdated : method == "DELETE" ? AuditActions.StudentGroupDeleted : AuditActions.StudentGroupViewed, "D05,D14");
        if (Starts(path, "/api/student-guide"))
            return (AuditCategories.Assessment, method == "POST" ? AuditActions.StudentGuideCompleted : AuditActions.StudentGuideViewed, "D05");
        // ---- Authentication / sessions (D03, D14) ----
        if (Starts(path, "/api/auth/captcha"))
            return (AuditCategories.Authentication, Ends(path, "/challenge") ? AuditActions.CaptchaChallengeIssued : AuditActions.CaptchaConsumed, "D14");
        if (Starts(path, "/api/auth/page"))
            return (AuditCategories.Authentication, Ends(path, "/claim") ? AuditActions.PageLeaseClaimed : AuditActions.PageLeaseReleased, "D14");
        if (Starts(path, "/api/auth/sessions"))
            return (AuditCategories.Authentication, Ends(path, "/revoke") ? AuditActions.SessionRevoked : AuditActions.SessionIssued, "D14");
        if (Ends(path, "/api/auth/login")) return (AuditCategories.Authentication, AuditActions.LoginAttempt, "D03");
        if (Ends(path, "/api/auth/register")) return (AuditCategories.Authentication, AuditActions.RegistrationAttempt, "D03");
        if (Ends(path, "/api/auth/refresh")) return (AuditCategories.Authentication, AuditActions.SessionRefreshed, "D14");
        if (Ends(path, "/api/auth/logout")) return (AuditCategories.Authentication, AuditActions.SessionRevoked, "D14");
        if (Ends(path, "/api/auth/password")) return (AuditCategories.Authentication, AuditActions.PasswordChanged, "D03");
        if (Starts(path, "/api/owner/security"))
            return (AuditCategories.Authentication, path.Contains("/images") || path.Contains("/captcha") ? AuditActions.CaptchaBankChanged : AuditActions.SecuritySettingsChanged, "D14");
        if (Starts(path, "/api/users"))
        {
            var action = Ends(path, "/reset-password") ? AuditActions.PasswordReset
                : Ends(path, "/identity-requests") ? AuditActions.IdentityReviewed
                : Ends(path, "/accounts") || Ends(path, "/staff") ? AuditActions.AccountProvisioned
                : AuditActions.UserUpdated;
            return (AuditCategories.Authentication, action, "D03");
        }
        if (Starts(path, "/api/policy"))
            return (AuditCategories.Authentication, method == "PUT" ? AuditActions.PolicyPublished : AuditActions.PolicyAccepted, "D03");

        // ---- Assessment / monitoring (D05, D06, D14) ----
        if (Starts(path, "/api/assessment/approval"))
            return (AuditCategories.Assessment, Ends(path, "/request") ? AuditActions.BrowserApprovalRequested : AuditActions.BrowserApprovalDecided, "D14");
        if (path.Contains("/attempts/") && Ends(path, "/decision")) return (AuditCategories.Assessment, AuditActions.AssessmentWarningDecision, "D06,D14");
        if (path.Contains("/attempts/") && Ends(path, "/rebind")) return (AuditCategories.Assessment, AuditActions.AssessmentBrowserRebound, "D14");
        if (path.Contains("/attempts/") && Ends(path, "/observe")) return (AuditCategories.Assessment, AuditActions.AssessmentObservation, "D06,D14");
        if (Ends(path, "/reservation/release")) return (AuditCategories.Assessment, AuditActions.AssessmentReservationReleased, "D14");
        if (Ends(path, "/monitor")) return (AuditCategories.Assessment, AuditActions.AssessmentMonitorViewed, "D14");
        if (Starts(path, "/api/assessment")) return (AuditCategories.Assessment, AuditActions.AssessmentObservation, "D14");
        if (path.Contains("/attempts/") && Ends(path, "/answers")) return (AuditCategories.Assessment, AuditActions.AssessmentAnswersSaved, "D05,D14");
        if (path.Contains("/attempts/") && Ends(path, "/submit")) return (AuditCategories.Assessment, AuditActions.AssessmentSubmitted, "D05,D14");
        if (path.Contains("/sections/") && Ends(path, "/attempts")) return (AuditCategories.Assessment, AuditActions.AssessmentAttemptStarted, "D05,D14");
        if (Starts(path, "/api/play")) return (AuditCategories.Assessment, AuditActions.LearningProgress, "D05");

        // ---- Authoring / library / transfer (D04, D07, D12, D13) ----
        if (Starts(path, "/api/lab-transfer"))
        {
            var action = Ends(path, "/exports") ? AuditActions.LabExportRequested
                : Ends(path, "/imports") ? AuditActions.LabImportRequested
                : Ends(path, "/chunk") ? AuditActions.LabPackageChunkUploaded
                : Ends(path, "/download") ? AuditActions.LabPackageDownloaded
                : AuditActions.LabExportRequested;
            return (AuditCategories.Authoring, action, "D12,D13");
        }
        if (Starts(path, "/api/library"))
        {
            var action = Ends(path, "/chunk") ? AuditActions.LibraryChunkUploaded
                : Ends(path, "/complete") ? AuditActions.LibraryUploadCompleted
                : path.Contains("/review") ? AuditActions.LibraryRevisionReviewed
                : Ends(path, "/unpublish") ? AuditActions.LibraryItemUnpublished
                : Ends(path, "/content") ? AuditActions.LibraryUploadCompleted
                : AuditActions.LibraryRevisionReviewed;
            return (AuditCategories.Authoring, action, "D07");
        }
        if (Starts(path, "/api/manage/labs"))
        {
            var action = Ends(path, "/publish") ? AuditActions.LabPublished
                : Ends(path, "/validate") ? AuditActions.LabValidated
                : Ends(path, "/preview") || path.Contains("/preview") ? AuditActions.LabPreviewed
                : method == "PUT" ? AuditActions.LabSaved
                : method == "DELETE" ? AuditActions.LabArchived
                : AuditActions.LabCreated;
            return (AuditCategories.Authoring, action, "D04");
        }
        if (Starts(path, "/api/assets"))
            return (AuditCategories.Authoring, method == "POST" ? AuditActions.AssetUploaded : method == "DELETE" ? AuditActions.AssetDeleted : AuditActions.AssetUploaded, "D04");
        if (Starts(path, "/api/manage/backgrounds")) return (AuditCategories.Authoring, AuditActions.BackgroundChanged, "D04");

        // ---- Coursework (D08, D15) ----
        if (Starts(path, "/api/assignments"))
        {
            var action = Ends(path, "/join") ? AuditActions.CourseworkJoined
                : Ends(path, "/chunk") ? AuditActions.CourseworkChunkUploaded
                : Ends(path, "/submit") ? AuditActions.CourseworkSubmitted
                : Ends(path, "/export") || Ends(path, "/exports") ? AuditActions.CourseworkExportQueued
                : Ends(path, "/content") ? AuditActions.CourseworkFileDownloaded
                : AuditActions.CourseworkSettingsChanged;
            return (AuditCategories.Coursework, action, "D08,D15");
        }

        // ---- Backup / recovery (D10, D11) ----
        if (Starts(path, "/api/owner/backups"))
        {
            if (method == "GET" && (path == "/api/owner/backups" || path == "/api/owner/backups/"))
                return (AuditCategories.Backup, AuditActions.BackupStatusViewed, "D10");
            var action = path.Contains("/resources") ? AuditActions.ResourceLimitsChanged
                : path.Contains("/restore") || path.Contains("/recover") ? AuditActions.RestoreRequested
                : path.Contains("/download") || Ends(path, "/content") ? AuditActions.BackupDownloaded
                : path.Contains("/validate") || path.Contains("/verify") ? AuditActions.BackupArchiveTested
                : path.Contains("/settings") ? AuditActions.BackupSettingsChanged
                : method == "PUT" ? AuditActions.BackupSettingsChanged
                : AuditActions.BackupRequested;
            return (AuditCategories.Backup, action, "D10,D11");
        }

        // ---- Operations ----
        if (Starts(path, "/api/reporting")) return (AuditCategories.Operations, method=="DELETE"?AuditActions.ReportCancelled:path.EndsWith("/download")?AuditActions.ReportDownloaded:path.EndsWith("/preview")?AuditActions.ReportPreviewed:method=="POST"?AuditActions.ReportQueued:AuditActions.ReportCatalogViewed, "D05");
        if (Starts(path, "/api/reports")) return (AuditCategories.Operations, AuditActions.ReportExported, "D05");
        if (Starts(path, "/api/manage/audit")) return (AuditCategories.System, AuditActions.AuditTrailViewed, "D14");
        return (AuditCategories.Operations, AuditActions.ApiRequest, "D14");
    }

    /// <summary>
    /// Classify one HTTP exchange. Denials and errors always win over the route action so
    /// that tampering attempts are easy to filter without losing the original module.
    /// </summary>
    public static AuditDescriptor Classify(string method, string path, int status)
    {
        method = method.ToUpperInvariant();
        var (category, action, diagram) = Route(path, method);
        var always = AlwaysAuditPrefixes.Any(p => Starts(path, p));

        string outcome;
        string severity;
        if (status >= 500)
        {
            action = AuditActions.ServerError; category = AuditCategories.System;
            outcome = AuditOutcomes.Error; severity = AuditSeverities.Critical;
        }
        else if (status == 429)
        {
            action = AuditActions.RateLimitRejected; category = AuditCategories.Resources;
            outcome = AuditOutcomes.Rejected; severity = AuditSeverities.Warning; diagram = "D09";
        }
        else if (status == 416)
        {
            action = AuditActions.RangeRejected; category = AuditCategories.Resources;
            outcome = AuditOutcomes.Rejected; severity = AuditSeverities.Warning; diagram = "D09";
        }
        else if (status == 403)
        {
            action = AuditActions.AuthorizationDenied; category = AuditCategories.AccessControl;
            outcome = AuditOutcomes.Denied; severity = AuditSeverities.Critical; diagram = "D14";
        }
        else if (status == 401)
        {
            if (!path.Contains("/auth/login") && !path.Contains("/auth/register") && !path.Contains("/auth/refresh"))
            { action = AuditActions.AuthenticationDenied; category = AuditCategories.AccessControl; diagram = "D03"; }
            outcome = AuditOutcomes.Failure; severity = AuditSeverities.Warning;
        }
        else if (status >= 400)
        {
            if (!action.EndsWith("Attempt", StringComparison.Ordinal) && !action.EndsWith("Submitted", StringComparison.Ordinal))
                action = AuditActions.RequestRejected;
            outcome = AuditOutcomes.Rejected; severity = AuditSeverities.Warning;
        }
        else
        {
            outcome = AuditOutcomes.Success; severity = AuditSeverities.Info;
        }

        var mutation = method is not ("GET" or "HEAD" or "OPTIONS");
        var shouldAudit = Starts(path, "/api")
            && (mutation || status >= 400 || always)
            && !IsHighFrequencySuccess(path, method, status);

        return new AuditDescriptor(shouldAudit, category, action, severity, outcome, diagram, always);
    }

    /// <summary>Exposes the route classification for reporting without exposing it for mutation.</summary>
    public static (string Action, string Category, string Diagram) RouteForReport(string method, string path)
    {
        var (category, action, diagram) = Route(path, method.ToUpperInvariant());
        return (action, category, diagram);
    }

    /// <summary>First GUID in a request path, used as a stable audit target identifier.</summary>
    public static string TargetFrom(string path)
    {
        var m = GuidRegex.Match(path);
        return m.Success ? m.Value : "";
    }

    private static readonly Regex GuidRegex = new(
        "[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
}
