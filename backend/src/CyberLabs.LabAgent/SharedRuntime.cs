using System.Collections.Concurrent;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using CyberLabs.Domain;
namespace CyberLabs.LabAgent;

public sealed class SharedMachineDefinition {
 public string Id {get;set;}="";
 public string Name {get;set;}="";
 public string Path {get;set;}="";
 public string ArtifactSha256 {get;set;}="";
 public string Network {get;set;}="";
 public int MemoryMiB {get;set;}
 public int Cpu {get;set;}
 public bool IsolationApproved {get;set;}
 public string GuestUser {get;set;}="";
 public string GuestPassword {get;set;}="";
}
public sealed class SharedMachineState {
 public string State {get;set;}="Stopped";
 public string Detail {get;set;}="لم يبدأ التشغيل.";
 public string Target {get;set;}="";
 public bool CloneApproved {get;set;}
 public bool AdmissionBlocked {get;set;}
 public HashSet<string> AdmissionBlockedTargets {get;set;}=[];
 public bool Blocked {get;set;}
 public HashSet<string> BlockedTargets {get;set;}=[];
 public HashSet<string> StartedTargets {get;set;}=[];
}
public interface ISharedVmDriver {
 Task Start(SharedMachineDefinition machine,SharedMachineState state,CancellationToken ct);
 Task<bool> Running(SharedMachineDefinition machine,CancellationToken ct);
 Task<string> Address(SharedMachineDefinition machine,CancellationToken ct);
 Task Service(SharedMachineDefinition machine,AgentTemplate target,string action,CancellationToken ct);
 Task Stop(SharedMachineDefinition machine,CancellationToken ct);
 Task Rebuild(SharedMachineDefinition machine,CancellationToken ct);
}
/// <summary>One physical runtime, many independent access leases. Session expiry NEVER calls vmrun stop.</summary>
public sealed class SharedRuntime {
 readonly AgentOptions options;readonly ISharedVmDriver driver;readonly SemaphoreSlim serial=new(1),stateIo=new(1);
 public Func<int> ExternalOccupiedMemory {get;set;}=()=>0;
 readonly ConcurrentDictionary<string,SharedMachineState> states=new(StringComparer.Ordinal);
 readonly Dictionary<string,DateTime> probeUntil=new(StringComparer.Ordinal);
 public SharedRuntime(AgentOptions options):this(options,new WindowsSharedVmDriver(options)){}
 public SharedRuntime(AgentOptions options,ISharedVmDriver driver){
  if(driver is not WindowsSharedVmDriver&&!options.TestMode)throw new InvalidOperationException("TEST_DRIVER_PRODUCTION_FORBIDDEN");
  this.options=options;this.driver=driver;
  foreach(var machine in options.SharedMachines){
   ValidateDefinition(machine,options);var path=StatePath(machine.Id);
   var state=File.Exists(path)?Json.Read<SharedMachineState>(File.ReadAllText(path)):new SharedMachineState();
   // Unknown in-flight power state remains occupied until explicit reconciliation/stop.
   if(state.State is "Starting" or "Stopping"){state.State="Error";state.Detail="عملية سابقة غير مؤكدة؛ الموارد محجوزة حتى المراجعة.";}
   if(!states.TryAdd(machine.Id,state))throw new InvalidOperationException("DUPLICATE_SHARED_MACHINE");
  }
 }
 public static bool Id(string value,int max=64)=>Regex.IsMatch(value,@"\A[A-Za-z0-9_-]{1,"+max+@"}\z");
 public static void ValidateDefinition(SharedMachineDefinition m,AgentOptions o){
  if(!Id(m.Id)||m.Name.Trim().Length is <1 or >160||m.MemoryMiB<64||m.Cpu<1||m.Cpu>256||m.ArtifactSha256.Length!=64||!m.IsolationApproved||!o.Networks.Any(n=>n.Name==m.Network&&n.IsolationApproved))throw new InvalidOperationException("SHARED_MACHINE_APPROVAL_REQUIRED");
  if(o.SharedMachines.Count(x=>x.Id==m.Id)>1||o.SharedMachines.Count(x=>x.Network==m.Network)>1)throw new InvalidOperationException("DUPLICATE_SHARED_MACHINE_OR_NETWORK");
 }
 SharedMachineDefinition Machine(string id)=>options.SharedMachines.Single(m=>m.Id==id);
 public SharedMachineDefinition For(AgentTemplate t)=>Machine(t.MachineId);
 public bool OccupiesNetwork(string network)=>options.SharedMachines.Any(m=>m.Network==network);
 public string[] OccupiedMachines=>states.Where(p=>p.Value.State!="Stopped").Select(p=>p.Key).ToArray();
 public int OccupiedMemory=>options.SharedMachines.Where(m=>states[m.Id].State!="Stopped").Sum(m=>m.MemoryMiB);
 string StatePath(string id){var directory=Path.Combine(Path.GetFullPath(options.Root),"shared-runtime");AgentSecurity.PrivateDirectory(directory);return AgentSecurity.Within(directory,id+".json",false);}
 async Task Save(string id){await stateIo.WaitAsync();try{var path=StatePath(id);var temp=path+".tmp";await File.WriteAllTextAsync(temp,Json.Write(states[id]));AgentSecurity.PrivateFile(temp);File.Move(temp,path,true);}finally{stateIo.Release();}}
 public void Accept(SharedMachineDefinition machine){if(!states.TryAdd(machine.Id,new()))throw new InvalidOperationException("SHARED_STATE_ALREADY_EXISTS");}
 public object Inventory()=>new{machines=options.SharedMachines.Select(m=>new SharedMachineInfo(m.Id,m.Name,states[m.Id].State,states[m.Id].Detail,options.Templates.Where(t=>t.Runtime==CatalogRules.Runtime&&t.MachineId==m.Id).Select(t=>t.Id).ToArray(),m.MemoryMiB,m.Cpu,states[m.Id].Blocked,states[m.Id].AdmissionBlocked)).ToArray(),targets=options.Templates.Where(t=>t.Runtime==CatalogRules.Runtime).Select(t=>new SharedTargetInfo(t.Id,t.Name,t.MachineId,states[t.MachineId].StartedTargets.Contains(t.Id)?"Started":"Stopped",states[t.MachineId].Detail,t.WebPort>0,t.TcpPorts,states[t.MachineId].Blocked||states[t.MachineId].BlockedTargets.Contains(t.Id),t.ServiceId!="",states[t.MachineId].AdmissionBlocked||states[t.MachineId].AdmissionBlockedTargets.Contains(t.Id))).ToArray()};
 public bool UnavailableForNew(AgentTemplate t){var s=states[t.MachineId];return s.AdmissionBlocked||s.AdmissionBlockedTargets.Contains(t.Id)||s.Blocked||s.BlockedTargets.Contains(t.Id)||s.State is "Error" or "Stopping";}
 public bool Blocked(AgentTemplate t){var state=states[t.MachineId];return state.Blocked||state.BlockedTargets.Contains(t.Id)||state.State!="Running";}
 public bool Matches(AgentTemplate t,string machine,string? target)=>t.Runtime==CatalogRules.Runtime&&t.MachineId==machine&&(target==null||t.Id==target);
 public async Task SetAdmission(string machine,string? target,bool blocked){var s=states[machine];lock(states){if(target==null)s.AdmissionBlocked=blocked;else s.AdmissionBlockedTargets=blocked?new(s.AdmissionBlockedTargets){target}:new(s.AdmissionBlockedTargets.Where(t=>t!=target));}await Save(machine);}
 public async Task SetBlocked(string machine,string? target,bool blocked){var s=states[machine];lock(states){if(target==null)s.Blocked=blocked;else if(blocked)s.BlockedTargets=new(s.BlockedTargets){target};else s.BlockedTargets=new(s.BlockedTargets.Where(t=>t!=target));}await Save(machine);}
 async Task EnsureMachine(SharedMachineDefinition m,SharedMachineState s,CancellationToken ct){
  if(s.Blocked)throw new InvalidOperationException("SHARED_MACHINE_MAINTENANCE");
  if(s.State=="Error"||s.State=="Stopping")throw new InvalidOperationException("SHARED_POWER_UNCERTAIN_RESERVES_CAPACITY");
  if(s.State=="Stopped"){
   if(states.Values.Count(x=>x.State!="Stopped")>=options.MaxSharedMachines||OccupiedMemory+ExternalOccupiedMemory()+m.MemoryMiB>options.MemoryBudgetMiB)throw new InvalidOperationException("SHARED_PHYSICAL_CAPACITY_FULL");
   s.State="Starting";s.Detail="جارٍ تشغيل المشين المشتركة؛ أوقات الطلاب لم تبدأ.";await Save(m.Id);
   try{await driver.Start(m,s,ct);s.State="Running";s.Detail="المشين تعمل؛ جاهزية كل خدمة تُفحص منفصلة.";await Save(m.Id);}catch{s.State="Error";s.Detail="فشل أو تعذر تأكيد التشغيل؛ الوصول مغلق والموارد محجوزة.";await Save(m.Id);throw;}
  }else if(!await driver.Running(m,ct)){s.State="Error";s.Detail="توقف غير متوقع؛ يلزم إيقاف مؤكد أو صيانة.";await Save(m.Id);throw new InvalidOperationException("SHARED_VM_NOT_RUNNING");}
  if(s.Target==""){var ip=await driver.Address(m,ct);var network=options.Networks.Single(n=>n.Name==m.Network);if(!AgentSecurity.InSubnet(ip,network.Subnet)||ip==network.HostAddress)throw new InvalidOperationException("SHARED_GUEST_ADDRESS_OUTSIDE_PRIVATE_SLOT");s.Target=ip;await Save(m.Id);}
 }
 public async Task Acquire(AgentSession lease,AgentTemplate target,CancellationToken ct){
  await serial.WaitAsync(ct);try{
   if(!options.SharedEnabled||!target.IsolationApproved||target.Runtime!=CatalogRules.Runtime||target.BootstrapRequired)throw new InvalidOperationException("SHARED_TARGET_NOT_APPROVED");
   var m=For(target);var s=states[m.Id];if(s.BlockedTargets.Contains(target.Id))throw new InvalidOperationException("SHARED_TARGET_MAINTENANCE");
   await EnsureMachine(m,s,ct);
   if(!s.StartedTargets.Contains(target.Id)){await driver.Service(m,target,"start",ct);s.StartedTargets=new(s.StartedTargets){target.Id};await Save(m.Id);}
   if(s.Blocked||s.BlockedTargets.Contains(target.Id))throw new InvalidOperationException("SHARED_TARGET_REVOKED_DURING_START");
   lease.Target=s.Target;lease.Network=m.Network;lease.Ports=target.TcpPorts.Where(p=>p>0).ToDictionary(p=>p,p=>p);lease.SeedAcknowledged=true;
  }finally{serial.Release();}
 }
 public async Task<bool> Probe(AgentSession lease,AgentTemplate target,CancellationToken ct){
  await serial.WaitAsync(ct);try{
   var m=For(target);var s=states[m.Id];
   if(s.Blocked||s.BlockedTargets.Contains(target.Id)||s.State!="Running"||lease.Target!=s.Target)return false;
   if(probeUntil.GetValueOrDefault(m.Id)<=DateTime.UtcNow){if(!await driver.Running(m,ct))return false;probeUntil[m.Id]=DateTime.UtcNow.AddSeconds(5);}
  }finally{serial.Release();}
  return await Readiness(lease.Target,target,ct);
 }
 public async Task CheckRunning(IEnumerable<AgentTemplate> targets,CancellationToken ct){
  foreach(var group in targets.GroupBy(t=>t.MachineId)){
   await serial.WaitAsync(ct);try{
    var m=Machine(group.Key);var s=states[m.Id];if(s.State!="Running"||s.Blocked)continue;
    try{if(!await driver.Running(m,ct))throw new InvalidOperationException("RUNTIME_NOT_RUNNING");}
    catch(OperationCanceledException)when(ct.IsCancellationRequested){throw;}
    catch{s.State="Error";s.Detail="فشل تحقق التشغيل أو سياسة العزل؛ الوصول محجوب والوقت الأصلي مستمر حتى المراجعة.";await Save(m.Id);continue;}
    foreach(var t in group.Where(t=>!s.BlockedTargets.Contains(t.Id)))if(!await Readiness(s.Target,t,ct)){s.BlockedTargets=new(s.BlockedTargets){t.Id};s.Detail="فشل فحص الخدمة؛ وصولها محجوب. أصلحها ثم شغّلها إداريًا دون تجديد المواعيد.";await Save(m.Id);}
   }finally{serial.Release();}
  }
 }
 public static async Task<bool> Readiness(string address,AgentTemplate t,CancellationToken ct){
  try{
   if(t.WebPort==0){using var tcp=new TcpClient();using var limit=CancellationTokenSource.CreateLinkedTokenSource(ct);limit.CancelAfter(TimeSpan.FromSeconds(3));await tcp.ConnectAsync(address,t.ReadyTcpPort,limit.Token);return true;}
   using var handler=new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseProxy=false};using var client=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(3)};
   using var response=await client.GetAsync($"http://{address}:{t.WebPort}{t.HealthPath}",HttpCompletionOption.ResponseHeadersRead,ct);if((int)response.StatusCode!=200)return false;
   using var stream=await response.Content.ReadAsStreamAsync(ct);var buffer=new byte[65536];var count=await stream.ReadAsync(buffer,ct);return System.Text.Encoding.UTF8.GetString(buffer,0,count).Contains(t.HealthContains,StringComparison.Ordinal);
  }catch(OperationCanceledException)when(ct.IsCancellationRequested){throw;}catch{return false;}
 }
 public async Task Operate(string machine,string? target,string action,CancellationToken ct){
  await serial.WaitAsync(ct);try{
   var m=Machine(machine);var s=states[m.Id];
   try{
    if(action=="start"){
     if(target==null)s.Blocked=false;else{if(s.Blocked)throw new InvalidOperationException("START_MACHINE_BEFORE_TARGET");s.BlockedTargets=new(s.BlockedTargets.Where(t=>t!=target));}await Save(m.Id);await EnsureMachine(m,s,ct);
     if(target!=null){var t=options.Templates.Single(t=>t.Id==target&&t.MachineId==machine&&t.Runtime==CatalogRules.Runtime);await driver.Service(m,t,"start",ct);s.StartedTargets=new(s.StartedTargets){target};}
    }else if(target!=null){
     var t=options.Templates.Single(t=>t.Id==target&&t.MachineId==machine&&t.Runtime==CatalogRules.Runtime);
     if(t.ServiceId=="")throw new InvalidOperationException("MACHINE_ONLY_TARGET_REQUIRES_MACHINE_STOP");
     if(s.State=="Running")await driver.Service(m,t,"stop",ct);s.StartedTargets=new(s.StartedTargets.Where(t=>t!=target));
    }else{
     s.State="Stopping";s.Detail="الوصول مسحوب؛ جارٍ تأكيد إطفاء المشين.";await Save(m.Id);
     await driver.Stop(m,ct);
     s.State="Stopped";s.Target="";s.StartedTargets=[];probeUntil.Remove(m.Id);
     if(action=="rebuild"){await driver.Rebuild(m,ct);s.CloneApproved=false;}
    }
    s.Detail=action=="start"?"اكتمل طلب التشغيل؛ اختبار الخدمة يحدد الجاهزية.":"تأكد تنفيذ الإيقاف؛ جلسات الطلاب لا تتجدد.";await Save(m.Id);
   }catch{s.State="Error";s.Detail="تعذر تأكيد الإجراء؛ الوصول مغلق والموارد محجوزة للمراجعة.";await Save(m.Id);throw;}
  }finally{serial.Release();}
 }
}

