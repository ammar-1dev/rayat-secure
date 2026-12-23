using System.Text;
using System.Text.Json;
using CyberLabs.Domain;

namespace CyberLabs.Tests;

public class UnifiedSimulationTests {
 static string RepoRoot(){
  var dir=new DirectoryInfo(AppContext.BaseDirectory);
  while(dir!=null&&!File.Exists(Path.Combine(dir.FullName,"frontend","package.json")))dir=dir.Parent;
  Assert.NotNull(dir);
  return dir!.FullName;
 }

 [Fact]
 public void Builtin_themes_has_5_code_and_5_terminal_distinct_themes(){
  Assert.Equal(5,SimThemes.CodeThemes.Count);
  Assert.Equal(5,SimThemes.TerminalThemes.Count);
  Assert.Equal(10,SimThemes.All.Count);
  Assert.Equal(10,SimThemes.All.Select(t=>t.Id).Distinct(StringComparer.Ordinal).Count());
  foreach(var t in SimThemes.All){
   Assert.False(string.IsNullOrWhiteSpace(t.NameAr));
   Assert.Matches("^#[0-9a-fA-F]{6}$",t.Accent);
   Assert.Matches("^#[0-9a-fA-F]{6}$",t.Console);
  }
  // Cross-family rejection
  Assert.NotEmpty(SimThemes.Validate(new SimAppearance{Theme="term-ubuntu-purple"},"code"));
  Assert.NotEmpty(SimThemes.Validate(new SimAppearance{Theme="code-vscode-dark"},"terminal"));
  Assert.Empty(SimThemes.Validate(new SimAppearance{Theme="code-dracula"},"code"));
  Assert.Empty(SimThemes.Validate(new SimAppearance{Theme="term-powershell-blue"},"terminal"));
 }

 [Fact]
 public void Terminal_unified_roundtrip_preserves_appearance_variables_and_flag_config(){
  var act=SimulationTemplates.Create("Linux");
  act.Environment.Appearance=new SimAppearance{Theme="term-kali-cyber",FontFamily="mono",FontSize=15,AccentColor="#22d3ee"};
  act.Variables=[new SimVariable{Key="targetDir",Label="Dir",Value="/home/student",Description="Main path"}];
  act.FlagConfig=new SimFlagConfig{RevealOnTasksComplete=true,Label="Lab Flag",Hint="Finish tasks"};

  var (fileName,contentType,json)=UnifiedSimulationPackageRules.Export(act);
  Assert.EndsWith(UnifiedSimulationPackageRules.TerminalExtension,fileName);
  Assert.Equal("application/json",contentType);

  var preview=UnifiedSimulationPackageRules.ParseAndValidate(json,"terminal");
  Assert.Equal("terminal",preview.Kind);
  Assert.Equal("Linux",preview.Engine);
  Assert.Equal("term-kali-cyber",preview.Appearance.Theme);
  Assert.Equal(15,preview.Appearance.FontSize);
  Assert.Equal("#22d3ee",preview.Appearance.AccentColor);
  Assert.Single(preview.Variables);
  Assert.True(preview.FlagConfig.RevealOnTasksComplete);
  Assert.Equal(act.App.Goals.Count,preview.TasksCount);
 }

 [Fact]
 public void Code_unified_roundtrip_preserves_language_tests_and_appearance(){
  var act=CodeSimulationEngine.Template("python");
  act.Environment.Appearance=new SimAppearance{Theme="code-vscode-dark",FontFamily="code",FontSize=14,AccentColor="#569cd6"};
  act.FlagConfig=new SimFlagConfig{RevealOnTasksComplete=true,Label="Code Flag",Hint="Pass all tests"};

  var (fileName,_,json)=UnifiedSimulationPackageRules.Export(act);
  Assert.EndsWith(UnifiedSimulationPackageRules.CodeExtension,fileName);

  var preview=UnifiedSimulationPackageRules.ParseAndValidate(json,"code");
  Assert.Equal("code",preview.Kind);
  Assert.Equal("Code",preview.Engine);
  Assert.Equal("python",preview.Language);
  Assert.Equal("code-vscode-dark",preview.Appearance.Theme);
  Assert.True(preview.FlagConfig.RevealOnTasksComplete);
  Assert.Contains(preview.Activity.App.Goals,g=>g.Kind=="CodeExecutes"&&g.TestCases.Count>0);
 }

 [Fact]
 public void Rejects_legacy_format_1_and_external_payloads(){
  const string legacyFormat1="""{"format":1,"type":"RayatSecure-Simulation","environment":null,"app":null}""";
  Assert.Throws<DomainError>(()=>UnifiedSimulationPackageRules.ParseAndValidate(legacyFormat1));
  Assert.Throws<DomainError>(()=>UnifiedSimulationPackageRules.ParseAndValidate(legacyFormat1,"terminal"));
  Assert.Throws<DomainError>(()=>UnifiedSimulationPackageRules.ParseAndValidate(legacyFormat1,"code"));

  const string legacyExternal="""{"format":2,"type":"RayatSecure-ExternalSimulation","name":"old","version":"1.0.0"}""";
  Assert.Throws<DomainError>(()=>UnifiedSimulationPackageRules.ParseAndValidate(legacyExternal));
 }

