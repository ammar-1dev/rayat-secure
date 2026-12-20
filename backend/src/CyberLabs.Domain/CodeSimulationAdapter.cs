namespace CyberLabs.Domain;

/// <summary>
/// Code-engine adapter: registered in the trusted registry alongside Linux,
/// Windows, Router and Custom. The student never issues commands — the single
/// editor + Submit path uses the engine's execution/grading directly. ExecuteCommand
/// is intentionally a no-op; grading goes through EvaluateGoal and Submit.
/// </summary>
public sealed class CodeSimulationAdapter:ISimulationEngineAdapter {
 public string Key=>CodeSimulationEngine.Key;
 public string Version=>"1";
 public string View=>"CodeEditor";
 public IReadOnlyList<string> Commands{get;}=[];
 public IReadOnlyList<string> GoalKinds{get;}=["CodeExecutes","CodeMatches"];
 public SimActivity Template(string language="cpp")=>CodeSimulationEngine.Template(language);
 SimActivity ISimulationEngineAdapter.Template()=>Template();
 public string ExecuteCommand(SimEnvironment e,SimState s,string command,List<string> arguments,string? standardInput)=>"";
 public bool EvaluateGoal(SimGoal goal,SimEnvironment e,SimState s)=>CodeSimulationEngine.EvaluateGoal(goal,e,s,s.CodeResult);
}