public sealed class WindowsSharedVmDriver(AgentOptions options):ISharedVmDriver {
 string Folder(SharedMachineDefinition m)=>AgentSecurity.Within(Path.Combine(Path.GetFullPath(options.Root),"shared-vms"),m.Id,false);
 string Vmx(SharedMachineDefinition m)=>Path.Combine(Folder(m),"machine.vmx");
 void Windows(){if(!OperatingSystem.IsWindows()||options.TestMode)throw new InvalidOperationException("NATIVE_WINDOWS_VMWARE_REQUIRED");}
 async Task Verify(SharedMachineDefinition m,CancellationToken ct){
  Windows();var n=options.Networks.Single(n=>n.Name==m.Network&&n.IsolationApproved);
  if(!Regex.IsMatch(n.Name,@"\AVMnet(?:[2-7]|9|1[0-9])\z")||!NetworkInterface.GetAllNetworkInterfaces().Any(i=>i.Name==n.Interface&&i.GetIPProperties().UnicastAddresses.Any(a=>a.Address.ToString()==n.HostAddress)))throw new InvalidOperationException("ISOLATED_INTERFACE_REQUIRED");
  await Command.Run("powershell.exe",["-NoProfile","-NonInteractive","-File",Path.Combine(AppContext.BaseDirectory,"policy","Verify-VMnet.ps1"),"-Name",n.Name,"-Interface",n.Interface,"-Subnet",n.Subnet,"-HostAddress",n.HostAddress,"-BootstrapPort",options.Port.ToString(),"-SharedNoBootstrap"],25,ct:ct);
 }
 async Task<bool> RunningRaw(SharedMachineDefinition m,CancellationToken ct){Windows();var list=await Command.Run(options.Vmrun,["-T","ws","list"],20,ct:ct);return list.Split('\n').Any(l=>l.Trim().Equals(Vmx(m),StringComparison.OrdinalIgnoreCase));}
 public async Task<bool> Running(SharedMachineDefinition m,CancellationToken ct){await Verify(m,ct);return await RunningRaw(m,ct);}
 public static (int MemoryMiB,int Cpu) Sizing(string source){
  var lines=File.ReadAllLines(source);int Read(string key){var values=lines.Select(l=>Regex.Match(l,@"^\s*"+key+"\\s*=\\s*\"([0-9]+)\"",RegexOptions.IgnoreCase)).Where(x=>x.Success).ToArray();if(values.Length!=1||!int.TryParse(values[0].Groups[1].Value,out var value))throw new InvalidOperationException("EXPLICIT_UNAMBIGUOUS_VM_SIZING_REQUIRED");return value;}
  return(Read("memsize"),Read("numvcpus"));
 }
 public async Task Start(SharedMachineDefinition m,SharedMachineState s,CancellationToken ct){
  await Verify(m,ct);var source=AgentSecurity.Within(options.TemplateRoot,m.Path);VmwareTemplate.Validate(source);
  if(!ManagedRules.EqualHash(AgentArtifact.Hash(source),m.ArtifactSha256))throw new InvalidOperationException("SHARED_TEMPLATE_CHANGED");
  var sizing=Sizing(source);if(sizing.MemoryMiB!=m.MemoryMiB||sizing.Cpu!=m.Cpu)throw new InvalidOperationException("REGISTERED_RESOURCES_DO_NOT_MATCH_TEMPLATE");
  if(!s.CloneApproved){
   if(Directory.Exists(Folder(m)))throw new InvalidOperationException("UNAPPROVED_PARTIAL_CLONE_REQUIRES_REBUILD");
   var required=Directory.EnumerateFiles(Path.GetDirectoryName(source)!,"*",SearchOption.AllDirectories).Sum(f=>new FileInfo(AgentSecurity.Within(Path.GetDirectoryName(source)!,f)).Length)+1024L*1024*1024;
   if(new DriveInfo(Path.GetPathRoot(Path.GetFullPath(options.Root))!).AvailableFreeSpace<required)throw new InvalidOperationException("FULL_CLONE_DISK_RESERVE_REQUIRED");
   AgentSecurity.PrivateDirectory(Folder(m));await Command.Run(options.Vmrun,["-T","ws","clone",source,Vmx(m),"full"],1800,ct:ct);
   var lines=VmwareTemplate.Sanitize(await File.ReadAllLinesAsync(Vmx(m),ct),m.Network,m.MemoryMiB,m.Cpu,"https://127.0.0.1/bootstrap-disabled",preserveSizing:true);
   lines.RemoveAll(l=>l.StartsWith("guestinfo.rayat.seed",StringComparison.OrdinalIgnoreCase));await File.WriteAllLinesAsync(Vmx(m),lines,ct);s.CloneApproved=true;
  }
  if(!await Running(m,ct))await Command.Run(options.Vmrun,["-T","ws","start",Vmx(m),"nogui"],120,ct:ct);
 }
 public async Task<string> Address(SharedMachineDefinition m,CancellationToken ct){
  for(var attempt=0;attempt<90;attempt++){ct.ThrowIfCancellationRequested();try{var ip=(await Command.Run(options.Vmrun,["-T","ws","getGuestIPAddress",Vmx(m)],10,ct:ct)).Trim();if(ip!="")return ip;}catch(OperationCanceledException)when(ct.IsCancellationRequested){throw;}catch{}await Task.Delay(1000,ct);}throw new InvalidOperationException("SHARED_GUEST_IP_NOT_READY");
 }
 public async Task Service(SharedMachineDefinition m,AgentTemplate target,string action,CancellationToken ct){
  if(target.ServiceId=="")return;
  Windows();if(!SharedRuntime.Id(target.ServiceId)||m.GuestUser==""||m.GuestPassword==""||action is not("start" or "stop"))throw new InvalidOperationException("PREPARED_GUEST_SERVICE_CONTROL_REQUIRED");
  // Guest-only account, never a Windows host/platform credential. Arguments are not a shell command.
  await Command.Run(options.Vmrun,["-T","ws","-gu",m.GuestUser,"-gp",m.GuestPassword,"runProgramInGuest",Vmx(m),"/usr/bin/sudo","-n","/usr/local/sbin/rayat-site-control",action,target.ServiceId],45,ct:ct);
 }
 public async Task Stop(SharedMachineDefinition m,CancellationToken ct){
  Windows();if(!File.Exists(Vmx(m)))return;
  if(await RunningRaw(m,ct)){try{await Command.Run(options.Vmrun,["-T","ws","stop",Vmx(m),"soft"],30,ct:ct);}catch{await Command.Run(options.Vmrun,["-T","ws","stop",Vmx(m),"hard"],30,ct:ct);}}
  if(await RunningRaw(m,ct))throw new InvalidOperationException("SHARED_STOP_NOT_CONFIRMED");
 }
 public async Task Rebuild(SharedMachineDefinition m,CancellationToken ct){Windows();if(await RunningRaw(m,ct))throw new InvalidOperationException("DRAIN_AND_STOP_BEFORE_REBUILD");if(Directory.Exists(Folder(m)))Directory.Delete(Folder(m),true);}
}
