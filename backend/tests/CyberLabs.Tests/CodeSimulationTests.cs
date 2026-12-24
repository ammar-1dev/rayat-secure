using CyberLabs.Domain;
using CyberLabs.Api;
namespace CyberLabs.Tests;

/// <summary>
/// Verifies the Code-engine simulation: template, validation, and real functional
/// execution grading (compile → run against test cases → pass/fail). This is the
/// requirement-9 guarantee: correctness is established by execution, not text match.
/// </summary>
public class CodeSimulationTests {

 const string GoodCpp="#include <bits/stdc++.h>\nint main(){int a,b;std::cin>>a>>b;std::cout<<a+b<<'\\n';return 0;}";
 const string BadCpp="#include <bits/stdc++.h>\nint main(){std::cout<<0<<'\\n';return 0;}";
 const string NonCompilingCpp="this is not valid c++ code and will not compile";
 const string GoodPython="import sys\na,b=map(int,sys.stdin.read().split())\nprint(a+b)";

 static SimActivity Template(string language="cpp")=>CodeSimulationEngine.Template(language);
 static SimActivity ExecTemplate(string language="cpp"){
  var a=CodeSimulationEngine.Template(language);
  a.App.Goals.Add(new SimGoal{Title="Execute",Kind="CodeExecutes",Points=70,TestCases=[new SimTestCase{Input="3 5",Expected="8"}]});
  return a;
 }

 [Fact]
 public void Code_template_validates(){
  var activity=Template();
  Assert.Empty(SimRules.Validate(activity));
  Assert.Equal(CodeSimulationEngine.Key,activity.Environment.Engine);
  Assert.Contains(activity.App.Goals,g=>g.Kind=="CodeMatches"&&g.MinimumPercent==80m);
 }

 [Fact]
 public void Code_template_rejects_unknown_goal_kind(){
  var activity=Template();
  activity.App.Goals.Add(new SimGoal{Title="bad",Kind="FileExists"});
  Assert.Contains(SimRules.Validate(activity),e=>e.Contains("نوع هدف"));
 }

 [Fact]
 public void Code_template_rejects_disallowed_language(){
  var activity=Template();
  activity.Environment.Language="javascript";
  Assert.Contains(SimRules.Validate(activity),e=>e.Contains("لغة البرمجة"));
 }

 [Fact]
 public void Code_executes_correct_cpp_and_passes(){
  var activity=ExecTemplate("cpp");
  var state=new SimState{Code=GoodCpp};
  var dir=Temp();
  try{
   var result=CodeSimulationEngine.Execute(activity,state,dir);
   Assert.True(result.Compiled);
   Assert.True(result.Executed);
   Assert.Equal(1,result.CasesTotal);
   Assert.True(result.CasesPassed==1,$"Cases[0]: code={result.ExitCode} expected={result.Cases[0].Expected} actual={result.Cases[0].Actual} reason={result.Cases[0].Reason} err={result.Stderr}");
   Assert.Equal(100,result.Percentage);
   var executeGoal=activity.App.Goals.First(g=>g.Kind=="CodeExecutes");
   Assert.True(CodeSimulationEngine.EvaluateGoal(executeGoal,activity.Environment,state,result));
  }finally{TryDelete(dir);}
 }

 [Fact]
 public void Code_executes_wrong_cpp_output_and_fails(){
  var activity=ExecTemplate("cpp");
  // Compiles, runs, but prints the wrong answer → functional failure.
  var state=new SimState{Code=BadCpp};
  var dir=Temp();
  try{
   var result=CodeSimulationEngine.Execute(activity,state,dir);
   Assert.True(result.Compiled);
   Assert.Equal(0,result.CasesPassed);
   Assert.Equal(0,result.Percentage);
   var executeGoal=activity.App.Goals.First(g=>g.Kind=="CodeExecutes");
   Assert.False(CodeSimulationEngine.EvaluateGoal(executeGoal,activity.Environment,state,result));
  }finally{TryDelete(dir);}
 }

 [Fact]
 public void Code_failing_to_compile_is_reported_not_thrown(){
  var activity=Template("cpp");
  var state=new SimState{Code=NonCompilingCpp};
  var dir=Temp();
  try{
   var result=CodeSimulationEngine.Execute(activity,state,dir);
   Assert.False(result.Compiled);
   Assert.False(result.Executed);
   Assert.False(string.IsNullOrEmpty(result.Stderr));
   Assert.Contains("تجميع",result.Error);
  }finally{TryDelete(dir);}
 }

