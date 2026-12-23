using System.Text.RegularExpressions;

namespace CyberLabs.Domain;

/// <summary>
/// Code-engine simulation: the student writes full program source in one editor;
/// grading executes that source against declared test cases (real functional
/// verification), plus an optional text-comparison goal against a hidden model.
///
/// Safety model (important): the student is not running on the host. Source is
/// written to an isolated per-session directory and executed in a child process
/// with a wall-clock limit, an output cap and a strictly allow-listed binary
/// (compiler or interpreter). The program receives test input on stdin and its
/// output is compared to the expected output. Nothing else is reachable — there
/// is no interactive shell, no network is opened and the process runs without
/// the caller's privileges. This replaces plain text comparison as the primary
/// correctness signal while still allowing a structural/text goal where
/// execution alone is not the point.
/// </summary>
public static class CodeSimulationEngine {

 public const string Key="Code";
 public static readonly IReadOnlyList<string> Languages=["cpp","python"];
 /// <summary>Max bytes accepted for the whole code field batch (source + revision marker).</summary>
 public const int CodeFieldLimit=8192;

 public static bool IsAllowedLanguage(string? language)=>Languages.Contains(language?.ToLowerInvariant());

 /// <summary>Reference (model) code for the structural/text-comparison goal (max 4000 chars). Never exposed to students.</summary>
 public static string ReferenceCode(SimEnvironment e)=>e.Reference.Length>SimulationCodeComparison.MaxCharacters?e.Reference[..SimulationCodeComparison.MaxCharacters]:e.Reference;

 public static SimActivity Template(string language="cpp")=>SimulationTemplates.CreateCode(language);

 /// <summary>Compile (cpp) the submitted source. Returns build stdout/stderr for feedback.</summary>
 public static (bool ok,string stdout,string stderr) Build(SimEnvironment e,SimState state,string workingDir)
 {
  if(Normalize(e.Language)=="python")return(true,"","");
  var source=Path.Combine(workingDir,"solution.cpp");
  File.WriteAllText(source,state.Code);
  var binary=Path.Combine(workingDir,BinaryName);
  var arguments=$@"-O2 -std=c++17 -o ""{binary}"" ""{source}""";
  var (code,outp,errp)=CodeProcessRunner.Run(CodeProcessRunner.GccPath,arguments,workingDir,"");
  return(code==0,outp,errp);
 }

 /// <summary>Execute the submitted program against every test case and grade functional correctness.</summary>
 public static CodeExecutionResult Execute(SimActivity activity,SimState state,string workingDir)
 {
  var e=activity.Environment;
  var result=new CodeExecutionResult{CasesTotal=activity.App.Goals.Sum(g=>g.TestCases.Count)};
  Directory.CreateDirectory(workingDir);
  var language=Normalize(e.Language);
  var cppBinary=Path.Combine(workingDir,BinaryName);
  var pySource=Path.Combine(workingDir,"solution.py");

  if(language=="cpp")
  {
   var (ok,_,errp)=Build(e,state,workingDir);
   result.Compiled=ok;
   if(!ok){result.Executed=false;result.Stderr=errp;result.Error="لم يتم تجميع البرنامج. تم عرض أخطاء الترجمة أعلاه.";return result;}
  }
  else{File.WriteAllText(pySource,state.Code);result.Compiled=true;}

  result.Executed=true;
  var allPass=true;
  foreach(var goal in activity.App.Goals)
  {
   foreach(var test in goal.TestCases)
   {
    var (program,args)=language=="cpp"?(cppBinary,""):(CodeProcessRunner.PythonPath,$"\"{pySource}\"");
    var (code,stdout,stderr)=CodeProcessRunner.Run(program,args,workingDir,test.Input);
    var passed=code==0&&Matches(stdout,test.Expected);
    if(!passed)allPass=false;
    result.Cases.Add(new SimTestCaseOutcome{Input=test.Input,Expected=test.Expected,Actual=stdout,Passed=passed,Reason=!passed?(code!=0?$"كود الإخراج {code}":"المخرجات لا تتطابق مع المطلوب"):""});
    result.Stderr=Append(result.Stderr,stderr);
    result.Stdout=Append(result.Stdout,stdout);
    result.ExitCode=code;
   }
  }
  result.CasesPassed=result.Cases.Count(c=>c.Passed);
  result.Percentage=result.CasesTotal>0?Math.Round((decimal)result.CasesPassed*100/result.CasesTotal,2):0;
  if(!allPass&&result.Error.Length==0)result.Error=result.Cases.Count>0?"فشل اختبار واحد أو أكثر (راجع تفاصيل كل حالة).":"لم تنجح الاختبارات.";
  return result;
 }

 /// <summary>Grade a goal. CodeExecutes → execution passed; CodeMatches → text comparison ≥ threshold.</summary>
 public static bool EvaluateGoal(SimGoal goal,SimEnvironment e,SimState state,CodeExecutionResult? result)
 {
  result??=state.CodeResult;
  return goal.Kind switch
  {
   "CodeExecutes"=>result!=null&&result.Executed&&result.Compiled&&(goal.TestCases.Count>0?result.Cases.Count>0&&result.Cases.All(c=>c.Passed):result.ExitCode==0),
   "CodeMatches"=>SimulationCodeComparison.Compare(ReferenceCode(e),state.Code,goal.MinimumPercent).Accepted,
   _=>false
  };
 }

 private static string BinaryName=>OperatingSystem.IsWindows()?"solution.exe":"solution.out";

 private static string Normalize(string? language)
 {
  var lang=(language??"cpp").ToLowerInvariant();
  return lang=="python"?"python":"cpp";
 }

 private static string Append(string current,string extra)
 {
  if(extra.Length==0)return current;
  var combined=current.Length>0?current+"\n"+extra:extra;
  return combined.Length>OutputCap?combined[..OutputCap]:combined;
 }

 private static bool Matches(string actual,string expected)
 {
  if(expected.Trim()==actual.Trim())return true;
  var normalize=new Regex(@"\s+").Replace(actual.Trim()," ");
  var expectedN=new Regex(@"\s+").Replace(expected.Trim()," ");
  return normalize==expectedN;
 }

 private const int OutputCap=16384;
}
