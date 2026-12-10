using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Net.WebSockets;
using CyberLabs.Domain;
namespace CyberLabs.LabAgent;

public static class Gateway {
 static readonly HashSet<string> Hop=new(StringComparer.OrdinalIgnoreCase){"Connection","Transfer-Encoding","Upgrade","Keep-Alive","Proxy-Authenticate","Proxy-Authorization","TE","Trailer","Host","Forwarded","X-Forwarded-For","X-Forwarded-Host","X-Forwarded-Proto"};
 public static async Task Web(HttpContext c,AgentEngine engine,Guid id){
  c.Response.Headers.CacheControl="no-store";c.Response.Headers["X-Content-Type-Options"]="nosniff";c.Response.Headers["Referrer-Policy"]="no-referrer";
  if(!c.Request.Host.Host.Equals(engine.Options.PublicHost,StringComparison.OrdinalIgnoreCase)){c.Response.StatusCode=421;return;}
  if(c.Request.Path=="/__rayat/enter"){
   var token=await engine.ConsumeTicket(id,c.Request.Query["ticket"].ToString());if(token==null){c.Response.StatusCode=403;await c.Response.WriteAsync("انتهى رابط الفتح أو استُخدم؛ افتح البيئة مجددًا من المنصة.");return;}
   // Cookies ignore ports: namespace by lease so opening a second task never logs the first one out.
   c.Response.Cookies.Append("rayat_lab_"+id.ToString("N"),token,new(){HttpOnly=true,Secure=!engine.Options.TestMode,SameSite=SameSiteMode.Lax,Path="/",Expires=engine.Find(id).ExpiresAt});
   c.Response.Headers["Referrer-Policy"]="no-referrer";c.Response.Redirect("/");return;
  }
  var bearer=c.Request.Cookies["rayat_lab_"+id.ToString("N")]??"";
  if(!engine.Authorized(id,bearer)){c.Response.StatusCode=403;await c.Response.WriteAsync("الوصول غير مسموح أو انتهت الجلسة. عد إلى المنصة للتحقق.");return;}
  if(c.Request.Path.StartsWithSegments("/__rayat")){c.Response.StatusCode=404;return;}
  var s=engine.Find(id);var t=engine.Template(s);
  try{
   var tracked=engine.Track(id,bearer,c.RequestAborted);using var registration=tracked.Registration;
   var raw=c.Request.Path.ToUriComponent()+c.Request.QueryString.ToUriComponent();var destination=new Uri($"http://{s.Target}:{engine.Provider.BackendPort(s,t.WebPort)}"+raw);
   if(destination.Host!=s.Target){c.Response.StatusCode=400;return;}
   if(c.WebSockets.IsWebSocketRequest){await ProxySocket(c,destination,tracked.Token);return;}
   using var handler=new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseProxy=false,AutomaticDecompression=DecompressionMethods.None};using var http=new HttpClient(handler){Timeout=Timeout.InfiniteTimeSpan};
   using var request=new HttpRequestMessage(new HttpMethod(c.Request.Method),destination);
   if(c.Request.ContentLength>0||c.Request.Headers.ContainsKey("Transfer-Encoding"))request.Content=new StreamContent(c.Request.Body);
   foreach(var header in c.Request.Headers){if(Hop.Contains(header.Key)||header.Key.Equals("Cookie",StringComparison.OrdinalIgnoreCase))continue;if(!request.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray()))request.Content?.Headers.TryAddWithoutValidation(header.Key,header.Value.ToArray());}
   var cookies=c.Request.Cookies.Where(x=>!x.Key.StartsWith("rayat",StringComparison.OrdinalIgnoreCase)&&!x.Key.StartsWith("cyberlabs",StringComparison.OrdinalIgnoreCase));var cookie=string.Join("; ",cookies.Select(x=>x.Key+"="+x.Value));if(cookie!="")request.Headers.TryAddWithoutValidation("Cookie",cookie);
   request.Headers.Host=c.Request.Host.Value;request.Headers.TryAddWithoutValidation("X-Forwarded-Proto",c.Request.Scheme);request.Headers.TryAddWithoutValidation("X-Forwarded-Host",c.Request.Host.Value);
   using var result=await http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,tracked.Token);c.Response.StatusCode=(int)result.StatusCode;
   foreach(var header in result.Headers.Concat(result.Content.Headers)){
    if(Hop.Contains(header.Key)||header.Key.Equals("Set-Cookie",StringComparison.OrdinalIgnoreCase)||header.Key.Equals("Location",StringComparison.OrdinalIgnoreCase)||header.Key.Equals("Cache-Control",StringComparison.OrdinalIgnoreCase))continue;
    c.Response.Headers[header.Key]=header.Value.ToArray();
   }
   if(result.Headers.TryGetValues("Set-Cookie",out var values))foreach(var value in values){
    var parts=value.Split(';',StringSplitOptions.TrimEntries);var name=parts[0].Split('=')[0];if(name.StartsWith("rayat",StringComparison.OrdinalIgnoreCase)||name.StartsWith("cyberlabs",StringComparison.OrdinalIgnoreCase))continue;
    c.Response.Headers.Append("Set-Cookie",string.Join("; ",parts.Where(x=>!x.StartsWith("Domain=",StringComparison.OrdinalIgnoreCase))));
   }
   if(result.Headers.Location is Uri location){
    var target=location.IsAbsoluteUri?location:null;
    c.Response.Headers.Location=target!=null&&target.Host==s.Target?$"{c.Request.Scheme}://{c.Request.Host}{target.PathAndQuery}{target.Fragment}":location.ToString();
   }
   c.Response.Headers.CacheControl="no-store";await result.Content.CopyToAsync(c.Response.Body,tracked.Token);
  }catch(OperationCanceledException){c.Abort();}catch{if(!c.Response.HasStarted){c.Response.StatusCode=502;await c.Response.WriteAsync("تعذر الاتصال بنسخة الهدف. تحقق من حالة الجلسة في المنصة.");}else c.Abort();}
 }
 static async Task ProxySocket(HttpContext c,Uri destination,CancellationToken ct){
  using var upstream=new ClientWebSocket();upstream.Options.Proxy=null;var uri=new UriBuilder(destination){Scheme="ws"}.Uri;
  var protocols=c.Request.Headers["Sec-WebSocket-Protocol"].ToString().Split(',',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);foreach(var p in protocols)upstream.Options.AddSubProtocol(p);
  await upstream.ConnectAsync(uri,ct);using var downstream=await c.WebSockets.AcceptWebSocketAsync(upstream.SubProtocol);
  using var stop=CancellationTokenSource.CreateLinkedTokenSource(ct);var a=CopySocket(downstream,upstream,stop.Token);var b=CopySocket(upstream,downstream,stop.Token);await Task.WhenAny(a,b);await stop.CancelAsync();try{await Task.WhenAll(a,b);}catch{}downstream.Abort();upstream.Abort();
 }
 static async Task CopySocket(WebSocket from,WebSocket to,CancellationToken ct){var buffer=new byte[32768];while(!ct.IsCancellationRequested){var r=await from.ReceiveAsync(buffer,ct);if(r.MessageType==WebSocketMessageType.Close)break;await to.SendAsync(buffer.AsMemory(0,r.Count),r.MessageType,r.EndOfMessage,ct);}}
 public static async Task Tcp(HttpContext c,AgentEngine engine,Guid id,int port){
  var header=c.Request.Headers.Authorization.ToString();var token=header.StartsWith("Bearer ",StringComparison.Ordinal)?header[7..]:"";
  if(!engine.Authorized(id,token)){c.Response.StatusCode=403;return;}
  var s=engine.Find(id);if(!AgentSecurity.AllowedPort(engine.Template(s),port)||!c.WebSockets.IsWebSocketRequest){c.Response.StatusCode=400;return;}
  try{
   var tracked=engine.Track(id,token,c.RequestAborted);using var registration=tracked.Registration;using var stop=CancellationTokenSource.CreateLinkedTokenSource(tracked.Token);
   using var client=new TcpClient();using(var deadline=CancellationTokenSource.CreateLinkedTokenSource(stop.Token)){deadline.CancelAfter(TimeSpan.FromSeconds(4));await client.ConnectAsync(s.Target,engine.Provider.BackendPort(s,port),deadline.Token);}
   using var ws=await c.WebSockets.AcceptWebSocketAsync();using var network=client.GetStream();
   var up=SocketToStream(ws,network,stop.Token);var down=StreamToSocket(network,ws,stop.Token);await Task.WhenAny(up,down);await stop.CancelAsync();try{await Task.WhenAll(up,down);}catch{}ws.Abort();
  }catch(OperationCanceledException){c.Abort();}catch{if(!c.Response.HasStarted)c.Response.StatusCode=502;else c.Abort();}
 }
 public static async Task SocketToStream(WebSocket socket,Stream stream,CancellationToken ct){var buffer=new byte[32768];while(!ct.IsCancellationRequested){var r=await socket.ReceiveAsync(buffer,ct);if(r.MessageType==WebSocketMessageType.Close)break;if(r.MessageType!=WebSocketMessageType.Binary)throw new IOException("BINARY_STREAM_REQUIRED");await stream.WriteAsync(buffer.AsMemory(0,r.Count),ct);}}
 public static async Task StreamToSocket(Stream stream,WebSocket socket,CancellationToken ct){var buffer=new byte[32768];int n;while((n=await stream.ReadAsync(buffer,ct))>0)await socket.SendAsync(buffer.AsMemory(0,n),WebSocketMessageType.Binary,true,ct);}
}
