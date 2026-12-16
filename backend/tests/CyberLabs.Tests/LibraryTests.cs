using CyberLabs.Api;
using CyberLabs.Domain;
namespace CyberLabs.Tests;
public class LibraryTests {
 [Theory][InlineData("file.zip")][InlineData("file.RAR")][InlineData("file.7z")][InlineData("file.tar")][InlineData("file.tar.gz")][InlineData("file.tgz")]
 public void Library_accepts_declared_formats_at_five_GiB(string name)=>LibraryEndpoints.ValidateName(name,5L*1024*1024*1024);
 [Theory][InlineData("../x.zip")][InlineData("C:\\x.zip")][InlineData("x.zip.exe")][InlineData("x.txt")][InlineData("x\n.zip")]
 public void Library_rejects_unsafe_names_or_unlisted_extensions(string name)=>Assert.Throws<DomainError>(()=>LibraryEndpoints.ValidateName(name,40));
 [Fact] public void Library_rejects_over_five_GiB()=>Assert.Throws<DomainError>(()=>LibraryEndpoints.ValidateName("f.zip",LibraryEndpoints.MaxBytes+1));
 [Fact] public void Library_rejects_empty_file()=>Assert.Throws<DomainError>(()=>LibraryEndpoints.ValidateName("f.zip",0));
 [Theory][InlineData("f.zip","504B0304")][InlineData("f.zip","504B0506")][InlineData("f.rar","526172211A0700")][InlineData("f.rar","526172211A070100")][InlineData("f.7z","377ABCAF271C")][InlineData("f.tar.gz","1F8B08")][InlineData("f.tgz","1F8B08")]
 public void Library_recognizes_signatures_without_claiming_complete_archive_validation(string name,string signature)=>LibraryEndpoints.ValidateSignature(name,Convert.FromHexString(signature));
 [Fact] public void Tar_checks_ustar(){var bytes=new byte[512];System.Text.Encoding.ASCII.GetBytes("ustar").CopyTo(bytes,257);LibraryEndpoints.ValidateSignature("f.tar",bytes);}
 [Theory][InlineData("f.zip")][InlineData("f.rar")][InlineData("f.7z")][InlineData("f.tar")][InlineData("f.tar.gz")]
 public void Fake_archive_rejected(string name)=>Assert.Throws<DomainError>(()=>LibraryEndpoints.ValidateSignature(name,new byte[512]));
 [Theory][InlineData("https://ctf.example/challenge?id=7")][InlineData("http://192.168.1.50:8080/ctf")]
 public void External_task_can_navigate_http_sites_without_server_fetch(string url)=>Assert.True(LinkSafety.Valid(url));
 [Theory][InlineData("javascript:alert(1)")][InlineData("data:text/html,hello")][InlineData("//host/path")][InlineData("https://user:pass@host/path")][InlineData("https://host\\other/path")][InlineData("https://host/a b")][InlineData("https://host/\n")][InlineData("")]
 public void External_task_rejects_unsafe_URL(string url)=>Assert.False(LinkSafety.Valid(url));
 [Fact] public void Public_task_never_exposes_link_pool_or_flags(){var s=new Section{Type="Task",TaskMode="LinkPool",TaskVariants=[new(){Url="https://secret-pool.example",FlagHash="DO_NOT_RETURN"}]};var json=Json.Write(PlayEndpoints.PublicSection(s));Assert.DoesNotContain("secret-pool",json);Assert.DoesNotContain("DO_NOT_RETURN",json);Assert.DoesNotContain("taskVariants",json);Assert.Contains("LinkPool",json);}
 [Theory][InlineData("SuperAdmin",true)][InlineData("Admin",true)][InlineData("Doctor",true)][InlineData("Student",false)]
 public void Library_management_roles(string role,bool expected)=>Assert.Equal(expected,LibraryEndpoints.Staff(new User{Role=role}));
 [Theory][InlineData("SuperAdmin","Admin",true)][InlineData("SuperAdmin","Doctor",true)][InlineData("Admin","Doctor",true)][InlineData("Admin","Admin",false)][InlineData("Doctor","Admin",false)][InlineData("Doctor","Student",false)]
 public void Library_permissions_can_only_be_delegated_down_the_staff_hierarchy(string grantor,string target,bool expected)=>Assert.Equal(expected,LibraryEndpoints.CanGrant(new User{Role=grantor},new User{Role=target}));
 [Theory][InlineData("SuperAdmin",false,true)][InlineData("Admin",false,false)][InlineData("Admin",true,true)][InlineData("Doctor",false,false)][InlineData("Doctor",true,true)][InlineData("Student",true,false)]
 public void Library_contribution_requires_an_explicit_staff_grant_except_for_owner(string role,bool granted,bool expected)=>Assert.Equal(expected,LibraryEndpoints.CanContribute(new User{Role=role},granted));
 [Theory][InlineData("SuperAdmin",false,true)][InlineData("Admin",false,false)][InlineData("Admin",true,true)][InlineData("Doctor",false,false)][InlineData("Doctor",true,true)][InlineData("Student",true,false)]
 public void Direct_category_creation_requires_owner_or_owner_granted_staff_permission(string role,bool granted,bool expected)=>Assert.Equal(expected,LibraryEndpoints.CanCreateCategories(new User{Role=role},granted));
 [Theory][InlineData("SuperAdmin",false,true)][InlineData("Admin",false,false)][InlineData("Admin",true,true)][InlineData("Doctor",false,false)][InlineData("Doctor",true,true)][InlineData("Student",true,false)]
 public void Direct_publication_requires_a_staff_grant_except_owner(string role,bool granted,bool expected)=>Assert.Equal(expected,LibraryEndpoints.CanPublishWithoutReview(new User{Role=role},granted));
}
