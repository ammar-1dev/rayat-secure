using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using CyberLabs.Api;
using CyberLabs.Domain;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
namespace CyberLabs.Tests;
public class ManagedTransportR15Tests {
 sealed class Env(string name):IHostEnvironment{public string EnvironmentName{get;set;}=name;public string ApplicationName{get;set;}="R15-TLS-QA";public string ContentRootPath{get;set;}=Path.GetTempPath();public IFileProvider ContentRootFileProvider{get;set;}=new NullFileProvider();}
 static IConfiguration Config(string url,string pin,bool test=false)=>new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{{"ManagedLabs:Enabled","true"},{"ManagedLabs:Workers:0:Name","test"},{"ManagedLabs:Workers:0:Url",url},{"ManagedLabs:Workers:0:Key",new string('K',64)},{"ManagedLabs:Workers:0:CertificateSha256",pin},{"ManagedLabs:Workers:0:TestLoopbackHttp",test.ToString()}}).Build();
 [Fact] public async Task Production_rejects_http_even_when_test_transport_flag_is_set(){var client=new ManagedAgentClient(Config("http://127.0.0.1:1/","",true),new Env(Environments.Production));var ex=await Assert.ThrowsAsync<DomainError>(()=>client.Call<AgentTemplateInfo[]>("test",HttpMethod.Get,"control/templates"));Assert.Equal("WORKER_TRANSPORT_UNSAFE",ex.Code);}
 [Fact] public async Task Test_http_exception_is_never_allowed_for_a_remote_host(){var client=new ManagedAgentClient(Config("http://192.0.2.1/","",true),new Env(Environments.Development));var ex=await Assert.ThrowsAsync<DomainError>(()=>client.Call<AgentTemplateInfo[]>("test",HttpMethod.Get,"control/templates"));Assert.Equal("WORKER_TRANSPORT_UNSAFE",ex.Code);}
 [Fact] public async Task Actual_tls_accepts_only_the_pinned_unexpired_certificate(){
  using var rsa=RSA.Create(2048);var request=new CertificateRequest("CN=127.0.0.1",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);var names=new SubjectAlternativeNameBuilder();names.AddIpAddress(IPAddress.Loopback);request.CertificateExtensions.Add(names.Build());using var cert=request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-1),DateTimeOffset.UtcNow.AddHours(1));
  var b=WebApplication.CreateSlimBuilder();b.WebHost.ConfigureKestrel(k=>k.Listen(IPAddress.Loopback,0,l=>l.UseHttps(cert)));await using var app=b.Build();app.MapGet("/control/templates",(Microsoft.AspNetCore.Http.HttpContext c)=>c.Request.Headers.Authorization=="Bearer "+new string('K',64)?Microsoft.AspNetCore.Http.Results.Ok(Array.Empty<AgentTemplateInfo>()):Microsoft.AspNetCore.Http.Results.Unauthorized());await app.StartAsync();
  try{var address=app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single()+"/";var good=new ManagedAgentClient(Config(address,cert.GetCertHashString(HashAlgorithmName.SHA256)),new Env(Environments.Production));Assert.Empty(await good.Call<AgentTemplateInfo[]>("test",HttpMethod.Get,"control/templates"));var wrong=new ManagedAgentClient(Config(address,new string('0',64)),new Env(Environments.Production));await Assert.ThrowsAnyAsync<HttpRequestException>(()=>wrong.Call<AgentTemplateInfo[]>("test",HttpMethod.Get,"control/templates"));}
  finally{await app.StopAsync();}
 }
 [Fact] public void Configuration_binding_never_appends_hidden_default_ports_or_flag_keys(){var data=new Dictionary<string,string?>{{"Templates:0:Id","x"},{"Templates:0:TcpPorts:0","80"},{"Templates:0:FlagKeys:0","USER"},{"Templates:0:FlagKeys:1","ROOT"}};var options=new ConfigurationBuilder().AddInMemoryCollection(data).Build().Get<CyberLabs.LabAgent.AgentOptions>()!;Assert.Equal(new[]{80},options.Templates[0].TcpPorts);Assert.Equal(new[]{"USER","ROOT"},options.Templates[0].FlagKeys);}
}
