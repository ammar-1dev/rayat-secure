using CyberLabs.Api;
using CyberLabs.Api.Studio;
using CyberLabs.Domain;
using Microsoft.Extensions.Configuration;
namespace CyberLabs.Tests;
public sealed class InterfaceRefinementsTests
{
    [Theory]
    [InlineData("Bachelor",1,true)][InlineData("Bachelor",2,true)][InlineData("Bachelor",3,true)][InlineData("Bachelor",4,true)]
    [InlineData("Diploma",1,true)][InlineData("Diploma",2,true)][InlineData("Bachelor",5,false)][InlineData("Bachelor",8,false)]
    [InlineData("Diploma",3,false)][InlineData("Diploma",4,false)][InlineData("Bachelor",0,false)][InlineData("Diploma",-1,false)]
    [InlineData("Unknown",1,false)][InlineData("",1,false)][InlineData(null,1,false)][InlineData("Bachelor",null,false)]
    public void Only_six_study_levels_are_valid(string? program,int? year,bool expected)=>Assert.Equal(expected,AcademicIdentity.Valid(program,year));
    [Theory][InlineData("Bachelor",5)][InlineData("Diploma",3)][InlineData("Diploma",8)][InlineData("Other",1)]
    public void Invalid_program_year_is_rejected_with_specific_error(string program,int year){var error=Assert.Throws<DomainError>(()=>AcademicIdentity.Validate(program,year));Assert.Equal("ACADEMIC_LEVEL_INVALID",error.Code);Assert.Equal(400,error.Status);}
    [Fact] public void Administrative_creation_stores_program_independently_of_year(){var u=AccountProvisioning.Prepare(new User{Role="SuperAdmin"},new CreateAccountDto("diploma_user","طالب دبلوم","Student","TestOnlyStrong2026!","TestOnlyStrong2026!","DIP_001",2,"Diploma",Email:"diploma@example.invalid"));Assert.Equal("Diploma",u.StudyProgram);Assert.Equal(2,u.AcademicYear);}
    [Fact] public void Missing_run_has_zero_completed_sections()=>Assert.Empty(WorkspaceProgress.Completed(null));
    [Fact] public void Completed_ids_come_from_progress_not_exam_attempt_counts(){var a=Guid.NewGuid();var b=Guid.NewGuid();var r=new Run{Progress=Json.Write(new Dictionary<Guid,decimal>{{a,0},{b,30}})};Assert.Equal(2,WorkspaceProgress.Completed(r).Count);Assert.Contains(a,WorkspaceProgress.Completed(r));}
    [Fact] public void A_finished_run_does_not_mislabel_uncompleted_section_as_completed(){var id=Guid.NewGuid();Assert.Equal("EndedIncomplete",WorkspaceProgress.State(new Run{FinishedAt=DateTime.UtcNow},id,new HashSet<Guid>(),new HashSet<Guid>()));}
    [Fact] public void All_workspace_states_have_distinct_meanings(){var id=Guid.NewGuid();Assert.Equal("NotStarted",WorkspaceProgress.State(null,id,new HashSet<Guid>(),new HashSet<Guid>()));Assert.Equal("InProgress",WorkspaceProgress.State(new Run(),id,new HashSet<Guid>(),new HashSet<Guid>{id}));Assert.Equal("Completed",WorkspaceProgress.State(new Run{FinishedAt=DateTime.UtcNow},id,new HashSet<Guid>{id},new HashSet<Guid>()));}
    [Fact] public void Assistance_is_one_use_and_expires_at_the_boundary(){var now=DateTime.UtcNow;var code=new AuthAssistance{ExpiresAt=now.AddMinutes(10)};Assert.True(AccessibleAuthentication.Usable(code,now));Assert.False(AccessibleAuthentication.Usable(code,code.ExpiresAt));code.ConsumedAt=now;Assert.False(AccessibleAuthentication.Usable(code,now));}
    [Fact] public void Assistance_purpose_hash_is_keyed_and_code_is_not_stored(){var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{{"Security:FlagKey",new string('x',64)}}).Build();var a=AccessibleAuthentication.Fingerprint(new string('A',64),config);var b=AccessibleAuthentication.Fingerprint(new string('B',64),config);Assert.Equal(64,a.Length);Assert.NotEqual(a,b);Assert.DoesNotContain(new string('A',64),Json.Write(new AuthAssistance{TokenHash=a}));}
}
