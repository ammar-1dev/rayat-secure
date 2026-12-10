using CyberLabs.Api;
using CyberLabs.Domain;
namespace CyberLabs.Tests;
public class PlayerExperienceR6Tests {
 [Theory]
 [InlineData("192.168.1.1","flag{***.***.*.*}")]
 [InlineData("RAYAT{STATIC_READY}","RAYAT{******_*****}")]
 [InlineData("flag{abc-123.xyz}","flag{***-***.***}")]
 [InlineData("CYBER{0123456789abcdef0123456789abcdef}","CYBER{********************************}")]
 [InlineData("عربي١٢٣","flag{*******}")]
 [InlineData("flag{😀ab}","flag{***}")]
 public void Public_mask_never_contains_answer_letters_or_numbers(string answer,string expected){Assert.Equal(expected,FlagHints.Create(answer));Assert.True(FlagHints.Valid(expected));}
 [Theory][InlineData("flag{192.168}")][InlineData("flag{SECRET}")][InlineData("flag{😀}")][InlineData("flag{**\n*}")][InlineData("flag{nested{***}}")][InlineData("not_a_mask")]
 public void Unsafe_manual_hint_is_rejected(string hint)=>Assert.False(FlagHints.Valid(hint));
 [Theory][InlineData("")][InlineData("flag{***.***.*.*}")][InlineData("RAYAT{******_*****}")]
 public void Legacy_empty_and_masked_hints_remain_supported(string hint)=>Assert.True(FlagHints.Valid(hint));
 [Fact]public void Existing_video_defaults_to_full_viewing()=>Assert.Equal(100,new ContentBlock().RequiredWatchPercent);
 [Theory][InlineData(80,24)][InlineData(90,27)][InlineData(100,30)]
 public void Watch_target_uses_author_percentage(int percentage,double target)=>Assert.Equal(target,ContentRules.WatchTarget(new(){DurationSeconds=30,RequiredWatchPercent=percentage}));
 static (Lab,Definition) Video(int percent,double seconds){var block=new ContentBlock{Kind="Video",Title="فيديو اختبار",AssetId=Guid.NewGuid(),DurationSeconds=100,Points=10,RequiredWatchPercent=percent,Checkpoints=[new(){Seconds=seconds,Question=new(){Text="سؤال",Options=[new(){Text="صحيح",Correct=true},new(){Text="بديل"}]}}]};return(new(){Name="لاب اختباري",TotalPoints=10},new(){Modules=[new(){Name="وحدة",Points=10,Sections=[new(){Title="شرح",Type="Explanation",Points=10,Blocks=[block]}]}]});}
 [Fact]public void Publishing_rejects_question_after_watch_limit(){var(l,d)=Video(80,81);Assert.Contains(Rules.Validate(l,d,true),x=>x.Contains("بعد حد المشاهدة"));}
 [Fact]public void Publishing_accepts_question_at_watch_limit(){var(l,d)=Video(80,80);Assert.DoesNotContain(Rules.Validate(l,d,true),x=>x.Contains("بعد حد المشاهدة"));}
 [Fact]public void Draft_can_be_saved_before_moving_late_question(){var(l,d)=Video(80,81);Assert.DoesNotContain(Rules.Validate(l,d,false),x=>x.Contains("بعد حد المشاهدة"));}
 [Theory][InlineData(0)][InlineData(101)][InlineData(-1)]
 public void Invalid_watch_percentage_rejected(int percent){var(l,d)=Video(percent,1);Assert.Contains(Rules.Validate(l,d,false),x=>x.Contains("نسبة مشاهدة"));}
 [Theory][InlineData(null)][InlineData("")][InlineData("not-an-email")][InlineData("a@b")][InlineData("a b@example.com")]
 public void New_or_edited_profile_requires_valid_email(string? raw)=>Assert.Throws<DomainError>(()=>AccountDetails.Email(raw));
 [Fact]public void Email_is_trimmed_and_case_normalized()=>Assert.Equal("learner@example.invalid",AccountDetails.Email(" Learner@Example.Invalid "));
 [Fact]public void Nullable_email_does_not_create_a_new_login_gate(){var u=new User{Email=null};Assert.Null(u.Email);Assert.False(u.MustChangePassword);}
 [Theory][InlineData("Checklist",true)][InlineData("Steps",true)][InlineData("Reveal",true)][InlineData("Accordion",true)][InlineData("Callout",false)][InlineData("Text",false)][InlineData("Video",false)]
 public void Every_interactive_focus_item_is_required(string kind,bool expected)=>Assert.Equal(expected,ContentRules.ReadingItemsRequired(new(){Kind=kind}));
 [Fact]public void Navigation_state_is_bounded_by_actual_question_ids(){var id=Guid.NewGuid();var a=new Attempt{Questions=Json.Write(new[]{new Question{Id=id}})};ReaderNavigation.Apply(a,new(new(),[id],id));Assert.Equal(id,a.CurrentQuestionId);Assert.Equal(new[]{id},Json.Read<List<Guid>>(a.ReviewQuestionIds));}
 [Fact]public void Navigation_cannot_inject_other_question_or_duplicate_bookmarks(){var id=Guid.NewGuid();var a=new Attempt{Questions=Json.Write(new[]{new Question{Id=id}})};Assert.Throws<DomainError>(()=>ReaderNavigation.Apply(a,new(new(),[Guid.NewGuid()])));Assert.Throws<DomainError>(()=>ReaderNavigation.Apply(a,new(new(),[id,id])));Assert.Throws<DomainError>(()=>ReaderNavigation.Apply(a,new(new(),null,Guid.NewGuid())));}
 [Fact]public void Navigation_does_not_change_grading_or_expiry(){var id=Guid.NewGuid();var expiry=DateTime.UtcNow.AddMinutes(5);var a=new Attempt{Questions=Json.Write(new[]{new Question{Id=id}}),ExpiresAt=expiry,Number=2,AwardedPoints=37};ReaderNavigation.Apply(a,new(new(),[id],id));Assert.Equal(expiry,a.ExpiresAt);Assert.Equal(37,a.AwardedPoints);Assert.Equal(2,a.Number);Assert.Null(a.SubmittedAt);}
 [Fact]public void Retry_error_preserves_exact_server_deadline(){var until=DateTime.UtcNow.AddSeconds(43);var e=new DomainError("AUTH_THROTTLED","انتظر",429,until);Assert.Equal(until,e.RetryAt);Assert.Equal(429,e.Status);}
}
