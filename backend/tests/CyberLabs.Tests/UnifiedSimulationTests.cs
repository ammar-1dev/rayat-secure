using System.Text;
using System.Text.Json;
using CyberLabs.Api;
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
  Assert.NotEmpty(SimThemes.Validate(new SimAppearance{Theme="term-ubuntu-purple"},"code"));
  Assert.NotEmpty(SimThemes.Validate(new SimAppearance{Theme="code-vscode-dark"},"terminal"));
  Assert.Empty(SimThemes.Validate(new SimAppearance{Theme="code-dracula"},"code"));
  Assert.Empty(SimThemes.Validate(new SimAppearance{Theme="term-powershell-blue"},"terminal"));
 }

 [Fact]
 public void Terminal_unified_roundtrip_preserves_full_clone_and_pass_percentage(){
  var act=SimulationTemplates.Create("Linux");
  act.Environment.Appearance=new SimAppearance{Theme="term-kali-cyber",FontFamily="mono",FontSize=15,AccentColor="#22d3ee"};
  act.Variables=[new SimVariable{Key="targetDir",Label="Dir",Value="/home/student",Description="Main path"}];
  act.PassPercentage=85m;
  act.Environment.Files.Add(new SimFile{Path="/home/student/secret.txt",Content="hello\n",Permissions="600"});

  var (fileName,contentType,json)=UnifiedSimulationPackageRules.Export(act);
  Assert.EndsWith(UnifiedSimulationPackageRules.TerminalExtension,fileName);
  Assert.Equal("application/json",contentType);
  Assert.DoesNotContain("flagConfig",json);

  var preview=UnifiedSimulationPackageRules.ParseAndValidate(json,"terminal");
  Assert.Equal("terminal",preview.Kind);
  Assert.Equal("Linux",preview.Engine);
  Assert.Equal("term-kali-cyber",preview.Appearance.Theme);
  Assert.Equal(15,preview.Appearance.FontSize);
  Assert.Equal("#22d3ee",preview.Appearance.AccentColor);
  Assert.Equal(85m,preview.PassPercentage);
  Assert.Single(preview.Variables);
  Assert.Equal(act.App.Goals.Count,preview.TasksCount);
  Assert.Contains(preview.Activity.Environment.Files,f=>f.Path=="/home/student/secret.txt"&&f.Permissions=="600");
 }

 [Fact]
 public void Code_unified_roundtrip_preserves_compare_only_rename_identifiers_and_appearance(){
  var act=CodeSimulationEngine.Template("python");
  act.Environment.Appearance=new SimAppearance{Theme="code-vscode-dark",FontFamily="code",FontSize=14,AccentColor="#569cd6"};
  act.PassPercentage=80m;
  act.RenameIdentifiers=["nodesCount","grade"];

  var (fileName,_,json)=UnifiedSimulationPackageRules.Export(act);
  Assert.EndsWith(UnifiedSimulationPackageRules.CodeExtension,fileName);
  Assert.DoesNotContain("flagConfig",json);

  var preview=UnifiedSimulationPackageRules.ParseAndValidate(json,"code");
  Assert.Equal("code",preview.Kind);
  Assert.Equal("Code",preview.Engine);
  Assert.Equal("python",preview.Language);
  Assert.Equal("code-vscode-dark",preview.Appearance.Theme);
  Assert.Equal(80m,preview.PassPercentage);
  Assert.Equal(["nodesCount","grade"],preview.RenameIdentifiers);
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

  Assert.NotEmpty(SimThemes.Validate(new SimAppearance{Theme="neon-unknown",FontFamily="mono",FontSize=13}));
  Assert.NotEmpty(SimThemes.Validate(new SimAppearance{Theme="dark-slate",FontFamily="mono",FontSize=40}));
  Assert.NotEmpty(SimThemes.Validate(new SimAppearance{Theme="dark-slate",FontFamily="mono",FontSize=13,AccentColor="red"}));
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
 [InlineData("cpp-variables-loop-exam.rayatcode","code")]
 public void Example_demo_files_validate_cleanly(string fileName,string expectedKind){
  var path=Path.Combine(RepoRoot(),"frontend","public","examples",fileName);
  Assert.True(File.Exists(path),$"Missing example file: {path}");
  var raw=File.ReadAllText(path,Encoding.UTF8);
  var preview=UnifiedSimulationPackageRules.ParseAndValidate(raw,expectedKind);
  Assert.Equal(expectedKind,preview.Kind);
  Assert.True(preview.TasksCount>0);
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
   Assert.False(doc.RootElement.GetProperty("properties").TryGetProperty("flagConfig",out _));
  }
  using var codeDoc=JsonDocument.Parse(UnifiedSimulationPackageRules.JsonSchema("code"));
  Assert.True(codeDoc.RootElement.GetProperty("properties").TryGetProperty("renameIdentifiers",out _));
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
 public void Code_compare_only_scores_exact_percent_delta_and_never_leaks_reference(){
  var refCode=new string('a',100);
  var stu80=new string('a',80)+new string('x',20);
  var stu79=new string('a',79)+new string('x',21);

  var spec=new SimActivity{
   Environment=new SimEnvironment{Engine=CodeSimulationEngine.Key,Language="cpp",Reference=refCode},
   PassPercentage=80m,
   App=new SimApp{Engine=CodeSimulationEngine.Key,Goals=[new SimGoal{Title="Match",Kind="CodeMatches",Points=100,MinimumPercent=80m}]}
  };
  Assert.True(SimulationService.IsCompareOnlyCode(spec));

  var st80=new SimState{Code=stu80};
  var c80=JsonSerializer.SerializeToElement(SimulationService.BuildCodeComparison(spec,st80,80m));
  Assert.Equal(80m,c80.GetProperty("similarityPercent").GetDecimal());
  Assert.Equal(0m,c80.GetProperty("deltaPercent").GetDecimal());
  Assert.True(c80.GetProperty("accepted").GetBoolean());
  Assert.Equal(20,c80.GetProperty("differingChars").GetInt32());
  Assert.Equal(80m,SimulationService.RequiredGoalsPercentage(spec,st80));

  var st95=new SimState{Code=new string('a',95)+new string('z',5)};
  var c95=JsonSerializer.SerializeToElement(SimulationService.BuildCodeComparison(spec,st95,80m));
  Assert.Equal(95m,c95.GetProperty("similarityPercent").GetDecimal());
  Assert.Equal(15m,c95.GetProperty("deltaPercent").GetDecimal());
  Assert.True(c95.GetProperty("accepted").GetBoolean());

  var st79=new SimState{Code=stu79};
  var c79=JsonSerializer.SerializeToElement(SimulationService.BuildCodeComparison(spec,st79,80m));
  Assert.Equal(79m,c79.GetProperty("similarityPercent").GetDecimal());
  Assert.Equal(-1m,c79.GetProperty("deltaPercent").GetDecimal());
  Assert.False(c79.GetProperty("accepted").GetBoolean());
  Assert.Equal(21,c79.GetProperty("differingChars").GetInt32());
 }

 [Fact]
 public void Same_length_renamer_generates_collision_free_readable_identifiers_and_preserves_labels(){
  var path=Path.Combine(RepoRoot(),"frontend","public","examples","cpp-variables-loop-exam.rayatcode");
  var preview=UnifiedSimulationPackageRules.ParseAndValidate(File.ReadAllText(path,Encoding.UTF8),"code");
  Assert.Equal(80m,preview.Activity.PassPercentage);
  Assert.Equal(4,preview.Activity.Variants.Count);
  Assert.Equal(["nodesCount","latencyMs","grade","isSecure"],preview.Activity.RenameIdentifiers);
  Assert.True(SimulationService.IsCompareOnlyCode(preview.Activity));

  var originalInstructions=preview.Activity.App.Instructions;
  var samples=Enumerable.Range(1,30).Select(seed=>SimVariantPersonalizer.Personalize(preview.Activity,seed)).ToList();

  foreach(var s in samples){
   Assert.DoesNotContain("{{",s.App.Instructions);
   Assert.DoesNotContain("{{",s.App.Code);
   Assert.DoesNotContain("{{",s.Environment.Reference);
   // Case-sensitive label "Grade: " must remain intact while variable name is renamed!
   Assert.Contains("\"Grade: \"",s.Environment.Reference);
   // Every personalized reference code must have the EXACT SAME character length as the original (modulo variant value digits).
   // Check declared identifiers lengths directly via regex on int/double/char/bool lines.
   var mInt=System.Text.RegularExpressions.Regex.Match(s.Environment.Reference,@"int\s+([A-Za-z_]\w*)\s*=");
   var mDbl=System.Text.RegularExpressions.Regex.Match(s.Environment.Reference,@"double\s+([A-Za-z_]\w*)\s*=");
   var mChr=System.Text.RegularExpressions.Regex.Match(s.Environment.Reference,@"char\s+([A-Za-z_]\w*)\s*=");
   var mBol=System.Text.RegularExpressions.Regex.Match(s.Environment.Reference,@"bool\s+([A-Za-z_]\w*)\s*=");
   Assert.True(mInt.Success&&mDbl.Success&&mChr.Success&&mBol.Success);
   Assert.Equal("nodesCount".Length,mInt.Groups[1].Value.Length);
   Assert.Equal("latencyMs".Length,mDbl.Groups[1].Value.Length);
   Assert.Equal("grade".Length,mChr.Groups[1].Value.Length);
   Assert.Equal("isSecure".Length,mBol.Groups[1].Value.Length);
   var ids=new[]{mInt.Groups[1].Value,mDbl.Groups[1].Value,mChr.Groups[1].Value,mBol.Groups[1].Value};
   Assert.Equal(4,ids.Distinct(StringComparer.OrdinalIgnoreCase).Count());
   // Instruction text must match the exact same renamed variables as the reference code.
   foreach(var id in ids)Assert.Contains(id,s.App.Instructions);
  }

  // Must produce multiple distinct variable name sets across seeds.
  Assert.True(samples.Select(s=>System.Text.RegularExpressions.Regex.Match(s.Environment.Reference,@"char\s+(\w+)").Groups[1].Value).Distinct().Count()>=5);
  Assert.Equal(originalInstructions,preview.Activity.App.Instructions);
 }

 [Fact]
 public void Universal_terminal_emulator_supports_editors_navigation_kali_windows_and_router(){
  // Linux + Kali + editor read/write (template already carries all SimRules.LinuxCommands)
  var linuxAct=SimulationTemplates.Create("Linux");
  var linuxEnv=linuxAct.Environment;
  var st=SimulationEngine.Create(linuxAct,"rayat{test}");
  Assert.False(SimulationEngine.ReadFileForEditor(linuxEnv,st,"notes.txt").exists);
  Assert.True(SimulationEngine.WriteFileFromEditor(linuxEnv,st,"notes.txt","alpha\nbeta\n").bytes>0);
  var rf=SimulationEngine.ReadFileForEditor(linuxEnv,st,"notes.txt");
  Assert.True(rf.exists);
  Assert.Contains("alpha",rf.content);
  var tree=SimulationEngine.Execute(linuxEnv,st,"tree");
  Assert.Contains("notes.txt",tree);
  Assert.Contains("alpha",SimulationEngine.Execute(linuxEnv,st,"cat notes.txt"));
  Assert.Contains("open",SimulationEngine.Execute(linuxEnv,st,"nmap localhost"),StringComparison.OrdinalIgnoreCase);

  // Directory navigation cd -
  var origCwd=st.Cwd;
  SimulationEngine.Execute(linuxEnv,st,"cd /");
  Assert.Equal("/",st.Cwd);
  SimulationEngine.Execute(linuxEnv,st,"cd -");
  Assert.Equal(origCwd,st.Cwd);

  // Windows PowerShell
  var winAct=SimulationTemplates.Create("Windows");
  var winEnv=winAct.Environment;
  var winSt=SimulationEngine.Create(winAct,"rayat{test}");
  Assert.NotEmpty(SimulationEngine.Execute(winEnv,winSt,"Get-ChildItem"));
  Assert.NotEmpty(SimulationEngine.Execute(winEnv,winSt,"Get-NetIPAddress"));

  // Cisco Router
  var rtrAct=SimulationTemplates.Create("Router");
  var rtrEnv=rtrAct.Environment;
  var rtrSt=SimulationEngine.Create(rtrAct,"rayat{test}");
  Assert.NotEmpty(SimulationEngine.Execute(rtrEnv,rtrSt,"show running-config"));
  Assert.NotEmpty(SimulationEngine.Execute(rtrEnv,rtrSt,"show ip route"));
 }

 [Fact]
 public void Require_completion_validator_and_default_code_template_are_compare_only(){
  var codeTpl=CodeSimulationEngine.Template("cpp");
  Assert.True(SimulationService.IsCompareOnlyCode(codeTpl));
  Assert.Equal(80m,codeTpl.PassPercentage);
  Assert.Contains(codeTpl.App.Goals,g=>g.Kind=="CodeMatches"&&g.MinimumPercent==80m);
  Assert.Contains("1.",codeTpl.App.Instructions);
  Assert.Contains("2.",codeTpl.App.Instructions);
  Assert.Contains("1.",CodeSimulationEngine.Template("python").App.Instructions);

  // EffectiveCodeThreshold stays consistent when an older activity carries PassPercentage=100 but CodeMatches=80
  codeTpl.PassPercentage=100m;
  var cmpJson=JsonSerializer.SerializeToElement(SimulationService.BuildCodeComparison(codeTpl,new SimState{Code=""},100m));
  Assert.Equal(80m,cmpJson.GetProperty("passThreshold").GetDecimal());

  // Invalid rename identifier rejected (reserved keyword)
  Assert.NotEmpty(SimSameLengthRenamer.Validate(["int"]));
  Assert.NotEmpty(SimSameLengthRenamer.Validate(["class"]));
  Assert.Empty(SimSameLengthRenamer.Validate(["nodesCount","latencyMs","grade","isSecure"]));

  // Inline Lab security/exam controls validate bounds
  codeTpl.CooldownMinutes=1500;
  Assert.Contains(SimRules.Validate(codeTpl),e=>e.Contains("انتظار"));
  codeTpl.CooldownMinutes=5;
  codeTpl.Penalties=[0,95];
  Assert.Contains(SimRules.Validate(codeTpl),e=>e.Contains("خصومات"));
  codeTpl.Penalties=[0,15];
  codeTpl.BlockClipboard=true;codeTpl.BindBrowser=true;codeTpl.Restricted=true;codeTpl.AllowAnswerReview=false;codeTpl.AwardFlagOnSuccess=true;
  Assert.Empty(SimRules.Validate(codeTpl));
 }

 [Fact]
 public void Dynamic_replacements_personalize_code_and_terminal_consistently_without_collisions(){
  // 1) Single-pass collision-free renamer
  var map=new Dictionary<string,string>(StringComparer.Ordinal){["alpha"]="betaA",["betaA"]="gamma"};
  var outOnce=SimSameLengthRenamer.Apply("alpha + betaA",map);
  Assert.Equal("betaA + gamma",outOnce);

  // 2) Code dynamic rules: same-length identifier + custom options across code/reference/instructions/goals while preserving {{FLAG}}
  var code=CodeSimulationEngine.Template("cpp");
  code.App.Code="int totalSum = 0; // {{FLAG}}\n";
  code.Environment.Reference="int totalSum = 1; // reportLabel\n";
  code.App.Instructions="احسب totalSum وأخرج reportLabel مع {{FLAG}}";
  code.DynamicReplacements=[
   new SimDynamicRule{Target="totalSum",Kind="identifier"},
   new SimDynamicRule{Target="reportLabel",Kind="options",Options=["summaryTag","metricsTag"]}
  ];
  Assert.Empty(SimRules.Validate(code));
  var codeP=SimVariantPersonalizer.Personalize(code,17);
  Assert.Contains("{{FLAG}}",codeP.App.Code);
  Assert.Contains("{{FLAG}}",codeP.App.Instructions);
  Assert.DoesNotContain("totalSum",codeP.App.Code);
  Assert.DoesNotContain("totalSum",codeP.Environment.Reference);
  Assert.DoesNotContain("reportLabel",codeP.App.Instructions);
  Assert.True(codeP.App.Instructions.Contains("summaryTag")||codeP.App.Instructions.Contains("metricsTag"));

  // Round-trip .rayatcode export/import preserves DynamicReplacements
  var(_,_,codeJson)=UnifiedSimulationPackageRules.Export(code);
  var reimportedCode=UnifiedSimulationPackageRules.ParseAndValidate(codeJson,"code");
  Assert.Equal(2,reimportedCode.Activity.DynamicReplacements.Count);

  // 3) Terminal Linux dynamic rules: filename extension preservation + IPv4 shifting across files/instructions/goals
  var term=SimulationTemplates.Create("Linux");
  term.Environment.StartPath="/home/student";
  term.Environment.Files=[
   new SimFile{Path="/home/student/audit.log",Content="ping 10.10.10.2 to check gateway 10.10.10.1 {{FLAG}}",Permissions="644"},
   new SimFile{Path="/etc/network.conf",Content="host=10.10.10.2\ngw=10.10.10.1",Permissions="644"}
  ];
  term.App.Instructions="اقرأ audit.log وافحص 10.10.10.2 عبر 10.10.10.1";
  term.App.Goals=[new SimGoal{Title="افحص audit.log",Kind="FileContains",Path="/home/student/audit.log",Expected="10.10.10.2",Points=10}];
  term.DynamicReplacements=[
   new SimDynamicRule{Target="audit.log",Kind="filename"},
   new SimDynamicRule{Target="10.10.10.1",Kind="ip"},
   new SimDynamicRule{Target="10.10.10.2",Kind="ip"}
  ];
  Assert.Empty(SimRules.Validate(term));
  var termMap=SimDynamicPersonalizer.BuildMapping(term.DynamicReplacements,new Random(42));
  Assert.EndsWith(".log",termMap["audit.log"]);
  Assert.NotEqual("audit.log",termMap["audit.log"]);
  var gwOcts=termMap["10.10.10.1"].Split('.');
  var srvOcts=termMap["10.10.10.2"].Split('.');
  Assert.Equal(gwOcts[2],srvOcts[2]); // Same /24 subnet preserved
  Assert.Equal("1",gwOcts[3]);
  Assert.Equal("2",srvOcts[3]);

  var termP=SimVariantPersonalizer.Personalize(term,42);
  Assert.Contains(termP.Environment.Files,f=>f.Path=="/home/student/"+termMap["audit.log"]);
  Assert.Equal("/home/student/"+termMap["audit.log"],termP.App.Goals[0].Path);
  Assert.Equal(termMap["10.10.10.2"],termP.App.Goals[0].Expected);
  Assert.Contains("{{FLAG}}",termP.Environment.Files.Single(f=>f.Path=="/home/student/"+termMap["audit.log"]).Content);

  // 4) Router dynamic rules: sibling /24 IPs + CIDR interface addresses + Route.Destination /24 network ID stay consistent
  var rtr=SimulationTemplates.Create("Router");
  rtr.Environment.Links=[];
  rtr.Environment.Devices=[
   new SimDevice{Name="gw",Interfaces=[new SimPort{Name="eth0",Address="10.10.10.1/24",Up=true}],Routes=[new SimRoute{Destination="10.10.10.0/24",NextHop="10.10.10.1"}]},
   new SimDevice{Name="srv",Interfaces=[new SimPort{Name="eth0",Address="10.10.10.2/24",Up=true}],Routes=[]}
  ];
  rtr.App.Goals=[
   new SimGoal{Title="Interface",Kind="RouterAddress",Device="gw",Port="eth0",Expected="10.10.10.1/24"},
   new SimGoal{Title="Route",Kind="RouteExists",Device="gw",Path="10.10.10.0/24",Expected="10.10.10.1"}
  ];
  rtr.DynamicReplacements=[
   new SimDynamicRule{Target="10.10.10.1",Kind="ip"},
   new SimDynamicRule{Target="10.10.10.2",Kind="ip"}
  ];
  Assert.Empty(SimRules.Validate(rtr));
  var rtrMap=SimDynamicPersonalizer.BuildMapping(rtr.DynamicReplacements,new Random(42));
  var rtrP=SimVariantPersonalizer.Personalize(rtr,42);
  var newThird=rtrMap["10.10.10.1"].Split('.')[2];
  Assert.Equal(rtrMap["10.10.10.1"]+"/24",rtrP.Environment.Devices[0].Interfaces[0].Address);
  Assert.Equal(rtrMap["10.10.10.2"]+"/24",rtrP.Environment.Devices[1].Interfaces[0].Address);
  Assert.Equal($"10.10.{newThird}.0/24",rtrP.Environment.Devices[0].Routes[0].Destination);
  Assert.Equal(rtrMap["10.10.10.1"],rtrP.Environment.Devices[0].Routes[0].NextHop);
  Assert.Equal(rtrMap["10.10.10.1"]+"/24",rtrP.App.Goals[0].Expected);
  Assert.Equal($"10.10.{newThird}.0/24",rtrP.App.Goals[1].Path);
  Assert.Equal(rtrMap["10.10.10.1"],rtrP.App.Goals[1].Expected);

  // Round-trip .rayatterm export/import preserves DynamicReplacements
  var(_,_,termJson)=UnifiedSimulationPackageRules.Export(term);
  var reimportedTerm=UnifiedSimulationPackageRules.ParseAndValidate(termJson,"terminal");
  Assert.Equal(3,reimportedTerm.Activity.DynamicReplacements.Count);

  // 4) Validation rejects invalid rules
  Assert.NotEmpty(SimDynamicPersonalizer.Validate([new SimDynamicRule{Target="{{FLAG}}",Kind="options",Options=["a"]}]));
  Assert.NotEmpty(SimDynamicPersonalizer.Validate([new SimDynamicRule{Target="word",Kind="options",Options=[]}]));
  Assert.NotEmpty(SimDynamicPersonalizer.Validate([new SimDynamicRule{Target="not-an-ip",Kind="ip"}]));
  Assert.NotEmpty(SimDynamicPersonalizer.Validate([new SimDynamicRule{Target="int",Kind="identifier"}]));
  Assert.NotEmpty(SimDynamicPersonalizer.Validate([new SimDynamicRule{Target="foo",Kind="bogus"}]));
  Assert.NotEmpty(SimDynamicPersonalizer.Validate([new SimDynamicRule{Target="dup",Kind="options",Options=["a"]},new SimDynamicRule{Target="dup",Kind="options",Options=["b"]}]));

  // 5) Unified "auto" mode auto-detects identifier, filename, ip, options, and arbitrary token without requiring a manual kind
  var autoRules=new List<SimDynamicRule>{
   new(){Target="nodesCount",Kind="auto"},
   new(){Target="report.txt",Kind="auto"},
   new(){Target="10.20.30.5",Kind="auto"},
   new(){Target="10.20.30.9",Kind="auto"},
   new(){Target="labTag",Kind="auto",Options=["alphaTag","betaTag"]},
   new(){Target="secret-box",Kind="auto"}
  };
  Assert.Empty(SimDynamicPersonalizer.Validate(autoRules));
  var autoMap=SimDynamicPersonalizer.BuildMapping(autoRules,new Random(9));
  Assert.Equal("nodesCount".Length,autoMap["nodesCount"].Length);
  Assert.EndsWith(".txt",autoMap["report.txt"]);
  Assert.Equal(autoMap["10.20.30.5"].Split('.')[2],autoMap["10.20.30.9"].Split('.')[2]);
  Assert.True(autoMap["labTag"] is "alphaTag" or "betaTag");
  Assert.StartsWith("secret-box-",autoMap["secret-box"]);
 }

 [Fact]
 public void Embedded_assistant_reference_round_trips_in_rayatcode_and_rayatterm_and_validates(){
  var refDoc=new SimEmbeddedReference{
   Title="ملخص الشبكات",
   SourceName="net.txt",
   Pages=[new(){Number=1,Text="الأمر ip addr يعرض عناوين الواجهات."},new(){Number=2,Text="الأمر ping يفحص الاتصال."}]
  };
  var code=CodeSimulationEngine.Template("cpp");
  code.AssistantReference=refDoc;
  var(_,_,codeJson)=UnifiedSimulationPackageRules.Export(code);
  var codeImp=UnifiedSimulationPackageRules.ParseAndValidate(codeJson,"code");
  Assert.NotNull(codeImp.Activity.AssistantReference);
  Assert.Equal(2,codeImp.Activity.AssistantReference!.Pages.Count);
  Assert.Equal("ملخص الشبكات",codeImp.Activity.AssistantReference.Title);

  var term=SimulationTemplates.Create("Linux");
  term.AssistantReference=refDoc;
  var(_,_,termJson)=UnifiedSimulationPackageRules.Export(term);
  var termImp=UnifiedSimulationPackageRules.ParseAndValidate(termJson,"terminal");
  Assert.NotNull(termImp.Activity.AssistantReference);
  Assert.Equal("net.txt",termImp.Activity.AssistantReference!.SourceName);

  // Validation rejects empty, duplicate pages, bad sha256, and oversized content
  Assert.NotEmpty(SimEmbeddedReference.Validate(new(){Title="",Pages=[new(){Number=1,Text="x"}]}));
  Assert.NotEmpty(SimEmbeddedReference.Validate(new(){Title="t",Pages=[new(){Number=1,Text="   "}]}));
  Assert.NotEmpty(SimEmbeddedReference.Validate(new(){Title="t",Pages=[new(){Number=1,Text="a"},new(){Number=1,Text="b"}]}));
  Assert.NotEmpty(SimEmbeddedReference.Validate(new(){Title="t",SourceSha256="bad",Pages=[new(){Number=1,Text="a"}]}));
 }

 [Fact]
 public void All_starter_templates_include_valid_embedded_ai_references_with_default_opt_in_off(){
  foreach(var (eng,lang) in new[]{("Linux",null),("Windows",null),("Router",null),("Custom",null),("Arduino",null),("Code","cpp"),("Code","python")}){
   var act=eng=="Code"?CodeSimulationEngine.Template(lang!):SimulationTemplates.Create(eng);
   Assert.False(act.ExternalAssistantEnabled);
   Assert.NotNull(act.AssistantReference);
   Assert.Empty(SimEmbeddedReference.Validate(act.AssistantReference));
   Assert.Matches("^[a-f0-9]{64}$",act.AssistantReference!.SourceSha256);
   Assert.True(act.AssistantReference.Pages.Count>=2);
   if(eng=="Code")Assert.Equal("",act.App.Code);
  }
 }
}
