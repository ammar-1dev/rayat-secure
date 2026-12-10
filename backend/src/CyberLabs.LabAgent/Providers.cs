using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CyberLabs.Domain;
namespace CyberLabs.LabAgent;

public sealed class Providers(AgentOptions o,AgentStore store,ISharedVmDriver? sharedDriver=null) {
 public SharedRuntime Shared {get;}=new(o,sharedDriver??new WindowsSharedVmDriver(o));
 public static string ArtifactHash(string path)=>AgentArtifact.Hash(path);
 public string DirectoryFor(AgentSession s)=>Path.Combine(Path.GetFullPath(o.Root),"sessions",s.Id.ToString("N"));
 public string VmPath(AgentSession s)=>Path.Combine(DirectoryFor(s),"vm","target.vmx");
 static string Project(AgentSession s)=>"rayat-"+s.Id.ToString("N");
 public static int FreePort(){var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();var port=((IPEndPoint)listener.LocalEndpoint).Port;listener.Stop();return port;}
 public async Task Start(AgentSession s,AgentTemplate t,CancellationToken ct){
  if(t.Runtime==CatalogRules.Runtime){await Shared.Acquire(s,t,ct);await store.Save(s);return;}
  var approved=AgentSecurity.Within(o.TemplateRoot,t.Path);
  if(t.ArtifactSha256.Length!=64||!ManagedRules.EqualHash(ArtifactHash(approved),t.ArtifactSha256.ToUpperInvariant()))throw new InvalidOperationException("APPROVED_ARTIFACT_CHANGED");
  AgentSecurity.PrivateDirectory(DirectoryFor(s));
  var drive=new DriveInfo(Path.GetPathRoot(Path.GetFullPath(o.Root))!);if(drive.AvailableFreeSpace<512L*1024*1024)throw new InvalidOperationException("LOW_DISK_RESERVE");
  if(t.Runtime=="Docker")await StartDocker(s,t,ct);
  else if(t.Runtime=="Vmware")await StartVm(s,t,ct);
  else if(t.Runtime!="Fixture"||!o.TestMode)throw new InvalidOperationException("UNSUPPORTED_PROVIDER");
 }
 async Task StartDocker(AgentSession s,AgentTemplate t,CancellationToken ct){
  if(!OperatingSystem.IsLinux()||!t.IsolationApproved)throw new InvalidOperationException("DOCKER_REQUIRES_APPROVED_LINUX_WORKER");
  var original=AgentSecurity.Within(o.TemplateRoot,t.Path);if(Path.GetExtension(original) is not(".yml" or ".yaml" or ".json"))throw new InvalidOperationException("COMPOSE_FILE_REQUIRED");
  var rendered=await Command.Run(o.Docker,["compose","--project-directory",Path.GetDirectoryName(original)!,"-f",original,"config","--format","json"],60,ct:ct);
  var config=JsonNode.Parse(rendered)?.AsObject()??throw new InvalidDataException();
  var services=config["services"]?.AsObject()??throw new InvalidDataException();if(services.Count is <1 or >8||!services.ContainsKey(t.WebService)||t.MemoryMiB/services.Count<64)throw new InvalidOperationException("COMPOSE_BUDGET_INVALID");
  var dir=DirectoryFor(s);var flags=Path.Combine(dir,"flags");AgentSecurity.PrivateDirectory(flags);
  await File.WriteAllTextAsync(Path.Combine(flags,"flags.json"),Json.Write(s.Flags));AgentSecurity.PrivateFile(Path.Combine(flags,"flags.json"));
  foreach(var f in s.Flags){var path=Path.Combine(flags,f.Key+".txt");await File.WriteAllTextAsync(path,f.Value);AgentSecurity.PrivateFile(path);}
  if(!OperatingSystem.IsWindows()){File.SetUnixFileMode(flags,UnixFileMode.UserRead|UnixFileMode.UserWrite|UnixFileMode.UserExecute|UnixFileMode.GroupRead|UnixFileMode.GroupExecute|UnixFileMode.OtherRead|UnixFileMode.OtherExecute);foreach(var f in Directory.GetFiles(flags))File.SetUnixFileMode(f,UnixFileMode.UserRead|UnixFileMode.GroupRead|UnixFileMode.OtherRead);}
  if(t.TcpPorts.Contains(0)||t.TcpPorts.Length>32)throw new InvalidOperationException("DOCKER_EXPLICIT_PORTS_REQUIRED");
  s.Ports=t.TcpPorts.Append(t.WebPort).Where(p=>p>0).Distinct().ToDictionary(p=>p,_=>FreePort());s.Target="127.0.0.1";
  foreach(var item in services){
   var service=item.Value!.AsObject();
   if(service["privileged"]?.GetValue<bool>()==true||service["network_mode"]!=null||service["pid"]!=null||service["ipc"]!=null||service["devices"]!=null||service["volumes_from"]!=null||service["external_links"]!=null||service["links"]!=null||service["build"]!=null)throw new InvalidOperationException("COMPOSE_UNSAFE_OPTION");
   if(service["image"]==null||!Regex.IsMatch(service["image"]!.GetValue<string>(),@"(?:\Asha256:|@sha256:)[a-f0-9]{64}\z"))throw new InvalidOperationException("DIGEST_PINNED_PREBUILT_IMAGE_REQUIRED");
   foreach(var forbidden in new[]{"extends","provider","develop","cgroup","cgroup_parent","uts","userns_mode","use_api_socket","credential_spec"})if(service[forbidden]!=null)throw new InvalidOperationException("COMPOSE_UNSAFE_OPTION");
   service.Remove("deploy");service.Remove("env_file");
   service.Remove("container_name");service.Remove("ports");service.Remove("restart");service.Remove("mac_address");service.Remove("sysctls");
   service["networks"]=new JsonArray("default");service["restart"]="no";service["mem_limit"]=t.MemoryMiB*1024L*1024/services.Count;service["memswap_limit"]=t.MemoryMiB*1024L*1024/services.Count;service["cpus"]=Math.Clamp(t.Cpu/services.Count,.1,2);service["pids_limit"]=128;
   service["cap_drop"]=new JsonArray("ALL");service["cap_add"]=new JsonArray("CHOWN","SETUID","SETGID","DAC_OVERRIDE","FOWNER","NET_BIND_SERVICE");service["security_opt"]=new JsonArray("no-new-privileges:true");
   service["labels"]=new JsonObject{["rayat.managed"]="r15",["rayat.session"]=s.Id.ToString("N")};service["logging"]=new JsonObject{["driver"]="json-file",["options"]=new JsonObject{["max-size"]="5m",["max-file"]="2"}};
   var volumes=service["volumes"]?.AsArray()??new JsonArray();foreach(var volume in volumes){
    if(volume is not JsonObject v)throw new InvalidOperationException("NORMALIZED_VOLUMES_REQUIRED");
    if(v["type"]?.GetValue<string>() is not("bind" or "volume"))throw new InvalidOperationException("ONLY_PRIVATE_VOLUME_OR_READONLY_APPROVED_BIND");
    var destination=v["target"]?.GetValue<string>()??"";if(destination=="/"||destination.StartsWith("/proc",StringComparison.Ordinal)||destination.StartsWith("/sys",StringComparison.Ordinal)||destination=="/run/rayat")throw new InvalidOperationException("RESERVED_MOUNT_TARGET");
    if(v["type"]?.GetValue<string>()=="bind"){
     var source=v["source"]?.GetValue<string>()??"";AgentSecurity.Within(Path.GetDirectoryName(original)!,source);if(v["read_only"]?.GetValue<bool>()!=true)throw new InvalidOperationException("SHARED_WRITABLE_BIND_FORBIDDEN");
    }
   }
   if(item.Key==t.WebService){
    volumes.Add(new JsonObject{["type"]="bind",["source"]=flags,["target"]="/run/rayat",["read_only"]=true});
    service["ports"]=new JsonArray(s.Ports.Select(p=>(JsonNode)new JsonObject{["target"]=p.Key,["published"]=p.Value.ToString(),["protocol"]="tcp",["host_ip"]="127.0.0.1"}).ToArray());
   }
   service["volumes"]=volumes.DeepClone();
  }
  if(config["volumes"] is JsonObject topVolumes)foreach(var volume in topVolumes){var v=volume.Value as JsonObject;if(v!=null&&(v["external"]?.GetValue<bool>()==true||v["driver_opts"]!=null))throw new InvalidOperationException("EXTERNAL_VOLUME_FORBIDDEN");if(v!=null){v.Remove("name");v["labels"]=new JsonObject{["rayat.session"]=s.Id.ToString("N")};}}
  if(config["configs"] is JsonObject cc&&cc.Count>0||config["secrets"] is JsonObject ss&&ss.Count>0||services.Any(x=>x.Value is JsonObject v&&(v["configs"]!=null||v["secrets"]!=null)))throw new InvalidOperationException("COMPOSE_CONFIGS_SECRETS_REQUIRE_ADAPTED_TEMPLATE");
  config.Remove("name");config.Remove("configs");config.Remove("secrets");
  var bridge="vg"+s.Id.ToString("N")[..11];s.Network=bridge;
  config["networks"]=new JsonObject{["default"]=new JsonObject{["driver"]="bridge",["internal"]=true,["enable_ipv6"]=false,["driver_opts"]=new JsonObject{["com.docker.network.bridge.name"]=bridge}}};
  var output=Path.Combine(dir,"compose.json");await File.WriteAllTextAsync(output,config.ToJsonString());AgentSecurity.PrivateFile(output);
  // Block target-initiated access to worker services; established replies to the worker's proxy remain valid.
  await store.Save(s);
  await Command.Run("iptables",["-I","INPUT","1","-i",bridge,"-m","conntrack","--ctstate","NEW,INVALID","-j","DROP"],15,ct:ct);
  await Command.Run(o.Docker,["compose","--project-directory",Path.GetDirectoryName(original)!,"-f",output,"-p",Project(s),"up","-d","--no-build","--pull","never"],Math.Clamp(t.StartupSeconds,30,600),ct:ct);
  s.SeedAcknowledged=true;
 }
 async Task StartVm(AgentSession s,AgentTemplate t,CancellationToken ct){
  if(!OperatingSystem.IsWindows()||!t.IsolationApproved||!t.BootstrapRequired)throw new InvalidOperationException("VM_APPROVAL_AND_BOOTSTRAP_REQUIRED");
  var slot=o.Networks.Single(n=>n.Name==s.Network);if(!slot.IsolationApproved||!Regex.IsMatch(slot.Name,@"\AVMnet(?:[2-7]|9|1[0-9])\z"))throw new InvalidOperationException("PRIVATE_VMNET_REQUIRED");
  var nic=NetworkInterface.GetAllNetworkInterfaces().SingleOrDefault(n=>n.Name==slot.Interface);if(nic==null||!nic.GetIPProperties().UnicastAddresses.Any(a=>a.Address.ToString()==slot.HostAddress))throw new InvalidOperationException("PRIVATE_INTERFACE_MISSING");
  var verifier=Path.Combine(AppContext.BaseDirectory,"policy","Verify-VMnet.ps1");
  if(!File.Exists(verifier))throw new InvalidOperationException("VM_POLICY_VERIFIER_MISSING");
  await Command.Run("powershell.exe",["-NoProfile","-NonInteractive","-File",verifier,"-Name",slot.Name,"-Interface",slot.Interface,"-Subnet",slot.Subnet,"-HostAddress",slot.HostAddress,"-BootstrapPort",o.Port.ToString()],25,ct:ct);
  var source=AgentSecurity.Within(o.TemplateRoot,t.Path);if(!source.EndsWith(".vmx",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("VMX_REQUIRED");
  VmwareTemplate.Validate(source);
  Directory.CreateDirectory(Path.GetDirectoryName(VmPath(s))!);
  await Command.Run(o.Vmrun,["-T","ws","clone",source,VmPath(s),"full"],Math.Clamp(t.StartupSeconds,60,1800),ct:ct);
  var lines=VmwareTemplate.Sanitize(await File.ReadAllLinesAsync(VmPath(s),ct),slot.Name,t.MemoryMiB,(int)t.Cpu,s.SeedUrl);
  await File.WriteAllLinesAsync(VmPath(s),lines,ct);await store.Save(s);await Command.Run(o.Vmrun,["-T","ws","start",VmPath(s),"nogui"],60,ct:ct);
 }
 public async Task<bool> Probe(AgentSession s,AgentTemplate t,CancellationToken ct){
  if(t.Runtime==CatalogRules.Runtime)return await Shared.Probe(s,t,ct);
  if(t.Runtime=="Vmware"){
   if(s.Target==""){
    try{var ip=(await Command.Run(o.Vmrun,["-T","ws","getGuestIPAddress",VmPath(s)],10,ct:ct)).Trim();var slot=o.Networks.Single(n=>n.Name==s.Network);
     if(!AgentSecurity.InSubnet(ip,slot.Subnet)||ip==slot.HostAddress)return false;s.Target=ip;s.Ports=t.TcpPorts.Where(p=>p>0).ToDictionary(p=>p,p=>p);
    }catch{return false;}
   }
   if(!s.SeedAcknowledged)return false;
  }
  if(t.Runtime=="Fixture")return true;
  if(t.WebPort<=0){
   if(!s.SeedAcknowledged||t.ReadyTcpPort is <1 or >65535||!AgentSecurity.AllowedPort(t,t.ReadyTcpPort))return false;
   try{using var tcp=new TcpClient();using var deadline=CancellationTokenSource.CreateLinkedTokenSource(ct);deadline.CancelAfter(TimeSpan.FromSeconds(3));await tcp.ConnectAsync(s.Target,BackendPort(s,t.ReadyTcpPort),deadline.Token);return true;}catch{return false;}
  }
  try{
   using var h=new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseProxy=false};using var client=new HttpClient(h){Timeout=TimeSpan.FromSeconds(3)};
   using var result=await client.GetAsync($"http://{s.Target}:{BackendPort(s,t.WebPort)}{t.HealthPath}",HttpCompletionOption.ResponseHeadersRead,ct);
   if((int)result.StatusCode!=200)return false;
   if(t.HealthContains!=""){using var stream=await result.Content.ReadAsStreamAsync(ct);var buffer=new byte[65536];var n=await stream.ReadAsync(buffer,ct);return System.Text.Encoding.UTF8.GetString(buffer,0,n).Contains(t.HealthContains,StringComparison.Ordinal);}
   return true;
  }catch{return false;}
 }
 public int BackendPort(AgentSession s,int requested)=>s.Ports.TryGetValue(requested,out var port)?port:requested;
 public async Task Stop(AgentSession s,AgentTemplate t,CancellationToken ct){
  if(t.Runtime==CatalogRules.Runtime)return; // Detach this access lease only; shared power is an administrative operation.
  if(t.Runtime=="Fixture"&&o.TestMode&&o.TestKeepTargetOnStop)throw new InvalidOperationException("QA_INJECTED_CLEANUP_FAILURE");
  if(t.Runtime=="Docker"){
   var config=Path.Combine(DirectoryFor(s),"compose.json");if(File.Exists(config))await Command.Run(o.Docker,["compose","-f",config,"-p",Project(s),"down","--volumes","--remove-orphans","--timeout","10"],45,ct:ct);
   if(s.Network!="")try{await Command.Run("iptables",["-D","INPUT","-i",s.Network,"-m","conntrack","--ctstate","NEW,INVALID","-j","DROP"],15,ct:ct);}catch{}
  }else if(t.Runtime=="Vmware"&&File.Exists(VmPath(s))){
   var list=await Command.Run(o.Vmrun,["-T","ws","list"],15,ct:ct);
   if(list.Split('\n').Any(l=>l.Trim().Equals(VmPath(s),StringComparison.OrdinalIgnoreCase))){
    try{await Command.Run(o.Vmrun,["-T","ws","stop",VmPath(s),"soft"],15,ct:ct);}catch{await Command.Run(o.Vmrun,["-T","ws","stop",VmPath(s),"hard"],20,ct:ct);}
    list=await Command.Run(o.Vmrun,["-T","ws","list"],15,ct:ct);if(list.Contains(VmPath(s),StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("VM_STILL_RUNNING");
   }
  }
  var dir=DirectoryFor(s);if(Directory.Exists(dir)){AgentSecurity.Within(Path.Combine(Path.GetFullPath(o.Root),"sessions"),dir,false);Directory.Delete(dir,true);}
 }
}
