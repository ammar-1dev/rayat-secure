using CyberLabs.Domain;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace CyberLabs.Api;
public sealed record LocalCitation(string Document, int Page, string Text);
public sealed record LocalSearchAnswer(bool Found, string Answer, IReadOnlyList<LocalCitation> Sources, string Method, long ElapsedMs = 0);
public sealed record SearchPassage(string Document, int Page, string Text, string[] Tokens, IReadOnlyDictionary<string,int> Counts);
public static class LocalSearch {
 public const string Algorithm="BM25+CharacterTrigrams+RRF/v1";
 static readonly HashSet<string> Stop=["ما","ماهو","ماهي","هو","هي","كيف","ماذا","اشرح","اشرحلي","لي","عن","في","من","الي","علي","هذا","هذه","ذلك","الذي","التي","هل","و","او","مع","what","is","are","the","a","an","how","explain","please","of","to","in","and","for"];
 public static SearchPassage[] Build(string title, ReferencePayload payload) {
  var chunks=new List<SearchPassage>();
  foreach(var p in payload.Pages.OrderBy(p=>p.Number)){
   var text=p.Text.Replace("\r\n","\n").Trim();int pos=0;
   while(pos<text.Length){
    int end=Math.Min(pos+1000,text.Length);
    if(end<text.Length){int split=text.LastIndexOfAny(['\n',' ','\t'],end-1,end-pos);if(split>pos+450)end=split;}
    var part=text[pos..end].Trim();if(part.Length>0){var tokens=LocalText.SearchTokens(title+" "+part);chunks.Add(new(title,p.Number,part,tokens,tokens.GroupBy(x=>x).ToDictionary(x=>x.Key,x=>x.Count())));}
    if(end>=text.Length)break;pos=Math.Max(pos+1,end-100);while(pos<end&&pos>0&&!char.IsWhiteSpace(text[pos-1]))pos++;
   }
  }
  return chunks.ToArray();
 }
 static string Key(string text)=>string.Join(' ',LocalText.Tokens(text));
 static HashSet<string> Grams(string token){var padded="^"+token+"$";var set=new HashSet<string>();for(int i=0;i+2<padded.Length;i++)set.Add(padded.Substring(i,3));return set;}
 static bool OneEdit(string a,string b){
  if(a==b)return true;if(a.Length<5||b.Length<5||Math.Abs(a.Length-b.Length)>1||a.Any(char.IsDigit)||b.Any(char.IsDigit))return false;
  int i=0,j=0,edits=0;while(i<a.Length&&j<b.Length){if(a[i]==b[j]){i++;j++;continue;}if(++edits>1)return false;if(a.Length==b.Length){if(i+1<a.Length&&a[i]==b[j+1]&&a[i+1]==b[j]){i+=2;j+=2;}else{i++;j++;}}else if(a.Length>b.Length)i++;else j++;}return edits+(a.Length-i)+(b.Length-j)<=1;
 }
 static double Dice(string a,string b){if(a==b)return 1;if(a.Length<5||b.Length<5||a.Any(char.IsDigit)||b.Any(char.IsDigit)||Math.Abs(a.Length-b.Length)>2)return 0;var aa=Grams(a);var bb=Grams(b);return 2d*aa.Count(bb.Contains)/Math.Max(1,aa.Count+bb.Count);}
 public static LocalSearchAnswer Ask(IEnumerable<SearchPassage> source, IEnumerable<LocalAssistantFaq> faqs,IEnumerable<LocalSynonym> synonyms,string question,CancellationToken ct=default,string variant="Hybrid") {
  var clock=Stopwatch.StartNew();Rules.Require(question.Trim().Length is >=2 and <=500,"اكتب سؤالًا من2–500 محرف.");
  var key=Key(question);
  foreach(var faq in faqs){ct.ThrowIfCancellationRequested();if(faq.Aliases.Prepend(faq.Question).Any(x=>Key(x)==key))return new(true,faq.Answer,[],"AuthorApproved",clock.ElapsedMilliseconds);}
  var original=LocalText.SearchTokens(question).Where(x=>!Stop.Contains(x)).Distinct().Take(24).ToArray();
  if(original.Length==0)return new(false,"اكتب اسم المصطلح أو موضوعًا محددًا من هذا اللاب.",[],Algorithm,clock.ElapsedMilliseconds);
  var groups=original.Select(x=>new HashSet<string>{x}).ToArray();
  foreach(var syn in synonyms){var terms=syn.Alternatives.Prepend(syn.Term).SelectMany(LocalText.SearchTokens).Distinct().Take(40).ToArray();foreach(var g in groups)if(g.Overlaps(terms))g.UnionWith(terms);}
  var passages=source.Take(1400).ToArray();int n=passages.Length;double average=Math.Max(1,passages.Select(x=>x.Tokens.Length).DefaultIfEmpty(1).Average());
  var dfs=groups.Select(g=>passages.Count(p=>p.Counts.Keys.Any(g.Contains))).ToArray();
  // Expand each query once against the bounded vocabulary, rather than constructing n-grams per passage.
  var vocabulary=passages.SelectMany(p=>p.Counts.Keys).Distinct().Take(40000).ToArray();
  var fuzzyGroups=groups.Select(g=>g.ToDictionary(x=>x,_=>1d)).ToArray();
  for(int q=0;q<groups.Length;q++){ct.ThrowIfCancellationRequested();var nearest=vocabulary.Where(w=>!groups[q].Contains(w)&&OneEdit(original[q],w)).Select(w=>(Word:w,Score:Dice(original[q],w))).Where(x=>x.Score>=.6).OrderByDescending(x=>x.Score).ThenBy(x=>x.Word,StringComparer.Ordinal).Take(12);foreach(var near in nearest)fuzzyGroups[q][near.Word]=Math.Max(.72,near.Score);}
  var scored=new List<(int Id,double Bm,double Fuzzy,double Coverage)>();
  for(int i=0;i<n;i++){
   if((i&15)==0)ct.ThrowIfCancellationRequested();var p=passages[i];double bm=0,fuzzy=0,coverage=0;
   for(int q=0;q<groups.Length;q++){
    int tf=groups[q].Sum(t=>p.Counts.GetValueOrDefault(t));
    if(tf>0){double idf=Math.Log(1+(n-dfs[q]+.5)/(dfs[q]+.5));bm+=idf*tf*2.2/(tf+1.2*(.25+.75*p.Tokens.Length/average));fuzzy+=1;coverage+=1;}
    else{
     // Typo recovery is retrieval-only; never used by RubricGrader to grant points.
     double best=0;foreach(var candidate in fuzzyGroups[q])if(p.Counts.ContainsKey(candidate.Key))best=Math.Max(best,candidate.Value);
     if(best>=.72){fuzzy+=best;coverage+=.65;}
    }
   }
   double ratio=coverage/groups.Length;
   if(ratio>=(groups.Length==1?.6:.38)&&(bm>0||fuzzy>=.72))scored.Add((i,bm,fuzzy,ratio));
  }
  var bmRanks=scored.Where(x=>x.Bm>0).OrderByDescending(x=>x.Bm).ThenBy(x=>x.Id).Take(40).Select((x,i)=>(x.Id,Rank:i+1)).ToDictionary(x=>x.Id,x=>x.Rank);
  var fuzzyRanks=scored.OrderByDescending(x=>x.Fuzzy).ThenByDescending(x=>x.Bm).ThenBy(x=>x.Id).Take(40).Select((x,i)=>(x.Id,Rank:i+1)).ToDictionary(x=>x.Id,x=>x.Rank);
  double Fused((int Id,double Bm,double Fuzzy,double Coverage) x)=>variant=="BM25"?x.Bm:variant=="Trigram"?x.Fuzzy:(bmRanks.TryGetValue(x.Id,out var b)?1d/(60+b):0)+(fuzzyRanks.TryGetValue(x.Id,out var f)?1d/(60+f):0);
  var ranked=scored.Where(x=>variant!="BM25"||x.Bm>0).OrderByDescending(Fused).ThenByDescending(x=>x.Coverage).ThenBy(x=>x.Id);
  var hits=new List<LocalCitation>();
  foreach(var item in ranked){var p=passages[item.Id];if(hits.Any(h=>h.Document==p.Document&&h.Page==p.Page&&h.Text.Contains(p.Text,StringComparison.Ordinal)))continue;hits.Add(new(p.Document,p.Page,p.Text));if(hits.Count==3)break;}
  return hits.Count==0?new(false,"لم أجد جوابًا واضحًا في مراجع هذا القسم. جرّب مصطلحًا آخر أو راجع الموضوعات المقترحة.",[],Algorithm,clock.ElapsedMilliseconds):new(true,"وجدت المقاطع التالية في مراجع هذا اللاب. هذه مقتطفات من المرجع، وليست إجابة مولّدة:",hits,Algorithm,clock.ElapsedMilliseconds);
 }
}
