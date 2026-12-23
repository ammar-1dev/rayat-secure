using System.Text.Json;
using CyberLabs.Api;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Tests;
public class SimulationR11Tests {
 static (SimActivity,SimState) World(string engine="Linux"){var a=SimulationTemplates.Create(engine);return(a,SimulationEngine.Create(a,"RayatSecure{session-secret}"));}
 static string Run(SimActivity a,SimState s,string command)=>SimulationEngine.Execute(a.Environment,s,command);
 [Theory][InlineData("Linux")][InlineData("Windows")][InlineData("Router")]
 public void Every_template_validates_and_creates_an_independent_world(string engine){var(a,s)=World(engine);Assert.Empty(SimRules.Validate(a));Assert.NotEmpty(s.Files);Assert.Equal("RayatSecure{session-secret}",s.Flag);Assert.DoesNotContain(s.Transcript,t=>t.Output.Contains(s.Flag));}
 [Fact]public void File_changes_affect_future_commands(){var(a,s)=World();Run(a,s,"echo ready > report.txt");Assert.Equal("ready\n",Run(a,s,"cat report.txt"));Assert.Contains("report.txt",Run(a,s,"ls"));Assert.True(SimulationEngine.Goal(a.App.Goals[0],a.Environment,s));}
 [Fact]public void Quoted_arguments_and_append_are_stateful(){var(a,s)=World();Run(a,s,"echo \"hello world\" > \"my report.txt\"");Run(a,s,"echo second >> \"my report.txt\"");Assert.Equal("hello world\nsecond\n",Run(a,s,"cat \"my report.txt\""));}
 [Fact]public void Directories_paths_and_normalization_are_virtual(){var(a,s)=World();Run(a,s,"mkdir -p work/nested");Run(a,s,"cd work/nested");Assert.Equal("/home/student/work/nested",Run(a,s,"pwd"));Run(a,s,"cd ../..");Assert.Equal("/home/student",s.Cwd);Assert.Equal("/",SimulationEngine.PathOf("../../../../etc","/","Linux")[..1]);}
 [Fact]public void Hidden_files_are_not_in_plain_ls(){var(a,s)=World();Assert.DoesNotContain(".vault",Run(a,s,"ls"));Assert.Contains(".vault",Run(a,s,"ls -la"));Assert.Contains(s.Flag,Run(a,s,"cat .vault/flag.txt"));}
 [Theory][InlineData("bash")][InlineData("powershell")][InlineData("python -c x")][InlineData("sh")]
 public void Unsupported_commands_never_invoke_a_host_shell(string command){var(a,s)=World();var before=Json.Write(s.Files);Assert.Contains("غير مدعوم",Run(a,s,command));Assert.Equal(before,Json.Write(s.Files));}
 [Fact]public void Simulated_kali_and_network_commands_stay_offline_and_virtual(){var(a,s)=World();var before=Json.Write(s.Files);Assert.Contains("معطّل",Run(a,s,"curl https://example.invalid"));Assert.Contains("offline simulation",Run(a,s,"nmap 192.0.2.1"));Assert.Contains("File not found",Run(a,s,"sudo cat /etc/passwd"));Assert.Equal(before,Json.Write(s.Files));}
 [Theory][InlineData("echo x; cat /etc/passwd")][InlineData("echo $(whoami)")][InlineData("echo `whoami`")][InlineData("echo 'unterminated")]
 public void Invalid_scripts_or_quotes_do_not_modify_state(string command){var(a,s)=World();var before=Json.Write(s.Files);Assert.StartsWith("✕",Run(a,s,command));Assert.Equal(before,Json.Write(s.Files));}
 [Fact]public void Redirect_error_rolls_back_directory_changes(){var(a,s)=World();var cwd=s.Cwd;Assert.StartsWith("✕",Run(a,s,"cd .vault > /nonexistent/result"));Assert.Equal(cwd,s.Cwd);}
 [Fact]public void Read_permissions_are_enforced_within_the_model(){var(a,s)=World();Run(a,s,"chmod 000 README.txt");Assert.Contains("Permission denied",Run(a,s,"cat README.txt"));Run(a,s,"chmod 600 README.txt");Assert.DoesNotContain("Permission denied",Run(a,s,"cat README.txt"));}
 [Fact]public void Copy_move_and_delete_are_not_canned_replies(){var(a,s)=World();Run(a,s,"echo ready > x");Run(a,s,"cp x y");Run(a,s,"mv y z");Assert.Equal("ready\n",Run(a,s,"cat z"));Run(a,s,"rm z");Assert.Contains("File not found",Run(a,s,"cat z"));}
 [Fact]public void Text_filter_pipelines_support_real_input(){var(a,s)=World();Run(a,s,"echo 'Ready' > a");Assert.Equal("Ready",Run(a,s,"cat a | grep -i ready"));Assert.Equal("1:Ready",Run(a,s,"grep -n Ready a"));Assert.Equal("1",Run(a,s,"cat a | wc -l"));}
 [Fact]public void Head_and_tail_accept_a_file_without_n(){var(a,s)=World();Run(a,s,"echo one > a");Run(a,s,"echo two >> a");Assert.Equal("one",Run(a,s,"head -n 1 a"));Assert.Equal("two",Run(a,s,"tail -n 1 a"));Assert.Equal("one\ntwo",Run(a,s,"head a"));}
 [Fact]public void Large_commands_and_transcripts_are_bounded(){var(a,s)=World();Assert.Throws<DomainError>(()=>Run(a,s,new string('a',2001)));for(var i=0;i<120;i++)Run(a,s,"echo line");Assert.True(s.Transcript.Count<=80);}
 [Fact]public void Clear_only_clears_output_not_files_or_goals(){var(a,s)=World();Run(a,s,"echo ready > report.txt");Run(a,s,"clear");Assert.Empty(s.Transcript);Assert.True(SimulationEngine.Goal(a.App.Goals[0],a.Environment,s));}
 [Fact]public void Different_students_do_not_share_mutable_worlds(){var(a,s)=World();var second=SimulationEngine.Create(a,"RayatSecure{another}");Run(a,s,"echo ready > report.txt");Assert.DoesNotContain(second.Files,f=>f.Path.EndsWith("report.txt"));Assert.NotEqual(s.Flag,second.Flag);}
 [Fact]public void Flag_is_per_session_and_does_not_pass_from_a_different_session(){var(a,s)=World();s.SubmittedFlag="RayatSecure{other}";Assert.False(SimulationEngine.Goal(a.App.Goals[1],a.Environment,s));s.SubmittedFlag=s.Flag;Assert.True(SimulationEngine.Goal(a.App.Goals[1],a.Environment,s));}
 [Fact]public void Goals_allow_equivalent_valid_sequences(){var(a,s)=World();Run(a,s,"touch report.txt");Run(a,s,"echo ready >> report.txt");Assert.True(SimulationEngine.Goal(a.App.Goals[0],a.Environment,s));}
 [Fact]public void Windows_paths_and_commands_are_case_insensitive(){var(a,s)=World("Windows");Run(a,s,"echo ready > REPORT.TXT");Assert.Equal("ready\n",Run(a,s,"TYPE C:\\Users\\Student\\report.txt"));Assert.Contains("report.txt",Run(a,s,"DIR"));}
 [Fact]public void Windows_powershell_aliases_change_the_virtual_world(){var(a,s)=World("Windows");Run(a,s,"Set-Content -Path report.txt -Value ready");Assert.Equal("ready\n",Run(a,s,"Get-Content report.txt"));Assert.Equal("True",Run(a,s,"Test-Path report.txt"));Run(a,s,"Copy-Item report.txt other.txt");Assert.Equal("ready\n",Run(a,s,"type other.txt"));}
 [Fact]public void Unsupported_windows_drive_is_rejected(){Assert.Throws<DomainError>(()=>SimulationEngine.PathOf("D:\\secret","/","Windows"));}
 [Fact]public void Router_starts_with_link_not_working_until_correct_configuration(){var(a,s)=World("Router");Assert.False(SimulationEngine.Reachable(a.Environment,s,"R1","10.10.10.2"));Run(a,s,"enable");Run(a,s,"configure terminal");Run(a,s,"interface GigabitEthernet0/0");Run(a,s,"ip address 10.10.10.1 255.255.255.0");Run(a,s,"no shutdown");Assert.True(SimulationEngine.Reachable(a.Environment,s,"R1","10.10.10.2"));Assert.Contains("100 percent",Run(a,s,"ping 10.10.10.2"));Assert.Equal(100,SimulationEngine.Percentage(a,s));}
 [Fact]public void Router_ip_requires_interface_mode(){var(a,s)=World("Router");Assert.StartsWith("✕",Run(a,s,"ip address 10.10.10.1 255.255.255.0"));Assert.Equal("",s.Devices[0].Interfaces[0].Address);}
 [Fact]public void Router_ping_does_not_contact_the_internet(){var(a,s)=World("Router");Assert.Contains("0 percent",Run(a,s,"ping 8.8.8.8"));}
 [Fact]public void Router_noncontiguous_masks_are_rejected(){Assert.Throws<DomainError>(()=>SimulationEngine.Mask("255.0.255.0"));}
 [Theory][InlineData("255.255.255.0",24)][InlineData("255.255.0.0",16)][InlineData("0.0.0.0",0)][InlineData("255.255.255.255",32)]
 public void Router_masks_use_the_actual_prefix(string mask,int prefix)=>Assert.Equal(prefix,SimulationEngine.Mask(mask));
 [Fact]public void Router_cannot_be_a_regex_or_host_command_engine(){var(a,s)=World("Router");Assert.Contains("غير مدعوم",Run(a,s,"sh -c id"));Assert.Equal("R1",s.Device);}
 static readonly DateTime Now=new(2026,11,19,12,0,0,DateTimeKind.Utc);
 static SimulationSession Session()=>new(){CreatedAt=Now};
 [Fact]public void Continuous_time_does_not_pause_when_window_is_closed(){var a=SimulationTemplates.Create("Linux");a.Minutes=20;var s=Session();SimClock.Renew(s,a,"a",Now);SimClock.Pause(s,a,Now.AddMinutes(5));Assert.Equal(300,SimClock.Remaining(s,a,Now.AddMinutes(15)),3);}
 [Fact]public void Active_time_stops_after_explicit_pause(){var a=SimulationTemplates.Create("Linux");a.ClockPolicy="Active";var s=Session();SimClock.Renew(s,a,"a",Now);SimClock.Pause(s,a,Now.AddSeconds(10));Assert.Equal(1190,SimClock.Remaining(s,a,Now.AddHours(1)),3);}
 [Fact]public void Active_disconnect_consumes_only_the_disclosed_grace(){var a=SimulationTemplates.Create("Linux");a.ClockPolicy="Active";var s=Session();SimClock.Renew(s,a,"a",Now);SimClock.Settle(s,a,Now.AddMinutes(5));Assert.Equal(25,s.UsedSeconds,3);Assert.Equal("Paused",s.Status);Assert.Equal(1175,SimClock.Remaining(s,a,Now.AddMinutes(5)),3);}
 [Fact]public void Get_state_does_not_freeze_an_active_clock(){var a=SimulationTemplates.Create("Linux");a.ClockPolicy="Active";var s=Session();SimClock.Renew(s,a,"a",Now);SimClock.Settle(s,a,Now.AddSeconds(5));SimClock.Settle(s,a,Now.AddSeconds(10));Assert.Equal(10,s.UsedSeconds,3);Assert.Equal(1185,SimClock.Remaining(s,a,Now.AddSeconds(15)),3);}
 [Fact]public void Repeated_open_does_not_reset_time_budget(){var a=SimulationTemplates.Create("Linux");a.ClockPolicy="Active";var s=Session();for(int i=0;i<10;i++)SimClock.Renew(s,a,"same",Now.AddSeconds(i));Assert.Equal(9,s.UsedSeconds,3);Assert.Equal(Now,s.CreatedAt);}
 [Fact]public void A_second_live_window_does_not_get_a_fresh_lease(){var a=SimulationTemplates.Create("Linux");var s=Session();SimClock.Renew(s,a,"first",Now);Assert.Throws<DomainError>(()=>SimClock.Renew(s,a,"second",Now.AddSeconds(1)));}
 [Fact]public void An_expired_lease_can_resume_but_keeps_the_budget(){var a=SimulationTemplates.Create("Linux");a.ClockPolicy="Active";var s=Session();SimClock.Renew(s,a,"first",Now);SimClock.Renew(s,a,"second",Now.AddMinutes(1));Assert.Equal(25,s.UsedSeconds,3);Assert.Equal("second",s.ClientKey);}
 [Theory][InlineData("Wall")][InlineData("Active")]
 public void Parent_assessment_deadline_wins_for_both_clock_policies(string policy){var a=SimulationTemplates.Create("Linux");a.ClockPolicy=policy;var s=Session();s.Deadline=Now.AddSeconds(8);SimClock.Renew(s,a,"a",Now);Assert.Equal(3,SimClock.Remaining(s,a,Now.AddSeconds(5)),3);SimClock.Settle(s,a,Now.AddSeconds(8));Assert.Equal("Expired",s.Status);Assert.Throws<DomainError>(()=>SimClock.Renew(s,a,"a",Now.AddSeconds(9)));}
 [Fact]public void Submitted_clock_does_not_keep_counting_down(){var a=SimulationTemplates.Create("Linux");var s=Session();s.SubmittedAt=Now.AddSeconds(10);s.Status="Submitted";Assert.Equal(1190,SimClock.Remaining(s,a,Now.AddHours(1)),3);}
 [Fact]public void Unsupported_engine_is_not_accepted_from_a_manifest(){var(a,_)=World();a.Environment.Engine="QEMU";Assert.NotEmpty(SimRules.Validate(a));}
 [Fact]public void Unsupported_engine_version_is_rejected(){var(a,_)=World();a.Environment.EngineVersion="99";Assert.NotEmpty(SimRules.Validate(a));}
 [Fact]public void Engine_and_app_must_match(){var(a,_)=World();a.App.Engine="Windows";Assert.NotEmpty(SimRules.Validate(a));}
 [Fact]public void Import_cannot_grant_an_arbitrary_command(){var(a,_)=World();a.Environment.Commands.Add("exec");Assert.NotEmpty(SimRules.Validate(a));}
 [Theory][InlineData(0)][InlineData(1441)]public void Duration_is_bounded(int minutes){var(a,_)=World();a.Minutes=minutes;Assert.NotEmpty(SimRules.Validate(a));}
 [Fact]public void Normalized_alias_paths_are_rejected(){var(a,_)=World();a.Environment.Files.Add(new(){Path="/home/student/a/../README.txt"});Assert.NotEmpty(SimRules.Validate(a));}
 [Fact]public void File_cannot_be_an_ancestor_of_another_file(){var(a,_)=World();a.Environment.Files.Add(new(){Path="/home/student/README.txt/child"});Assert.NotEmpty(SimRules.Validate(a));}
 [Fact]public void Goal_ids_must_be_unique(){var(a,_)=World();a.App.Goals[1].Id=a.App.Goals[0].Id;Assert.NotEmpty(SimRules.Validate(a));}
 [Fact]public void Null_lists_and_items_fail_validation_instead_of_crashing(){var(a,_)=World();a.Environment.Files=null!;Assert.NotEmpty(SimRules.Validate(a));a=SimulationTemplates.Create("Router");a.Environment.Devices[0].Interfaces=null!;Assert.NotEmpty(SimRules.Validate(a));a=SimulationTemplates.Create("Linux");a.App.Goals[0].Path=null!;Assert.NotEmpty(SimRules.Validate(a));}
 [Fact]public void Public_projection_excludes_initial_files_and_grader_values(){var a=SimulationTemplates.Create("Linux");a.Environment.Files[0].Content="PRIVATE_FILE_MARKER";a.App.Goals[0].Expected="PRIVATE_GRADER_MARKER";var s=new Section{Simulation=a,Blocks=[new(){Kind="Simulation",Simulation=a}]};var text=Json.Write(PlayEndpoints.PublicSection(s));Assert.DoesNotContain("PRIVATE_FILE_MARKER",text);Assert.DoesNotContain("PRIVATE_GRADER_MARKER",text);Assert.DoesNotContain("{{FLAG}}",text);Assert.Contains("clockPolicy",text);}
 [Fact]public void Multiple_simulations_can_be_authored_inside_one_section(){var s=new Section{Title="شرح",Points=10,Blocks=[new(){Kind="Simulation",Points=5,Simulation=SimulationTemplates.Create("Linux")},new(){Kind="Simulation",Points=5,Simulation=SimulationTemplates.Create("Windows")}]};var d=new Definition{Modules=[new(){Points=10,Sections=[s]}]};Assert.Empty(Rules.Validate(new(){Name="محاكيات متعددة",TotalPoints=10},d,true));Assert.Equal(2,ExperienceEndpoints.Required(s).Count());}
 [Fact]public void Practical_exam_is_supported_without_a_fake_question_bank(){var s=new Section{Type="Practical",Title="تقييم عملي",Points=100,Simulation=SimulationTemplates.Create("Linux")};var d=new Definition{FinalTest=s};Assert.Empty(Rules.Validate(new(){Name="اختبار عملي",Kind="Exam"},d,true));}
 [Fact]public void Practical_assessment_cannot_include_hidden_solution_clarifications(){var s=new Section{Type="Practical",Title="اختبار",Points=100,Simulation=SimulationTemplates.Create("Linux"),Clarifications=[new(){Question="حل",Answer="ready"}]};Assert.Contains(Rules.Validate(new(){Name="اختبار عملي",Kind="Exam"},new(){FinalTest=s},true),e=>e.Contains("التقييم العملي"));}
 [Fact]public void Missing_requirements_identify_a_simulator_not_a_reading(){var b=new ContentBlock{Kind="Simulation",Title="تطبيق",Simulation=SimulationTemplates.Create("Linux")};var s=new Section{Blocks=[b]};Assert.Equal("simulation",ExperienceEndpoints.MissingItem(s,b.Id,[]).Kind);}
 [Fact]public void Finished_review_does_not_publish_an_interactive_or_private_simulator(){var d=new Definition{Modules=[new(){Sections=[new(){Blocks=[new(){Kind="Simulation",Simulation=SimulationTemplates.Create("Linux")}]}]}],FinalTest=new(){Type="Practical",Simulation=SimulationTemplates.Create("Linux")}};var result=Json.Write(ReviewQueries.ReadOnly(d));Assert.DoesNotContain("goals",result);Assert.DoesNotContain("Simulation",result);}
 [Fact]public void New_tables_have_unique_session_and_attempt_constraints(){using var db=new AppDb(new DbContextOptionsBuilder<AppDb>().UseNpgsql("Host=localhost;Database=unused").Options);var entity=db.Model.FindEntityType(typeof(SimulationSession))!;Assert.Contains(entity.GetIndexes(),i=>i.IsUnique&&i.Properties.Select(p=>p.Name).SequenceEqual(new[]{"RunId","ActivityId","Number"}));Assert.Contains(entity.GetIndexes(),i=>i.IsUnique&&i.Properties.Count==1&&i.Properties[0].Name=="AttemptId");Assert.True(entity.FindProperty("Revision")!.IsConcurrencyToken);}

