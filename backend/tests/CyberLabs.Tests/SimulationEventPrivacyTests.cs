using CyberLabs.Domain;
namespace CyberLabs.Tests;
public class SimulationEventPrivacyTests {
 [Fact] public void GeneratedFlagsAreRedactedFromCommandsOutputAndStructuredFields(){
  var state=new SimState{Flag="platform{abc}",RewardFlag="platform{reward}",Flags=new(){["ONE"]="platform{abcd}"}};
  Assert.Equal("cat [محجوب] [محجوب]",SimulationEventPrivacy.RedactKnownFlags("cat platform{abcd} platform{abc}",state));
  Assert.Equal("[محجوب]",SimulationEventPrivacy.RedactKnownFlags("platform{reward}",state));
  var fields=new Dictionary<string,string>{{"answer","value platform{abc}"},{"code","literal \\\"quoted\\\""}};
  var result=System.Text.Json.JsonDocument.Parse(SimulationEventPrivacy.Input("Fields","","",fields,state));
  Assert.Equal("value [محجوب]",result.RootElement.GetProperty("answer").GetString());
  Assert.Equal(fields["code"],result.RootElement.GetProperty("code").GetString());
 }
 [Fact] public void AnySubmittedValueIsNotDuplicatedInTheArchive(){
  var state=new SimState();Assert.Equal(SimulationEventPrivacy.Hidden,SimulationEventPrivacy.Input("Submit","","some entered value",null,state));
  Assert.Equal("",SimulationEventPrivacy.Input("Submit","","",null,state));
  Assert.Equal("pwd",SimulationEventPrivacy.Input("Command","pwd","",null,state));
 }
}