 [Fact]
 public void Strict_separation_rejects_mismatched_simulation_types(){
  var (_,_,termJson)=UnifiedSimulationPackageRules.Export(SimulationTemplates.Create("Linux"));
  var (_,_,codeJson)=UnifiedSimulationPackageRules.Export(CodeSimulationEngine.Template("cpp"));

  Assert.Throws<DomainError>(()=>UnifiedSimulationPackageRules.ParseAndValidate(termJson,"code"));
  Assert.Throws<DomainError>(()=>UnifiedSimulationPackageRules.ParseAndValidate(codeJson,"terminal"));
 }

 [Fact]
 public void Rejects_unknown_fields_and_invalid_appearance(){
  var (_,_,termJson)=UnifiedSimulationPackageRules.Export(SimulationTemplates.Create("Linux"));
  var tampered=termJson.TrimEnd()[..^1]+",\"unexpected\":true}";
  Assert.Throws<DomainError>(()=>UnifiedSimulationPackageRules.ParseAndValidate(tampered,"terminal"));

  var badTheme=new SimAppearance{Theme="neon-unknown",FontFamily="mono",FontSize=13};
  Assert.NotEmpty(SimThemes.Validate(badTheme));

  var badFontSize=new SimAppearance{Theme="dark-slate",FontFamily="mono",FontSize=40};
  Assert.NotEmpty(SimThemes.Validate(badFontSize));

  var badHex=new SimAppearance{Theme="dark-slate",FontFamily="mono",FontSize=13,AccentColor="red"};
  Assert.NotEmpty(SimThemes.Validate(badHex));
 }

 [Fact]
 public void Rejects_duplicate_json_keys(){
  var (_,_,termJson)=UnifiedSimulationPackageRules.Export(SimulationTemplates.Create("Linux"));
  var dup=termJson.Replace("\"format\": 2","\"format\": 2, \"format\": 2");
  if(!dup.Contains("\"format\": 2, \"format\": 2"))dup=termJson.Replace("\"format\":2","\"format\":2,\"format\":2");
  Assert.Throws<DomainError>(()=>UnifiedSimulationPackageRules.ParseAndValidate(dup,"terminal"));
 }

 [Theory]
 [InlineData("linux-network-demo.rayatterm","terminal")]
 [InlineData("python-sum-demo.rayatcode","code")]
 [InlineData("cpp-sum-demo.rayatcode","code")]
 public void Example_demo_files_validate_cleanly(string fileName,string expectedKind){
  var path=Path.Combine(RepoRoot(),"frontend","public","examples",fileName);
  Assert.True(File.Exists(path),$"Missing example file: {path}");
  var raw=File.ReadAllText(path,Encoding.UTF8);
  var preview=UnifiedSimulationPackageRules.ParseAndValidate(raw,expectedKind);
  Assert.Equal(expectedKind,preview.Kind);
  Assert.True(preview.TasksCount>0);
  Assert.True(preview.FlagConfig.RevealOnTasksComplete);
  Assert.NotEmpty(preview.Appearance.Theme);
  Assert.NotEmpty(preview.Variables);
 }

 [Fact]
 public void Json_schemas_are_valid_and_match_type_constants(){
  foreach(var (kind,expectedType) in new[]{("terminal",UnifiedSimulationPackageRules.TerminalType),("code",UnifiedSimulationPackageRules.CodeType)}){
   var schemaText=UnifiedSimulationPackageRules.JsonSchema(kind);
   using var doc=JsonDocument.Parse(schemaText);
   Assert.Equal(expectedType,doc.RootElement.GetProperty("properties").GetProperty("type").GetProperty("const").GetString());
   Assert.Equal(2,doc.RootElement.GetProperty("properties").GetProperty("format").GetProperty("const").GetInt32());
  }
 }

 [Fact]
 public void Event_privacy_redacts_known_flags_in_verify_fields(){
  var state=new SimState{Flag="FLAG{secret-session-123}"};
  var redacted=SimulationEventPrivacy.Input("Verify","","",new Dictionary<string,string>{["code"]="print('FLAG{secret-session-123}')"},state);
  Assert.DoesNotContain("secret-session-123",redacted);
  using var doc=JsonDocument.Parse(redacted);
  Assert.Contains(SimulationEventPrivacy.Hidden,doc.RootElement.GetProperty("code").GetString()!);
 }

 [Fact]
 public void Code_executes_goal_requires_all_test_cases_to_pass(){
  var env=new SimEnvironment{Engine=CodeSimulationEngine.Key,Language="python"};
  var state=new SimState();
  var goal=new SimGoal{Kind="CodeExecutes",TestCases=[new SimTestCase{Input="1 2",Expected="3"},new SimTestCase{Input="2 2",Expected="4"}]};
  var failing=new CodeExecutionResult{Compiled=true,Executed=true,ExitCode=0,Cases=[new(){Passed=true},new(){Passed=false}]};
  Assert.False(CodeSimulationEngine.EvaluateGoal(goal,env,state,failing));

  var passing=new CodeExecutionResult{Compiled=true,Executed=true,ExitCode=0,Cases=[new(){Passed=true},new(){Passed=true}]};
  Assert.True(CodeSimulationEngine.EvaluateGoal(goal,env,state,passing));
 }
}
