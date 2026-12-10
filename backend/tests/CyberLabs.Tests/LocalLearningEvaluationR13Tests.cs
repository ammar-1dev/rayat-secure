using System.Text.Json;
using CyberLabs.Api;
using CyberLabs.Domain;
using Xunit;
namespace CyberLabs.Tests;

/// <summary>Synthetic, developer-authored diagnostics, NOT a held-out Arabic accuracy benchmark.</summary>
public sealed class LocalLearningEvaluationR13Tests {
 [Fact]public void ReproducibleRetrievalAndRubricDiagnostics(){
  var corpus=new[]{("Firewall", "جدار الحماية يراقب حركة البيانات ويطبق قواعد السماح والمنع. Firewall filters network traffic using explicit rules."),
   ("DNS", "DNS resolves domain names to IP addresses. نظام أسماء النطاقات يحول أسماء النطاقات إلى عناوين الشبكة."),
   ("Permissions", "The chmod command changes file permissions. الأمر chmod يغير صلاحيات الملفات. مثال محدد: chmod 600 key.txt"),
   ("Routing", "A router forwards packets between networks using a routing table. الموجه ينقل حزم البيانات بين الشبكات وفق جدول التوجيه.")}
   .SelectMany((x,i)=>LocalSearch.Build(x.Item1,new ReferencePayload{Pages=[new(){Number=i+1,Text=x.Item2}]})).ToArray();
  var queries=new(string Query,string? Document)[]{("firewall","Firewall"),("firewal","Firewall"),("network traffic","Firewall"),("جدار الحماية","Firewall"),("حركة البيانات","Firewall"),("قواعد السماح","Firewall"),("DNS","DNS"),("domain names","DNS"),("أسماء النطاقات","DNS"),("اسماء النطاقات","DNS"),("chmod","Permissions"),("permissions","Permissions"),("permisions","Permissions"),("صلاحيات الملفات","Permissions"),("chmod 600","Permissions"),("router","Routing"),("routing table","Routing"),("جدول التوجيه","Routing"),("حزم البيانات","Routing"),("astronomy telescope",null),("تشغيل الموسيقى",null),("why do humans sleep",null)};
  var retrieval=new List<object>();
  foreach(var variant in new[]{"BM25","Trigram","Hybrid"})foreach(var row in queries){var result=LocalSearch.Ask(corpus,[],[],row.Query,variant:variant);var correct=row.Document is null?!result.Found:result.Sources.FirstOrDefault()?.Document==row.Document;retrieval.Add(new{variant,query=row.Query,expected=row.Document,actual=result.Sources.FirstOrDefault()?.Document,found=result.Found,correct});if(variant=="Hybrid")Assert.True(correct,"Hybrid regression: "+row.Query);}
  var rubric=new ShortAnswerRubric{ModelAnswer="مراقبة حركة البيانات والسماح بالاتصالات وفق قواعد",Threshold=50,Criteria=[new(){Label="Traffic",Weight=50,Aliases=["مراقبة حركة البيانات","فحص حركة الشبكة"]},new(){Label="Rules",Weight=50,Aliases=["السماح بالاتصالات وفق قواعد"]}]};
  var compatible=new(string Text,bool Pass)[]{("مراقبة حركة البيانات",true),("فحص حركة الشبكة",true),("مُراقَبَة حَرَكَة البَيَانَات",true),("مراقبة حركة البيانات والسماح بالاتصالات وفق قواعد",true),("لا مراقبة حركة البيانات",false),("ليس هناك مراقبة حركة البيانات",false),("مراقبة حركة البيانات ليست مطلوبة",false),("البيانات حركة مراقبة",false),("مراقبه حركه البيانات",false),("تشغيل الموسيقى",false)};
  var grading=compatible.Select(x=>{var actual=RubricGrader.Grade(rubric,x.Text);Assert.Equal(x.Pass,actual.Passed);return new{answer=x.Text,expectedByExplicitRubric=x.Pass,actual=actual.Passed,actual.Percentage,actual.Reason};}).ToArray();
  // These are deliberately outside the promised explicit-alias contract: publish misses, never hide them.
  var challenge=new(string Text,bool IllustrativeHumanJudgment)[]{("يتتبع مرور الحزم ويضبط عبورها حسب سياسة المسؤول",true),("يراقب البيانات الشبكية",true),("مراقبة حركة البيانات تعني تشغيل الموسيقى",false),("مراقبة حركة البيانات مجرد اسم للوحة الصوت",false)}
   .Select(x=>{var actual=RubricGrader.Grade(rubric,x.Text);return new{answer=x.Text,illustrativeHumanJudgment=x.IllustrativeHumanJudgment,actual=actual.Passed,agrees=actual.Passed==x.IllustrativeHumanJudgment,reason=actual.Reason};}).ToArray();
  var report=new{classification="Synthetic regression and explicit limitation probes; not independent, held-out, teacher-validated or statistically generalizable",algorithms=new{retrieval=LocalSearch.Algorithm,rubric="RayatSecure-Rubric-1",note="BM25/Trigram rows are ranking ablations over shared bounded candidate generation; no production vector or LLM model."},retrieval,explicitRubric=grading,outOfContractSemanticProbes=challenge,limitations="Novel valid paraphrases can fail; a copied accepted phrase inside a semantically incorrect statement can pass. Negation guards are local heuristics, not entailment. Never use this as unrestricted essay marking."};
  var output=Environment.GetEnvironmentVariable("R13_DIAGNOSTICS_OUT");if(!string.IsNullOrWhiteSpace(output))File.WriteAllText(output,JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}));
 }
 [Fact]public async Task AssistantGateBoundsQueueAndCleansCancelledUsers(){
  using var gate=new LocalAssistantGate();var held=new List<IDisposable>();using var cancelled=new CancellationTokenSource();var user=Guid.NewGuid();
  try{
   for(int i=0;i<4;i++)held.Add(await gate.Enter(Guid.NewGuid(),CancellationToken.None));
   var pending=gate.Enter(user,cancelled.Token);var duplicate=await Assert.ThrowsAsync<DomainError>(()=>gate.Enter(user,CancellationToken.None));Assert.Equal(429,duplicate.Status);
   var queued=Enumerable.Range(0,31).Select(_=>gate.Enter(Guid.NewGuid(),cancelled.Token)).ToArray();var full=await Assert.ThrowsAsync<DomainError>(()=>gate.Enter(Guid.NewGuid(),CancellationToken.None));Assert.Equal(429,full.Status);
   cancelled.Cancel();await Assert.ThrowsAnyAsync<OperationCanceledException>(async()=>{await pending;});await Assert.ThrowsAnyAsync<OperationCanceledException>(async()=>{await Task.WhenAll(queued);});
   held[0].Dispose();held.RemoveAt(0);using var again=await gate.Enter(user,CancellationToken.None);Assert.NotNull(again);
  }finally{foreach(var lease in held)lease.Dispose();}
 }
}
