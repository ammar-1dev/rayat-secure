namespace CyberLabs.Domain;

/// <summary>Reusable rosters. Deletion is archival, never deletion of room membership or results.</summary>
public class StudentGroup : Entity {
 public Guid OwnerId { get; set; }
 public string Name { get; set; } = "";
 public string NormalizedName { get; set; } = "";
 public int Revision { get; set; } = 1;
 public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
 public DateTime? DeletedAt { get; set; }
}
public class StudentGroupMember { public Guid GroupId { get; set; } public Guid StudentId { get; set; } }
/// <summary>Auditable label/count snapshot taken when a draft room is saved, not a live membership link.</summary>
public class RoomGroupSelection {
 public Guid RoomId { get; set; } public Guid GroupId { get; set; }
 public string GroupName { get; set; } = ""; public int GroupRevision { get; set; }
 public int StudentCount { get; set; }
}
public class StudentGuideState {
 public Guid UserId { get; set; } public int CompletedVersion { get; set; }
 public DateTime CompletedAt { get; set; }
}
