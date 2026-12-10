using CyberLabs.Domain;
using CyberLabs.Application;
namespace CyberLabs.Tests;
public class DomainTests {
 static (Lab,Definition,Section) Valid(){var q=new Question{Text="Which protocol?",Options=[new(){Text="HTTPS",Correct=true},new(){Text="FTP"}]};var s=new Section{Type="SectionTest",Title="Final",Points=100,Questions=[q]};return(new Lab{Name="Valid lab",Kind="Exam",TotalPoints=100},new Definition{FinalTest=s},s);}
 [Fact] public void Valid_exam_can_publish(){var(l,d,_)=Valid();Assert.Empty(Rules.Validate(l,d,true));}
 [Fact] public void Exam_rejects_modules(){var(l,d,_)=Valid();d.Modules.Add(new());Assert.NotEmpty(Rules.Validate(l,d,true));}
 [Fact] public void Reject_budget_overflow(){var(l,d,s)=Valid();s.Points=101;Assert.NotEmpty(Rules.Validate(l,d,false));}
 [Fact] public void Reject_unallocated_points_at_publish(){var(l,d,s)=Valid();s.Points=99;Assert.Empty(Rules.Validate(l,d,false));Assert.NotEmpty(Rules.Validate(l,d,true));}
 [Theory][InlineData(-1)][InlineData(91)] public void Reject_invalid_penalties(int penalty){var(l,d,s)=Valid();s.Test.Penalties[2]=penalty;Assert.NotEmpty(Rules.Validate(l,d,true));}
 [Fact] public void First_attempt_must_not_have_penalty(){var(l,d,s)=Valid();s.Test.Penalties[0]=10;Assert.NotEmpty(Rules.Validate(l,d,true));}
 [Fact] public void Penalties_must_be_monotonic(){var(l,d,s)=Valid();s.Test.Penalties=[0,20,10];Assert.NotEmpty(Rules.Validate(l,d,true));}
 [Fact] public void Penalty_count_must_match_attempts(){var(l,d,s)=Valid();s.Test.Attempts=5;Assert.NotEmpty(Rules.Validate(l,d,true));}
 [Fact] public void Question_pool_must_fit(){var(l,d,s)=Valid();s.Test.Count=2;Assert.NotEmpty(Rules.Validate(l,d,true));}
 [Fact] public void Single_choice_has_one_correct(){var(l,d,s)=Valid();s.Questions[0].Options.ForEach(o=>o.Correct=true);Assert.NotEmpty(Rules.Validate(l,d,true));}
 [Fact] public void True_false_has_two_options(){var(l,d,s)=Valid();s.Questions[0].Type="TrueFalse";s.Questions[0].Options.Add(new(){Text="Other"});Assert.NotEmpty(Rules.Validate(l,d,true));}
 [Fact] public void Grade_correct_points_on_pass(){var(_,_,s)=Valid();var q=s.Questions[0];var a=new Dictionary<Guid,List<Guid>>{{q.Id,[q.Options[0].Id]}};var result=Rules.Grade(s,s.Questions,a,2);Assert.Equal(100,result.percentage);Assert.Equal(90,result.points);Assert.True(result.passed);}
 [Fact] public void Failed_exam_awards_no_points(){var(_,_,s)=Valid();var result=Rules.Grade(s,s.Questions,[],1);Assert.False(result.passed);Assert.Equal(0,result.points);}
 [Fact] public void Expired_exam_cannot_pass(){var(_,_,s)=Valid();var q=s.Questions[0];var r=Rules.Grade(s,s.Questions,new(){{q.Id,[q.Options[0].Id]}},1,true);Assert.False(r.passed);Assert.Equal(0,r.points);}
 [Fact] public void Multiple_choice_requires_exact_set(){var(_,_,s)=Valid();var q=s.Questions[0];q.Type="MultipleChoice";q.Options[1].Correct=true;Assert.False(Rules.Grade(s,s.Questions,new(){{q.Id,[q.Options[0].Id]}},1).passed);Assert.True(Rules.Grade(s,s.Questions,new(){{q.Id,q.Options.Select(o=>o.Id).ToList()}},1).passed);}
 [Fact] public void Snapshot_keeps_same_questions_and_options(){var(_,_,s)=Valid();s.Questions.Add(new(){Text="Other"});var first=AssessmentEngine.SelectQuestions(s);var again=AssessmentEngine.SelectQuestions(s,Json.Write(first));Assert.Equal(first.Select(q=>q.Id).Order(),again.Select(q=>q.Id).Order());Assert.Equal(first.SelectMany(q=>q.Options).Select(o=>o.Id).Order(),again.SelectMany(q=>q.Options).Select(o=>o.Id).Order());}
 [Fact] public void Selection_does_not_mutate_original(){var(_,_,s)=Valid();var snapshot=Json.Write(s);AssessmentEngine.SelectQuestions(s);Assert.Equal(snapshot,Json.Write(s));}
 [Theory][InlineData("short")][InlineData("lowercasepassword123")][InlineData("UPPERCASEPASSWORD123")][InlineData("NoNumbersInThisPassword")]
 public void Weak_password_rejected(string password)=>Assert.Throws<DomainError>(()=>Rules.Password(password));
 [Fact] public void Strong_password_accepted()=>Rules.Password("ExampleStrong934!");
 [Fact] public void Mixed_budget_must_be_fully_allocated(){var l=new Lab{Name="Mixed lab",TotalPoints=100};var d=new Definition{Modules=[new(){Points=100,Sections=[new(){Title="Read",Content="Hello",Points=90}]}]};Assert.NotEmpty(Rules.Validate(l,d,true));d.Modules[0].Sections[0].Points=100;Assert.Empty(Rules.Validate(l,d,true));}
 [Fact] public void Duplicate_section_ids_rejected(){var l=new Lab{Name="Mixed lab",TotalPoints=100};var s=new Section{Content="Hello",Points=50};var d=new Definition{Modules=[new(){Points=100,Sections=[s,s]}]};Assert.NotEmpty(Rules.Validate(l,d,true));}
}
