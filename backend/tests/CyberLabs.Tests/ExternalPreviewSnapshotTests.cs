using CyberLabs.Api;
using CyberLabs.Domain;
namespace CyberLabs.Tests;
public class ExternalPreviewSnapshotTests {
 static ExternalSimulationPackage Package()=>ExternalSimulationPackageReader.Read("""{"format":2,"type":"RayatSecure-ExternalSimulation","key":"demo","version":"1","name":"Demo","html":"<main>Demo</main>","fields":[{"id":"code","kind":"code","initial":"","maxLength":100}],"rules":[{"id":"goal","title":"Goal","field":"code","kind":"equals","expected":"correct","minimumPercent":100}]}""");
 [Fact] public void SaveCachesServerGradeAndRetryKeepsSameGrade(){
  var p=Package();var initial=ExternalSimulationPreviewEndpoints.CreateSnapshot(p);Assert.Equal(0,initial.Grade!.Percentage);
  var id=Guid.NewGuid();var saved=ExternalSimulationPreviewEndpoints.SaveSnapshot(p,initial,0,id,new Dictionary<string,string>{{"code","correct"}});
  Assert.Equal(100,saved.Grade!.Percentage);Assert.Equal(1,saved.Revision);
  var retried=ExternalSimulationPreviewEndpoints.SaveSnapshot(p,saved,0,id,new Dictionary<string,string>{{"code","changed"}});
  Assert.Equal("correct",retried.Values["code"]);Assert.Same(saved.Grade,retried.Grade);
  Assert.Throws<InvalidOperationException>(()=>ExternalSimulationPreviewEndpoints.SaveSnapshot(p,saved,0,Guid.NewGuid(),new Dictionary<string,string>{{"code","changed"}}));
 }
 [Fact] public void LegacySnapshotWithoutGradeRemainsReadableAndGetsCachedOnSave(){
  var p=Package();var legacy=Json.Read<ExternalPreviewSnapshot>("""{"revision":0,"lastRequestId":null,"values":{"code":""}}""");Assert.Null(legacy.Grade);
  var saved=ExternalSimulationPreviewEndpoints.SaveSnapshot(p,legacy,0,Guid.NewGuid(),new Dictionary<string,string>{{"code","correct"}});Assert.Equal(100,saved.Grade!.Percentage);
 }
}
