using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;
public static class AssessmentReviewPolicies {
 public static async Task Apply(AppDb db,Guid labId,Definition definition,CancellationToken ct=default){
  var overrides=await db.AssessmentReviewPolicies.AsNoTracking().Where(p=>p.LabId==labId).ToDictionaryAsync(p=>p.SectionId,p=>p.AllowAnswerReview,ct);
  foreach(var section in definition.Sections())if(overrides.TryGetValue(section.Id,out var allowed))section.Test.AllowAnswerReview=allowed;
 }
}
public record AnswerReviewPolicyDto(bool AllowAnswerReview);
