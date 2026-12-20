using CyberLabs.Domain;
namespace CyberLabs.Tests;
public class ExternalTrainingValidationTests {
 static ExternalSimulationPackage Package()=>ExternalSimulationPackageReader.Read("""{"format":2,"type":"RayatSecure-ExternalSimulation","key":"demo","version":"1","name":"Demo","html":"<main>Demo</main>","fields":[{"id":"answer","kind":"text","initial":"","maxLength":100}],"rules":[{"id":"g","title":"Goal","field":"answer","kind":"equals","expected":"ready","minimumPercent":100}]}""");
 [Fact] public void RejectExternalTrainingThatDoesNotDeclareFlagFreeBeforePublishing(){
  var activity=SimulationTemplates.Create("Linux");activity.External=Package();activity.FlagFreeTraining=false;
  var section=new Section{Type="Explanation",Title="Training",Blocks=[new ContentBlock{Kind="Simulation",Simulation=activity}]};var definition=new Definition{Modules=[new Module{Name="Module",Sections=[section]}]};var lab=new Lab{Name="Lab",Kind="Mixed"};
  Assert.Contains(Rules.Validate(lab,definition,false),e=>e.Contains("التدريب بالمحاكاة الخارجية يجب أن يكون بلا فلاغات"));
  activity.FlagFreeTraining=true;Assert.DoesNotContain(Rules.Validate(lab,definition,false),e=>e.Contains("التدريب بالمحاكاة الخارجية يجب أن يكون بلا فلاغات"));
 }
 [Fact] public void PracticalAssessmentDoesNotRequireTrainingFlag(){
  var activity=SimulationTemplates.Create("Linux");activity.External=Package();activity.FlagFreeTraining=false;
  var lab=new Lab{Name="Exam",Kind="Exam"};var definition=new Definition{FinalTest=new Section{Type="Practical",Title="Practical",Simulation=activity}};
  Assert.DoesNotContain(Rules.Validate(lab,definition,false),e=>e.Contains("التدريب بالمحاكاة الخارجية يجب أن يكون بلا فلاغات"));
 }
 [Fact] public void ExternalTrainingThresholdIsBoundedAndLegacyDefaultsToAllGoals(){
  var activity=SimulationTemplates.Create("Linux");activity.External=Package();
  Assert.Equal(100,activity.ExternalTrainingPassPercentage);Assert.False(CyberLabs.Api.SimulationService.TrainingPassed(activity,99));
  activity.ExternalTrainingPassPercentage=50;Assert.True(CyberLabs.Api.SimulationService.TrainingPassed(activity,50));Assert.False(CyberLabs.Api.SimulationService.TrainingPassed(activity,49.99m));
  activity.ExternalTrainingPassPercentage=100.01m;Assert.Contains(SimRules.Validate(activity),e=>e.Contains("نسبة نجاح التدريب الخارجي"));
  activity.ExternalTrainingPassPercentage=1.001m;Assert.Contains(SimRules.Validate(activity),e=>e.Contains("نسبة نجاح التدريب الخارجي"));
  activity.External=null;activity.ExternalTrainingPassPercentage=50;Assert.False(CyberLabs.Api.SimulationService.TrainingPassed(activity,99));
  var legacy=Json.Read<SimActivity>("{}");Assert.Equal(100,legacy.ExternalTrainingPassPercentage);
 }
}
