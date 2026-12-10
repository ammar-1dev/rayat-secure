using System.Net;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using CyberLabs.Domain;
using CyberLabs.LabAgent;

if(args.Length>=3&&args[0]=="--init"){
 var root=Path.GetFullPath(args[1]);if(root.TrimEnd(Path.DirectorySeparatorChar)==Path.GetPathRoot(root)!.TrimEnd(Path.DirectorySeparatorChar)||Directory.Exists(root)&&Directory.EnumerateFileSystemEntries(root).Any())throw new InvalidOperationException("Initialization requires a NEW empty dedicated directory, never a drive root or existing data folder.");AgentSecurity.PrivateDirectory(root);var configPath=Path.Combine(root,"agent.json");if(File.Exists(configPath))throw new InvalidOperationException("Existing configuration is never overwritten by --init.");
 if(OperatingSystem.IsWindows())await Command.Run("icacls.exe",[root,"/inheritance:r","/grant:r",Environment.UserDomainName+"\\"+Environment.UserName+":(OI)(CI)F","/grant:r","*S-1-5-18:(OI)(CI)F","/grant:r","*S-1-5-32-544:(OI)(CI)F"]);
 var initOptions=new AgentOptions{Root=root,TemplateRoot=Path.Combine(root,"templates"),PublicHost=args[2],Key=Convert.ToHexString(RandomNumberGenerator.GetBytes(48)),Certificate=Path.Combine(root,"agent.pfx"),CertificatePassword=AgentSecurity.Token()};
 AgentSecurity.PrivateDirectory(initOptions.TemplateRoot);
 using var caKey=RSA.Create(3072);var caReq=new CertificateRequest("CN=RayatSecure Local Lab CA",caKey,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);caReq.CertificateExtensions.Add(new X509BasicConstraintsExtension(true,false,0,true));caReq.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign|X509KeyUsageFlags.CrlSign,true));using var ca=caReq.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5),DateTimeOffset.UtcNow.AddYears(3));
 using var key=RSA.Create(3072);var req=new CertificateRequest("CN="+initOptions.PublicHost,key,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);req.CertificateExtensions.Add(new X509BasicConstraintsExtension(false,false,0,true));req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature|X509KeyUsageFlags.KeyEncipherment,true));req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection{new("1.3.6.1.5.5.7.3.1")},false));
 var names=new SubjectAlternativeNameBuilder();if(IPAddress.TryParse(initOptions.PublicHost,out var hostIp))names.AddIpAddress(hostIp);else names.AddDnsName(initOptions.PublicHost);names.AddIpAddress(IPAddress.Loopback);
 foreach(var ip in NetworkInterface.GetAllNetworkInterfaces().SelectMany(n=>n.GetIPProperties().UnicastAddresses).Select(n=>n.Address).Where(a=>a.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork&&!IPAddress.IsLoopback(a)).Distinct())names.AddIpAddress(ip);
 req.CertificateExtensions.Add(names.Build());using var leaf=req.Create(ca,DateTimeOffset.UtcNow.AddMinutes(-5),DateTimeOffset.UtcNow.AddYears(1),RandomNumberGenerator.GetBytes(16));using var server=leaf.CopyWithPrivateKey(key);
 await File.WriteAllBytesAsync(initOptions.Certificate,server.Export(X509ContentType.Pfx,initOptions.CertificatePassword));AgentSecurity.PrivateFile(initOptions.Certificate);
 await File.WriteAllTextAsync(Path.Combine(root,"RayatSecure-Lab-CA.crt"),ca.ExportCertificatePem());
 await File.WriteAllTextAsync(configPath,System.Text.Json.JsonSerializer.Serialize(initOptions,new System.Text.Json.JsonSerializerOptions(Json.Options){WriteIndented=true}));AgentSecurity.PrivateFile(configPath);
 Console.WriteLine("Created private agent configuration: "+configPath);Console.WriteLine("Public certificate SHA256: "+server.GetCertHashString(HashAlgorithmName.SHA256));Console.WriteLine("Do not distribute agent.json, the control key, or agent.pfx. Distribute only the public CA certificate.");return;
}
if(args.Length==4&&args[0]=="--export-worker"){
 var o=System.Text.Json.JsonSerializer.Deserialize<AgentOptions>(await File.ReadAllTextAsync(args[1]),Json.Options)??throw new InvalidDataException();
 if(o.TestMode||o.Key.Length<48||!Uri.TryCreate(args[2],UriKind.Absolute,out var control)||control.Scheme!="https"||control.UserInfo!=""||control.AbsolutePath!="/"||control.Query!=""||control.Fragment!="")throw new InvalidOperationException("Production pinned HTTPS control URL required.");
 var output=AgentSecurity.Within(o.Root,args[3],false);if(File.Exists(output))throw new InvalidOperationException("Private registration export already exists; not overwritten.");
 using var cert=X509CertificateLoader.LoadPkcs12FromFile(o.Certificate,o.CertificatePassword);
 var info=new{url=control.AbsoluteUri,publicHost=o.PublicHost,key=o.Key,certificateSha256=cert.GetCertHashString(HashAlgorithmName.SHA256),testLoopbackHttp=false};
 await using(var stream=new FileStream(output,FileMode.CreateNew,FileAccess.Write,FileShare.None)){AgentSecurity.PrivateFile(output);await System.Text.Json.JsonSerializer.SerializeAsync(stream,info,Json.Options);stream.Flush(true);}
 Console.WriteLine("Private worker registration saved. Transfer ONLY to the platform operator over an authenticated channel, never to students: "+output);return;
}
if(args.Length==2&&args[0]=="--hash-template"){var path=Path.GetFullPath(args[1]);if(path.EndsWith(".vmx",StringComparison.OrdinalIgnoreCase))VmwareTemplate.Validate(path);Console.WriteLine(AgentArtifact.Hash(path));return;}
var config=args.Length>=2&&args[0]=="--config"?args[1]:"agent.json";
var b=WebApplication.CreateSlimBuilder(args);b.Configuration.AddJsonFile(Path.GetFullPath(config),optional:false);var options=b.Configuration.Get<AgentOptions>()??throw new InvalidDataException();
if(Uri.CheckHostName(options.PublicHost)==UriHostNameType.Unknown||options.Key.Length<48||options.MaxSessions is <1 or >100||options.MemoryBudgetMiB<64||options.Port is <1024 or >65000||options.WebPortStart is <1024 or >65300)throw new InvalidOperationException("INVALID_AGENT_CONFIGURATION");
if(options.MaxSharedSessions is <1 or >1000||options.MaxSharedMachines is <1 or >100||options.WebPortStart+options.MaxSessions+options.MaxSharedSessions+5>65535)throw new InvalidOperationException("INVALID_SHARED_CAPACITY");
if(options.TestKeepTargetOnStop&&!options.TestMode)throw new InvalidOperationException("TEST_FAILURE_INJECTION_FORBIDDEN");
if(options.TestMode&&(!b.Environment.IsDevelopment()||!IPAddress.TryParse(options.PublicHost,out var testIp)||!IPAddress.IsLoopback(testIp)))throw new InvalidOperationException("TEST_MODE_LOOPBACK_DEVELOPMENT_ONLY");
SharedRegistry.Load(options);
if(options.Templates.Any(t=>!System.Text.RegularExpressions.Regex.IsMatch(t.Id,@"\A[a-zA-Z0-9_-]{1,80}\z")||t.FlagKeys.Length is <1 or >20||!t.FlagKeys.All(ManagedRules.FlagKey)||t.FlagKeys.Distinct().Count()!=t.FlagKeys.Length||t.MemoryMiB<64||t.MemoryMiB>options.MemoryBudgetMiB||t.StartupSeconds is <5 or >1800||t.TcpPorts.Length>64||t.TcpPorts.Any(p=>p<0||p>65535)||t.WebPort<0||t.WebPort>65535||t.ReadyTcpPort<0||t.ReadyTcpPort>65535||t.Runtime!="Fixture"&&t.WebPort==0&&(t.ReadyTcpPort==0||!AgentSecurity.AllowedPort(t,t.ReadyTcpPort))||!t.HealthPath.StartsWith('/')||t.HealthPath.StartsWith("//")||t.Runtime=="Fixture"&&!options.TestMode))throw new InvalidOperationException("INVALID_TEMPLATE_CONFIGURATION");
foreach(var machine in options.SharedMachines)SharedRuntime.ValidateDefinition(machine,options);
foreach(var target in options.Templates.Where(t=>t.Runtime==CatalogRules.Runtime)){var machine=options.SharedMachines.Single(m=>m.Id==target.MachineId);if(target.MemoryMiB!=machine.MemoryMiB||target.Cpu!=machine.Cpu||target.TcpPorts.Length==0||target.WebPort>0&&(!target.TcpPorts.Contains(target.WebPort)||target.HealthContains=="")||options.Templates.Any(t=>t!=target&&t.Runtime==CatalogRules.Runtime&&t.MachineId==target.MachineId&&(target.ServiceId!=""&&t.ServiceId==target.ServiceId||t.TcpPorts.Intersect(target.TcpPorts).Any()))||target.BootstrapRequired||target.ArtifactSha256!=machine.ArtifactSha256||target.Path!=machine.Path||target.TcpPorts.Contains(0)||target.ServiceId!=""&&!SharedRuntime.Id(target.ServiceId))throw new InvalidOperationException("INVALID_SHARED_TARGET");}
if(!options.TestMode){
 var privateRoot=Path.GetFullPath(options.Root);AgentSecurity.PrivateDirectory(privateRoot);
 if(OperatingSystem.IsWindows()){
  var verifier=Path.Combine(AppContext.BaseDirectory,"policy","Verify-PrivateState.ps1");
  await Command.Run("powershell.exe",["-NoProfile","-NonInteractive","-File",verifier,"-Root",privateRoot,"-Config",Path.GetFullPath(config),"-Certificate",Path.GetFullPath(options.Certificate)],60);
 }else{
  var mode=File.GetUnixFileMode(Path.GetFullPath(config));if((mode&(UnixFileMode.GroupRead|UnixFileMode.GroupWrite|UnixFileMode.GroupExecute|UnixFileMode.OtherRead|UnixFileMode.OtherWrite|UnixFileMode.OtherExecute))!=0)throw new InvalidOperationException("PRIVATE_AGENT_CONFIG_MODE_0600_REQUIRED");
 }
}
b.Logging.SetMinimumLevel(LogLevel.Warning);b.Services.ConfigureHttpJsonOptions(j=>{j.SerializerOptions.MaxDepth=20;j.SerializerOptions.RespectNullableAnnotations=true;});
b.Services.AddSingleton(options);b.Services.AddSingleton<SharedRegistry>();b.Services.AddSingleton<AgentStore>();b.Services.AddSingleton<Providers>();b.Services.AddSingleton<AgentEngine>();b.Services.AddHostedService(sp=>sp.GetRequiredService<AgentEngine>());
X509Certificate2? certificate=options.TestMode?null:X509CertificateLoader.LoadPkcs12FromFile(options.Certificate,options.CertificatePassword);
b.WebHost.ConfigureKestrel(k=>{k.AddServerHeader=false;k.Limits.MaxConcurrentConnections=256;k.Limits.MaxConcurrentUpgradedConnections=128;k.Limits.RequestHeadersTimeout=TimeSpan.FromSeconds(10);k.Limits.MaxRequestBodySize=256*1024;
 void Listen(IPAddress address)=>k.Listen(address,options.Port,l=>{if(certificate!=null)l.UseHttps(certificate);});
 if(options.TestMode){Listen(IPAddress.Loopback);if(options.PublicHost!="127.0.0.1")Listen(IPAddress.Parse(options.PublicHost));}else Listen(IPAddress.Any);
});
var app=b.Build();app.UseWebSockets();
app.Use(async(c,next)=>{
 c.Response.Headers.CacheControl="no-store";
 try{
  if(c.Request.Path.StartsWithSegments("/control")){
   var header=c.Request.Headers.Authorization.ToString();if(!header.StartsWith("Bearer ",StringComparison.Ordinal)||!AgentSecurity.TokenEquals(AgentSecurity.Hash(options.Key),header[7..])){c.Response.StatusCode=401;return;}
  }
  await next();
 }catch(KeyNotFoundException){if(!c.Response.HasStarted){c.Response.StatusCode=404;await c.Response.WriteAsJsonAsync(new{code="SESSION_NOT_FOUND"});}else c.Abort();}
 catch(OperationCanceledException){c.Abort();}
 catch(Exception ex){if(!c.Response.HasStarted){c.Response.StatusCode=409;await c.Response.WriteAsJsonAsync(new{code="AGENT_OPERATION_REJECTED",errorType=ex.GetType().Name});}else c.Abort();}
});
SharedAgentEndpoints.Map(app);
app.MapGet("/health",()=>new{status="ok",maxSessions=options.MaxSessions,memoryBudgetMiB=options.MemoryBudgetMiB,testMode=options.TestMode});
app.MapGet("/control/templates",(Providers p)=>options.Templates.Where(t=>t.IsolationApproved&&(t.Runtime!=CatalogRules.Runtime||!p.Shared.UnavailableForNew(t))).Select(t=>t.Info()));
app.MapGet("/control/sessions",(AgentEngine engine)=>engine.Inventory());
app.MapGet("/control/sessions/{id:guid}/resources",(Guid id,AgentEngine engine)=>{var s=engine.Find(id);return new{s.Id,s.State,s.Target,s.Ports,s.Network,s.WebListenPort};});
app.MapGet("/control/sessions/{id:guid}",(Guid id,AgentEngine engine)=>engine.Status(id));
app.MapPost("/control/sessions/{id:guid}/start",async(Guid id,AgentStartRequest request,AgentEngine engine)=>{if(id!=request.Id)throw new InvalidOperationException("ID_MISMATCH");return await engine.Start(request);});
app.MapPost("/control/sessions/{id:guid}/activate",async(Guid id,AgentLeaseRequest request,AgentEngine engine)=>await engine.Activate(id,request));
app.MapPost("/control/sessions/{id:guid}/authorization",async(Guid id,AgentAuthorization request,AgentEngine engine)=>{await engine.Authorize(id,request);return Results.Ok();});
app.MapPost("/control/sessions/{id:guid}/grant",async(Guid id,AgentGrantRequest request,AgentEngine engine)=>await engine.Grant(id,request));
app.MapPost("/control/sessions/{id:guid}/stop",async(Guid id,AgentCommand request,AgentEngine engine)=>{engine.Find(id);await engine.Stop(id,request.Revision);if(!ManagedRules.Terminal(engine.Status(id).State))throw new InvalidOperationException("CLEANUP_PENDING");return Results.Ok();});
app.MapPost("/control/sessions/{id:guid}/reset",async(Guid id,AgentCommand request,AgentEngine engine)=>{await engine.Reset(id,request.Revision);return Results.Ok();});
app.MapGet("/bootstrap/{id:guid}",async(Guid id,HttpContext c,AgentEngine engine)=>{var result=await engine.Seed(id,c.Request.Query["token"].ToString(),false);return result==null?Results.StatusCode(410):Results.Ok(result);});
app.MapPost("/bootstrap/{id:guid}",async(Guid id,HttpContext c,AgentEngine engine)=>{var result=await engine.Seed(id,c.Request.Query["token"].ToString(),true);return result==null?Results.StatusCode(410):Results.Ok();});
app.MapGet("/tcp/{id:guid}/{port:int}",(Guid id,int port,HttpContext c,AgentEngine engine)=>Gateway.Tcp(c,engine,id,port));
app.Run();
