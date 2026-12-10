using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using CyberLabs.Domain;
namespace CyberLabs.LabAgent;

public sealed partial class AgentEngine:BackgroundService {
 public readonly AgentOptions Options;public readonly Providers Provider;public readonly X509Certificate2? Certificate;
 readonly ILogger<AgentEngine> log;readonly AgentStore store;readonly SemaphoreSlim gate=new(1);
 readonly ConcurrentDictionary<Guid,AgentSession> sessions=[];
 readonly Guid[] recoveredSessions;
 readonly ConcurrentDictionary<Guid,Task> starts=[],stops=[];
 readonly ConcurrentDictionary<Guid,CancellationTokenSource> startupTokens=[];
 readonly ConcurrentDictionary<Guid,WebApplication> webHosts=[],fixtures=[];
 readonly ConcurrentDictionary<Guid,(Guid Session,string Token,CancellationTokenSource Source)> streams=[];
 // Recovery retains assignments/deadlines, but a later heartbeat must never revive pre-restart bearer tokens or tickets.
 public AgentEngine(AgentOptions options,AgentStore state,Providers providers,ILogger<AgentEngine> logger){log=logger;Options=options;store=state;Provider=providers;Provider.Shared.ExternalOccupiedMemory=()=>sessions.Values.Where(s=>!ManagedRules.Terminal(s.State)&&Template(s).Runtime!=CatalogRules.Runtime).Sum(s=>Template(s).MemoryMiB);if(!options.TestMode)Certificate=X509CertificateLoader.LoadPkcs12FromFile(options.Certificate,options.CertificatePassword);foreach(var x in store.Load()){x.AuthorizationUntil=DateTime.MinValue;x.Grants.Clear();x.Families.Clear();x.TicketHash="";x.TicketUntil=DateTime.MinValue;x.TicketFamily=Guid.Empty;sessions[x.Id]=x;}recoveredSessions=sessions.Keys.ToArray();}
 public AgentTemplate Template(AgentSession s)=>s.Snapshot??Options.Templates.Single(t=>t.Id==s.Template&&t.Fingerprint==s.Fingerprint);
 string[] ReservedSharedMachines()=>Provider.Shared.OccupiedMachines.Concat(sessions.Values.Where(s=>!ManagedRules.Terminal(s.State)&&Template(s).Runtime==CatalogRules.Runtime).Select(s=>Template(s).MachineId)).Concat(sharedJobs.Where(p=>p.Value.State=="Busy").Select(p=>p.Key.Split(':')[0])).Distinct().ToArray();
 int ReservedSharedMemory()=>Options.SharedMachines.Where(m=>ReservedSharedMachines().Contains(m.Id)).Sum(m=>m.MemoryMiB);
 int ReservedIndependentMemory()=>sessions.Values.Where(s=>!ManagedRules.Terminal(s.State)&&Template(s).Runtime!=CatalogRules.Runtime).Sum(s=>Template(s).MemoryMiB);
 void RequireSharedCapacity(string machine){var reserved=ReservedSharedMachines();if(!reserved.Contains(machine)&&(reserved.Length>=Options.MaxSharedMachines||ReservedSharedMemory()+ReservedIndependentMemory()+Options.SharedMachines.Single(m=>m.Id==machine).MemoryMiB>Options.MemoryBudgetMiB))throw new InvalidOperationException("SHARED_PHYSICAL_CAPACITY_FULL");}
 public AgentStatus[] Inventory()=>sessions.Keys.Select(Status).ToArray();
 public AgentSession Find(Guid id)=>sessions.TryGetValue(id,out var s)?s:throw new KeyNotFoundException("SESSION_NOT_FOUND");
 public AgentStatus Status(Guid id){var s=Find(id);var t=Template(s);return new(s.Id,s.State=="Ready"&&t.Runtime==CatalogRules.Runtime&&Provider.Shared.Blocked(t)?"Maintenance":s.State,s.Detail,s.ReadyAt,s.ExpiresAt,t.Runtime is "Vmware" or CatalogRules.Runtime?s.Target:"target.rayat",t.TcpPorts,t.WebPort>0,s.Revision);}
 bool TimeValid(AgentSession s)=>s.State=="Ready"&&s.ExpiresAt>DateTime.UtcNow&&s.HardDeadline.GetValueOrDefault(DateTime.MaxValue)>DateTime.UtcNow&&!(Template(s).Runtime==CatalogRules.Runtime&&Provider.Shared.Blocked(Template(s)));
 public bool Authorized(Guid id,string token){
  if(!sessions.TryGetValue(id,out var s)||!TimeValid(s)||s.AuthorizationUntil<=DateTime.UtcNow)return false;
  lock(s.Grants)return s.Grants.TryGetValue(AgentSecurity.Hash(token),out var grant)&&grant.ExpiresAt>DateTime.UtcNow&&s.Families.Contains(grant.Family);
 }
 public async Task<AgentStatus> Start(AgentStartRequest request){
  await gate.WaitAsync();try{
   if(sessions.TryGetValue(request.Id,out var prior)){if(prior.Template!=request.Template||prior.Fingerprint!=request.Fingerprint||request.Revision<prior.Revision)throw new InvalidOperationException("STALE_COMMAND");return Status(request.Id);}
   var t=Options.Templates.Single(x=>x.Id==request.Template&&x.Fingerprint==request.Fingerprint);
   if(!t.IsolationApproved||request.Id==Guid.Empty||request.Minutes is <1 or >1440||request.HardDeadline<=DateTime.UtcNow||(t.Runtime==CatalogRules.Runtime?(!Options.SharedEnabled||t.BootstrapRequired||request.Flags.Count!=0||Provider.Shared.UnavailableForNew(t)):request.Flags.Count is <1 or >20)||!request.Flags.All(k=>t.FlagKeys.Contains(k.Key)&&k.Value.Length is >=3 and <=500))throw new InvalidOperationException("INVALID_PROVISION_REQUEST");
   var live=sessions.Values.Where(s=>!ManagedRules.Terminal(s.State)).ToList();
   var shared=t.Runtime==CatalogRules.Runtime;
   if(shared?live.Count(s=>Template(s).Runtime==CatalogRules.Runtime)>=Options.MaxSharedSessions:live.Count(s=>Template(s).Runtime!=CatalogRules.Runtime)>=Options.MaxSessions||ReservedIndependentMemory()+ReservedSharedMemory()+t.MemoryMiB>Options.MemoryBudgetMiB)throw new InvalidOperationException("CAPACITY_FULL");
   if(shared)RequireSharedCapacity(t.MachineId);
   var s=new AgentSession{Id=request.Id,Template=t.Id,Snapshot=t,Fingerprint=t.Fingerprint,Flags=request.Flags,Minutes=request.Minutes,HardDeadline=request.HardDeadline,Revision=request.Revision};
   s.WebListenPort=Enumerable.Range(Options.WebPortStart,Options.MaxSessions+Options.MaxSharedSessions+5).First(p=>!live.Any(q=>q.WebListenPort==p));
   if(t.Runtime=="Vmware"){
    var n=Options.Networks.FirstOrDefault(n=>n.IsolationApproved&&!Provider.Shared.OccupiesNetwork(n.Name)&&!live.Any(q=>q.Network==n.Name))??throw new InvalidOperationException("NO_ISOLATED_NETWORK_SLOT");s.Network=n.Name;
    var token=AgentSecurity.Token();s.SeedTokenHash=AgentSecurity.Hash(token);s.SeedUrl=$"https://{n.HostAddress}:{Options.Port}/bootstrap/{s.Id}?token={token}";
   }
   sessions[s.Id]=s;await store.Save(s);Begin(s,t);return Status(s.Id);
  }finally{gate.Release();}
 }
 void Begin(AgentSession s,AgentTemplate t){var source=new CancellationTokenSource(TimeSpan.FromSeconds(Math.Clamp(t.StartupSeconds,10,1800)));startupTokens[s.Id]=source;starts[s.Id]=Task.Run(async()=>{
  try{
   if(t.Runtime=="Fixture")await StartFixture(s,t,source.Token);else await Provider.Start(s,t,source.Token);
   while(!source.IsCancellationRequested&&!await Provider.Probe(s,t,source.Token))await Task.Delay(800,source.Token);
   source.Token.ThrowIfCancellationRequested();
   await gate.WaitAsync();try{if(s.State!="Starting")return;await EnsureWebHost(s,t);s.State="Prepared";s.Detail="جاهزة للالتزام بالموعد؛ الوصول لا يزال مغلقًا.";await store.Save(s);}finally{gate.Release();}
  }catch(Exception ex){log.LogWarning("Managed provision failed ({Type}); access remains closed.",ex.GetType().Name);await gate.WaitAsync();try{if(s.State=="Starting"){s.State="Stopping";s.ErrorCode="PROVISION_FAILED";s.Detail="فشل تجهيز القالب؛ لم تُمنح جلسة جاهزة. جارٍ تأكيد التنظيف.";await store.Save(s);}}finally{gate.Release();} _=Task.Run(async()=>{await Task.Yield();await Stop(s.Id,s.Revision,"Failed");});}
 });}
 public async Task<AgentStatus> Activate(Guid id,AgentLeaseRequest lease){
  await gate.WaitAsync();try{var s=Find(id);if(lease.Revision<s.Revision||s.State is not("Prepared" or "Ready"))throw new InvalidOperationException("STALE_OR_ENDED");
   if(lease.ReadyAt>DateTime.UtcNow.AddSeconds(10)||lease.ExpiresAt<=DateTime.UtcNow||lease.ExpiresAt>ManagedRules.Deadline(lease.ReadyAt,s.Minutes,s.HardDeadline).AddSeconds(1)||s.ExpiresAt.HasValue&&(s.ReadyAt!=lease.ReadyAt||s.ExpiresAt!=lease.ExpiresAt))throw new InvalidOperationException("DEADLINE_RENEWAL_REJECTED");
   s.ReadyAt=lease.ReadyAt;s.ExpiresAt=lease.ExpiresAt;s.Revision=lease.Revision;s.State="Ready";s.Detail="جاهزة؛ الموعد لا يتجدد بالتحديث أو إعادة الضبط.";await store.Save(s);return Status(id);
  }finally{gate.Release();}
 }
 public async Task Authorize(Guid id,AgentAuthorization request){await gate.WaitAsync();try{var s=Find(id);s.Families=request.Families.Where(x=>x!=Guid.Empty).Take(10).ToHashSet();s.AuthorizationUntil=DateTime.UtcNow.AddSeconds(30);await store.Save(s);}finally{gate.Release();}}
 public async Task<AgentGrant> Grant(Guid id,AgentGrantRequest request){
  await gate.WaitAsync();try{var s=Find(id);if(!TimeValid(s)||request.Family==Guid.Empty)throw new InvalidOperationException("SESSION_ENDED");
   var token=AgentSecurity.Token();var ticket=AgentSecurity.Token();lock(s.Grants){foreach(var h in s.Grants.Where(x=>x.Value.ExpiresAt<=DateTime.UtcNow).Select(x=>x.Key).ToArray())s.Grants.Remove(h);if(s.Grants.Count>=128)throw new InvalidOperationException("GRANT_LIMIT");s.Grants[AgentSecurity.Hash(token)]=new(request.Family,s.ExpiresAt!.Value);}
   s.Families=new HashSet<Guid>(s.Families){request.Family};s.AuthorizationUntil=DateTime.UtcNow.AddSeconds(30);s.TicketHash=AgentSecurity.Hash(ticket);s.TicketUntil=DateTime.UtcNow.AddSeconds(60);s.TicketFamily=request.Family;await store.Save(s);
   var scheme=Options.TestMode?"http":"https";var gateway=$"{scheme}://{Options.PublicHost}:{Options.Port}";var web=$"{scheme}://{Options.PublicHost}:{s.WebListenPort}/__rayat/enter?ticket={ticket}";
   return new(Template(s).WebPort>0?web:"",gateway,Certificate?.GetCertHashString(System.Security.Cryptography.HashAlgorithmName.SHA256)??"",token,Status(id).Target,Template(s).TcpPorts,s.ExpiresAt.Value);
  }finally{gate.Release();}
 }
 public async Task<string?> ConsumeTicket(Guid id,string ticket){
  await gate.WaitAsync();try{var s=Find(id);if(!TimeValid(s)||s.TicketUntil<=DateTime.UtcNow||!AgentSecurity.TokenEquals(s.TicketHash,ticket)||!s.Families.Contains(s.TicketFamily))return null;
   s.TicketHash="";var token=AgentSecurity.Token();lock(s.Grants)s.Grants[AgentSecurity.Hash(token)]=new(s.TicketFamily,s.ExpiresAt!.Value);await store.Save(s);return token;
  }finally{gate.Release();}
 }
 public async Task<Dictionary<string,string>?> Seed(Guid id,string token,bool ack){
  await gate.WaitAsync();try{var s=Find(id);if(s.State!="Starting"||s.SeedAcknowledged||!AgentSecurity.TokenEquals(s.SeedTokenHash,token)||DateTime.UtcNow-s.CreatedAt>TimeSpan.FromMinutes(30))return null;
   if(ack){s.SeedAcknowledged=true;s.SeedTokenHash="";s.SeedUrl="";await store.Save(s);return [];}
   return new Dictionary<string,string>(s.Flags);
  }finally{gate.Release();}
 }
 public (CancellationToken Token,IDisposable Registration) Track(Guid session,string token,CancellationToken peer){
  var s=Find(session);
  // Serialize registration with grant revocation and the per-lease connection limit.
  // Otherwise a stream can miss the revocation snapshot after its authorization check.
  lock(s.Grants){
   if(!Authorized(session,token)||streams.Values.Count(x=>x.Session==session)>=64)throw new InvalidOperationException("ACCESS_OR_CONNECTION_LIMIT");
   var source=CancellationTokenSource.CreateLinkedTokenSource(peer);var remaining=s.ExpiresAt!.Value-DateTime.UtcNow;source.CancelAfter(remaining>TimeSpan.Zero?remaining:TimeSpan.Zero);var key=Guid.NewGuid();streams[key]=(session,token,source);
   return(source.Token,new Cleanup(()=>{if(streams.TryRemove(key,out _))source.Dispose();}));
  }
 }
 static void CancelStream(CancellationTokenSource source){try{source.Cancel();}catch(ObjectDisposedException){/* Request completed after the concurrent snapshot. */}}
 void Revoke(AgentSession s){lock(s.Grants)s.Grants.Clear();s.TicketHash="";s.AuthorizationUntil=DateTime.MinValue;foreach(var c in streams.Values.Where(x=>x.Session==s.Id))CancelStream(c.Source);}
 public async Task Reset(Guid id,int revision){
  var s=Find(id);if(Template(s).Runtime==CatalogRules.Runtime)throw new InvalidOperationException("SHARED_STUDENT_RESET_FORBIDDEN");await gate.WaitAsync();try{if(revision==s.Revision)return;if(!TimeValid(s)||revision<s.Revision)throw new InvalidOperationException("RESET_REJECTED");s.Revision=revision;s.State="Resetting";Revoke(s);await store.Save(s);}finally{gate.Release();}
  try{await CloseHosts(s);await Provider.Stop(s,Template(s),CancellationToken.None);}catch{s.State="Stopping";await store.Save(s);throw;}
  await gate.WaitAsync();try{
   if(s.ExpiresAt<=DateTime.UtcNow){s.State="Expired";await store.Save(s);return;}
   s.State="Starting";s.Target="";s.Ports=[];s.SeedAcknowledged=false;s.CreatedAt=DateTime.UtcNow;
   if(Template(s).Runtime=="Vmware"){var n=Options.Networks.Single(n=>n.Name==s.Network);var token=AgentSecurity.Token();s.SeedTokenHash=AgentSecurity.Hash(token);s.SeedUrl=$"https://{n.HostAddress}:{Options.Port}/bootstrap/{s.Id}?token={token}";}
   await store.Save(s);Begin(s,Template(s));
  }finally{gate.Release();}
 }
 public async Task Stop(Guid id,int revision,string terminal="Stopped"){
  if(!sessions.TryGetValue(id,out var s))return;
  Task operation;
  await gate.WaitAsync();try{
   if(revision<s.Revision)throw new InvalidOperationException("STALE_COMMAND");if(ManagedRules.Terminal(s.State))return;
   s.Revision=revision;s.State="Stopping";Revoke(s);if(startupTokens.TryGetValue(id,out var source))source.Cancel();await store.Save(s);
   operation=stops.GetOrAdd(id,_=>Task.Run(async()=>{
    if(starts.TryGetValue(id,out var starting))try{await starting;}catch{}
    await CloseHosts(s);
    try{await Provider.Stop(s,Template(s),CancellationToken.None);await gate.WaitAsync();try{s.State=s.ExpiresAt<=DateTime.UtcNow?"Expired":s.ErrorCode!=""?"Failed":terminal;s.Detail=s.State=="Failed"?"فشل التجهيز وتم تأكيد التنظيف.":"سُحب الوصول وتأكد الإيقاف والتنظيف.";s.Flags=[];s.SeedTokenHash="";s.SeedUrl="";await store.Save(s);}finally{gate.Release();}}
    catch{await gate.WaitAsync();try{s.Detail="الوصول محجوب؛ تعذر تأكيد إيقاف الموارد. يلزم فحص العامل وستعاد المحاولة.";await store.Save(s);}finally{gate.Release();}throw;}
   }));
  }finally{gate.Release();}
  try{await operation;}finally{if(operation.IsCompleted)stops.TryRemove(id,out _);}
 }
 async Task CloseHosts(AgentSession s){if(webHosts.TryRemove(s.Id,out var app)){await app.StopAsync(TimeSpan.FromSeconds(3));await app.DisposeAsync();}if(!Options.TestKeepTargetOnStop&&fixtures.TryRemove(s.Id,out var f)){await f.StopAsync(TimeSpan.FromSeconds(3));await f.DisposeAsync();}}
 async Task EnsureWebHost(AgentSession s,AgentTemplate t){
  if(t.WebPort<=0||webHosts.ContainsKey(s.Id))return;
  var b=WebApplication.CreateSlimBuilder();b.Logging.ClearProviders();b.WebHost.ConfigureKestrel(k=>{k.AddServerHeader=false;k.Limits.MaxConcurrentConnections=64;k.Limits.MaxConcurrentUpgradedConnections=64;k.Limits.RequestHeadersTimeout=TimeSpan.FromSeconds(10);k.Limits.MaxRequestBodySize=8*1024*1024;k.Listen(Options.TestMode?IPAddress.Parse(Options.PublicHost):IPAddress.Any,s.WebListenPort,l=>{if(Certificate!=null)l.UseHttps(Certificate);});});
  var app=b.Build();app.UseWebSockets();app.Run(c=>Gateway.Web(c,this,s.Id));await app.StartAsync();webHosts[s.Id]=app;
 }
 async Task StartFixture(AgentSession s,AgentTemplate t,CancellationToken ct){
  if(!Options.TestMode)throw new InvalidOperationException("TEST_ONLY");s.Target="127.0.0.1";var port=Providers.FreePort();s.Ports=t.TcpPorts.Where(p=>p>0).ToDictionary(p=>p,_=>port);
  var b=WebApplication.CreateSlimBuilder();b.Logging.ClearProviders();b.WebHost.UseUrls("http://127.0.0.1:"+port);var app=b.Build();app.MapGet("/",()=>Results.Content("<!doctype html><h1>Isolated QA fixture, not a deployed pentest target</h1>","text/html"));app.MapGet("/fixture-flags",()=>s.Flags);app.MapGet("/echo",()=>"fixture-ok");app.MapGet("/stream",async(HttpContext c)=>{c.Response.ContentType="text/plain";try{while(!c.RequestAborted.IsCancellationRequested){await c.Response.WriteAsync("fixture-stream\n",c.RequestAborted);await c.Response.Body.FlushAsync(c.RequestAborted);await Task.Delay(200,c.RequestAborted);}}catch(OperationCanceledException){}});await app.StartAsync(ct);fixtures[s.Id]=app;s.SeedAcknowledged=true;
 }
 protected override async Task ExecuteAsync(CancellationToken ct){
  foreach(var s in recoveredSessions.Select(Find).Where(s=>!ManagedRules.Terminal(s.State))){
   try{if(Options.TestMode&&Template(s).Runtime=="Fixture"&&s.State=="Ready"&&s.ExpiresAt>DateTime.UtcNow)await StartFixture(s,Template(s),ct);if(s.State=="Ready"&&s.LastClock<=DateTime.UtcNow.AddSeconds(5)&&s.ExpiresAt>DateTime.UtcNow&&await Provider.Probe(s,Template(s),ct))await EnsureWebHost(s,Template(s));else await Stop(s.Id,s.Revision,"Failed");}catch{ s.State="Stopping";s.Detail="استعادة آمنة: الوصول مغلق حتى تأكيد التنظيف.";await store.Save(s);}
  }
  var persistClock=DateTime.UtcNow;var checkAt=DateTime.MinValue;Task? sharedHealth=null;using var timer=new PeriodicTimer(TimeSpan.FromSeconds(1));
  while(!ct.IsCancellationRequested){
   var now=DateTime.UtcNow;
   if(now>=checkAt&&(sharedHealth==null||sharedHealth.IsCompleted)){var targets=sessions.Values.Where(s=>s.State=="Ready"&&Template(s).Runtime==CatalogRules.Runtime).Select(Template).DistinctBy(t=>t.Id).ToArray();checkAt=now.AddSeconds(5);sharedHealth=Task.Run(async()=>{try{await Provider.Shared.CheckRunning(targets,ct);}catch(OperationCanceledException)when(ct.IsCancellationRequested){}catch{log.LogWarning("Shared health verification failed; existing deadlines were not changed.");}},ct);}
   foreach(var c in streams.Values)if(!Authorized(c.Session,c.Token))CancelStream(c.Source);
   foreach(var s in sessions.Values.Where(s=>!ManagedRules.Terminal(s.State))){
    if(s.LastClock>now.AddSeconds(5)||s.ExpiresAt<=now||s.HardDeadline<=now||s.State=="Prepared"&&s.ExpiresAt==null&&now-s.CreatedAt>TimeSpan.FromMinutes(30)||s.State=="Stopping"){
     var expired=s.ExpiresAt<=now||s.HardDeadline<=now;_=Task.Run(async()=>{try{await Stop(s.Id,s.Revision,expired?"Expired":s.ErrorCode!=""?"Failed":"Stopped");}catch{}},ct);
    }
    s.LastClock=now;
   }
   if(now-persistClock>=TimeSpan.FromSeconds(5)){await gate.WaitAsync(ct);try{foreach(var active in sessions.Values.Where(s=>!ManagedRules.Terminal(s.State)))await store.Save(active);persistClock=now;}finally{gate.Release();}}
   try{await timer.WaitForNextTickAsync(ct);}catch(OperationCanceledException){break;}
  }
  if(sharedHealth!=null)try{await sharedHealth;}catch{}
  foreach(var connection in streams.Values)CancelStream(connection.Source);
  foreach(var host in webHosts.Values)await host.StopAsync(TimeSpan.FromSeconds(2));
  foreach(var host in fixtures.Values)await host.StopAsync(TimeSpan.FromSeconds(2));
 }
 sealed class Cleanup(Action cleanup):IDisposable{public void Dispose()=>cleanup();}
}
