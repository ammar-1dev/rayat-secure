using CyberLabs.Domain;
namespace CyberLabs.Api;
public static class ReaderNavigation {
 public static void Apply(Attempt a,AnswerDto x){var ids=Json.Read<List<Question>>(a.Questions).Select(q=>q.Id).ToHashSet();
  if(x.ReviewQuestionIds!=null){Rules.Require(x.ReviewQuestionIds.Count<=ids.Count&&x.ReviewQuestionIds.Distinct().Count()==x.ReviewQuestionIds.Count&&x.ReviewQuestionIds.All(ids.Contains),"علامات مراجعة خارج المحاولة.");a.ReviewQuestionIds=Json.Write(x.ReviewQuestionIds);}
  if(x.CurrentQuestionId.HasValue){Rules.Require(ids.Contains(x.CurrentQuestionId.Value),"سؤال خارج المحاولة.");a.CurrentQuestionId=x.CurrentQuestionId;}
 }
}
