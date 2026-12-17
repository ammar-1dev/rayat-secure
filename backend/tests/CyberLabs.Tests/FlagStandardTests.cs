using CyberLabs.Domain;
using Xunit;
namespace CyberLabs.Tests;
public class FlagStandardTests {
 [Fact] public void UsesDefaultOrConfiguredPrefix() {
  Assert.Equal("rayat{network_access_42}",FlagStandard.Compose(null,"network_access_42"));
  Assert.Equal("Acme_1{network_access_42}",FlagStandard.Compose("Acme_1","network_access_42"));
  Assert.Equal("rayat",FlagStandard.PrefixOrDefault("  "));
 }
 [Theory] [InlineData("a-b")] [InlineData("عربي")] [InlineData("a{b}")] [InlineData("a b")]
 public void RejectsInvalidPrefixes(string prefix) => Assert.Throws<ArgumentException>(()=>FlagStandard.Compose(prefix,"secret"));
 [Theory] [InlineData("")] [InlineData("a{b}")] [InlineData("a\nb")]
 public void RejectsInvalidPayload(string payload) => Assert.Throws<ArgumentException>(()=>FlagStandard.Compose("rayat",payload));
 [Fact] public void ManagedFlagsKeepLegacyAndBindPrefixToSession() {
  var session=Guid.NewGuid();var item=Guid.NewGuid();var secret=new string('x',64);
  var old=ManagedRules.PersonalFlag(secret,session,item);var newer=ManagedRules.PersonalFlag(secret,session,item,"acme");
  Assert.StartsWith("RayatSecure{",old);Assert.StartsWith("acme{",newer);Assert.Equal(old[(old.IndexOf('{'))..],newer[(newer.IndexOf('{'))..]);
  Assert.NotEqual(newer,ManagedRules.PersonalFlag(secret,Guid.NewGuid(),item,"acme"));
 }
 [Fact] public void SimulationSecondaryFlagRespectsSessionPrefixAndLegacyReset() {
  var old=CustomEngine.FlagValue("RAYAT{old-session-secret}","FLAG2");
  Assert.Equal(old,CustomEngine.FlagValue("RAYAT{old-session-secret}","FLAG2"));
  Assert.StartsWith("RAYAT{",old);Assert.StartsWith("acme{",CustomEngine.FlagValue("acme{new-session-secret}","FLAG2"));
 }
}
