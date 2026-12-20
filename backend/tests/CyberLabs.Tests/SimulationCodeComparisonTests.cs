using CyberLabs.Domain;
namespace CyberLabs.Tests;
public class SimulationCodeComparisonTests {
 [Fact] public void LineEndingDifferencesAreNormalized(){var r=SimulationCodeComparison.Compare("a\r\nb\r", "a\nb\n",100);Assert.Equal(100m,r.SimilarityPercent);Assert.True(r.Accepted);Assert.Empty(r.DifferingStudentLines);}
 [Fact] public void SimilarityIsTextOnlyAndReturnsLineHints(){var r=SimulationCodeComparison.Compare("a\nb\nc", "a\nx\nc",90);Assert.Equal(80m,r.SimilarityPercent);Assert.False(r.Accepted);Assert.Equal(new[]{2},r.DifferingStudentLines);}
 [Fact] public void ThresholdUsesUnroundedScore(){var r=SimulationCodeComparison.Compare(new string('a', 3001),new string('a',3000)+"b",99.97m);Assert.Equal(99.97m,r.SimilarityPercent);Assert.False(r.Accepted);}
 [Fact] public void MissingLinePointsToWhereItWouldBe(){var r=SimulationCodeComparison.Compare("a\nb", "a",0);Assert.Equal(new[]{2},r.DifferingStudentLines);}
 [Fact] public void EmptyStringsAreIdentical(){var r=SimulationCodeComparison.Compare("", "",100);Assert.Equal(100m,r.SimilarityPercent);Assert.True(r.Accepted);}
 [Fact] public void RejectsOversizeAndInvalidThreshold(){Assert.Throws<ArgumentOutOfRangeException>(()=>SimulationCodeComparison.Compare(new string('a',4001),"",90));Assert.Throws<ArgumentOutOfRangeException>(()=>SimulationCodeComparison.Compare("a","a",101));}
 [Fact] public void BoundsDiagnostics(){var r=SimulationCodeComparison.Compare(string.Join('\n',Enumerable.Repeat("a",110)),string.Join('\n',Enumerable.Repeat("b",110)),0);Assert.Equal(100,r.DifferingStudentLines.Count);Assert.True(r.AdditionalDifferences);}
}
