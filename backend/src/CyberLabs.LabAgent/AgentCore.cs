using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using CyberLabs.Domain;
namespace CyberLabs.LabAgent;

public class AgentOptions {
 public string Key {get;set;}=""; public string PublicHost {get;set;}="labs.rayat.test";
 public int Port {get;set;}=9443; public int WebPortStart {get;set;}=9450;
 public bool SharedEnabled {get;set;}
 public int MaxSharedSessions {get;set;}=30; public int MaxSharedMachines {get;set;}=1;
 public List<SharedMachineDefinition> SharedMachines {get;set;}=[];
 public int MaxSessions {get;set;}=1; public int MemoryBudgetMiB {get;set;}=1024;
 public string Root {get;set;}="lab-agent-data"; public string TemplateRoot {get;set;}="templates";
 public string Certificate {get;set;}="agent.pfx"; public string CertificatePassword {get;set;}="";
 public string Vmrun {get;set;}="vmrun"; public string Docker {get;set;}="docker";
 public bool TestMode {get;set;} public bool TestKeepTargetOnStop {get;set;}
 public List<AgentTemplate> Templates {get;set;}=[];
 public List<NetworkSlot> Networks {get;set;}=[];
}
public class AgentTemplate {
 public string Id {get;set;}=""; public string Name {get;set;}="";
 public string Runtime {get;set;}="Docker";
 public string MachineId {get;set;}=""; public string ServiceId {get;set;}="";
 public string Path {get;set;}="";
 public string WebService {get;set;}="web"; public int WebPort {get;set;}=80; public int ReadyTcpPort {get;set;}
 public int[] TcpPorts {get;set;}=[]; public int MemoryMiB {get;set;}=512;
 public double Cpu {get;set;}=1; public string HealthPath {get;set;}="/";
 public string HealthContains {get;set;}=""; public int StartupSeconds {get;set;}=300;
 public string[] FlagKeys {get;set;}=[];
 public bool IsolationApproved {get;set;}
 public bool BootstrapRequired {get;set;}=true;
 public string ArtifactSha256 {get;set;}="";
 public string Fingerprint=>Runtime==CatalogRules.Runtime?AgentSecurity.Hash(Json.Write(new{Id,Name,Runtime,MachineId,ServiceId,WebPort,ReadyTcpPort,TcpPorts,HealthPath,HealthContains,StartupSeconds,FlagKeys,IsolationApproved,BootstrapRequired,ArtifactSha256})):Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new{Id,Name,Runtime,Path,WebService,WebPort,ReadyTcpPort,TcpPorts,MemoryMiB,Cpu,HealthPath,HealthContains,StartupSeconds,FlagKeys,IsolationApproved,BootstrapRequired,ArtifactSha256}))));
 public AgentTemplateInfo Info()=>new(Id,Name,Runtime,Fingerprint,MemoryMiB,FlagKeys,TcpPorts,WebPort>0);
}
public class NetworkSlot {
 public string Name {get;set;}="VMnet2"; public string Interface {get;set;}="VMware Network Adapter VMnet2";
 public string Subnet {get;set;}="172.29.2.0/24"; public string HostAddress {get;set;}="172.29.2.1";
 public bool IsolationApproved {get;set;}
}
public class AgentSession {
 public Guid PreviewOwner {get;set;}
 public Guid Id {get;set;} public string Template {get;set;}=""; public AgentTemplate? Snapshot {get;set;} public string Fingerprint {get;set;}="";
 public string State {get;set;}="Starting"; public string Detail {get;set;}="";
 public DateTime CreatedAt {get;set;}=DateTime.UtcNow;
 public DateTime? ReadyAt {get;set;} public DateTime? ExpiresAt {get;set;} public DateTime? HardDeadline {get;set;}
 public int Minutes {get;set;} public int Revision {get;set;}
 public Dictionary<string,string> Flags {get;set;}=[];
 public string Target {get;set;}=""; public Dictionary<int,int> Ports {get;set;}=[];
 public int WebListenPort {get;set;} public string Network {get;set;}="";
 public string SeedTokenHash {get;set;}=""; public bool SeedAcknowledged {get;set;}
 public string SeedUrl {get;set;}="";
 public Dictionary<string,GrantLease> Grants {get;set;}=[];
 public HashSet<Guid> Families {get;set;}=[];public DateTime AuthorizationUntil {get;set;}
 public Guid TicketFamily {get;set;}
 public string TicketHash {get;set;}=""; public DateTime TicketUntil {get;set;}
 public DateTime LastClock {get;set;}=DateTime.UtcNow;
 public string ErrorCode {get;set;}="";
}
public static class AgentSecurity {
 public static string Token()=>Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
 public static string Hash(string s)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s)));
 public static bool TokenEquals(string expected,string token)=>ManagedRules.EqualHash(expected,Hash(token));
 public static bool AllowedPort(AgentTemplate t,int port)=>port is >0 and <=65535&&(t.TcpPorts.Contains(port)||t.TcpPorts.Contains(0));
 public static bool InSubnet(string address,string subnet){
  var bits=subnet.Split('/');if(bits.Length!=2||!int.TryParse(bits[1],out var prefix)||prefix is <8 or >30||!IPAddress.TryParse(address,out var ip)||!IPAddress.TryParse(bits[0],out var network))return false;
  var a=ip.GetAddressBytes();var n=network.GetAddressBytes();if(a.Length!=4||n.Length!=4)return false;
  var mask=uint.MaxValue<<(32-prefix);var x=System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(a);var y=System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(n);return (x&mask)==(y&mask)&&(x&~mask)!=0&&(x&~mask)!=~mask;
 }
 public static string Within(string root,string file,bool mustExist=true){
  root=System.IO.Path.GetFullPath(root);if(Directory.Exists(root)&&new DirectoryInfo(root).LinkTarget!=null)throw new InvalidOperationException("APPROVED_ROOT_CANNOT_BE_LINKED");var full=System.IO.Path.GetFullPath(file,root);var relative=System.IO.Path.GetRelativePath(root,full);
  if(relative==".."||relative.StartsWith(".."+System.IO.Path.DirectorySeparatorChar)||System.IO.Path.IsPathRooted(relative))throw new InvalidOperationException("PATH_OUTSIDE_APPROVED_ROOT");
  for(var p=full;p!=root;p=System.IO.Path.GetDirectoryName(p)!){if((File.Exists(p)||Directory.Exists(p))&&new FileInfo(p).LinkTarget!=null)throw new InvalidOperationException("SYMLINK_NOT_ALLOWED");}
  if(mustExist&&!File.Exists(full))throw new FileNotFoundException("APPROVED_TEMPLATE_NOT_FOUND");return full;
 }
 public static void PrivateDirectory(string path){Directory.CreateDirectory(path);if(!OperatingSystem.IsWindows())File.SetUnixFileMode(path,UnixFileMode.UserRead|UnixFileMode.UserWrite|UnixFileMode.UserExecute);}
 public static void PrivateFile(string path){if(!OperatingSystem.IsWindows())File.SetUnixFileMode(path,UnixFileMode.UserRead|UnixFileMode.UserWrite);}
}
public sealed class AgentStore {
 readonly string directory;readonly byte[] key;readonly SemaphoreSlim serial=new(1);
 public AgentStore(AgentOptions o){directory=System.IO.Path.Combine(System.IO.Path.GetFullPath(o.Root),"state");AgentSecurity.PrivateDirectory(directory);key=SHA256.HashData(Encoding.UTF8.GetBytes(o.Key+":state-r15"));}
 public async Task Save(AgentSession value){
  await serial.WaitAsync();try{var nonce=RandomNumberGenerator.GetBytes(12);var plain=JsonSerializer.SerializeToUtf8Bytes(value,Json.Options);var cipher=new byte[plain.Length];var tag=new byte[16];using(var aes=new AesGcm(key,16))aes.Encrypt(nonce,plain,cipher,tag);var data=nonce.Concat(tag).Concat(cipher).ToArray();var path=System.IO.Path.Combine(directory,value.Id.ToString("N")+".bin");var tmp=path+".tmp";await using(var stream=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None,4096,FileOptions.WriteThrough)){AgentSecurity.PrivateFile(tmp);await stream.WriteAsync(data);stream.Flush(true);}File.Move(tmp,path,true);}finally{serial.Release();}
 }
 public List<AgentSession> Load(){var list=new List<AgentSession>();foreach(var path in Directory.GetFiles(directory,"*.bin")){var data=File.ReadAllBytes(path);if(data.Length<29)throw new InvalidDataException("STATE_CORRUPT_FAIL_CLOSED");var plain=new byte[data.Length-28];using(var aes=new AesGcm(key,16))aes.Decrypt(data.AsSpan(0,12),data.AsSpan(28),data.AsSpan(12,16),plain);list.Add(JsonSerializer.Deserialize<AgentSession>(plain,Json.Options)??throw new InvalidDataException());}return list;}
}
public static class Command {
 public static async Task<string> Run(string file,IEnumerable<string> args,int timeout=60,string? directory=null,Dictionary<string,string>? env=null,CancellationToken ct=default){
  var info=new ProcessStartInfo(file){RedirectStandardOutput=true,RedirectStandardError=true,UseShellExecute=false,CreateNoWindow=true};
  if(directory!=null)info.WorkingDirectory=directory;foreach(var a in args)info.ArgumentList.Add(a);if(env!=null)foreach(var item in env)info.Environment[item.Key]=item.Value;
  using var process=Process.Start(info)??throw new InvalidOperationException("PROCESS_START_FAILED");
  // Bound captured output to avoid a target-controlled diagnostics stream exhausting the worker.
  static async Task<string> Read(StreamReader reader){var chars=new char[4096];var output=new StringBuilder();int n;while((n=await reader.ReadAsync(chars))>0){if(output.Length<2_000_000)output.Append(chars,0,Math.Min(n,2_000_000-output.Length));}return output.ToString();}
  var stdout=Read(process.StandardOutput);var stderr=Read(process.StandardError);
  using var limit=CancellationTokenSource.CreateLinkedTokenSource(ct);limit.CancelAfter(TimeSpan.FromSeconds(timeout));
  try{await process.WaitForExitAsync(limit.Token);}catch{try{process.Kill(true);}catch{}throw;}
  var result=await stdout;await stderr;if(process.ExitCode!=0)throw new InvalidOperationException("COMMAND_FAILED");return result;
 }
}

public record GrantLease(Guid Family,DateTime ExpiresAt);
