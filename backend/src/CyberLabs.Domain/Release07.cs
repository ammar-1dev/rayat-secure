namespace CyberLabs.Domain;
public class BrowserDevice:Entity {public string TokenHash{get;set;}="";public string Agent{get;set;}="";public DateTime LastSeenAt{get;set;}=DateTime.UtcNow;}
public class AccountPresence {public Guid UserId{get;set;}public Guid Family{get;set;}public Guid BrowserId{get;set;}public string TabHash{get;set;}="";public DateTime UntilUtc{get;set;}public DateTime UpdatedAt{get;set;}}
public class BrowserApproval:Entity {public Guid StudentId{get;set;}public Guid BrowserId{get;set;}public Guid ScopeId{get;set;}public string ScopeKind{get;set;}="Lab";public string State{get;set;}="Requested";public Guid? ReviewedBy{get;set;}public DateTime? ReviewedAt{get;set;}}
public class AssessmentReservation {public Guid BrowserId{get;set;}public Guid ScopeId{get;set;}public Guid StudentId{get;set;}public DateTime UntilUtc{get;set;}}
public class AssessmentWarning:Entity {public Guid AttemptId{get;set;}public Guid EventId{get;set;}public string Reason{get;set;}="";public DateTime UntilUtc{get;set;}public string Decision{get;set;}="Waiting";public Guid? ReviewedBy{get;set;}public DateTime? ReviewedAt{get;set;}}
public class LabTransferJob:Entity {public Guid OwnerId{get;set;}public Guid? LabId{get;set;}public Guid? UploadId{get;set;}public string Kind{get;set;}="Export";public string Status{get;set;}="Queued";public string SecretCipher{get;set;}="";public string FileKey{get;set;}="";public string Error{get;set;}="";public long Bytes{get;set;}public string Sha256{get;set;}="";public DateTime? FinishedAt{get;set;}}
public class LabTransferUpload:Entity {public Guid OwnerId{get;set;}public long Bytes{get;set;}public long Received{get;set;}public string State{get;set;}="Uploading";}
public static class AssessmentProtection {
 public static bool Held(Attempt a,DateTime utc)=>a.Restricted&&a.SubmittedAt==null&&a.ExpiresAt>utc&&(a.HoldDecision=="Denied"||a.HoldDecision=="Waiting"&&a.HoldUntilUtc>utc);
 public static DateTime WaitUntil(DateTime utc,DateTime expires)=>utc.AddMinutes(5)<expires?utc.AddMinutes(5):expires;
}
