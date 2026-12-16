namespace CyberLabs.Domain;
// Separate operational policy: published question content remains immutable.
public sealed class AssessmentReviewPolicy {
 public Guid LabId {get;set;}
 public Guid SectionId {get;set;}
 public bool AllowAnswerReview {get;set;}
 public Guid ChangedById {get;set;}
 public DateTime ChangedAt {get;set;}=DateTime.UtcNow;
}
