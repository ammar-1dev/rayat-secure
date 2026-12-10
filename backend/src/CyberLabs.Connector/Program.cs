using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;

if(args.Length==0||args.Contains("--help")){
 Console.WriteLine("RayatSecure TCP connector. No VPN, no administrator required.\nRayatSecure-Connect session.rayat.json [--socks-port 1080] [--forward 18080:80] [--probe 22,80,443 or 1-1024]\nSOCKS5 binds to 127.0.0.1 and requires the per-launch password printed below.\nOnly the assigned target and approved TCP ports are reachable. UDP/ICMP/raw SYN are unsupported.\nLocal forwards are application tunnels, NOT truthful substitutes for a target TCP port scan; use --probe or SOCKS-aware tools.\nKeep the grant file private. Server-side revocation/expiry wins, even if this client clock is wrong.");return;
}
try{await MainAsync(args);}catch(OperationCanceledException){}catch(Exception ex){Console.Error.WriteLine("Connector stopped: "+ex.Message);Environment.ExitCode=1;}
static async Task MainAsync(string[] args){
 var path=Path.GetFullPath(args[0]);if(new FileInfo(path).Length>65536)throw new InvalidDataException("Grant file too large.");
 var grant=JsonSerializer.Deserialize(await File.ReadAllTextAsync(path),ConnectorJsonContext.Default.Grant)??throw new InvalidDataException("Invalid grant.");
 var test=args.Contains("--test-http");if(!Uri.TryCreate(grant.Gateway,UriKind.Absolute,out var uri)||uri.UserInfo!=""||uri.AbsolutePath!="/"||uri.Query!=""||grant.Version!=1||grant.SessionId==Guid.Empty||grant.Token.Length!=64||grant.Ports.Length>64||grant.Ports.Any(p=>p<0||p>65535)||grant.Target.Length>255||grant.Target.Length==0||grant.ExpiresAt<=DateTime.UtcNow)throw new InvalidDataException("Invalid or expired session grant.");
 if(uri.Scheme!="https"||!System.Text.RegularExpressions.Regex.IsMatch(grant.CertificateSha256,"\\A[a-fA-F0-9]{64}\\z")){
  if(!(test&&uri.IsLoopback&&uri.Scheme=="http"))throw new InvalidDataException("Pinned HTTPS is required.");
 }
 var socks=grant.SocksPort;var forwards=new List<(int Local,int Remote)>();string? probe=null;
 for(var i=1;i<args.Length;i++){
  string Value(){if(++i>=args.Length)throw new ArgumentException("Missing option value.");return args[i];}
  if(args[i]=="--test-http")continue;
  if(args[i]=="--socks-port")socks=int.Parse(Value());else if(args[i]=="--forward"){var bits=Value().Split(':');if(bits.Length!=2)throw new ArgumentException("Use localPort:targetPort.");forwards.Add((int.Parse(bits[0]),int.Parse(bits[1])));}else if(args[i]=="--probe")probe=Value();else throw new ArgumentException("Unknown option: "+args[i]);
 }
 bool Allowed(int p)=>p is >0 and <=65535&&(grant.Ports.Contains(0)||grant.Ports.Contains(p));
 if(socks is <1024 or >65535||forwards.Count>32||forwards.Any(p=>p.Local<1024||p.Local>65535||!Allowed(p.Remote))||forwards.Select(p=>p.Local).Append(socks).Distinct().Count()!=forwards.Count+1)throw new ArgumentException("Invalid/local duplicate port, or destination port not approved for this target.");
 using var ended=new CancellationTokenSource();Console.CancelKeyPress+=(_,e)=>{e.Cancel=true;ended.Cancel();};
 using var expiry=new Timer(_=>ended.Cancel(),null,grant.ExpiresAt-DateTime.UtcNow,Timeout.InfiniteTimeSpan);
 async Task<ClientWebSocket> Open(int port,CancellationToken ct){
  if(!Allowed(port))throw new InvalidOperationException("Destination port not approved.");
  var socket=new ClientWebSocket();socket.Options.Proxy=null;socket.Options.KeepAliveInterval=TimeSpan.FromSeconds(10);socket.Options.SetRequestHeader("Authorization","Bearer "+grant.Token);
  if(uri.Scheme=="https")socket.Options.RemoteCertificateValidationCallback=(_,cert,_,_)=>{
   if(cert==null)return false;using var publicCertificate=X509CertificateLoader.LoadCertificate(cert.Export(X509ContentType.Cert));
   return publicCertificate.NotBefore.ToUniversalTime()<=DateTime.UtcNow&&publicCertificate.NotAfter.ToUniversalTime()>DateTime.UtcNow&&CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(publicCertificate.GetCertHashString(HashAlgorithmName.SHA256).ToUpperInvariant()),Encoding.ASCII.GetBytes(grant.CertificateSha256.ToUpperInvariant()));
  };
  var endpoint=new UriBuilder(uri){Scheme=uri.Scheme=="https"?"wss":"ws",Path=$"/tcp/{grant.SessionId}/{port}"}.Uri;
  using var limit=CancellationTokenSource.CreateLinkedTokenSource(ct);limit.CancelAfter(TimeSpan.FromSeconds(8));
  try{await socket.ConnectAsync(endpoint,limit.Token);return socket;}catch{socket.Dispose();throw;}
 }
 if(probe!=null){
  var ports=new SortedSet<int>();foreach(var part in probe.Split(',',StringSplitOptions.RemoveEmptyEntries)){var bits=part.Split('-');var first=int.Parse(bits[0]);var last=bits.Length==1?first:int.Parse(bits[1]);if(bits.Length>2||first<1||last>65535||last<first)throw new ArgumentException("Invalid probe range.");for(var p=first;p<=last;p++){if(Allowed(p))ports.Add(p);if(ports.Count>4096)throw new ArgumentException("Probe at most 4096 approved TCP ports per command.");}}
  if(ports.Count==0)throw new ArgumentException("None of the requested TCP ports are approved for this target.");
  Console.WriteLine("Assigned target: "+grant.Target+". TCP connect probe only; timeout/blocked is NOT proof of a closed port.");
  await Parallel.ForEachAsync(ports,new ParallelOptions{MaxDegreeOfParallelism=4,CancellationToken=ended.Token},async(port,ct)=>{try{using var ws=await Open(port,ct);Console.WriteLine($"{port}/tcp connect-open");ws.Abort();}catch{Console.WriteLine($"{port}/tcp unavailable (closed, filtered, expired or worker unreachable)");}});return;
 }
 var password=Convert.ToHexString(RandomNumberGenerator.GetBytes(12)).ToLowerInvariant();
 var examplePort=grant.Ports.Contains(0)||grant.Ports.Contains(80)?80:grant.Ports.First(p=>p>0);
 Console.WriteLine($"Assigned target: {grant.Target}. Expiry UTC: {grant.ExpiresAt:O}\nSOCKS5: 127.0.0.1:{socks}, username rayat, password {password}\nExample: curl --proxy socks5h://rayat:{password}@127.0.0.1:{socks} http://{grant.Target}:{examplePort}/ (only if this service speaks HTTP)\nKeep this console and grant file private. Ctrl+C closes this connector only; the server clock continues.");
 var tasks=new ConcurrentDictionary<long,Task>();long key=0;using var count=new SemaphoreSlim(32);var listeners=new List<TcpListener>();
 async Task Bridge(NetworkStream stream,ClientWebSocket socket,CancellationToken ct){
  using var stop=CancellationTokenSource.CreateLinkedTokenSource(ct);
  var up=Task.Run(async()=>{var buffer=new byte[32768];int n;while((n=await stream.ReadAsync(buffer,stop.Token))>0)await socket.SendAsync(buffer.AsMemory(0,n),WebSocketMessageType.Binary,true,stop.Token);},stop.Token);
  var down=Task.Run(async()=>{var buffer=new byte[32768];while(!stop.IsCancellationRequested){var r=await socket.ReceiveAsync(buffer,stop.Token);if(r.MessageType==WebSocketMessageType.Close)break;if(r.MessageType!=WebSocketMessageType.Binary)throw new IOException("Nonbinary TCP transport.");await stream.WriteAsync(buffer.AsMemory(0,r.Count),stop.Token);}},stop.Token);
  await Task.WhenAny(up,down);await stop.CancelAsync();socket.Abort();try{await Task.WhenAll(up,down);}catch{}
 }
 async Task<int> Socks(NetworkStream stream,CancellationToken ct){
  async Task<byte[]> Read(int n){var bytes=new byte[n];await stream.ReadExactlyAsync(bytes,ct);return bytes;}
  var hello=await Read(2);if(hello[0]!=5||hello[1]==0)throw new IOException("SOCKS5 required.");var methods=await Read(hello[1]);if(!methods.Contains((byte)2)){await stream.WriteAsync(new byte[]{5,255},ct);throw new IOException("SOCKS5 username/password required.");}await stream.WriteAsync(new byte[]{5,2},ct);
  var auth=await Read(2);if(auth[0]!=1)throw new IOException("Invalid auth.");var user=Encoding.UTF8.GetString(await Read(auth[1]));var passLen=(await Read(1))[0];var pass=Encoding.UTF8.GetString(await Read(passLen));var accepted=user=="rayat"&&CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(pass),Encoding.UTF8.GetBytes(password));await stream.WriteAsync(new byte[]{1,accepted?(byte)0:(byte)1},ct);if(!accepted)throw new IOException("Local proxy authentication failed.");
  var request=await Read(4);if(request[0]!=5||request[1]!=1||request[2]!=0)throw new IOException("TCP CONNECT only.");
  var target=request[3] switch{1=>new IPAddress(await Read(4)).ToString(),3=>Encoding.UTF8.GetString(await Read((await Read(1))[0])),4=>new IPAddress(await Read(16)).ToString(),_=>throw new IOException("Invalid target address.")};
  var portBytes=await Read(2);var port=portBytes[0]*256+portBytes[1];if(!target.Equals(grant.Target,StringComparison.OrdinalIgnoreCase)||!Allowed(port)){await stream.WriteAsync(new byte[]{5,2,0,1,0,0,0,0,0,0},ct);throw new IOException("Only the assigned target and approved TCP ports are permitted. Use proxy-side DNS.");}return port;
 }
 async Task Handle(TcpClient client,int? remote){
  using(client){if(!await count.WaitAsync(0,ended.Token))return;try{
   using var stream=client.GetStream();int port;
   if(remote==null){using var handshake=CancellationTokenSource.CreateLinkedTokenSource(ended.Token);handshake.CancelAfter(TimeSpan.FromSeconds(10));port=await Socks(stream,handshake.Token);}else port=remote.Value;
   ClientWebSocket socket;try{socket=await Open(port,ended.Token);}catch{if(remote==null)try{await stream.WriteAsync(new byte[]{5,5,0,1,0,0,0,0,0,0},ended.Token);}catch{}return;}
   using(socket){if(remote==null)await stream.WriteAsync(new byte[]{5,0,0,1,127,0,0,1,0,0},ended.Token);await Bridge(stream,socket,ended.Token);}
  }catch{}finally{count.Release();}}
 }
 async Task Listen(int port,int? remote){var listener=new TcpListener(IPAddress.Loopback,port);listener.Start(32);lock(listeners)listeners.Add(listener);try{while(!ended.IsCancellationRequested){var client=await listener.AcceptTcpClientAsync(ended.Token);var id=Interlocked.Increment(ref key);var task=Handle(client,remote);tasks[id]=task;_=task.ContinueWith(_=>tasks.TryRemove(id,out var ignored),TaskScheduler.Default);}}finally{listener.Stop();}}
 var running=new List<Task>{Listen(socks,null)};foreach(var forward in forwards){Console.WriteLine($"Explicit application forward: 127.0.0.1:{forward.Local} -> {grant.Target}:{forward.Remote}. Any local user can connect; not a target-port status scan.");running.Add(Listen(forward.Local,forward.Remote));}
 try{await Task.WhenAny(running);await ended.CancelAsync();}finally{foreach(var listener in listeners)listener.Stop();try{await Task.WhenAll(running.Concat(tasks.Values));}catch{}}
 Console.WriteLine("Connector closed. To obtain a new grant, return to the platform; this does not renew the lab deadline.");
}
public sealed record Grant(int Version,Guid SessionId,string Gateway,string CertificateSha256,string Token,string Target,int[] Ports,DateTime ExpiresAt,int SocksPort=1080);

[System.Text.Json.Serialization.JsonSerializable(typeof(Grant))]
[System.Text.Json.Serialization.JsonSourceGenerationOptions(PropertyNamingPolicy=System.Text.Json.Serialization.JsonKnownNamingPolicy.CamelCase,PropertyNameCaseInsensitive=true)]
internal partial class ConnectorJsonContext:System.Text.Json.Serialization.JsonSerializerContext {}
