using CyberLabs.Api;
using CyberLabs.Domain;
namespace CyberLabs.Tests;
public class ExternalStudentSimulationTests {
 static SimActivity Activity()=>new(){FlagFreeTraining=true,External=ExternalSimulationPackageReader.Read("""{"format":2,"type":"RayatSecure-ExternalSimulation","key":"demo","version":"1","name":"Demo","html":"<main>Demo</main>","fields":[{"id":"answer","kind":"text","initial":"","maxLength":100}],"rules":[{"id":"goal","title":"Goal","field":"answer","kind":"equals","expected":"PRIVATE_REFERENCE","minimumPercent":100}]}""")};
 [Fact] public void ActivityPublicProjectionDoesNotIncludeReference(){var a=Activity();SimulationService.Check(a);Assert.DoesNotContain("PRIVATE_REFERENCE",Json.Write(SimulationService.Public(a)));}
 [Fact] public void ExternalInitialStateNeverInjectsGeneratedFlagsAndGradesOnServer(){var a=Activity();var state=SimulationService.CreateState(a,"platform{test}");Assert.Equal("",state.Flag);Assert.Empty(state.Flags);Assert.Equal(0m,SimulationService.Percentage(a,state));state.ExternalValues["answer"]="PRIVATE_REFERENCE";state.ExternalGrade=ExternalSimulationGrader.Grade(a.External!,state.ExternalValues);Assert.Equal(100m,SimulationService.Percentage(a,state));}
 [Fact] public void InvalidExternalDefinitionAndTimingAreRejected(){var a=Activity();a.Minutes=0;Assert.NotEmpty(SimRules.Validate(a));a.Minutes=1;a.External!.Rules[0].Field="missing";Assert.NotEmpty(SimRules.Validate(a));}
 [Fact] public void FieldBatchAllowsFullSizeCodeAndEnforcesResourceLimits(){
  Assert.True(SimulationEndpoints.ValidExternalFieldBatch(new Dictionary<string,string>{{new string('a',64),new string('x',4000)}}));
  Assert.False(SimulationEndpoints.ValidExternalFieldBatch(new Dictionary<string,string>{{"code",new string('x',4001)}}));
  Assert.False(SimulationEndpoints.ValidExternalFieldBatch(new Dictionary<string,string>{{"a",new string('x',4000)},{"b",new string('x',4000)},{"c",new string('x',200)}}));
  Assert.False(SimulationEndpoints.ValidExternalFieldBatch(new Dictionary<string,string>()));
  Assert.False(SimulationEndpoints.ValidExternalFieldBatch(null));
 }
}
