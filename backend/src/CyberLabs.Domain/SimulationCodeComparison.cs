namespace CyberLabs.Domain;

/// <summary>
/// Bounded text comparison only. This does not execute code or establish program correctness.
/// The caller must keep the reference private and enforce authorization and rate limits.
/// </summary>
public static class SimulationCodeComparison {
 public const int MaxCharacters = 4000;
 public const int MaxReportedLines = 100;
 public record Result(decimal SimilarityPercent, bool Accepted, IReadOnlyList<int> DifferingStudentLines, bool AdditionalDifferences, int DifferingChars=0, int ReferenceLength=0, int StudentLength=0);

 // Only line endings are normalized: whitespace, capitalization and punctuation remain significant.
 static string Normalize(string s) => s.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
 public static Result Compare(string reference, string submission, decimal minimumPercent) {
  ArgumentNullException.ThrowIfNull(reference);
  ArgumentNullException.ThrowIfNull(submission);
  if(reference.Length > MaxCharacters || submission.Length > MaxCharacters)
   throw new ArgumentOutOfRangeException(nameof(submission), "Code exceeds the comparison limit.");
  if(minimumPercent < 0 || minimumPercent > 100)
   throw new ArgumentOutOfRangeException(nameof(minimumPercent));
  reference=Normalize(reference); submission=Normalize(submission);
  var max=Math.Max(reference.Length,submission.Length);
  // Compare exact values, without rounding, against the threshold.
  var distance=Distance(reference,submission);
  var exact=max==0?100m:100m*(max-distance)/max;
  var (lines,more)=DifferingLines(reference,submission);
  return new(Math.Round(exact,2,MidpointRounding.AwayFromZero),exact>=minimumPercent,lines,more,distance,reference.Length,submission.Length);
 }
 static int Distance(string a,string b) {
  if(a.Length>b.Length)(a,b)=(b,a);
  var previous=new int[a.Length+1]; var current=new int[a.Length+1];
  for(var i=0;i<=a.Length;i++)previous[i]=i;
  for(var j=1;j<=b.Length;j++){
   current[0]=j;
   for(var i=1;i<=a.Length;i++)current[i]=Math.Min(Math.Min(current[i-1]+1,previous[i]+1),previous[i-1]+(a[i-1]==b[j-1]?0:1));
   (previous,current)=(current,previous);
  }
  return previous[a.Length];
 }
 // Line numbers are approximate hints, not compiler diagnostics. A missing final line is
 // indicated by the next line number, even when that line does not yet exist in submission.
 static (IReadOnlyList<int>,bool) DifferingLines(string reference,string submission) {
  var expected=reference.Split('\n');var actual=submission.Split('\n');var lines=new List<int>();bool more=false;
  for(var i=0;i<Math.Max(expected.Length,actual.Length);i++){
   if(i<expected.Length && i<actual.Length && expected[i]==actual[i])continue;
   if(lines.Count<MaxReportedLines)lines.Add(i+1);else more=true;
  }
  return (lines,more);
 }
}
