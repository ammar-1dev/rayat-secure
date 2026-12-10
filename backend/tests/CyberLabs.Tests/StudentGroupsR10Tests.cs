using CyberLabs.Api;
using CyberLabs.Api.Auditing;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
namespace CyberLabs.Tests;

public class StudentGroupsR10Tests {
 static User Actor(string role,Guid? id=null)=>new(){Role=role,Id=id??Guid.NewGuid()};
 [Theory]
 [InlineData("Doctor","Doctor",true,true)]
 [InlineData("Doctor","Doctor",false,false)]
 [InlineData("Doctor","Admin",false,false)]
 [InlineData("Doctor","SuperAdmin",false,false)]
 [InlineData("Doctor","Student",false,false)]
 [InlineData("Doctor","Unknown",false,false)]
 [InlineData("Admin","Student",false,false)]
 [InlineData("Admin","Unknown",false,false)]
 [InlineData("Admin","Doctor",false,true)]
 [InlineData("Admin","Admin",true,true)]
 [InlineData("Admin","Admin",false,false)]
 [InlineData("Admin","SuperAdmin",false,false)]
 [InlineData("SuperAdmin","Doctor",false,true)]
 [InlineData("SuperAdmin","Admin",false,true)]
 [InlineData("SuperAdmin","SuperAdmin",false,true)]
 [InlineData("Student","Doctor",false,false)]
 [InlineData("Student","Student",true,false)]
 [InlineData("Unknown","Doctor",false,false)]
 public void Management_keeps_hierarchy_but_viewing_and_use_are_shared_by_all_staff(string role,string ownerRole,bool self,bool expected){
  var actor=Actor(role);var owner=Actor(ownerRole,self?actor.Id:null);
  Assert.Equal(expected,StudentGroupRules.CanManage(actor,owner));Assert.Equal(StudentGroupRules.Rank(role)>0,StudentGroupRules.CanUse(actor,owner));
 }
 [Theory][InlineData("Doctor")][InlineData("Admin")][InlineData("SuperAdmin")]
 public void Staff_can_enter_group_administration(string role)=>StudentGroupRules.Staff(Actor(role));
 [Theory][InlineData("Student")][InlineData("Anonymous")][InlineData("")]
 public void Nonstaff_cannot_enter_group_administration(string role)=>Assert.Equal(403,Assert.Throws<DomainError>(()=>StudentGroupRules.Staff(Actor(role))).Status);
 [Fact]public void Names_are_trimmed_normalized_and_whitespace_collapsed()=>Assert.Equal("السنة الرابعة — المجموعة الأولى",StudentGroupRules.Name("  السنة   الرابعة — المجموعة الأولى  "));
 [Fact]public void Unicode_compatibility_names_are_normalized()=>Assert.Equal("ABC",StudentGroupRules.Name("ＡＢＣ"));
 [Theory][InlineData(null)][InlineData("")][InlineData("  ")][InlineData("ab")][InlineData("abc\0d")]
 public void Invalid_names_rejected(string? name)=>Assert.Equal("INVALID_GROUP",Assert.Throws<DomainError>(()=>StudentGroupRules.Name(name)).Code);
 [Fact]public void Overlong_names_rejected()=>Assert.Throws<DomainError>(()=>StudentGroupRules.Name(new string('a',101)));
 [Fact]public void Student_selection_is_deduplicated_without_reordering(){var a=Guid.NewGuid();var b=Guid.NewGuid();Assert.Equal(new[]{a,b},StudentGroupRules.Students([a,b,a]));}
 [Fact]public void Empty_rosters_are_valid_drafts()=>Assert.Empty(StudentGroupRules.Students([]));
 [Fact]public void Empty_student_identifiers_rejected()=>Assert.Throws<DomainError>(()=>StudentGroupRules.Students([Guid.Empty]));
 [Fact]public void Null_student_selection_rejected()=>Assert.Throws<DomainError>(()=>StudentGroupRules.Students(null));
 [Fact]public void The_1000_student_bound_is_enforced(){Assert.Equal(1000,StudentGroupRules.Students(Enumerable.Range(0,1000).Select(_=>Guid.NewGuid()).ToList()).Count);Assert.Throws<DomainError>(()=>StudentGroupRules.Students(Enumerable.Range(0,1001).Select(_=>Guid.NewGuid()).ToList()));}
 [Fact]public void Legacy_room_dto_remains_compatible_and_direct_members_default_true(){var dto=new RoomDto("existing",true,[],[]);Assert.Null(dto.GroupIds);Assert.True(new Member().SelectedDirectly);}
 [Fact]public void Group_archival_cannot_mutate_an_existing_snapshot(){var g=new StudentGroup{Name="قبل",Revision=1};var snap=new RoomGroupSelection{GroupId=g.Id,GroupName=g.Name,GroupRevision=g.Revision,StudentCount=4};g.Name="بعد";g.Revision++;g.DeletedAt=DateTime.UtcNow;Assert.Equal("قبل",snap.GroupName);Assert.Equal(1,snap.GroupRevision);Assert.Equal(4,snap.StudentCount);}
 [Theory][InlineData(0,true)][InlineData(1,false)][InlineData(2,false)]
 public void Guide_requirement_is_versioned(int version,bool required)=>Assert.Equal(required,StudentGuideEndpoints.NeedsGuide(version));
 [Fact]public void Guide_acknowledgement_does_not_create_an_attempt_or_room_deadline(){var state=new StudentGuideState{UserId=Guid.NewGuid(),CompletedVersion=StudentGuideEndpoints.CurrentVersion,CompletedAt=DateTime.UtcNow};Assert.False(StudentGuideEndpoints.NeedsGuide(state.CompletedVersion));Assert.DoesNotContain(typeof(StudentGuideState).GetProperties(),p=>p.Name is "ExpiresAt" or "RunId" or "AttemptId" or "Points");}
 [Fact]public void Missing_focus_block_identifies_exact_unreviewed_children(){var a=new FocusItem{Title="راجعت الأول"};var b=new FocusItem{Title="بقي الثاني"};var block=new ContentBlock{Kind="Steps",Title="خطوات",FocusItems=[a,b]};var section=new Section{Blocks=[block]};var missing=ExperienceEndpoints.MissingItem(section,block.Id,[new(){ItemId=a.Id,Kind="ReviewItem"}]);Assert.Equal("reading",missing.Kind);Assert.Equal(block.Id,missing.BlockId);Assert.Equal(b.Id,Assert.Single(missing.PendingReviewItems).Id);Assert.Contains("راجع",missing.Reason);}
 [Fact]public void Completed_review_children_do_not_complete_the_parent_reading_block(){var b=new ContentBlock{Kind="Reveal",FocusItems=[new(){Title="x"}]};var s=new Section{Blocks=[b]};var d=new Definition{Modules=[new(){Sections=[s]}]};var evidence=new List<RunItem>{new(){ItemId=b.FocusItems[0].Id,Kind="ReviewItem"}};Assert.Contains(b.Id,ExperienceEndpoints.Required(s));Assert.Single(ExperienceEndpoints.Missing(d,evidence,[]));Assert.Empty(ExperienceEndpoints.MissingItem(s,b.Id,evidence).PendingReviewItems);}
 [Fact]public void Missing_checkpoint_points_to_its_video_without_a_correct_answer(){var correct=new Option{Text="NEVER_EXPOSE_CORRECT",Correct=true};var cp=new Checkpoint{Seconds=9,Question=new(){Text="سؤال عند التاسعة",Options=[correct,new(){Text="بديل"}]}};var b=new ContentBlock{Kind="Video",Title="فيديو",Checkpoints=[cp]};var s=new Section{Blocks=[b]};var missing=ExperienceEndpoints.MissingItem(s,cp.Id,[]);Assert.Equal("checkpoint",missing.Kind);Assert.Equal(b.Id,missing.BlockId);Assert.Equal(cp.Question.Text,missing.Title);Assert.DoesNotContain(correct.Text,Json.Write(missing));Assert.DoesNotContain("correct",Json.Write(missing));}
 [Fact]public void Practice_and_assessment_requirements_are_not_mislabelled_as_reading(){var p=new PracticeQuestion{Text="طبّق"};var s=new Section{Type="SectionTest",Practice=[p]};Assert.Equal("practice",ExperienceEndpoints.MissingItem(s,p.Id,[]).Kind);Assert.Equal("assessment",ExperienceEndpoints.MissingItem(s,s.Id,[]).Kind);}
 [Fact]public void Assessment_presence_is_safe_summary_metadata(){Assert.True(CatalogEndpoints.HasAssessment(Json.Write(new Definition{FinalTest=new(){Type="SectionTest"}})));Assert.False(CatalogEndpoints.HasAssessment("invalid-json"));Assert.False(CatalogEndpoints.HasAssessment(Json.Write(new Definition{Modules=[new(){Sections=[new(){Type="Explanation"}]}]})));}
 [Fact]public void New_audit_actions_are_registered_with_specific_routes(){foreach(var action in new[]{AuditActions.StudentGroupViewed,AuditActions.StudentGroupCreated,AuditActions.StudentGroupUpdated,AuditActions.StudentGroupDeleted,AuditActions.StudentGuideViewed,AuditActions.StudentGuideCompleted})Assert.Contains(AuditCatalog.All,e=>e.Action==action&&e.Diagram.Contains("D05"));Assert.Equal(AuditActions.StudentGroupUpdated,AuditCatalog.RouteForReport("PUT","/api/student-groups/"+Guid.NewGuid()).Action);Assert.Equal(AuditActions.StudentGuideCompleted,AuditCatalog.RouteForReport("POST","/api/student-guide/complete").Action);}
 [Fact]public void Schema_uses_archival_foreign_keys_and_concurrency_instead_of_cascading_deletion(){
  using var db=new AppDb(new DbContextOptionsBuilder<AppDb>().UseNpgsql("Host=localhost;Database=unused;Username=unused;Password=unused").Options);
  var group=db.Model.FindEntityType(typeof(StudentGroup))!;Assert.True(group.FindProperty(nameof(StudentGroup.Revision))!.IsConcurrencyToken);Assert.Contains(group.GetIndexes(),i=>i.IsUnique&&i.GetFilter()=="\"DeletedAt\" IS NULL");
  foreach(var type in new[]{typeof(StudentGroup),typeof(StudentGroupMember),typeof(RoomGroupSelection),typeof(StudentGuideState)})Assert.All(db.Model.FindEntityType(type)!.GetForeignKeys(),fk=>Assert.Equal(DeleteBehavior.Restrict,fk.DeleteBehavior));
  var member=db.Model.FindEntityType(typeof(Member))!.FindProperty(nameof(Member.SelectedDirectly))!;Assert.Equal(true,member.GetDefaultValue());Assert.Equal(ValueGenerated.Never,member.ValueGenerated);
 }
}
