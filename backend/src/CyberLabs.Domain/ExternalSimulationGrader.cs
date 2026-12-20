namespace CyberLabs.Domain;

public record ExternalSimulationGoalResult(string Id,bool Complete,decimal? SimilarityPercent=null,IReadOnlyList<int>? DifferingStudentLines=null,bool AdditionalDifferences=false);
public record ExternalSimulationGrade(decimal Percentage,IReadOnlyList<ExternalSimulationGoalResult> Goals);

/// <summary>Pure evaluation of submitted values; this does not prove that client-side interactions occurred.</summary>
public static class ExternalSimulationGrader {
 static void ValidateValues(ExternalSimulationPackage package,IReadOnlyDictionary<string,string> submitted){
  ArgumentNullException.ThrowIfNull(submitted);
  if(submitted.Count!=package.Fields.Count||submitted.Keys.Any(key=>!package.Fields.Any(f=>f.Id==key)))throw new FormatException("Invalid simulation fields.");
  foreach(var field in package.Fields){
   if(!submitted.TryGetValue(field.Id,out var value)||value==null||value.Length>field.MaxLength||value.Contains('\0'))throw new FormatException("Invalid simulation field value.");
  }
 }
 static ExternalSimulationGoalResult Evaluate(ExternalSimulationRule rule,string value){
  if(rule.Kind=="similarity"){
   var comparison=SimulationCodeComparison.Compare(rule.Expected,value,rule.MinimumPercent);
   return new(rule.Id,comparison.Accepted,comparison.SimilarityPercent,comparison.DifferingStudentLines,comparison.AdditionalDifferences);
  }
  var complete=rule.Kind switch{
   "equals"=>string.Equals(value,rule.Expected,StringComparison.Ordinal),
   "contains"=>value.Contains(rule.Expected,StringComparison.Ordinal),
   _=>false
  };
  return new(rule.Id,complete);
 }
 static ExternalSimulationGrade Result(ExternalSimulationGoalResult[] goals)=>new(Math.Round(100m*goals.Count(r=>r.Complete)/goals.Length,2,MidpointRounding.AwayFromZero),goals);
 public static ExternalSimulationGrade Grade(ExternalSimulationPackage package,IReadOnlyDictionary<string,string> submitted){
  ExternalSimulationPackageReader.Validate(package);ValidateValues(package,submitted);
  return Result(package.Rules.Select(rule=>Evaluate(rule,submitted[rule.Field])).ToArray());
 }
 /// <summary>Re-evaluates only rules whose field changed. Prior grade must be the server-owned grade for the prior values.</summary>
 public static ExternalSimulationGrade GradeAfterChanges(ExternalSimulationPackage package,IReadOnlyDictionary<string,string> previous,ExternalSimulationGrade? previousGrade,IReadOnlyDictionary<string,string> submitted){
  ExternalSimulationPackageReader.Validate(package);ValidateValues(package,submitted);
  if(previousGrade?.Goals==null||previousGrade.Goals.Count!=package.Rules.Count||package.Rules.Where((r,i)=>previousGrade.Goals[i]==null||previousGrade.Goals[i].Id!=r.Id).Any())return Grade(package,submitted);
  ValidateValues(package,previous);
  var changed=package.Fields.Where(f=>!string.Equals(previous[f.Id],submitted[f.Id],StringComparison.Ordinal)).Select(f=>f.Id).ToHashSet(StringComparer.Ordinal);
  return Result(package.Rules.Select((rule,i)=>changed.Contains(rule.Field)?Evaluate(rule,submitted[rule.Field]):previousGrade.Goals[i]).ToArray());
 }
}
