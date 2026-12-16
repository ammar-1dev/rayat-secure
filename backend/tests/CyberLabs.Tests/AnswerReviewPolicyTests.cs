using CyberLabs.Api;
using CyberLabs.Domain;
using Xunit;
namespace CyberLabs.Tests;
public sealed class AnswerReviewPolicyTests {
 [Fact] public void Legacy_definitions_keep_review_enabled_by_default(){
  var test=Json.Read<TestSettings>("{}");Assert.True(test.AllowAnswerReview);
  var section=new Section{Type="SectionTest",Test=test};var definition=new Definition{FinalTest=section};Assert.True(ExperienceEndpoints.AnswerReviewAllowed(definition,section.Id));
 }
 [Fact] public void Disabled_review_is_rejected_before_any_answer_projection(){
  var section=new Section{Type="SectionTest",Test=new TestSettings{AllowAnswerReview=false}};var definition=new Definition{FinalTest=section};var attempt=new Attempt{SectionId=section.Id,SubmittedAt=DateTime.UtcNow};
  var error=Assert.Throws<DomainError>(()=>ExperienceEndpoints.Review(attempt,definition));Assert.Equal("REVIEW_DISABLED",error.Code);Assert.Equal(403,error.Status);
 }
 [Fact] public void Missing_section_is_fail_closed(){var error=Assert.Throws<DomainError>(()=>ExperienceEndpoints.RequireAnswerReview(new Definition(),Guid.NewGuid()));Assert.Equal("REVIEW_DISABLED",error.Code);}
}
