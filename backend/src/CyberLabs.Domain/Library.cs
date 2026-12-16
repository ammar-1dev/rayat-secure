namespace CyberLabs.Domain;
// Uploaded bytes are immutable after completion. Public items point only to an approved revision.
public class LibraryPermission {
 public Guid UserId { get; set; }
 public bool CanContribute { get; set; }
 public bool CanPublishWithoutReview { get; set; }
 public bool CanCreateCategories { get; set; }
 public int Revision { get; set; } = 1;
 public Guid ChangedById { get; set; }
 public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
public class LibraryUpload:Entity { public Guid OwnerId{get;set;} public string Name{get;set;}=""; public long Bytes{get;set;} public long Received{get;set;} public string State{get;set;}="Uploading"; public string Sha256{get;set;}=""; }
public class LibraryCategory:Entity { public string Name{get;set;}=""; public Guid? ParentId{get;set;} public int Order{get;set;} public int Version{get;set;}=1; }
public class LibraryCategoryProposal:Entity { public Guid AuthorId{get;set;} public Guid CategoryId{get;set;} public Guid? ParentId{get;set;} public string Name{get;set;}=""; public int Order{get;set;} public int BaseVersion{get;set;} public bool CreatedWithoutApproval{get;set;} public string Status{get;set;}="Pending"; public string Reason{get;set;}=""; public Guid? ReviewerId{get;set;} public DateTime? ReviewedAt{get;set;} }
public class LibraryItem:Entity { public Guid OwnerId{get;set;} public Guid? CurrentRevisionId{get;set;} }
public class LibraryRevision:Entity { public Guid ItemId{get;set;} public Guid AuthorId{get;set;} public Guid UploadId{get;set;} public Guid CategoryId{get;set;} public Guid? BaseRevisionId{get;set;} public string Title{get;set;}=""; public string Description{get;set;}=""; public string Status{get;set;}="Pending"; public string Reason{get;set;}=""; public Guid? ReviewerId{get;set;} public DateTime? ReviewedAt{get;set;} }
public static class LinkSafety {
 public static bool Valid(string? value)=>value is {Length:>0 and <=2048} && !value.Any(c=>char.IsControl(c)||char.IsWhiteSpace(c)) && Uri.TryCreate(value,UriKind.Absolute,out var uri) && uri.Scheme is "http" or "https" && uri.UserInfo.Length==0 && uri.Host.Length>0 && !value.Contains('\\');
}
