namespace CyberLabs.Domain;

/// <summary>Additive evidence only. Never replaces saved questions, grading, credit or clocks.
/// Historical rows remain {}: missing policy/labels are explicitly unknown, not backfilled from a newer lab.</summary>
public sealed class AttemptArchiveEvidence {
 public int Version {get;set;}
 public DateTime CapturedAt {get;set;}
 public string MetadataSource {get;set;}="";
 public string LabName {get;set;}="";
 public decimal LabPoints {get;set;}
 public string SectionTitle {get;set;}="";
 public string Kind {get;set;}="";
 public bool ScoreRecorded {get;set;}
 public string GradingRule {get;set;}="";
 public decimal CorePointsAtGrading {get;set;}
 public decimal PassPercentageAtGrading {get;set;}
 public int PenaltyPercentAtGrading {get;set;}
 public decimal PossibleRaw {get;set;}
 public decimal EarnedRaw {get;set;}
 public List<ArchivedQuestionGrade> Questions {get;set;}=[];
}
public sealed record ArchivedQuestionGrade(Guid QuestionId,decimal PossibleRaw,decimal EarnedRaw,bool Correct);
public static class AttemptArchiving {
 public static AttemptArchiveEvidence Start(Lab lab,Section section,string source="CapturedAtStart")=>new(){Version=1,CapturedAt=DateTime.UtcNow,MetadataSource=source,LabName=lab.Name,LabPoints=lab.TotalPoints,SectionTitle=section.Title,Kind=section.Type};
 public static void Grade(AttemptArchiveEvidence evidence,Section section,Attempt attempt,List<Question> questions,Dictionary<Guid,List<Guid>> answers){
  evidence.GradingRule="ExactOptionSet-AllOrNothingSection-v1";evidence.CorePointsAtGrading=ContentRules.CorePoints(section);evidence.PassPercentageAtGrading=section.Test.PassPercentage;evidence.PenaltyPercentAtGrading=section.Test.Penalties[attempt.Number-1];
  evidence.Questions=questions.Select(q=>{var correct=answers.TryGetValue(q.Id,out var selected)&&selected.Distinct().Order().SequenceEqual(q.Options.Where(o=>o.Correct).Select(o=>o.Id).Order());return new ArchivedQuestionGrade(q.Id,q.Weight,correct?q.Weight:0,correct);}).ToList();evidence.PossibleRaw=evidence.Questions.Sum(q=>q.PossibleRaw);evidence.EarnedRaw=evidence.Questions.Sum(q=>q.EarnedRaw);evidence.ScoreRecorded=true;
 }
}
