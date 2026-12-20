using CyberLabs.Domain;
namespace CyberLabs.Tests;
public class ExternalRouterExampleTests {
 [Fact] public void ExamplePackageIsValidFlagFreeAndGradesItsDocumentedGoals(){
  var path=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../../../frontend/public/examples/router-demo.rayatsimpkg"));
  var p=ExternalSimulationPackageReader.Read(File.ReadAllText(path));var initial=ExternalSimulationStateMachine.Create(p).Values;
  Assert.Equal(0,ExternalSimulationGrader.Grade(p,initial).Percentage);Assert.DoesNotContain("{{FLAG",Json.Write(p),StringComparison.OrdinalIgnoreCase);
  initial["hostname"]="core-r1";initial["address"]="10.10.10.1/24";initial["enabled"]="on";Assert.Equal(100,ExternalSimulationGrader.Grade(p,initial).Percentage);
 }
}
