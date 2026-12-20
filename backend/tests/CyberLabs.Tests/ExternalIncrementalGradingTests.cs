using CyberLabs.Domain;
namespace CyberLabs.Tests;
public class ExternalIncrementalGradingTests {
 static ExternalSimulationPackage Package()=>ExternalSimulationPackageReader.Read("""{"format":2,"type":"RayatSecure-ExternalSimulation","key":"demo","version":"1","name":"Demo","html":"<main>Demo</main>","fields":[{"id":"code","kind":"code","initial":"","maxLength":100},{"id":"answer","kind":"text","initial":"","maxLength":100}],"rules":[{"id":"similar","title":"Code","field":"code","kind":"similarity","expected":"abc\ndef","minimumPercent":80},{"id":"equals","title":"Answer","field":"answer","kind":"equals","expected":"ready","minimumPercent":100},{"id":"contains","title":"Contains","field":"answer","kind":"contains","expected":"ead","minimumPercent":100}]}""");
 [Fact] public void IncrementalGradesMatchFullGradesForChangesAndResets(){
  var p=Package();var old=ExternalSimulationStateMachine.Create(p).Values;var grade=ExternalSimulationGrader.Grade(p,old);
  foreach(var (field,value) in new[]{("answer","ready"),("code","abc\ndef"),("answer","bad"),("code","abc\nwrong"),("code","")}){
   var next=new Dictionary<string,string>(old);next[field]=value;var inc=ExternalSimulationGrader.GradeAfterChanges(p,old,grade,next);var full=ExternalSimulationGrader.Grade(p,next);
   Assert.Equal(Json.Write(full),Json.Write(inc));for(var i=0;i<p.Rules.Count;i++)if(p.Rules[i].Field!=field)Assert.Same(grade.Goals[i],inc.Goals[i]);old=next;grade=inc;
  }
 }
 [Fact] public void MissingOrMismatchedCachedGradeFallsBackToFullEvaluation(){
  var p=Package();var old=ExternalSimulationStateMachine.Create(p).Values;var next=new Dictionary<string,string>(old);next["answer"]="ready";
  var full=ExternalSimulationGrader.Grade(p,next);var mismatched=new ExternalSimulationGrade(100,[new("wrong",true)]);
  Assert.Equal(Json.Write(full),Json.Write(ExternalSimulationGrader.GradeAfterChanges(p,old,null,next)));
  Assert.Equal(Json.Write(full),Json.Write(ExternalSimulationGrader.GradeAfterChanges(p,old,mismatched,next)));
 }
}
