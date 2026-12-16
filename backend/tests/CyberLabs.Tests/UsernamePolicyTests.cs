using CyberLabs.Api;
using CyberLabs.Domain;
namespace CyberLabs.Tests;
public class UsernamePolicyTests {
 [Theory][InlineData("")][InlineData("ab")][InlineData("abcd")][InlineData("ab-")][InlineData("ابج")][InlineData("abcdefghijklmnopqrstuvwxyz123456")]
 public void Invalid_usernames_are_rejected(string username)=>Assert.Throws<DomainError>(()=>Security.Username(username));
 [Theory][InlineData("abc")][InlineData("a_2")][InlineData("A19")]
 public void Exactly_three_supported_characters_are_valid(string username)=>Security.Username(username);
 [Fact] public void Administrative_account_creation_rejects_four_characters(){
  var dto=new CreateAccountDto("abcd","طالب تجريبي","Student","ValidPassword123!","ValidPassword123!","ACA2026",1,Email:"test@example.invalid");
  Assert.Throws<DomainError>(()=>AccountProvisioning.Prepare(new User{Role="Admin"},dto));
 }
 [Fact] public void Existing_long_username_may_remain_when_editing_other_details(){Security.UsernameForEdit("old_user","old_user");Security.UsernameForEdit("old_user","OLD_USER");}
 [Fact] public void Editing_username_enforces_new_policy(){Assert.Throws<DomainError>(()=>Security.UsernameForEdit("old_user","abcd"));Security.UsernameForEdit("old_user","xyz");}
}
