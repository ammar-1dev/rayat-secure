namespace CyberLabs.Domain;

/// <summary>Explicit, revocable capability. No row means no creation right; SuperAdmin is the root authority.</summary>
public class GroupCreationPermission {
 public Guid UserId { get; set; }
 public bool Enabled { get; set; }
 public int Revision { get; set; } = 1;
 public Guid ChangedById { get; set; }
 public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>A reusable saved audience, never a live link to group membership.</summary>
public class TargetAudience : Entity {
 public Guid OwnerId { get; set; }
 public string Context { get; set; } = "";
 public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
 public DateTime? FrozenAt { get; set; }
}
public class TargetAudienceMember {
 public Guid AudienceId { get; set; }
 public Guid StudentId { get; set; }
 public bool SelectedDirectly { get; set; }
}
public class TargetAudienceGroup {
 public Guid AudienceId { get; set; }
 public Guid GroupId { get; set; }
 public string Name { get; set; } = "";
 public int Revision { get; set; }
 public int Count { get; set; }
}
public record TargetingRequest(List<Guid>? GroupIds, List<Guid>? StudentIds, Dictionary<Guid,int>? GroupRevisions = null);
public record TargetGroupSnapshot(Guid GroupId, string Name, int Revision, int Count);
public record ResolvedTargeting(List<Guid> Direct, List<Guid> All, List<TargetGroupSnapshot> Groups);
