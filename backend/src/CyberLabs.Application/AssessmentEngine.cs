using CyberLabs.Domain;
using System.Security.Cryptography;
namespace CyberLabs.Application;
/// <summary>Pure assessment orchestration. No HTTP, database or EF dependencies.</summary>
public static class AssessmentEngine {
 public static List<Question> SelectQuestions(Section section,string? previousSnapshot=null){
  var source=previousSnapshot==null?section.Questions.OrderBy(_=>RandomNumberGenerator.GetInt32(int.MaxValue)).Take(section.Test.Count).ToList():Json.Read<List<Question>>(previousSnapshot);
  var copy=Json.Read<List<Question>>(Json.Write(source));
  copy=copy.OrderBy(_=>RandomNumberGenerator.GetInt32(int.MaxValue)).ToList();
  foreach(var question in copy){
   if(previousSnapshot==null&&question.OptionsToShow>0){var correct=question.Options.Where(o=>o.Correct).ToList();question.Options=correct.Concat(question.Options.Where(o=>!o.Correct).OrderBy(_=>RandomNumberGenerator.GetInt32(int.MaxValue)).Take(question.OptionsToShow-correct.Count)).ToList();}
   question.Options=question.Options.OrderBy(_=>RandomNumberGenerator.GetInt32(int.MaxValue)).ToList();
  }
  return copy;
 }
}
