using CyberLabs.Api;
using CyberLabs.Domain;
namespace CyberLabs.Tests;
public class UsernamePolicyTests {
 [Theory][InlineData("")][InlineData("ab")][InlineData("abc")][InlineData("ab-1")][InlineData("ابجد")][InlineData("abcdefghijklmnopqrstuvwxyz1234567")]
 public void Invalid_usernames_are_rejected(string username)=>Assert.Throws<DomainError>(()=>Security.Username(username));
 [Theory][InlineData("abcd")][InlineData("a_12")][InlineData("abcdefghijklmnopqrstuvwxyz123456")]
 public void Four_to_thirty_two_supported_characters_are_valid(string username)=>Security.Username(username);
 [Fact] public void Administrative_account_creation_rejects_three_characters(){
  var dto=new CreateAccountDto("abc","طالب تجريبي","Student","ValidPassword123!","ValidPassword123!","ACA2026",1,Email:"test@example.invalid");
  Assert.Throws<DomainError>(()=>AccountProvisioning.Prepare(new User{Role="Admin"},dto));
 }
 [Fact] public void Existing_short_username_may_remain_when_editing_other_details(){Security.UsernameForEdit("abc","abc");Security.UsernameForEdit("abc","ABC");}
 [Fact] public void Editing_username_enforces_new_policy(){Assert.Throws<DomainError>(()=>Security.UsernameForEdit("abc","xyz"));Security.UsernameForEdit("abc","valid_name");}
}
