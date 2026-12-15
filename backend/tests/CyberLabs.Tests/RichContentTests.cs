using CyberLabs.Domain;using CyberLabs.Application;
namespace CyberLabs.Tests;
public class RichContentTests {
 static readonly DateTime Now=new(2026,10,6,10,0,0,DateTimeKind.Utc);
 [Fact] public void Video_advance_tracks_elapsed_time(){var v=new VideoProgress{LastHeartbeatAt=Now};Assert.Equal(2,ContentRules.AdvanceVideo(v,2,10,null,Now.AddSeconds(2)));}
 [Fact] public void Video_fast_seek_rejected(){var v=new VideoProgress{LastHeartbeatAt=Now};Assert.Throws<DomainError>(()=>ContentRules.AdvanceVideo(v,8,10,null,Now.AddSeconds(1)));}
 [Fact] public void Video_checkpoint_is_a_hard_gate(){var v=new VideoProgress{LastHeartbeatAt=Now};Assert.Throws<DomainError>(()=>ContentRules.AdvanceVideo(v,4,10,2,Now.AddSeconds(10)));}
 [Fact] public void Video_checkpoint_arrival_is_verified_even_when_the_final_heartbeat_is_immediate(){var checkpoint=30d;var v=new VideoProgress{VerifiedSeconds=29.62,LastHeartbeatAt=Now};Assert.Equal(checkpoint,ContentRules.AdvanceVideo(v,checkpoint,120,checkpoint,Now.AddSeconds(.1)));}
 [Fact] public void Video_checkpoint_arrival_does_not_allow_a_large_unwatched_jump(){var checkpoint=30d;var v=new VideoProgress{VerifiedSeconds=27.4,LastHeartbeatAt=Now};Assert.Throws<DomainError>(()=>ContentRules.AdvanceVideo(v,checkpoint,120,checkpoint,Now.AddSeconds(.1)));}
 [Fact] public void Video_rewind_does_not_erase_credit(){var v=new VideoProgress{VerifiedSeconds=5,LastHeartbeatAt=Now};Assert.Equal(5,ContentRules.AdvanceVideo(v,1,10,null,Now.AddSeconds(2)));}
 [Fact] public void Video_long_pause_does_not_credit_entire_video(){var v=new VideoProgress{LastHeartbeatAt=Now};Assert.Throws<DomainError>(()=>ContentRules.AdvanceVideo(v,50,100,null,Now.AddMinutes(10)));}
 [Theory][InlineData(double.NaN)][InlineData(double.PositiveInfinity)][InlineData(-1)]public void Video_invalid_positions_rejected(double value){Assert.Throws<DomainError>(()=>ContentRules.AdvanceVideo(new(){LastHeartbeatAt=Now},value,10,null,Now.AddSeconds(2)));}
 [Fact] public void Practice_subtracts_from_core_budget(){var s=new Section{Points=100,Practice=[new(){Points=15},new(){Points=5}]};Assert.Equal(80,ContentRules.CorePoints(s));}
 [Fact] public void Practice_cannot_exceed_section_budget(){var s=new Section{Points=1,Practice=[new(){Text="question",Points=2}]};var d=new Definition{Modules=[new(){Sections=[s]}]};Assert.NotEmpty(ContentRules.Validate(new(){Kind="Mixed"},d,false));}
 [Fact] public void Duplicate_item_ids_rejected(){var id=Guid.NewGuid();var s=new Section{Id=id,Type="Explanation",Blocks=[new(){Id=id,Text="Text"}]};Assert.NotEmpty(ContentRules.Validate(new(){Kind="Mixed"},new(){Modules=[new(){Sections=[s]}]},false));}
 [Fact] public void Option_sampling_preserves_correct_option(){var q=new Question{Text="q",OptionsToShow=2,Options=[new(){Text="a",Correct=true},new(){Text="b"},new(){Text="c"}]};var s=new Section{Type="SectionTest",Questions=[q]};s.Test.Count=1;for(var i=0;i<50;i++){var selected=AssessmentEngine.SelectQuestions(s).Single();Assert.Equal(2,selected.Options.Count);Assert.Single(selected.Options,o=>o.Correct);}}
 [Fact] public void Core_grade_excludes_practice_points(){var q=new Question{Text="q",Options=[new(){Text="yes",Correct=true},new(){Text="no"}]};var s=new Section{Points=100,Questions=[q],Practice=[new(){Points=20}]};var grade=Rules.Grade(s,[q],new(){{q.Id,[q.Options[0].Id]}},1);Assert.Equal(80,grade.points);}
}
