using CyberLabs.Api;
using CyberLabs.Domain;
using Microsoft.Extensions.Configuration;
namespace CyberLabs.Tests;
public class SimulationRuntimeAvailabilityTests {
 static IConfiguration Config(bool enabled)=>new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{{"Simulation:ExternalStudentRuntime",enabled.ToString()}}).Build();
 static SimActivity External()=>new(){External=new ExternalSimulationPackage()};
 [Fact] public void ExternalAssessmentAndTrainingAreBlockedUntilRuntimeIsEnabled(){
  var assessment=new Definition{FinalTest=new Section{Type="Practical",Simulation=External()}};
  var training=new Definition{Modules=[new Module{Sections=[new Section{Type="Explanation",Blocks=[new ContentBlock{Kind="Simulation",Simulation=External()}]}]}]};
  foreach(var definition in new[]{assessment,training}){
   Assert.True(SimulationRuntimeAvailability.ContainsExternal(definition));
   var error=Assert.Throws<DomainError>(()=>SimulationRuntimeAvailability.RequireAvailable(definition,Config(false)));Assert.Equal("EXTERNAL_SIMULATION_NOT_READY",error.Code);Assert.Equal(409,error.Status);
   SimulationRuntimeAvailability.RequireAvailable(definition,Config(true));
  }
 }
 [Theory]
 [InlineData(true,false)]
 [InlineData(false,true)]
 public void ProductionLockOverridesEnabledSetting(bool production,bool expected){
  var configuration=new ConfigurationManager();configuration.AddInMemoryCollection(new Dictionary<string,string?>{{"Simulation:ExternalStudentRuntime","true"}});
  SimulationRuntimeAvailability.EnforceProductionLock(configuration,production);
  Assert.Equal(expected,configuration.GetValue<bool>("Simulation:ExternalStudentRuntime"));
  var definition=new Definition{FinalTest=new Section{Type="Practical",Simulation=External()}};
  if(production)Assert.Throws<DomainError>(()=>SimulationRuntimeAvailability.RequireAvailable(definition,configuration));else SimulationRuntimeAvailability.RequireAvailable(definition,configuration);
 }
 [Fact] public void ExistingSimulatorsAndUnrelatedBlocksRemainAvailable(){
  var d=new Definition{Modules=[new Module{Sections=[new Section{Type="Explanation",Blocks=[new ContentBlock{Kind="Simulation",Simulation=SimulationTemplates.Create("Linux")},new ContentBlock{Kind="Text",Simulation=External()}]}]}]};
  Assert.False(SimulationRuntimeAvailability.ContainsExternal(d));SimulationRuntimeAvailability.RequireAvailable(d,Config(false));
 }
}