 [Fact]public void Trusted_engine_registry_has_unique_keys_and_explicit_views(){Assert.Equal(5,SimulationAdapters.All.Count);Assert.Equal(5,SimulationAdapters.All.Select(e=>e.Key).Distinct().Count());Assert.All(SimulationAdapters.All,e=>{Assert.Equal("1",e.Version);Assert.NotEmpty(e.GoalKinds);Assert.NotEmpty(e.View);if(e.Key!=CodeSimulationEngine.Key)Assert.NotEmpty(e.Commands);});Assert.Null(SimulationAdapters.Find("UploadedDll"));}
 [Theory][InlineData("Linux","Terminal")][InlineData("Windows","FilesAndTerminal")][InlineData("Router","TopologyAndTerminal")]
 public void Public_descriptor_selects_a_trusted_view_without_executable_UI(string engine,string view){var text=Json.Write(SimulationService.Public(SimulationAdapters.Require(engine).Template()));Assert.Contains(view,text);Assert.DoesNotContain("expected",text);}
 [Theory][InlineData("Windows","Permission")][InlineData("Router","Flag")][InlineData("Linux","RouterUp")]
 public void Each_adapter_rejects_an_incompatible_grading_kind(string engine,string kind){var a=SimulationTemplates.Create(engine).App;a.Goals[0].Kind=kind;Assert.NotEmpty(SimRules.Validate(a));}
 [Fact]public void Router_environment_can_be_saved_independently_from_an_application(){var e=SimulationTemplates.Create("Router").Environment;e.Devices[0].Name="ClassroomRouter";e.Links[0].From="ClassroomRouter";SimulationService.CheckEnvironment(e);}
 [Theory][InlineData("show running-config > config.txt")][InlineData("show running-config | grep R1")]
 public void Router_is_not_accidentally_a_file_redirection_engine(string command){var(a,s)=World("Router");var before=Json.Write(s.Files);Assert.StartsWith("✕",Run(a,s,command));Assert.Equal(before,Json.Write(s.Files));}
 [Fact]public void Router_route_goal_requires_a_valid_next_hop(){var a=SimulationTemplates.Create("Router").App;a.Goals=[new(){Title="مسار",Kind="RouteExists",Device="R1",Path="0.0.0.0/0",Expected="not-an-ip"}];Assert.NotEmpty(SimRules.Validate(a));}
 [Fact]public void Library_definitions_are_private_unless_author_deliberately_shares(){Assert.False(new SimulationPackage().Shared);}
 [Fact]public void Portable_lab_remaps_goal_ids_but_never_GUID_shaped_scenario_data(){var a=SimulationTemplates.Create("Linux");var literal=Guid.NewGuid().ToString();a.Environment.Key=literal;a.Environment.Files[0].Content=literal;a.App.Goals[0].Expected=literal;var d=new Definition{Modules=[new(){Sections=[new(){Blocks=[new(){Kind="Simulation",Simulation=a}]}]}]};var copy=LabPackages.Remap(d,new());var b=copy.Modules[0].Sections[0].Blocks[0].Simulation!;Assert.NotEqual(a.App.Goals[0].Id,b.App.Goals[0].Id);Assert.Equal(literal,b.Environment.Key);Assert.Equal(literal,b.Environment.Files[0].Content);Assert.Equal(literal,b.App.Goals[0].Expected);}
 [Fact]public void Portable_lab_does_not_remap_a_GUID_shaped_question_or_option_text(){var literal=Guid.NewGuid().ToString();var d=new Definition{FinalTest=new(){Questions=[new(){Text=literal,Options=[new(){Text=literal,Correct=true}]}]}};var copy=LabPackages.Remap(d,new());Assert.Equal(literal,copy.FinalTest!.Questions[0].Text);Assert.Equal(literal,copy.FinalTest.Questions[0].Options[0].Text);Assert.NotEqual(d.FinalTest!.Questions[0].Id,copy.FinalTest.Questions[0].Id);}
 [Fact]public void Arduino_board_awards_ten_points_per_command_and_unlocks_at_one_hundred(){
  var a=SimulationTemplates.Create("Arduino");Assert.Empty(SimRules.Validate(a));
  var s=SimulationEngine.Create(a,"RayatSecure{0123456789abcdef0123456789abcdef}");
  var steps=new[]{("use IDLE",10m),("pinmode 2 OUTPUT",20m),("digitalwrite 2 HIGH",30m),("delay 1000",40m),
    ("serialbegin 9600",50m),("serialprint READY",60m),("pinmode 4 OUTPUT",70m),("digitalwrite 4 HIGH",80m),("compile",90m),("upload",100m)};
  foreach(var(step,expected)in steps){
   s.Earned+=ArduinoEngine.AwardFor(a.App.Goals.ToArray(),a.Environment,s,step);
   SimulationEngine.Execute(a.Environment,s,step);
   ArduinoEngine.Settle(a.Environment,s,a);
   Assert.Equal(expected,s.Earned);
  }
  Assert.True(s.Unlocked);
 }
 [Fact]public void Arduino_board_hides_the_flag_until_the_threshold(){
  var a=SimulationTemplates.Create("Arduino");
  var s=SimulationEngine.Create(a,"RayatSecure{0123456789abcdef0123456789abcdef}");
  Assert.Throws<DomainError>(()=>ArduinoEngine.ReadFlag(a.Environment,s,"flag"));
  s.Earned=100m;ArduinoEngine.Settle(a.Environment,s,a);
  Assert.Equal("RayatSecure{0123456789abcdef0123456789abcdef}",ArduinoEngine.ReadFlag(a.Environment,s,"flag"));
 }
 [Fact]public void Arduino_board_gives_every_student_a_different_flag(){
  var a=SimulationTemplates.Create("Arduino");
  var flags=new List<string>();
  foreach(var seed in new[]{"RayatSecure{aaaa}","RayatSecure{bbbb}","RayatSecure{cccc}"}){
   var s=SimulationEngine.Create(a,seed);s.Earned=100m;ArduinoEngine.Settle(a.Environment,s,a);
   flags.Add(ArduinoEngine.ReadFlag(a.Environment,s,"flag"));
  }
  Assert.Equal(3,flags.Distinct().Count());
 }
 [Fact]public void Arduino_board_never_awards_the_same_command_twice(){
  var a=SimulationTemplates.Create("Arduino");
  var s=SimulationEngine.Create(a,"RayatSecure{0123456789abcdef0123456789abcdef}");
  s.Earned+=ArduinoEngine.AwardFor(a.App.Goals.ToArray(),a.Environment,s,"use IDLE");
  var after=s.Earned;
  s.Earned+=ArduinoEngine.AwardFor(a.App.Goals.ToArray(),a.Environment,s,"use IDLE");
  Assert.Equal(after,s.Earned);
 }
 [Fact]public void Custom_engine_is_declarative_and_rejects_unknown_commands(){
  var a=SimulationTemplates.Create("Custom");var s=SimulationEngine.Create(a,"RayatSecure{0123456789abcdef0123456789abcdef}");
  Assert.StartsWith("✕",SimulationEngine.Execute(a.Environment,s,"rm -rf /"));
  Assert.Contains("Scanning",SimulationEngine.Execute(a.Environment,s,"scan 10.0.0.1"));
 }
 [Fact]public void Custom_engine_injects_a_distinct_deterministic_flag_per_key(){
  var a=SimulationTemplates.Create("Custom");var f="RayatSecure{0123456789abcdef0123456789abcdef}";
  var s1=SimulationEngine.Create(a,f);var s2=SimulationEngine.Create(a,f);
  Assert.NotEqual(s1.Flags["FLAG1"],s1.Flags["FLAG2"]);
  Assert.Equal(s1.Flags["FLAG2"],s2.Flags["FLAG2"]);
  Assert.Equal(s1.Flags["FLAG1"],f);
 }
 [Fact]public void Custom_engine_supports_multiple_flags_and_a_flag_less_lab(){
  var a=SimulationTemplates.Create("Custom");var s=SimulationEngine.Create(a,"RayatSecure{0123456789abcdef0123456789abcdef}");
  Assert.Equal("FLAG2",CustomEngine.Submit(a.Environment,s,s.Flags["FLAG2"]));
  Assert.True(SimulationEngine.Goal(a.App.Goals[2],a.Environment,s));
  Assert.False(SimulationEngine.Goal(a.App.Goals[1],a.Environment,s));
  var noFlags=SimulationTemplates.Create("Custom");noFlags.Environment.Flags.Clear();noFlags.App.Goals.RemoveAll(g=>g.Kind=="Flag");
  Assert.Empty(SimRules.Validate(noFlags));
  var nf=SimulationEngine.Create(noFlags,"RayatSecure{0123456789abcdef0123456789abcdef}");
  SimulationEngine.Execute(noFlags.Environment,nf,"scan 1.1.1.1");
  // Only the CommandUsed goal remains, and it is satisfied -> 100%.
  Assert.Equal(100m,SimulationEngine.Percentage(noFlags,nf));
  // A lab with no goals at all must not divide by zero.
  noFlags.App.Goals.Clear();
  Assert.Equal(0m,SimulationEngine.Percentage(noFlags,nf));
 }
 [Fact]public void Custom_engine_scales_to_many_authored_commands(){
  var a=SimulationTemplates.Create("Custom");a.Environment.Catalog.Clear();
  for(var i=0;i<120;i++)a.Environment.Catalog.Add(new(){Name="cmd"+i,Arity=0,Output="ok"+i});
  Assert.Empty(SimRules.Validate(a.Environment));
  var s=SimulationEngine.Create(a,"RayatSecure{0123456789abcdef0123456789abcdef}");
  Assert.Equal("ok119",SimulationEngine.Execute(a.Environment,s,"cmd119").Trim());
 }
 [Fact]public void Public_registry_cannot_be_extended_by_a_document_key(){var a=SimulationTemplates.Create("Linux");a.Environment.Engine="PluginFromUpload";Assert.NotEmpty(SimRules.Validate(a));Assert.Throws<DomainError>(()=>SimulationAdapters.Require("PluginFromUpload"));}
 [Theory][InlineData("Linux")][InlineData("Windows")][InlineData("Custom")]
 public void Server_generated_session_flags_are_distinct_and_foreign_flag_is_rejected(string engine){
  var spec=SimulationTemplates.Create(engine);
  var create=typeof(SimulationEndpoints).GetMethod("New",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!;
  SimulationSession Make()=> (SimulationSession)create.Invoke(null,[Guid.NewGuid(),spec,false,"rayat"])!;
  var first=Json.Read<SimState>(Make().State);var second=Json.Read<SimState>(Make().State);
  Assert.NotEqual(first.Flag,second.Flag);Assert.Matches("^rayat\\{[0-9a-f]{32}\\}$",first.Flag);
  if(engine=="Custom"){Assert.Equal("",CustomEngine.Submit(spec.Environment,second,first.Flag));}
  else {second.SubmittedFlag=first.Flag;Assert.False(SimulationEngine.Goal(spec.App.Goals.Single(g=>g.Kind=="Flag"),spec.Environment,second));}
 }
 [Fact]public void Reward_flag_is_only_visible_after_real_successful_practical_submission(){
  var flag="team_prefix{0123456789abcdef0123456789abcdef}";var state=new SimState{RewardFlag=flag};
  var session=new SimulationSession{AttemptId=Guid.NewGuid(),Status="Open",Preview=false,Passed=false};
  Assert.Null(SimulationService.Reward(session,state));session.SubmittedAt=DateTime.UtcNow;session.Status="Submitted";
  Assert.Null(SimulationService.Reward(session,state));session.Passed=true;
  Assert.Equal(flag,SimulationService.Reward(session,state));session.Preview=true;Assert.Null(SimulationService.Reward(session,state));
  session.Preview=false;session.AttemptId=null;Assert.Null(SimulationService.Reward(session,state));
  session.AttemptId=Guid.NewGuid();session.Status="Expired";Assert.Null(SimulationService.Reward(session,state));
 }
 [Fact]public void Session_generation_respects_platform_prefix_and_reset_reuses_session_flags(){
  var a=SimulationTemplates.Create("Custom");var create=typeof(SimulationEndpoints).GetMethod("New",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!;
  var session=(SimulationSession)create.Invoke(null,[Guid.NewGuid(),a,false,"team_25"])!;
  var original=Json.Read<SimState>(session.State);Assert.StartsWith("team_25{",original.Flag);
  Assert.All(original.Flags.Values,f=>Assert.StartsWith("team_25{",f));
  var reset=SimulationEngine.Create(a,original.Flag);Assert.Equal(original.Flag,reset.Flag);
  Assert.Equal(original.Flags.OrderBy(x=>x.Key),reset.Flags.OrderBy(x=>x.Key));
 }
 [Fact]public void Explicit_flag_free_training_has_no_generated_flag_and_rejects_flag_goals_or_placeholders(){
  var spec=SimulationTemplates.Create("Linux");spec.FlagFreeTraining=true;
  Assert.NotEmpty(SimRules.Validate(spec));
  spec.App.Goals.RemoveAll(g=>g.Kind=="Flag");spec.Environment.Files.RemoveAll(f=>f.Content.Contains("{{FLAG"));
  Assert.Empty(SimRules.Validate(spec));
  var create=typeof(SimulationEndpoints).GetMethod("New",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!;
  var session=(SimulationSession)create.Invoke(null,[Guid.NewGuid(),spec,false,"configured"])!;
  var state=Json.Read<SimState>(session.State);Assert.Equal("",state.Flag);Assert.Equal("",state.RewardFlag);
  spec.Environment.Files.Add(new SimFile{Path="/home/student/f",Content="{{FLAG}}"});Assert.NotEmpty(SimRules.Validate(spec));
 }
 [Fact]public void Old_training_documents_remain_legacy_by_default(){var old=Json.Read<SimActivity>("{}");Assert.False(old.FlagFreeTraining);}
 [Fact]public void Flag_free_training_grades_terminal_work_without_a_flag(){
  var spec=SimulationTemplates.Create("Linux");spec.FlagFreeTraining=true;
  spec.App.Goals.RemoveAll(g=>g.Kind=="Flag");spec.Environment.Files.RemoveAll(f=>f.Content.Contains("{{FLAG"));
  var state=SimulationEngine.Create(spec,"");
  Assert.Equal(0,SimulationEngine.Percentage(spec,state));
  SimulationEngine.Execute(spec.Environment,state,"echo ready > report.txt");
  Assert.Equal(100,SimulationEngine.Percentage(spec,state));
  Assert.Equal("",state.Flag);Assert.Equal("",state.RewardFlag);
 }
}
