using CyberLabs.Api;
using CyberLabs.Domain;
namespace CyberLabs.Tests;
public class ExternalSimulationImportTests {
 const string Valid="""{"format":2,"type":"RayatSecure-ExternalSimulation","key":"demo","version":"1","name":"Demo","html":"<main>Hello</main>","fields":[{"id":"answer","kind":"text","initial":"","maxLength":100}],"rules":[{"id":"g","title":"Goal","field":"answer","kind":"equals","expected":"secret","minimumPercent":100}]}""";
 [Fact] public void ImportsAnExternalPackageAsASeparateAuthorLibraryItem(){var id=Guid.NewGuid();var item=Assert.Single(SimulationEndpoints.ParsePortable(Valid,id));Assert.Equal(id,item.OwnerId);Assert.Equal("External",item.Kind);Assert.Equal("External",item.Engine);Assert.False(item.Active);Assert.Contains("secret",item.Document);}
 [Theory]
 [InlineData("\"format\":2", "\"format\":2,\"FORMAT\":2")]
 [InlineData("\"kind\":\"equals\"", "\"kind\":\"run\"")]
 public void InvalidExternalPackageIsRejectedWithoutRows(string oldValue,string newValue)=>Assert.Throws<DomainError>(()=>SimulationEndpoints.ParsePortable(Valid.Replace(oldValue,newValue),Guid.NewGuid()));
 [Fact] public void ExistingFormatStillRejectsEmptyPair()=>Assert.Throws<DomainError>(()=>SimulationEndpoints.ParsePortable("""{"format":1,"type":"RayatSecure-Simulation","environment":null,"app":null}""",Guid.NewGuid()));
 [Theory]
 [InlineData("Linux")] [InlineData("Windows")] [InlineData("Router")] [InlineData("Custom")] [InlineData("Arduino")]
 public void LegacyPortablePackagesRemainImportable(string engine){var activity=SimulationTemplates.Create(engine);var payload=Json.Write(new SimPortable(1,"RayatSecure-Simulation",activity.Environment,activity.App));var items=SimulationEndpoints.ParsePortable(payload,Guid.NewGuid());Assert.Equal(2,items.Count);Assert.Equal("Environment",items[0].Kind);Assert.Equal("App",items[1].Kind);}
}
