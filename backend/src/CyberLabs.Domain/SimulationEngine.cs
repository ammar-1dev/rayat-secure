using System.Net;
using System.Text;
using System.Text.RegularExpressions;
namespace CyberLabs.Domain;

/// <summary>A bounded in-memory world. No process, shell, disk or network APIs are used.</summary>
public static class SimulationEngine {
 public static string PathOf(string input,string cwd,string engine){
  Rules.Require(input.Length<=240&&!input.Contains('\0'),"المسار الافتراضي غير صالح.");var windows=engine=="Windows";
  var path=windows?input.Replace('\\','/'):input;
  if(windows&&Regex.IsMatch(path,"^[A-Za-z]:")){Rules.Require(char.ToUpperInvariant(path[0])=='C',"المحاكاة تدعم القرص C فقط.");path=path[2..];}
  if(path=="~")path=engine=="Windows"?"/Users/Student":"/home/student";
  var parts=(path.StartsWith('/')?path:cwd+"/"+path).Split('/',StringSplitOptions.RemoveEmptyEntries);var stack=new List<string>();
  foreach(var part in parts){if(part==".")continue;if(part==".."){if(stack.Count>0)stack.RemoveAt(stack.Count-1);continue;}Rules.Require(part.Length<=100&&!part.Any(char.IsControl),"اسم افتراضي غير صالح.");stack.Add(part);}
  var result="/"+string.Join('/',stack);return windows?result.ToLowerInvariant():result;
 }
 public static string DisplayPath(string path,string engine)=>engine=="Windows"?"C:"+path.Replace('/','\\'):path;
 static SimFile? FileAt(SimState state,string path)=>state.Files.FirstOrDefault(f=>f.Path==path);
 static void Parents(SimState state,string path){var p=path;while(p!="/"&&p.Contains('/')){p=p[..p.LastIndexOf('/')];if(p=="")p="/";var found=FileAt(state,p);Rules.Require(found==null||found.Directory,"أحد مكونات المسار ملف وليس مجلدًا.");if(found==null)state.Files.Add(new(){Path=p,Directory=true,Permissions="755"});}}
 public static SimState Create(SimActivity activity,string flag){
  var errors=SimRules.Validate(activity);Rules.Require(errors.Count==0,string.Join("\n",errors));var e=activity.Environment;
  var state=new SimState{Cwd=PathOf(e.StartPath,"/",e.Engine),Flag=flag,Devices=Json.Read<List<SimDevice>>(Json.Write(e.Devices)),Device=e.Devices.FirstOrDefault()?.Name??""};
  state.Files.Add(new(){Path="/",Directory=true,Permissions="755"});
  // Custom engine: derive every flag deterministically, then let the file loop below plant them.
  if(e.Engine==CustomEngine.Key){
   var index=0;
   foreach(var f in e.Flags)state.Flags[f.Key]=index++==0?flag:CustomEngine.FlagValue(flag,f.Key);
  }
  foreach(var f in e.Files.OrderByDescending(f=>f.Directory).ThenBy(f=>f.Path.Length)){var p=PathOf(f.Path,"/",e.Engine);Rules.Require(p!="/"&&(FileAt(state,p)==null||f.Directory&&FileAt(state,p)!.Directory),"ملف أو مجلد افتراضي مكرر بعد توحيد مساره.");if(f.Directory&&FileAt(state,p)!=null)state.Files.Remove(FileAt(state,p)!);Parents(state,p);var content=f.Content.Replace("{{FLAG}}",flag);
   foreach(var k in state.Flags.Keys)content=content.Replace("{{"+k+"}}",state.Flags[k]);
   state.Files.Add(new(){Path=p,Content=content,Directory=f.Directory,Permissions=f.Permissions});}
  Parents(state,state.Cwd+"/placeholder");Rules.Require(FileAt(state,state.Cwd)?.Directory==true,"مجلد البداية غير صالح.");
  state.Transcript.Add(new(){Output=e.Welcome+"\nمحاكاة تعليمية محدودة · help يعرض الأوامر المتاحة.\nالنسخ متاح، واللصق والسحب النصي إلى الطرفية غير متاحين."});return state;
 }
 public static string Prompt(SimEnvironment e,SimState s)=>e.Engine==CustomEngine.Key?e.Hostname+"> ":
  e.Engine=="Router"?s.Device+(s.Mode=="interface"?"(config-if)":s.Mode=="config"?"(config)":"")+(s.Mode=="user"?">":"#"):e.Engine=="Windows"?"PS "+DisplayPath(s.Cwd,e.Engine)+">":$"{e.Username}@{e.Hostname}:{s.Cwd}$";
 public static List<string> Tokenize(string text){
  var tokens=new List<string>();var b=new StringBuilder();char quote='\0';bool started=false;
  for(int i=0;i<text.Length;i++){var c=text[i];if(quote!='\0'){if(c==quote)quote='\0';else b.Append(c);started=true;continue;}
   if(c is '\'' or '"'){quote=c;started=true;}else if(char.IsWhiteSpace(c)){if(started){tokens.Add(b.ToString());b.Clear();started=false;}}
   else if(c is '>' or '|'){if(started){tokens.Add(b.ToString());b.Clear();started=false;}if(c=='>'&&i+1<text.Length&&text[i+1]=='>'){tokens.Add(">>");i++;}else tokens.Add(c.ToString());}
   else {Rules.Require(c is not('\n' or '\r' or '\0' or '`' or ';')&&!(c=='$'&&i+1<text.Length&&text[i+1]=='('),"تشغيل السكربتات وتسلسل أوامر النظام غير مدعوم.");b.Append(c);started=true;}
  }
  Rules.Require(quote=='\0',"أغلق علامة الاقتباس أولًا.");if(started)tokens.Add(b.ToString());Rules.Require(tokens.Count<=64,"عدد معاملات الأمر كبير.");return tokens;
 }
 static string Read(SimState state,string path){var f=FileAt(state,path);Rules.Require(f!=null&&!f.Directory,"File not found: "+path,"SIM_FILE_NOT_FOUND");Rules.Require(((f!.Permissions[0]-'0')&4)!=0,"Permission denied: "+path);return f.Content;}
 static void Write(SimState state,string path,string content,bool append=false){
  Rules.Require(path!="/"&&content.Length<=32768,"حجم الملف أو مساره خارج الحد.");var f=FileAt(state,path);Rules.Require(f==null||!f.Directory,"المسار مجلد.");Rules.Require(f==null||((f.Permissions[0]-'0')&2)!=0,"Permission denied: "+path);
  var parent=path[..path.LastIndexOf('/')];if(parent=="")parent="/";Rules.Require(FileAt(state,parent)?.Directory==true,"المجلد الأب غير موجود.");
  if(f==null){f=new(){Path=path};state.Files.Add(f);}var next=append?f.Content+content:content;Rules.Require(next.Length<=32768,"حد الملف32KiB.");f.Content=next;
 }
 static string Alias(string cmd)=>cmd.ToLowerInvariant() switch{"get-childitem"=>"dir","get-content"=>"type","set-location"=>"cd","get-location"=>"pwd","copy-item"=>"copy","move-item"=>"move","remove-item"=>"del","write-output"=>"echo","get-help"=>"help",_=>cmd.ToLowerInvariant()};
 public static string Execute(SimEnvironment e,SimState state,string input){
  Rules.Require(input.Length is >0 and <=2000&&!input.Any(c=>char.IsControl(c)&&c!='\t'),"الأمر من1إلى2000 محرف دون محارف تحكم.");
  var before=Json.Write(state);var prompt=Prompt(e,state);string result;
  try {
   var tokens=Tokenize(input);Rules.Require(tokens.Count>0,"اكتب أمرًا.");
   var pipes=tokens.Select((t,i)=>(t,i)).Where(x=>x.t=="|").Select(x=>x.i).ToList();Rules.Require(pipes.Count<=3,"الحد3 أنابيب في الأمر.");
   var redir=tokens.FindIndex(t=>t is ">" or ">>");Rules.Require(e.Engine!="Router"||redir<0&&pipes.Count==0,"تحويل الملفات والأنابيب غير مدعومين في طرفية الراوتر.");string? output=null;bool append=false;
   if(redir>=0){Rules.Require(redir==tokens.Count-2&&!tokens.Take(redir).Any(t=>t is ">" or ">>"),"صيغة التحويل: command > file");output=PathOf(tokens[^1],state.Cwd,e.Engine);append=tokens[redir]==">>";tokens=tokens.Take(redir).ToList();}
   var stages=new List<List<string>>();var stage=new List<string>();foreach(var t in tokens){if(t=="|"){stages.Add(stage);stage=[];}else stage.Add(t);}stages.Add(stage);
   string? piped=null;foreach(var args in stages){Rules.Require(args.Count>0,"أمر فارغ في الأنبوب.");var raw=args[0];var allowed=e.Engine==CustomEngine.Key?SimRules.Commands(e):e.Commands.ToArray();
   Rules.Require(allowed.Contains(raw,StringComparer.OrdinalIgnoreCase),"الأمر غير مدعوم في هذا السيناريو. استخدم help.","SIM_COMMAND_UNSUPPORTED");var cmd=Alias(raw);if(piped!=null)Rules.Require(cmd is "grep" or "findstr" or "head" or "tail" or "wc","الأنبوب يدعم grep / findstr / head / tail / wc فقط.");piped=SimulationAdapters.Require(e.Engine).ExecuteCommand(e,state,cmd,args.Skip(1).ToList(),piped);}
   result=piped??"";if(output!=null){Write(state,output,result+(result.EndsWith('\n')?"":"\n"),append);result="";}
   Rules.Require(state.Files.Count<=256&&state.Files.Sum(f=>f.Content.Length)<=220000,"تجاوزت حدود ملفات الجلسة الافتراضية.");
  }catch(DomainError ex){var old=Json.Read<SimState>(before);state.Files=old.Files;state.Cwd=old.Cwd;state.Devices=old.Devices;state.Device=old.Device;state.Mode=old.Mode;state.Interface=old.Interface;result="✕ "+ex.Message;}
  if(result.Length>12000)result=result[..12000]+"\n… تم اختصار المخرجات.";
  if(Alias(input.Trim()) is "clear" or "cls")state.Transcript.Clear();else state.Transcript.Add(new(){Input=input,Prompt=prompt,Output=result});
  while(state.Transcript.Count>80||state.Transcript.Sum(t=>t.Input.Length+t.Output.Length)>64000)state.Transcript.RemoveAt(0);
  return result;
 }
 internal static string ExecuteFiles(SimEnvironment e,SimState s,string cmd,List<string> args,string? piped){
  string P(string p)=>PathOf(p,s.Cwd,e.Engine);var non=args.Where(a=>!a.StartsWith('-')).ToList();string Need(int i){Rules.Require(non.Count>i,"Missing argument.");return non[i];}
  switch(cmd){
   case "help":return "Supported commands (simulation only):\n"+string.Join("  ",e.Commands)+"\nQuotes, > and >> are supported; Linux pipelines are limited to text filters.\nNo real operating system, external network or executable files.";
   case "pwd":return DisplayPath(s.Cwd,e.Engine);
   case "whoami":return e.Username;
   case "id":return $"uid=1000({e.Username}) gid=1000({e.Username}) groups=1000({e.Username})";
   case "uname":return args.Count>0?"Linux "+e.Hostname+" 6.0-rayat SIMULATED x86_64":"Linux";
   case "ver":return "RayatSecure Windows educational simulation [engine 1]";
   case "hostname":return e.Hostname;
   case "clear":case "cls":return "";
   case "history":return string.Join('\n',s.Transcript.Where(t=>t.Input.Length>0).Select((t,i)=>$"{i+1}  {t.Input}"));
   case "cd":{if(args.Count==0)return DisplayPath(s.Cwd,e.Engine);var p=P(args[0]);Rules.Require(FileAt(s,p)?.Directory==true,"Directory not found: "+p);s.Cwd=p;return "";}
   case "ls":case "dir":{
    var path=P(non.FirstOrDefault()??".");var f=FileAt(s,path);Rules.Require(f!=null,"Path not found.");if(!f!.Directory)return path.Split('/').Last();
    var prefix=path=="/"?"/":path+"/";bool all=args.Any(a=>a.StartsWith('-')&&a.Contains('a'))||cmd=="dir",longView=args.Any(a=>a.StartsWith('-')&&a.Contains('l'))||cmd=="dir";
    return string.Join('\n',s.Files.Where(x=>x.Path.StartsWith(prefix)&&x.Path!=path&&!x.Path[prefix.Length..].Contains('/')&&(all||!x.Path[prefix.Length..].StartsWith('.'))).OrderBy(x=>x.Path).Select(x=>longView?$"{(x.Directory?"d":"-")}{Permissions(x.Permissions)}  {e.Username,-10} {x.Content.Length,6}  {x.Path[prefix.Length..]}{(x.Directory?"/":"")}":x.Path[prefix.Length..]+(x.Directory?"/":"")));
   }
   case "cat":case "type":return string.Join('\n',non.Select(p=>Read(s,P(p))));
   case "mkdir":{foreach(var name in non){var p=P(name);Rules.Require(FileAt(s,p)==null,"Already exists.");if(args.Contains("-p"))Parents(s,p);else {var parent=p[..p.LastIndexOf('/')];Rules.Require(FileAt(s,parent==""?"/":parent)?.Directory==true,"Parent directory not found.");}s.Files.Add(new(){Path=p,Directory=true,Permissions="755"});}Rules.Require(non.Count>0,"Directory name required.");return "";}
   case "touch":{foreach(var name in non){var p=P(name);if(FileAt(s,p)==null)Write(s,p,"");}Rules.Require(non.Count>0,"File name required.");return "";}
   case "echo":return string.Join(' ',args);
   case "set-content":{var pidx=args.FindIndex(a=>a.Equals("-Path",StringComparison.OrdinalIgnoreCase));var vidx=args.FindIndex(a=>a.Equals("-Value",StringComparison.OrdinalIgnoreCase));if(pidx>=0&&vidx>=0){Rules.Require(pidx+1<args.Count&&vidx+1<args.Count,"Set-Content -Path file -Value text");Write(s,P(args[pidx+1]),args[vidx+1]+"\n");}else Write(s,P(Need(0)),string.Join(' ',non.Skip(1))+"\n");return "";}
   case "new-item":{var idx=args.FindIndex(a=>a.Equals("-Path",StringComparison.OrdinalIgnoreCase));var p=P(idx>=0&&idx+1<args.Count?args[idx+1]:Need(0));if(args.Any(a=>a.Equals("Directory",StringComparison.OrdinalIgnoreCase))){Rules.Require(FileAt(s,p)==null,"Already exists.");Parents(s,p);s.Files.Add(new(){Path=p,Directory=true,Permissions="755"});}else Write(s,p,"");return DisplayPath(p,e.Engine);}
   case "test-path":return FileAt(s,P(Need(0)))!=null?"True":"False";
   case "cp":case "copy":case "mv":case "move":{
    var src=P(Need(0));var target=P(Need(1));var f=FileAt(s,src);Rules.Require(f!=null&&!f.Directory,"Source file not found (directory copy is not supported).");if(FileAt(s,target)?.Directory==true)target=target.TrimEnd('/')+"/"+src.Split('/').Last();Write(s,target,Read(s,src));FileAt(s,target)!.Permissions=f!.Permissions;if(cmd is "mv" or "move"&&target!=src)s.Files.Remove(f);return "";
   }
   case "rm":case "del":case "rmdir":{
    var path=P(Need(0));Rules.Require(path!="/"&&path!=s.Cwd&&!s.Cwd.StartsWith(path+"/"),"Cannot remove root or current directory.");var f=FileAt(s,path);Rules.Require(f!=null,"File not found.");var children=s.Files.Where(x=>x.Path.StartsWith(path+"/")).ToList();Rules.Require(children.Count==0||args.Any(a=>a is "-r" or "-rf" or "/s"),"Directory not empty; use -r.");foreach(var child in children)s.Files.Remove(child);s.Files.Remove(f!);return "";
   }
   case "chmod":{var mode=Need(0);Rules.Require(Regex.IsMatch(mode,"^[0-7]{3}$"),"Use three octal digits, e.g. chmod 600 file");var f=FileAt(s,P(Need(1)));Rules.Require(f!=null,"File not found.");f!.Permissions=mode;return "";}
   case "find":{var root=P(non.FirstOrDefault()??".");var ni=args.IndexOf("-name");var pattern=ni>=0&&ni+1<args.Count?args[ni+1]:"*";return string.Join('\n',s.Files.Where(f=>(f.Path==root||f.Path.StartsWith(root=="/"?"/":root+"/"))&&Glob(f.Path.Split('/').Last(),pattern)).OrderBy(f=>f.Path).Select(f=>f.Path));}
   case "grep":case "findstr":{var needle=Need(0);var data=piped??string.Join('\n',non.Skip(1).Select(p=>Read(s,P(p))));Rules.Require(piped!=null||non.Count>1,"grep pattern file");var insensitive=args.Contains("-i")||args.Contains("/i");return string.Join('\n',data.Split('\n').Select((line,i)=>(line,i)).Where(x=>x.line.Contains(needle,insensitive?StringComparison.OrdinalIgnoreCase:StringComparison.Ordinal)).Select(x=>args.Contains("-n")?$"{x.i+1}:{x.line}":x.line));}
   case "head":case "tail":{var n=10;var ni=args.IndexOf("-n");if(ni>=0){Rules.Require(ni+1<args.Count&&int.TryParse(args[ni+1],out n)&&n is >=0 and <=500,"-n must be0–500");}var names=args.Where((a,i)=>!a.StartsWith('-')&&(ni<0||i!=ni+1)).ToList();var data=piped??Read(s,P(names.LastOrDefault()??""));var lines=data.TrimEnd('\n').Split('\n');return string.Join('\n',cmd=="head"?lines.Take(n):lines.TakeLast(n));}
   case "wc":{var data=piped??Read(s,P(Need(0)));return args.Contains("-l")?data.Count(c=>c=='\n').ToString():$"{data.Count(c=>c=='\n')} {data.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries).Length} {Encoding.UTF8.GetByteCount(data)}";}
   default:throw new DomainError("SIM_COMMAND_UNSUPPORTED","هذا الأمر غير مدعوم في المحرك الحالي.");
  }
 }
 static bool Glob(string text,string pattern)=>Regex.IsMatch(text,"^"+Regex.Escape(pattern).Replace("\\*",".*").Replace("\\?",".")+"$",RegexOptions.CultureInvariant|RegexOptions.NonBacktracking,TimeSpan.FromMilliseconds(50));
 static string Permissions(string mode)=>string.Concat(mode.Select(c=>{var n=c-'0';return ((n&4)>0?"r":"-")+((n&2)>0?"w":"-")+((n&1)>0?"x":"-");}));
 internal static string ExecuteRouter(SimEnvironment e,SimState s,string cmd,List<string> args){
  var d=s.Devices.Single(x=>x.Name==s.Device);var text=string.Join(' ',args);SimPort Port(){Rules.Require(s.Mode=="interface","Enter interface configuration first.");return d.Interfaces.Single(p=>p.Name==s.Interface);}
  switch(cmd){
   case "help":return string.Join("  ",e.Commands)+"\nshow ip interface brief | show running-config | show ip route\nenable → configure terminal → interface GigabitEthernet0/0 → ip address10.10.10.1 255.255.255.0 → no shutdown\nEducational IPv4 model; no external network.";
   case "history":return string.Join('\n',s.Transcript.Select(t=>t.Input));
   case "clear":return "";
   case "enable":s.Mode="privileged";return "";
   case "disable":s.Mode="user";return "";
   case "configure":Rules.Require(s.Mode=="privileged"&&text.Equals("terminal",StringComparison.OrdinalIgnoreCase),"Use enable, then configure terminal.");s.Mode="config";return "Enter configuration commands, one per line.";
   case "interface":Rules.Require(s.Mode is "config" or "interface","Enter configuration mode first.");var p=d.Interfaces.FirstOrDefault(p=>p.Name.Equals(text,StringComparison.OrdinalIgnoreCase));Rules.Require(p!=null,"Interface not found.");s.Interface=p!.Name;s.Mode="interface";return "";
   case "shutdown":Port().Up=false;return "";
   case "no":Rules.Require(text.Equals("shutdown",StringComparison.OrdinalIgnoreCase),"Supported: no shutdown");Port().Up=true;return "";
   case "exit":s.Mode=s.Mode=="interface"?"config":s.Mode=="config"?"privileged":"user";return "";
   case "end":s.Mode="privileged";return "";
   case "hostname":throw new DomainError("SIM_COMMAND_UNSUPPORTED","أسماء الأجهزة مثبتة في هذا الإصدار لحفظ مراجع الربط؛ عدّلها في محرر البيئة.");
   case "ip":{
    if(args.Count==3&&args[0].Equals("address",StringComparison.OrdinalIgnoreCase)){Rules.Require(SimRules.Ipv4(args[1]),"Invalid IPv4 address.");var prefix=Mask(args[2]);Port().Address=args[1]+"/"+prefix;return "";}
    if(args.Count==4&&args[0].Equals("route",StringComparison.OrdinalIgnoreCase)){Rules.Require(s.Mode=="config"&&SimRules.Ipv4(args[1])&&SimRules.Ipv4(args[3]),"ip route network mask next-hop (config mode)");Rules.Require(d.Routes.Count<32,"Route limit.");d.Routes.Add(new(){Destination=args[1]+"/"+Mask(args[2]),NextHop=args[3]});return "";}throw new DomainError("SIM_COMMAND_UNSUPPORTED","ip address ADDRESS MASK / ip route NETWORK MASK NEXT_HOP");
   }
   case "show":{
    if(text.Equals("ip interface brief",StringComparison.OrdinalIgnoreCase)||text.Equals("interfaces",StringComparison.OrdinalIgnoreCase))return "Interface                  IP-Address          Status\n"+string.Join('\n',d.Interfaces.Select(p=>$"{p.Name,-26} {p.Address,-19} {(p.Up?"up":"administratively down")}"));
    if(text.Equals("running-config",StringComparison.OrdinalIgnoreCase))return "hostname "+d.Name+"\n"+string.Join('\n',d.Interfaces.Select(p=>$"interface {p.Name}\n ip address {p.Address}\n {(p.Up?"no shutdown":"shutdown")}"))+"\n"+string.Join('\n',d.Routes.Select(r=>$"ip route {r.Destination} {r.NextHop}"));
    if(text.Equals("ip route",StringComparison.OrdinalIgnoreCase))return string.Join('\n',d.Interfaces.Where(p=>p.Up&&p.Address!="").Select(p=>$"C {p.Address} directly connected, {p.Name}").Concat(d.Routes.Select(r=>$"S {r.Destination} via {r.NextHop}")));
    throw new DomainError("SIM_COMMAND_UNSUPPORTED","show ip interface brief / show running-config / show ip route");
   }
   case "ping":Rules.Require(SimRules.Ipv4(text),"ping requires an IPv4 address.");return Reachable(e,s,d.Name,text)?"!!!!!\nSuccess rate is100 percent (5/5) [simulated IPv4]":".....\nSuccess rate is0 percent (0/5) [simulated IPv4]";
   default:throw new DomainError("SIM_COMMAND_UNSUPPORTED","الأمر غير مدعوم في هذا السيناريو.");
  }
 }
 public static int Mask(string mask){Rules.Require(SimRules.Ipv4(mask),"Invalid subnet mask.");var bits=string.Concat(IPAddress.Parse(mask).GetAddressBytes().Select(b=>Convert.ToString(b,2).PadLeft(8,'0')));Rules.Require(!bits.Contains("01"),"Subnet mask must be contiguous.");return bits.Count(c=>c=='1');}
 static uint Address(string ip){var b=IPAddress.Parse(ip).GetAddressBytes();return ((uint)b[0]<<24)|((uint)b[1]<<16)|((uint)b[2]<<8)|b[3];}
 static bool SameSubnet(string a,string b){if(!SimRules.Cidr(a)||!SimRules.Cidr(b))return false;var pa=a.Split('/');var pb=b.Split('/');var prefix=int.Parse(pa[1]);if(prefix!=int.Parse(pb[1]))return false;uint mask=prefix==0?0:uint.MaxValue<<(32-prefix);return (Address(pa[0])&mask)==(Address(pb[0])&mask);}
 // Deliberately honest first engine: direct, linked, matching IPv4 subnet only. Static routes can be authored/graded, not claimed as a full packet emulator.
 public static bool Reachable(SimEnvironment e,SimState s,string from,string target){var d=s.Devices.Single(x=>x.Name==from);if(d.Interfaces.Any(p=>p.Up&&p.Address.Split('/')[0]==target))return true;foreach(var l in e.Links.Where(l=>l.From==from||l.To==from)){var local=l.From==from?l.FromPort:l.ToPort;var other=l.From==from?l.To:l.From;var remote=l.From==from?l.ToPort:l.FromPort;var a=d.Interfaces.Single(p=>p.Name==local);var b=s.Devices.Single(x=>x.Name==other).Interfaces.Single(p=>p.Name==remote);if(a.Up&&b.Up&&b.Address.Split('/')[0]==target&&SameSubnet(a.Address,b.Address))return true;}return false;}
 public static bool Goal(SimGoal goal,SimEnvironment e,SimState s)=>SimulationAdapters.Require(e.Engine).EvaluateGoal(goal,e,s);
 internal static bool EvaluateGoal(SimGoal goal,SimEnvironment e,SimState s){
  if(e.Engine==CustomEngine.Key)return CustomEngine.EvaluateGoal(goal,e,s);
  var path=goal.Path.Length>0?PathOf(goal.Path,"/",e.Engine):"/";var f=FileAt(s,path);var d=s.Devices.FirstOrDefault(x=>x.Name==goal.Device);var p=d?.Interfaces.FirstOrDefault(x=>x.Name==goal.Port);
  return goal.Kind switch{"FileExists"=>f!=null,"FileContains"=>f!=null&&!f.Directory&&f.Content.Contains(goal.Expected.Replace("{{FLAG}}",s.Flag),StringComparison.Ordinal),"FileEquals"=>f!=null&&!f.Directory&&f.Content.TrimEnd('\r','\n')==goal.Expected.Replace("{{FLAG}}",s.Flag).TrimEnd('\r','\n'),"Permission"=>f?.Permissions==goal.Expected,"Flag"=>s.SubmittedFlag==s.Flag,"RouterAddress"=>p?.Address==goal.Expected,"RouterUp"=>p?.Up==true,"RouteExists"=>d?.Routes.Any(r=>r.Destination==goal.Path&&r.NextHop==goal.Expected)==true,_=>false};
 }
 public static decimal Percentage(SimActivity a,SimState s)=>a.App.Goals.Count==0?0m:Math.Round(100m*a.App.Goals.Count(g=>Goal(g,a.Environment,s))/a.App.Goals.Count,2);
}
