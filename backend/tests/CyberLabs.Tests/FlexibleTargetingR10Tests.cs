using CyberLabs.Api;
using CyberLabs.Api.Auditing;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
namespace CyberLabs.Tests;

public class FlexibleTargetingR10Tests {
 static User Actor(string role)=>new(){Role=role,Approval="Approved",Active=true};
 static readonly Guid First=Guid.Parse("2c0d6116-cd28-4c4d-b035-2107520961b1"),Second=Guid.Parse("26769fc3-26d4-4d4e-a3bc-89bd142c83b0");
 static ManualNotification Message(string kind)=>new(){ReplyKind=kind,Options=Json.Write(new List<NotificationChoice>{new(First,"الأول"),new(Second,"الثاني")})};
 [Theory][InlineData("SuperAdmin","Admin",true)][InlineData("SuperAdmin","Doctor",true)][InlineData("SuperAdmin","SuperAdmin",false)][InlineData("SuperAdmin","Student",false)][InlineData("Admin","Doctor",true)][InlineData("Admin","Admin",false)][InlineData("Admin","SuperAdmin",false)][InlineData("Admin","Student",false)][InlineData("Doctor","Doctor",false)][InlineData("Doctor","Student",false)][InlineData("Student","Doctor",false)]
 public void Explicit_granting_obeys_strict_role_hierarchy(string role,string target,bool allowed)=>Assert.Equal(allowed,StudentGroupRules.CanGrant(Actor(role),Actor(target)));
 [Theory][InlineData("Doctor",false,false)][InlineData("Doctor",true,true)][InlineData("Admin",false,false)][InlineData("Admin",true,true)][InlineData("SuperAdmin",false,true)][InlineData("SuperAdmin",true,true)][InlineData("Student",false,false)][InlineData("Student",true,false)][InlineData("Unknown",true,false)]
 public void Creation_is_opt_in_except_root_and_never_available_to_students(string role,bool grant,bool allowed)=>Assert.Equal(allowed,StudentGroupRules.CanCreate(Actor(role),grant));
 [Fact]public void A_new_permission_row_never_grants_automatically()=>Assert.False(new GroupCreationPermission().Enabled);
 [Fact]public void Legacy_coursework_and_room_contracts_remain_readable(){Assert.Null(new Coursework().AudienceId);var dto=new CourseworkDto("s","t","l","Report","i",DateTimeOffset.UtcNow,DateTimeOffset.UtcNow.AddDays(1),0,null);Assert.Null(dto.Targeting);Assert.Null(new RoomDto("room",true,[],[]).GroupRevisions);}
 [Theory][InlineData("Doctor")][InlineData("Admin")][InlineData("SuperAdmin")]
 public void Staff_can_view_and_select_even_a_higher_owners_group_without_editing_it(string role){var actor=Actor(role);var owner=Actor("SuperAdmin");Assert.True(StudentGroupRules.CanUse(actor,owner));Assert.Equal(role=="SuperAdmin",StudentGroupRules.CanManage(actor,owner));}
 [Fact]public void Snapshot_is_not_a_live_reference_to_a_mutable_group(){var group=new StudentGroup{Name="الأصل",Revision=1};var saved=new TargetGroupSnapshot(group.Id,group.Name,group.Revision,2);group.Name="تغير";group.Revision++;group.DeletedAt=DateTime.UtcNow;Assert.Equal("الأصل",saved.Name);Assert.Equal(1,saved.Revision);}
 [Theory][InlineData("None")][InlineData("FreeText")]
 public void No_response_and_free_text_do_not_invent_options(string kind)=>Assert.Empty(InteractiveNotificationRules.ValidateOptions(kind,[]));
 [Fact]public void True_false_choices_are_owned_by_server()=>Assert.Equal(new[]{"صح","خطأ"},InteractiveNotificationRules.ValidateOptions("TrueFalse",null));
 [Theory][InlineData("None")][InlineData("TrueFalse")][InlineData("FreeText")]
 public void Client_cannot_override_nonchoice_options(string kind)=>Assert.Throws<DomainError>(()=>InteractiveNotificationRules.ValidateOptions(kind,["injected"]));
 [Theory][InlineData("SingleChoice")][InlineData("MultipleChoice")]
 public void Choice_configuration_requires_two_to_ten_distinct_bounded_labels(string kind){Assert.Throws<DomainError>(()=>InteractiveNotificationRules.ValidateOptions(kind,["one"]));Assert.Throws<DomainError>(()=>InteractiveNotificationRules.ValidateOptions(kind,Enumerable.Range(0,11).Select(i=>i.ToString()).ToList()));Assert.Throws<DomainError>(()=>InteractiveNotificationRules.ValidateOptions(kind,[" A ","Ａ"]));Assert.Throws<DomainError>(()=>InteractiveNotificationRules.ValidateOptions(kind,["one",new string('a',201)]));Assert.Equal(new[]{"أول خيار","ثان"},InteractiveNotificationRules.ValidateOptions(kind,[" أول   خيار ","ثان"]));}
 [Theory][InlineData("")][InlineData("System")][InlineData("Grade")][InlineData("unknown")]
 public void Unknown_reply_types_are_rejected(string kind)=>Assert.Throws<DomainError>(()=>InteractiveNotificationRules.ValidateOptions(kind,[]));
 [Fact]public void Manual_type_icons_never_include_the_reserved_system_icon()=>Assert.DoesNotContain("system",InteractiveNotificationRules.Icons);
 [Fact]public void No_reply_notice_rejects_an_attempted_reply()=>Assert.Equal("REPLY_NOT_REQUESTED",Assert.Throws<DomainError>(()=>InteractiveNotificationRules.ValidateReply(Message("None"),new([First],"",true))).Code);
 [Theory][InlineData("TrueFalse")][InlineData("SingleChoice")][InlineData("MultipleChoice")][InlineData("FreeText")]
 public void Every_reply_requires_explicit_final_confirmation(string kind)=>Assert.Equal("FINAL_CONFIRMATION_REQUIRED",Assert.Throws<DomainError>(()=>InteractiveNotificationRules.ValidateReply(Message(kind),new([First],"text",false))).Code);
 [Theory][InlineData("TrueFalse")][InlineData("SingleChoice")]
 public void Exactly_one_known_option_is_required(string kind){var m=Message(kind);Assert.Throws<DomainError>(()=>InteractiveNotificationRules.ValidateReply(m,new([],"",true)));Assert.Throws<DomainError>(()=>InteractiveNotificationRules.ValidateReply(m,new([First,Second],"",true)));Assert.Equal(new[]{First},InteractiveNotificationRules.ValidateReply(m,new([First],null,true)).SelectedOptionIds);}
 [Fact]public void Multiple_choice_accepts_a_nonempty_set_without_grading(){var r=InteractiveNotificationRules.ValidateReply(Message("MultipleChoice"),new([Second,First],"",true));Assert.Equal(new[]{First,Second}.Order(),r.SelectedOptionIds);Assert.DoesNotContain(typeof(ValidatedNotificationReply).GetProperties(),p=>p.Name is "Correct" or "Points" or "Grade");}
 [Theory][InlineData("TrueFalse")][InlineData("SingleChoice")][InlineData("MultipleChoice")]
 public void Duplicates_unknown_ids_and_mixed_text_cannot_be_replies(string kind){var m=Message(kind);Assert.Throws<DomainError>(()=>InteractiveNotificationRules.ValidateReply(m,new([First,First],"",true)));Assert.Throws<DomainError>(()=>InteractiveNotificationRules.ValidateReply(m,new([Guid.NewGuid()],"",true)));Assert.Throws<DomainError>(()=>InteractiveNotificationRules.ValidateReply(m,new([Guid.Empty],"",true)));Assert.Throws<DomainError>(()=>InteractiveNotificationRules.ValidateReply(m,new([First],"extra",true)));}
 [Fact]public void Free_text_has_bounds_and_cannot_smuggle_choice_ids(){var m=Message("FreeText");Assert.Equal("جواب",InteractiveNotificationRules.ValidateReply(m,new([]," جواب ",true)).Text);Assert.Throws<DomainError>(()=>InteractiveNotificationRules.ValidateReply(m,new([First],"جواب",true)));Assert.Throws<DomainError>(()=>InteractiveNotificationRules.ValidateReply(m,new([]," ",true)));Assert.Throws<DomainError>(()=>InteractiveNotificationRules.ValidateReply(m,new([],new string('x',5001),true)));}
 [Fact]public void Free_text_is_plain_content_not_server_executed_markup()=>Assert.Equal("<script>literal</script>",InteractiveNotificationRules.ValidateReply(Message("FreeText"),new([],"<script>literal</script>",true)).Text);
 [Fact]public void Same_final_reply_replay_is_idempotent_but_different_payload_is_not(){var previous=new ManualNotificationRecipient{RespondedAt=DateTime.UtcNow,SelectedOptions=Json.Write(new[]{Second,First})};Assert.True(InteractiveNotificationRules.SameReply(previous,new([First,Second],"")));Assert.False(InteractiveNotificationRules.SameReply(previous,new([First],"")));Assert.False(InteractiveNotificationRules.SameReply(previous,new([First,Second],"changed")));}
 [Theory][InlineData(null)][InlineData("")][InlineData(" ")][InlineData("a\0b")]
 public void Required_manual_text_rejects_missing_or_control_content(string? value)=>Assert.Throws<DomainError>(()=>InteractiveNotificationRules.Text(value,1,100,"test"));
 [Fact]public void Manual_text_retains_legitimate_linebreaks()=>Assert.Equal("سطر\nسطر",InteractiveNotificationRules.Text(" سطر\nسطر ",1,100,"test"));
 [Fact]public void New_routes_have_specific_audit_actions_without_reply_text(){Assert.Equal(AuditActions.GroupCreationPermissionChanged,AuditCatalog.RouteForReport("PUT","/api/student-group-permissions/"+Guid.NewGuid()).Action);Assert.Equal(AuditActions.TargetAudiencePreviewed,AuditCatalog.RouteForReport("POST","/api/targeting/preview").Action);Assert.Equal(AuditActions.ManualNotificationReplied,AuditCatalog.RouteForReport("POST","/api/manual-notifications/"+Guid.NewGuid()+"/reply").Action);Assert.Equal(AuditActions.ManualNotificationSent,AuditCatalog.RouteForReport("POST","/api/manual-notifications").Action);Assert.Equal(AuditActions.NotificationCategoryChanged,AuditCatalog.RouteForReport("PUT","/api/manual-notifications/types/"+Guid.NewGuid()).Action);}
 [Fact]public void Schema_preserves_legacy_and_enforces_unique_recipients_and_request_ids(){
  using var db=new AppDb(new DbContextOptionsBuilder<AppDb>().UseNpgsql("Host=localhost;Database=unused;Username=unused;Password=unused").Options);
  Assert.True(db.Model.FindEntityType(typeof(Coursework))!.FindProperty(nameof(Coursework.AudienceId))!.IsNullable);
  Assert.True(db.Model.FindEntityType(typeof(GroupCreationPermission))!.FindProperty(nameof(GroupCreationPermission.Revision))!.IsConcurrencyToken);
  Assert.Equal(new[]{"AudienceId","StudentId"},db.Model.FindEntityType(typeof(TargetAudienceMember))!.FindPrimaryKey()!.Properties.Select(p=>p.Name));
  Assert.Equal(new[]{"NotificationId","StudentId"},db.Model.FindEntityType(typeof(ManualNotificationRecipient))!.FindPrimaryKey()!.Properties.Select(p=>p.Name));
  Assert.Contains(db.Model.FindEntityType(typeof(ManualNotification))!.GetIndexes(),i=>i.IsUnique&&i.Properties.Select(p=>p.Name).SequenceEqual(new[]{"SenderId","RequestId"}));
  foreach(var type in new[]{typeof(GroupCreationPermission),typeof(TargetAudience),typeof(TargetAudienceGroup),typeof(TargetAudienceMember),typeof(ManualNotification),typeof(ManualNotificationRecipient),typeof(NotificationCategory)})Assert.All(db.Model.FindEntityType(type)!.GetForeignKeys(),fk=>Assert.Equal(DeleteBehavior.Restrict,fk.DeleteBehavior));
  Assert.Equal(5000,db.Model.FindEntityType(typeof(ManualNotificationRecipient))!.FindProperty(nameof(ManualNotificationRecipient.ReplyText))!.GetMaxLength());
 }
}
