namespace CyberLabs.Domain;

/// <summary>Server-observed section entry and completion, with no historical backfill.</summary>
public class SectionActivity
{
    public Guid RunId { get; set; }
    public Guid SectionId { get; set; }
    public DateTime? EnteredAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
