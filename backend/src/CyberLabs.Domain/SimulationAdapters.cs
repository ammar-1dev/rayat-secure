namespace CyberLabs.Domain;

/// <summary>Trusted, compiled engine contract. Importing a scenario NEVER loads implementation code.</summary>
public interface ISimulationEngineAdapter {
 string Key {get;}
 string Version {get;}
 string View {get;}
 IReadOnlyList<string> Commands {get;}
 IReadOnlyList<string> GoalKinds {get;}
 SimActivity Template();
 string ExecuteCommand(SimEnvironment environment,SimState state,string command,List<string> arguments,string? standardInput);
 bool EvaluateGoal(SimGoal goal,SimEnvironment environment,SimState state);
}
public abstract class FileSystemSimulationAdapter:ISimulationEngineAdapter {
 public abstract string Key {get;}
 public string Version=>"1";
 public abstract string View {get;}
 public abstract IReadOnlyList<string> Commands {get;}
 public virtual IReadOnlyList<string> GoalKinds=>["FileExists","FileContains","FileEquals","Permission","Flag"];
 public SimActivity Template()=>SimulationTemplates.Create(Key);
 public string ExecuteCommand(SimEnvironment e,SimState s,string command,List<string> args,string? stdin)=>SimulationEngine.ExecuteFiles(e,s,command,args,stdin);
 public bool EvaluateGoal(SimGoal g,SimEnvironment e,SimState s)=>SimulationEngine.EvaluateGoal(g,e,s);
}
public sealed class LinuxSimulationAdapter:FileSystemSimulationAdapter {
 public override string Key=>"Linux";public override string View=>"Terminal";public override IReadOnlyList<string> Commands=>SimRules.LinuxCommands;
}
public sealed class WindowsSimulationAdapter:FileSystemSimulationAdapter {
 public override string Key=>"Windows";public override string View=>"FilesAndTerminal";public override IReadOnlyList<string> Commands=>SimRules.WindowsCommands;
 public override IReadOnlyList<string> GoalKinds=>["FileExists","FileContains","FileEquals","Flag"];
}
public sealed class RouterSimulationAdapter:ISimulationEngineAdapter {
 public string Key=>"Router";public string Version=>"1";public string View=>"TopologyAndTerminal";public IReadOnlyList<string> Commands=>SimRules.RouterCommands;public IReadOnlyList<string> GoalKinds=>["RouterAddress","RouterUp","RouteExists"];
 public SimActivity Template()=>SimulationTemplates.Create(Key);
 public string ExecuteCommand(SimEnvironment e,SimState s,string command,List<string> args,string? stdin){Rules.Require(stdin==null,"الأنابيب غير مدعومة في طرفية الراوتر.");return SimulationEngine.ExecuteRouter(e,s,command,args);}
 public bool EvaluateGoal(SimGoal g,SimEnvironment e,SimState s)=>SimulationEngine.EvaluateGoal(g,e,s);
}

/// <summary>
/// Author-defined engine. Every command is DATA stored in the environment document;
/// nothing here compiles or executes author code. Costs: no filesystem semantics —
/// only the declared catalog, the declared outputs and the declared goals.
/// </summary>
public sealed class CustomSimulationAdapter:ISimulationEngineAdapter {
 public string Key=>CustomEngine.Key;
 public string Version=>"1";
 public string View=>"CatalogTerminal";
 public IReadOnlyList<string> Commands=>ArduinoEngine.Builtins;
 public IReadOnlyList<string> GoalKinds=>["Flag","CommandUsed","CommandCount","Compiled","Uploaded","PinState","SketchHas","Points"];
 public SimActivity Template()=>SimulationTemplates.Create(Key);
 public string ExecuteCommand(SimEnvironment e,SimState s,string command,List<string> arguments,string? standardInput)
  =>e.Components.Count>0||e.Board=="esp32"
     ? ArduinoEngine.Execute(e,s,command,arguments,standardInput)
     : CustomEngine.Execute(e,s,command,arguments,standardInput);
 public bool EvaluateGoal(SimGoal g,SimEnvironment e,SimState s)
  =>e.Components.Count>0||e.Board=="esp32"
     ? ArduinoEngine.EvaluateGoal(g,e,s)
     : CustomEngine.EvaluateGoal(g,e,s);
}
public static class SimulationAdapters {
 // Extend this reviewed registry with a trusted adapter. No DLL scanning, eval or dynamic package execution.
 public static IReadOnlyList<ISimulationEngineAdapter> All {get;}=new ISimulationEngineAdapter[]{new LinuxSimulationAdapter(),new WindowsSimulationAdapter(),new RouterSimulationAdapter(),new CustomSimulationAdapter(),new CodeSimulationAdapter()};
 public static ISimulationEngineAdapter? Find(string? key)=>All.FirstOrDefault(e=>e.Key==key);
 public static ISimulationEngineAdapter Require(string key)=>Find(key)??throw new DomainError("SIMULATION_ENGINE_MISSING","المحرك غير معتمد أو غير متوفر.");
}
