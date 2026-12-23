using CyberLabs.Api;
using CyberLabs.Domain;
using Xunit;
namespace CyberLabs.Tests;
public class SimulationReferenceStageTests {
 [Fact] public void SimulationAssetsAreTrackedForDeletionAndExport(){
  var text=Guid.NewGuid();var pdf=Guid.NewGuid();var assessmentText=Guid.NewGuid();var assessmentPdf=Guid.NewGuid();
  var d=new Definition{Modules=[new(){Sections=[new(){Blocks=[new(){Simulation=new(){ExternalAssistantReference=new(){AssetId=text,SourcePdfAssetId=pdf}}}]}]}],FinalTest=new(){Simulation=new(){ExternalAssistantReference=new(){AssetId=assessmentText,SourcePdfAssetId=assessmentPdf}}}};
  Assert.Equal(new[]{text,pdf,assessmentText,assessmentPdf}.Order(),ReferenceRules.Assets(d).Order());
  Assert.Equal(ReferenceRules.Assets(d).Order(),LabPackages.Referenced(d).Order());
  Assert.Equal((6,"0.17.0-simref1"),LabPackages.FormatFor(d));
  Assert.False(LabPackages.Supports(2,"0.11.0-sim1",d));
  Assert.True(LabPackages.Supports(6,"0.17.0-simref1",d));
 }
 [Fact] public void RemapRebindsBothReferenceAndPdf(){
  var text=Guid.NewGuid();var pdf=Guid.NewGuid();var newText=Guid.NewGuid();var newPdf=Guid.NewGuid();
  var d=new Definition{FinalTest=new(){Simulation=new(){ExternalAssistantReference=new(){AssetId=text,SourcePdfAssetId=pdf}}}};
  var result=LabPackages.Remap(d,new(){[text]=newText,[pdf]=newPdf});
  Assert.Equal(newText,result.FinalTest!.Simulation!.ExternalAssistantReference!.AssetId);
  Assert.Equal(newPdf,result.FinalTest.Simulation.ExternalAssistantReference.SourcePdfAssetId);
 }
 [Fact] public void PublicSimulationDoesNotExposeReferenceMetadata(){
  var id=Guid.NewGuid();var a=new SimActivity{ExternalAssistantReference=new(){AssetId=id,Title="private document"}};
  var publicJson=System.Text.Json.JsonSerializer.Serialize(SimulationService.Public(a));
  Assert.DoesNotContain(id.ToString(),publicJson);Assert.DoesNotContain("private document",publicJson);
  Assert.Contains("\"assistantEnabled\":false",publicJson);
  a.ExternalAssistantEnabled=true;
  var enabledJson=System.Text.Json.JsonSerializer.Serialize(SimulationService.Public(a));
  Assert.Contains("\"assistantEnabled\":true",enabledJson);
  Assert.DoesNotContain(id.ToString(),enabledJson);Assert.DoesNotContain("private document",enabledJson);

  // Embedded package reference also sets assistantEnabled without exposing title or text
  var emb=new SimActivity{
   ExternalAssistantEnabled=true,
   AssistantReference=new(){Title="secret guide",SourceName="guide.pdf",Pages=[new(){Number=1,Text="classified explanation"}]}
  };
  var embJson=System.Text.Json.JsonSerializer.Serialize(SimulationService.Public(emb));
  Assert.Contains("\"assistantEnabled\":true",embJson);
  Assert.DoesNotContain("secret guide",embJson);
  Assert.DoesNotContain("classified explanation",embJson);
 }
}
