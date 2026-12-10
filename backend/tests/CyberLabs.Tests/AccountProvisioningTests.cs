using CyberLabs.Api;
using CyberLabs.Domain;
using Microsoft.AspNetCore.Identity;
namespace CyberLabs.Tests;
public class AccountProvisioningTests {
 const string Password="TemporaryStrong2026!";
 static CreateAccountDto Student=>new("Student_One","طالب جديد","Student",Password,Password," aca_2026 ",2,Email:"student@example.invalid");
 [Theory]
 [InlineData("SuperAdmin","Student",true)][InlineData("SuperAdmin","Admin",true)][InlineData("SuperAdmin","Doctor",true)]
 [InlineData("Admin","Student",true)][InlineData("Admin","Doctor",true)][InlineData("Admin","Admin",false)]
 [InlineData("SuperAdmin","SuperAdmin",false)][InlineData("Admin","SuperAdmin",false)]
 [InlineData("Doctor","Student",false)][InlineData("Student","Student",false)][InlineData("","Doctor",false)]
 [InlineData("SuperAdmin","Unknown",false)]
 public void Role_matrix(string actor,string target,bool expected)=>Assert.Equal(expected,AccountProvisioning.CanCreate(actor,target));
 [Fact] public void Student_is_approved_but_requires_password_change_and_has_no_catalog_rights(){var u=AccountProvisioning.Prepare(new(){Role="Admin"},Student);Assert.Equal("student_one",u.Username);Assert.Equal("ACA_2026",u.UniversityId);Assert.Equal(2,u.AcademicYear);Assert.Equal("Approved",u.Approval);Assert.True(u.Active&&u.MustChangePassword);Assert.False(u.Catalog);Assert.NotEqual(Password,u.PasswordHash);Assert.Equal(PasswordVerificationResult.Success,Security.Hasher.VerifyHashedPassword(u,u.PasswordHash,Password));}
 [Theory][InlineData(null,2)][InlineData("A",2)][InlineData("ACA",null)][InlineData("ACA",0)][InlineData("ACA",9)]
 public void Student_academic_identity_required(string? id,int? year)=>Assert.Throws<DomainError>(()=>AccountProvisioning.Prepare(new(){Role="Admin"},Student with{UniversityId=id,AcademicYear=year}));
 [Fact] public void Admin_cannot_create_admin_even_with_valid_fields(){var e=Assert.Throws<DomainError>(()=>AccountProvisioning.Prepare(new(){Role="Admin"},Student with{Role="Admin",UniversityId=null,AcademicYear=null}));Assert.Equal(403,e.Status);}
 [Fact] public void Staff_has_no_student_identity(){var u=AccountProvisioning.Prepare(new(){Role="Admin"},Student with{Role="Doctor",UniversityId=null,AcademicYear=null});Assert.Equal("Doctor",u.Role);Assert.Null(u.UniversityId);Assert.True(u.MustChangePassword);}
 [Fact] public void Password_confirmation_is_checked()=>Assert.Throws<DomainError>(()=>AccountProvisioning.Prepare(new(){Role="SuperAdmin"},Student with{ConfirmPassword="different"}));
 [Fact] public void Staff_cannot_sneak_in_academic_id()=>Assert.Throws<DomainError>(()=>AccountProvisioning.Prepare(new(){Role="SuperAdmin"},Student with{Role="Doctor"}));
}
