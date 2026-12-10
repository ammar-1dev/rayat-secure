using CyberLabs.Api;
using CyberLabs.Domain;
namespace CyberLabs.Tests;
public class StudentProfileR7Tests {
 static User Student=>new(){FullName="طالب معتمد",Role="Student",Approval="Approved",Email="old@example.invalid",Username="approved_student",UniversityId="R7_OLD",AcademicYear=2};
 [Theory][InlineData("Student","Approved",true)][InlineData("Student","Pending",false)][InlineData("Student","Rejected",false)][InlineData("Admin","Approved",false)][InlineData("Doctor","Approved",false)][InlineData("SuperAdmin","Approved",false)]
 public void Only_approved_student_self_identity_is_locked(string role,string approval,bool expected)=>Assert.Equal(expected,StudentProfilePolicy.Locked(new(){Role=role,Approval=approval}));
 [Fact]public void Approved_student_cannot_rename_self(){var u=Student;var e=Assert.Throws<DomainError>(()=>StudentProfilePolicy.RequireSelfProfile(u,new("اسم مزور",null,null)));Assert.Equal(403,e.Status);Assert.Equal("STUDENT_PROFILE_LOCKED",e.Code);Assert.Equal("طالب معتمد",u.FullName);}
 [Fact]public void Approved_student_cannot_clear_existing_avatar(){var u=Student;u.AvatarAssetId=Guid.NewGuid();Assert.Throws<DomainError>(()=>StudentProfilePolicy.RequireSelfProfile(u,new(u.FullName,null,null)));}
 [Fact]public void Student_cannot_set_or_replace_avatar(){var u=Student;Assert.Throws<DomainError>(()=>StudentProfilePolicy.RequireSelfProfile(u,new(u.FullName,Guid.NewGuid(),null)));}
 [Fact]public void Unchanged_legacy_payload_can_still_select_background(){var u=Student;u.AvatarAssetId=Guid.NewGuid();StudentProfilePolicy.RequireSelfProfile(u,new(u.FullName,u.AvatarAssetId,Guid.NewGuid()));Assert.Equal("طالب معتمد",u.FullName);}
 [Fact]public void Background_only_payload_does_not_contain_any_identity_fields(){var serialized=Json.Write(new ProfileBackgroundDto(Guid.NewGuid()));Assert.DoesNotContain("fullName",serialized);Assert.DoesNotContain("email",serialized);Assert.DoesNotContain("avatar",serialized);Assert.DoesNotContain("username",serialized);}
 [Fact]public void Approved_student_identity_requests_are_rejected()=>Assert.Equal("STUDENT_PROFILE_LOCKED",Assert.Throws<DomainError>(()=>StudentProfilePolicy.RequireIdentityRequest(Student)).Code);
 [Theory][InlineData("Avatar")][InlineData("Background")]
 public void Student_cannot_upload_personal_media(string purpose)=>Assert.Equal("STUDENT_MEDIA_UPLOAD_FORBIDDEN",Assert.Throws<DomainError>(()=>StudentProfilePolicy.RequirePersonalUpload(Student,purpose)).Code);
 [Theory][InlineData("Student","Pending")][InlineData("Student","Rejected")][InlineData("Student","Approved")]
 public void Student_media_restriction_cannot_be_bypassed_by_approval_state(string role,string state)=>Assert.Throws<DomainError>(()=>StudentProfilePolicy.RequirePersonalUpload(new(){Role=role,Approval=state},"Avatar"));
 [Theory][InlineData("Admin","Avatar")][InlineData("Admin","Background")][InlineData("SuperAdmin","Background")][InlineData("Doctor","Avatar")]
 public void Staff_reaches_existing_authorization_without_new_self_service_restriction(string role,string purpose)=>StudentProfilePolicy.RequirePersonalUpload(new(){Role=role},purpose);
 [Theory][InlineData("Image")][InlineData("Video")][InlineData("TaskZip")][InlineData("TaskTemplate")]
 public void Not_a_blanket_file_ban(string purpose)=>StudentProfilePolicy.RequirePersonalUpload(Student,purpose);
 [Fact]public void Pending_student_policy_does_not_claim_approval_lock(){var u=Student;u.Approval="Pending";StudentProfilePolicy.RequireSelfProfile(u,new("تصحيح قبل الاعتماد",null,null));}
 [Fact]public void Identity_fields_cannot_be_smuggled_through_legacy_profile_route(){var u=Student;foreach(var dto in new[]{new ProfileDto(u.FullName,null,null,Username:"new_user"),new ProfileDto(u.FullName,null,null,Email:"new@example.invalid"),new ProfileDto(u.FullName,null,null,UniversityId:"NEW_ID"),new ProfileDto(u.FullName,null,null,AcademicYear:4),new ProfileDto(u.FullName,null,null,StudyProgram:"Diploma")})Assert.Throws<DomainError>(()=>StudentProfilePolicy.RequireSelfProfile(u,dto));}
 [Theory][InlineData(null)][InlineData("")][InlineData("   ")]public void Malformed_names_cannot_bypass_approved_profile_lock_or_crash_it(string? fullName){var u=Student;var e=Assert.Throws<DomainError>(()=>StudentProfilePolicy.RequireSelfProfile(u,new(fullName!,null,null)));Assert.Equal("STUDENT_PROFILE_LOCKED",e.Code);Assert.Equal(403,e.Status);}
 [Fact]public void Background_only_contract_rejects_unknown_identity_fields()=>Assert.Throws<System.Text.Json.JsonException>(()=>Json.Read<ProfileBackgroundDto>("{\"backgroundId\":null,\"fullName\":\"not permitted\"}"));
 [Fact]public void Staff_profile_name_remains_editable(){var u=new User{Role="Admin",FullName="مشرف"};StudentProfilePolicy.RequireSelfProfile(u,new("اسم المشرف الجديد",null,null));}
}