 [Fact]
 public void Code_executes_correct_python_and_passes(){
  var activity=ExecTemplate("python");
  var state=new SimState{Code=GoodPython};
  var dir=Temp();
  try{
   var result=CodeSimulationEngine.Execute(activity,state,dir);
   Assert.True(result.Compiled);
   Assert.True(result.Executed);
   Assert.Equal(1,result.CasesPassed);
   Assert.Equal(100,result.Percentage);
  }finally{TryDelete(dir);}
 }

 [Fact]
 public void Code_matches_grades_against_hidden_reference(){
  var activity=Template("cpp");
  var matchGoal=activity.App.Goals.First(g=>g.Kind=="CodeMatches");
  var reference=CodeSimulationEngine.ReferenceCode(activity.Environment);
  Assert.False(string.IsNullOrEmpty(reference));
  var dir=Temp();
  try{
   // The hidden reference is not the starter; grading compares against it.
   var refState=new SimState{Code=reference};
   var refResult=CodeSimulationEngine.Execute(activity,refState,dir);
   Assert.True(CodeSimulationEngine.EvaluateGoal(matchGoal,activity.Environment,refState,refResult));
   // A completely different program fails the text-comparison goal.
   var diffState=new SimState{Code="totally different program content no relation to the model"};
   var diffResult=CodeSimulationEngine.Execute(activity,diffState,dir);
   Assert.False(CodeSimulationEngine.EvaluateGoal(matchGoal,activity.Environment,diffState,diffResult));
  }finally{TryDelete(dir);}
 }

 [Fact]
 public void Code_engine_is_registered_in_adapter_registry(){
  var adapter=SimulationAdapters.Require(CodeSimulationEngine.Key);
  Assert.Equal(CodeSimulationEngine.Key,adapter.Key);
  Assert.Contains(CodeSimulationEngine.Languages,l=>l=="cpp");
  Assert.Contains(CodeSimulationEngine.Languages,l=>l=="python");
 }

 [Fact]
 public void Code_environment_passes_environment_check(){
  var activity=Template("cpp");
  SimulationService.CheckEnvironment(activity.Environment);
  SimulationService.CheckEnvironment(Template("python").Environment);
 }

 [Fact]
 public void Code_export_import_roundtrip_preserves_all_fields(){
  var activity=ExecTemplate("cpp");
  var (fileName,contentType,json)=UnifiedSimulationPackageRules.Export(activity);
  Assert.EndsWith(UnifiedSimulationPackageRules.CodeExtension,fileName);
  Assert.Equal("application/json",contentType);
  var preview=UnifiedSimulationPackageRules.ParseAndValidate(json,UnifiedSimulationPackageRules.CodeKind);
  var env=preview.Activity.Environment;
  var app=preview.Activity.App;
  Assert.Equal("code",preview.Kind);
  Assert.Equal("cpp",env.Language);
  Assert.False(string.IsNullOrEmpty(env.Reference));
  Assert.Equal("",app.Code);
  // Also confirm a custom non-empty starterCode roundtrips accurately if an author explicitly provides one.
  activity.App.Code="#include <iostream>\n";
  var customPreview=UnifiedSimulationPackageRules.ParseAndValidate(UnifiedSimulationPackageRules.Export(activity).json,UnifiedSimulationPackageRules.CodeKind);
  Assert.Equal("#include <iostream>\n",customPreview.Activity.App.Code);
  var executeGoal=app.Goals.Single(g=>g.Kind=="CodeExecutes");
  Assert.NotEmpty(executeGoal.TestCases);
  Assert.Equal("3 5",executeGoal.TestCases[0].Input);
  Assert.Equal("8",executeGoal.TestCases[0].Expected);
  Assert.Contains(app.Goals,g=>g.Kind=="CodeMatches"&&g.MinimumPercent==80m);
 }

 static string Temp()=>Path.Combine(Path.GetTempPath(),"rayat-code-test-"+Guid.NewGuid().ToString("N"));
 static void TryDelete(string dir){try{if(Directory.Exists(dir))Directory.Delete(dir,true);}catch{}}
}
