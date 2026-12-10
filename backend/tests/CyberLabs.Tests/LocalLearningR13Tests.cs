using System.Text.Json;
using CyberLabs.Api;
using CyberLabs.Domain;
using Xunit;
namespace CyberLabs.Tests;
public class LocalLearningR13Tests {
 static ShortAnswerRubric Rubric(decimal threshold=50)=>new(){ModelAnswer="مراقبة حركة البيانات والسماح بالاتصالات وفق قواعد الحماية",Threshold=threshold,Criteria=[new(){Label="مراقبة",Weight=50,Aliases=["مراقبة حركة البيانات","فحص حركة الشبكة"]},new(){Label="قواعد",Weight=50,Aliases=["السماح بالاتصالات وفق قواعد","منع الاتصالات حسب قواعد"]}]};
 [Theory]
 [InlineData("مراقبة حركة البيانات",true,50)]
 [InlineData("فحص حركة الشبكة",true,50)]
 [InlineData("مُرَاقَبَة حَرَكَة البَيَانَات",true,50)]
 [InlineData("مراقبة حركة البيانات والسماح بالاتصالات وفق قواعد",true,100)]
 [InlineData("تشغيل الملفات الصوتية",false,0)]
 [InlineData("لا مراقبة حركة البيانات",false,0)]
 [InlineData("ليس هناك مراقبة حركة البيانات",false,0)]
 [InlineData("بدون مراقبة حركة البيانات",false,0)]
 [InlineData("مراقبة حركة البيانات. لا مراقبة حركة البيانات",false,0)]
 [InlineData("البيانات حركة مراقبة",false,0)]
 [InlineData("مراقبة كذا كذا كذا كذا كذا حركة البيانات",false,0)]
 public void WeightedCriteriaNotWordOverlap(string answer,bool accepted,int percentage){var result=RubricGrader.Grade(Rubric(),answer);Assert.Equal(accepted,result.Passed);Assert.Equal(percentage,result.Percentage);}
 [Theory][InlineData(50,true)][InlineData(50.01,false)][InlineData(80,false)][InlineData(100,false)]
 public void ThresholdInclusiveNoRoundingBeforeAcceptance(double threshold,bool passed)=>Assert.Equal(passed,RubricGrader.Grade(Rubric((decimal)threshold),"مراقبة حركة البيانات").Passed);
 [Fact] public void RequiredElementOverridesThreshold(){var r=Rubric();r.Criteria[1].Required=true;Assert.False(RubricGrader.Grade(r,"مراقبة حركة البيانات").Passed);}
 [Fact] public void ForbiddenPhraseBlocksAutomaticAcceptance(){var r=Rubric();r.ForbiddenPhrases=["تشغيل الصوت"];Assert.Equal("Forbidden",RubricGrader.Grade(r,"مراقبة حركة البيانات وتشغيل الصوت").Reason);}
 [Theory][InlineData("monitor network traffic",true)][InlineData("not monitor network traffic",false)][InlineData("never monitor network traffic",false)][InlineData("without monitor network traffic",false)][InlineData("don't monitor network traffic",false)][InlineData("isn’t monitor network traffic",false)]
 public void EnglishPolarity(string answer,bool expected){var r=Rubric();r.Criteria=[new(){Label="monitor",Aliases=["monitor network traffic"]}];Assert.Equal(expected,RubricGrader.Grade(r,answer).Passed);}
 [Theory][InlineData("chmod 600 key.txt",true)][InlineData("chmod 666 key.txt",false)][InlineData("CHMOD 600 key.txt",false)][InlineData("xchmod 600 key.txt",false)][InlineData("chmod 600 key.txtx",false)]
 public void TechnicalLiteralsKeepCasePunctuationNumbers(string answer,bool expected){var r=Rubric();r.Criteria=[new(){Label="command",Exact=true,Aliases=["chmod 600 key.txt"]}];Assert.Equal(expected,RubricGrader.Grade(r,answer).Passed);}
 [Fact] public void ApproximateTyposNeverGrade(){Assert.False(RubricGrader.Grade(Rubric(),"مراقبه حركه البيانات").Passed);}
 [Fact] public void AuthorMayExplicitlyAcceptAlternativeSpelling(){var r=Rubric();r.Criteria[0].Aliases.Add("مراقبه حركه البيانات");Assert.True(RubricGrader.Grade(r,"مراقبه حركه البيانات").Passed);}
 [Theory][InlineData(0)][InlineData(-1)][InlineData(100.01)]public void InvalidThresholdRejected(double t){var r=Rubric((decimal)t);Assert.NotEmpty(RubricGrader.Validate(r));}
 [Theory][InlineData(0)][InlineData(21)]public void AttemptsBounded(int n){var r=Rubric();r.MaxAttempts=n;Assert.NotEmpty(RubricGrader.Validate(r));}
 [Fact]public void EmptyRubricAllowedDraftButNotPublication(){var r=new ShortAnswerRubric();Assert.Empty(RubricGrader.Validate(r,false));Assert.NotEmpty(RubricGrader.Validate(r,true));}
 [Fact]public void EmptyAnswerRejected(){Assert.Throws<DomainError>(()=>RubricGrader.Grade(Rubric()," "));}
 [Fact]public void OversizeAnswerRejected(){Assert.Throws<DomainError>(()=>RubricGrader.Grade(Rubric(),new string('a',2001)));}
 [Fact]public void DuplicateCriterionIdsRejected(){var r=Rubric();r.Criteria[1].Id=r.Criteria[0].Id;Assert.NotEmpty(RubricGrader.Validate(r));}
 [Fact]public void ZeroWeightsRejected(){var r=Rubric();r.Criteria[0].Weight=0;Assert.NotEmpty(RubricGrader.Validate(r));}
 [Fact]public void ArabicNormalizationDoesNotConflateTaMarbuta(){Assert.Equal("اداره",LocalText.Normalize("إدارة").Replace('ة','ه'));Assert.NotEqual(LocalText.Normalize("ادارة"),LocalText.Normalize("اداره"));}
 [Fact]public void NormalizationSupportsPresentationFormsAndDiacritics(){Assert.Equal(LocalText.Normalize("الشبكة"),LocalText.Normalize("الشَّبَكَة"));Assert.Equal(LocalText.Normalize("الاوامر"),LocalText.Normalize("الأوامر"));}
 static SearchPassage[] Corpus()=>new[]{("دليل الشبكات",new ReferencePayload{Pages=[new(){Number=3,Text="جدار الحماية يراقب حركة البيانات في الشبكة ويطبّق قواعد الاتصالات. Firewall filters traffic with explicit rules."},new(){Number=4,Text="DNS resolves domain names to IP addresses. يحول DNS أسماء النطاقات إلى عناوين IP."}]}),("دليل لينكس",new ReferencePayload{Pages=[new(){Number=2,Text="The chmod command changes file permissions. الأمر chmod يضبط صلاحيات الملفات. استخدم ls لعرض الملفات."}]})}.SelectMany(x=>LocalSearch.Build(x.Item1,x.Item2)).ToArray();
 [Theory][InlineData("جدار الحماية","دليل الشبكات",3)][InlineData("firewall","دليل الشبكات",3)][InlineData("firewal","دليل الشبكات",3)][InlineData("DNS","دليل الشبكات",4)][InlineData("أسماء النطاقات","دليل الشبكات",4)][InlineData("صلاحيات الملفات","دليل لينكس",2)][InlineData("permissions","دليل لينكس",2)][InlineData("permisions","دليل لينكس",2)]
 public void HybridFindsCitedSource(string q,string document,int page){var a=LocalSearch.Ask(Corpus(),[],[],q);Assert.True(a.Found);Assert.Equal(document,a.Sources[0].Document);Assert.Equal(page,a.Sources[0].Page);}
 [Fact]public void NoSourceNoFabricatedAnswer(){var a=LocalSearch.Ask(Corpus(),[],[],"astronomy telescope galaxies");Assert.False(a.Found);Assert.Empty(a.Sources);}
 [Fact]public void EmptyQueryRejected(){Assert.Throws<DomainError>(()=>LocalSearch.Ask(Corpus(),[],[]," "));}
 [Fact]public void OversizeQueryRejected(){Assert.Throws<DomainError>(()=>LocalSearch.Ask(Corpus(),[],[],new string('a',501)));}
 [Fact]public void AuthoredFaqIsSeparateAndExact(){var a=LocalSearch.Ask([], [new(){Question="كيف أبدأ؟",Aliases=["البداية"],Answer="اقرأ المقدمة أولًا."}],[],"كيف أبدا؟");Assert.True(a.Found);Assert.Equal("AuthorApproved",a.Method);Assert.Empty(a.Sources);}
 [Fact]public void SynonymsRetrievalOnly(){var a=LocalSearch.Ask(Corpus(),[],[new(){Term="حائط",Alternatives=["firewall"]}],"حائط");Assert.True(a.Found);}
 [Fact]public void CancellationObserved(){using var c=new CancellationTokenSource();c.Cancel();Assert.ThrowsAny<OperationCanceledException>(()=>LocalSearch.Ask(Corpus(),[],[],"firewall",c.Token));}
 [Fact]public void PageNumbersNotInvented(){var p=new ReferencePayload{Pages=[new(){Number=17,Text="Unique authenticated reference."}]};var a=LocalSearch.Ask(LocalSearch.Build("Doc",p),[],[],"authenticated");Assert.Equal(17,a.Sources[0].Page);}
 [Fact]public void LongPagesBoundedAndOverlapping(){var p=new ReferencePayload{Pages=[new(){Number=1,Text=string.Join(' ',Enumerable.Repeat("network",1000))}]};var chunks=LocalSearch.Build("Doc",p);Assert.True(chunks.Length>1);Assert.All(chunks,c=>Assert.InRange(c.Text.Length,1,1000));}
 [Theory][InlineData(ReferenceRules.Learning)][InlineData(ReferenceRules.Grading)]public void PayloadKindsValidated(string kind){ReferenceRules.ValidatePayload(new(){Purpose=kind,Pages=[new(){Text="valid text"}]});}
 [Fact]public void ScannedEmptyPdfTextNotPretendedReady(){Assert.Throws<DomainError>(()=>ReferenceRules.ValidatePayload(new(){Pages=[new(){Text=" "}]}));}
 [Fact]public void DuplicatePageNumbersRejected(){Assert.Throws<DomainError>(()=>ReferenceRules.ValidatePayload(new(){Pages=[new(){Text="one"},new(){Text="two"}]}));}
 [Fact]public void ExtractionTextLimitEnforced(){Assert.Throws<DomainError>(()=>ReferenceRules.ValidatePayload(new(){Pages=[new(){Text=new string('a',200001)}]}));}
 [Theory][InlineData(ReferenceRules.Pdf)][InlineData(ReferenceRules.Learning)][InlineData(ReferenceRules.Grading)]public void ReferenceAssetsPrivate(string kind)=>Assert.True(ReferenceRules.IsPrivate(kind));
 [Fact]public void LegacyLabsDefaultOff(){var d=JsonSerializer.Deserialize<Definition>("{\"Modules\":[]}")!;Assert.Null(d.Assistant);var p=JsonSerializer.Deserialize<PracticeQuestion>("{}")!;Assert.Equal("Exact",p.Type);Assert.Null(p.Rubric);}
 [Fact]public void PublicProjectionNeverContainsAnswersOrRules(){var secret="PRIVATE_MODEL_SENTINEL";var d=new Definition{Assistant=new(){Enabled=true,Faqs=[new(){Question="q",Answer=secret}]},Modules=[new(){Sections=[new(){Practice=[new(){Type="Rubric",Rubric=new(){ModelAnswer=secret,Criteria=[new(){Label=secret,Aliases=[secret]}]}}],Clarifications=[new(){Question="Hint",Answer=secret}]}]}]};var json=JsonSerializer.Serialize(PlayEndpoints.PublicDefinition(d));Assert.DoesNotContain(secret,json);Assert.DoesNotContain("AnswerHashes",json);Assert.DoesNotContain("Criteria",json);Assert.DoesNotContain("ModelAnswer",json);}
 [Fact]public void ReferenceAndRubricIdsRemappedOnTransfer(){var s=new Section();var asset=Guid.NewGuid();var pdf=Guid.NewGuid();s.Practice=[new(){Type="Rubric",Rubric=new(){ReferenceAssetId=asset}}];var d=new Definition{Modules=[new(){Sections=[s]}],Assistant=new(){References=[new(){AssetId=asset,SourcePdfAssetId=pdf,SectionIds=[s.Id],Title="ref",Purpose=ReferenceRules.Grading}]}};var map=new Dictionary<Guid,Guid>{{asset,Guid.NewGuid()},{pdf,Guid.NewGuid()}};var remapped=LabPackages.Remap(d,map);var rr=remapped.Assistant!.References[0];Assert.Equal(map[asset],rr.AssetId);Assert.Equal(map[pdf],rr.SourcePdfAssetId);Assert.Equal(remapped.Modules[0].Sections[0].Id,rr.SectionIds[0]);Assert.Equal(map[asset],remapped.Modules[0].Sections[0].Practice[0].Rubric!.ReferenceAssetId);}
 [Fact]public void CrossLabUnknownScopeRejected(){var d=new Definition{Assistant=new(){References=[new(){Title="r",AssetId=Guid.NewGuid(),SectionIds=[Guid.NewGuid()]}]}};Assert.NotEmpty(ReferenceRules.Validate(d,true));}
 [Fact]public void DisabledAssistantDoesNotRequireReferences(){Assert.Empty(ReferenceRules.Validate(new(){Assistant=new(){Enabled=false}},true));}
 [Fact]public void EnabledAssistantRequiresLearningContentNotPrivateOnly(){Assert.NotEmpty(ReferenceRules.Validate(new(){Assistant=new(){Enabled=true,References=[new(){Title="private",Purpose=ReferenceRules.Grading,AssetId=Guid.NewGuid()}]}},true));}
 [Fact]public void MultilineEditingDraftAcceptsPendingBlankAliasButPublishRejectsIt(){var r=Rubric();r.Criteria[0].Aliases.Add("");r.ForbiddenPhrases=[""];Assert.Empty(RubricGrader.Validate(r,false));Assert.NotEmpty(RubricGrader.Validate(r,true));}
 [Fact]public void FaqAndSynonymDraftTolerateUnfinishedLine(){var d=new Definition{Assistant=new(){Faqs=[new(){Question="Start",Answer="Read",Aliases=["s",""]}],Synonyms=[new(){Term="DNS",Alternatives=["D",""]}]}};Assert.Empty(ReferenceRules.Validate(d,false));Assert.NotEmpty(ReferenceRules.Validate(d,true));}
 [Theory][InlineData("chmod 600 key.txt is not required",false)][InlineData("not chmod 600 key.txt",false)]
 public void ExactNegationGuardConsidersNearbyFollowingWords(string answer,bool passed){var r=Rubric();r.Criteria=[new(){Label="command",Exact=true,Aliases=["chmod 600 key.txt"]}];Assert.Equal(passed,RubricGrader.Grade(r,answer).Passed);}

}
