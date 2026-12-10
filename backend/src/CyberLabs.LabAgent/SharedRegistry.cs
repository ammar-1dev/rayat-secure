using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using CyberLabs.Domain;
namespace CyberLabs.LabAgent;

public sealed class SharedRegistryDocument {
 public List<SharedMachineDefinition> Machines {get;set;}=[];
 public List<AgentTemplate> Targets {get;set;}=[];
}
/// <summary>Only authenticated Owner operations can add immutable definitions. No host path/command comes from the browser.</summary>
public sealed class SharedRegistry {
 readonly AgentOptions options;readonly SemaphoreSlim serial=new(1);
 readonly ConcurrentDictionary<string,SharedControlReply> jobs=new();
 SharedRegistryDocument document;
 public SharedRegistry(AgentOptions options){this.options=options;document=Read(options);}
 static string FilePath(AgentOptions o)=>AgentSecurity.Within(Path.GetFullPath(o.Root),"shared-registry.private.json",false);
 static SharedRegistryDocument Read(AgentOptions o)=>File.Exists(FilePath(o))?Json.Read<SharedRegistryDocument>(File.ReadAllText(FilePath(o))):new();
 public static void Load(AgentOptions o){var saved=Read(o);if(saved.Machines.Any(m=>o.SharedMachines.Any(x=>x.Id==m.Id))||saved.Targets.Any(t=>o.Templates.Any(x=>x.Id==t.Id)))throw new InvalidOperationException("SHARED_REGISTRY_ID_COLLISION");o.SharedMachines=[..o.SharedMachines,..saved.Machines];o.Templates=[..o.Templates,..saved.Targets];}
 async Task Save(SharedRegistryDocument next){var path=FilePath(options);var temp=path+".tmp";await File.WriteAllTextAsync(temp,Json.Write(next));AgentSecurity.PrivateFile(temp);File.Move(temp,path,true);document=next;}
 string CandidateId(string relative)=>Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(options.Key),Encoding.UTF8.GetBytes("shared-source:"+relative)));
 Dictionary<string,string> Sources(){
  var result=new Dictionary<string,string>();if(!Directory.Exists(options.TemplateRoot))return result;
  var enumeration=new EnumerationOptions{RecurseSubdirectories=true,AttributesToSkip=FileAttributes.ReparsePoint,IgnoreInaccessible=false,MaxRecursionDepth=8};
  foreach(var path in Directory.EnumerateFiles(options.TemplateRoot,"*.vmx",enumeration).Take(201)){
   if(result.Count>=200)throw new InvalidOperationException("TOO_MANY_VM_SOURCES");var approved=AgentSecurity.Within(options.TemplateRoot,path);var relative=Path.GetRelativePath(options.TemplateRoot,approved);result.Add(CandidateId(relative),approved);
  }return result;
 }
 public object Inventory()=>new{candidates=Sources().Select(p=>{try{VmwareTemplate.Validate(p.Value);var sizing=WindowsSharedVmDriver.Sizing(p.Value);return new SharedCandidate(p.Key,Path.GetFileName(Path.GetDirectoryName(p.Value))!,sizing.MemoryMiB,sizing.Cpu);}catch{return null;}}).Where(c=>c!=null).ToArray(),networks=options.Networks.Where(n=>n.IsolationApproved&&!options.SharedMachines.Any(m=>m.Network==n.Name)).Select(n=>new{n.Name,n.Subnet}),jobs=jobs.Values.ToArray()};
 public SharedControlReply RegisterMachine(SharedMachineRegistration input,AgentEngine engine){
  if(!options.SharedEnabled||!SharedRuntime.Id(input.Id)||input.Name.Trim().Length is <1 or >160||!input.ConfirmOfflinePreparedIsolated||input.GuestUser.Length>128||input.GuestPassword.Length>256)throw new InvalidOperationException("SHARED_REGISTRATION_APPROVAL_REQUIRED");
  if(options.SharedMachines.Any(m=>m.Id==input.Id))throw new InvalidOperationException("SHARED_MACHINE_ID_EXISTS");
  if(jobs.TryGetValue(input.Id,out var prior)&&prior.State=="Busy")return prior;
  if(jobs.Values.Any(j=>j.State=="Busy"))throw new InvalidOperationException("APPROVAL_ALREADY_RUNNING");
  var job=new SharedControlReply(input.Id,"Busy","جارٍ اعتماد مصدر مطفأ وبصمته؛ لم يبدأ هدف تدريبي.");jobs[input.Id]=job;
  _=Task.Run(async()=>{
   await serial.WaitAsync();try{
    var path=Sources().GetValueOrDefault(input.CandidateId)??throw new InvalidOperationException("SOURCE_CANDIDATE_NOT_FOUND");
    if(!OperatingSystem.IsWindows()||options.TestMode)throw new InvalidOperationException("NATIVE_WINDOWS_APPROVAL_REQUIRED");
    var running=await Command.Run(options.Vmrun,["-T","ws","list"],20);if(running.Split('\n').Any(l=>l.Trim().Equals(path,StringComparison.OrdinalIgnoreCase)))throw new InvalidOperationException("SOURCE_VM_MUST_BE_OFFLINE");
    VmwareTemplate.Validate(path);var size=WindowsSharedVmDriver.Sizing(path);if(size.MemoryMiB>options.MemoryBudgetMiB)throw new InvalidOperationException("MACHINE_EXCEEDS_OPERATOR_CONFIGURED_BUDGET");
    var machine=new SharedMachineDefinition{Id=input.Id,Name=input.Name.Trim(),Path=Path.GetRelativePath(options.TemplateRoot,path),ArtifactSha256=AgentArtifact.Hash(path),Network=input.Network,MemoryMiB=size.MemoryMiB,Cpu=size.Cpu,IsolationApproved=true,GuestUser=input.GuestUser,GuestPassword=input.GuestPassword};
    SharedRuntime.ValidateDefinition(machine,options);
    running=await Command.Run(options.Vmrun,["-T","ws","list"],20);if(running.Split('\n').Any(l=>l.Trim().Equals(path,StringComparison.OrdinalIgnoreCase)))throw new InvalidOperationException("SOURCE_STARTED_DURING_APPROVAL");
    await engine.RegisterSharedMachine(machine,()=>Save(new(){Machines=[..document.Machines,machine],Targets=document.Targets}));
    jobs[input.Id]=new(input.Id,"Done","اعتمدت المشين المطفأة. أضف مواقعها أو هدف TCP ثم زامن الكتالوج.");
   }catch{jobs[input.Id]=new(input.Id,"Failed","رُفض الاعتماد؛ راجع إطفاء المصدر والموارد والشبكة المعتمدة ومراجعه المحلية. لا تتجاوز الرفض.");}finally{serial.Release();}
  });return job;
 }
 public async Task<AgentTemplateInfo> RegisterTarget(SharedTargetRegistration input,AgentEngine engine){
  await serial.WaitAsync();try{
   if(!options.SharedEnabled||!input.ConfirmPrepared||!SharedRuntime.Id(input.Id,80)||input.Name.Trim().Length is <1 or >160||input.ServiceId!=""&&!SharedRuntime.Id(input.ServiceId)||input.WebPort is <0 or >65535||input.ReadyTcpPort is <0 or >65535||input.TcpPorts.Length is <1 or >32||input.TcpPorts.Distinct().Count()!=input.TcpPorts.Length||input.TcpPorts.Any(p=>p<1||p>65535)||input.FlagKeys.Length is <1 or >20||input.FlagKeys.Distinct().Count()!=input.FlagKeys.Length||!input.FlagKeys.All(ManagedRules.FlagKey)||!input.HealthPath.StartsWith('/')||input.HealthPath.StartsWith("//")||input.HealthPath.Length>1000||input.HealthContains.Length>1000)throw new InvalidOperationException("INVALID_SHARED_TARGET_REGISTRATION");
   if(options.Templates.Any(t=>t.Id==input.Id))throw new InvalidOperationException("TARGET_ID_EXISTS_USE_NEW_VERSION");
   if(input.WebPort>0?!input.TcpPorts.Contains(input.WebPort)||input.HealthContains=="":input.ReadyTcpPort<1||!input.TcpPorts.Contains(input.ReadyTcpPort))throw new InvalidOperationException("REAL_READINESS_SERVICE_REQUIRED");
   var machine=options.SharedMachines.Single(m=>m.Id==input.MachineId);
   if(options.Templates.Any(t=>t.Runtime==CatalogRules.Runtime&&t.MachineId==machine.Id&&(input.ServiceId!=""&&t.ServiceId==input.ServiceId||t.TcpPorts.Intersect(input.TcpPorts).Any())))throw new InvalidOperationException("SERVICE_OR_PORT_ALREADY_REGISTERED_ON_MACHINE");
   if(input.ServiceId!=""&&(machine.GuestUser==""||machine.GuestPassword==""))throw new InvalidOperationException("GUEST_SERVICE_ACCOUNT_NOT_CONFIGURED");
   var target=new AgentTemplate{Id=input.Id,Name=input.Name.Trim(),Runtime=CatalogRules.Runtime,MachineId=machine.Id,ServiceId=input.ServiceId,Path=machine.Path,ArtifactSha256=machine.ArtifactSha256,MemoryMiB=machine.MemoryMiB,Cpu=machine.Cpu,TcpPorts=input.TcpPorts,WebPort=input.WebPort,ReadyTcpPort=input.ReadyTcpPort,HealthPath=input.HealthPath,HealthContains=input.HealthContains,FlagKeys=input.FlagKeys,IsolationApproved=true,BootstrapRequired=false,StartupSeconds=1800};
   await engine.RegisterSharedTarget(target,()=>Save(new(){Machines=document.Machines,Targets=[..document.Targets,target]}));return target.Info();
  }finally{serial.Release();}
 }
}
public sealed partial class AgentEngine {
 public async Task RegisterSharedMachine(SharedMachineDefinition machine,Func<Task> persist){await gate.WaitAsync();try{
  SharedRuntime.ValidateDefinition(machine,Options);if(Options.SharedMachines.Any(m=>m.Id==machine.Id||m.Network==machine.Network)||sessions.Values.Any(s=>!ManagedRules.Terminal(s.State)&&s.Network==machine.Network))throw new InvalidOperationException("NETWORK_OR_MACHINE_ALREADY_RESERVED");
  await persist();Provider.Shared.Accept(machine);Options.SharedMachines=[..Options.SharedMachines,machine];
 }finally{gate.Release();}}
 public async Task RegisterSharedTarget(AgentTemplate target,Func<Task> persist){await gate.WaitAsync();try{if(Options.Templates.Any(t=>t.Id==target.Id))throw new InvalidOperationException("TARGET_ALREADY_EXISTS");await persist();Options.Templates=[..Options.Templates,target];}finally{gate.Release();}}
}
