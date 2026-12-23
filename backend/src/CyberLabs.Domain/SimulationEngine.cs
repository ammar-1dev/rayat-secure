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
  state.Transcript.Add(new(){Output=e.Welcome+"\nمحاكاة تعليمية محدودة · help يعرض الأوامر المتاحة.\nتخضع إعدادات النسخ واللصق لسياسة النشاط."});return state;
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
 static string Alias(string cmd)=>cmd.ToLowerInvariant() switch{"get-childitem"=>"dir","get-content"=>"type","set-location"=>"cd","get-location"=>"pwd","copy-item"=>"copy","move-item"=>"move","remove-item"=>"del","write-output"=>"echo","get-help"=>"help","clear-host"=>"cls","select-string"=>"findstr","get-process"=>"tasklist","get-history"=>"history","md"=>"mkdir","rd"=>"rmdir","printenv"=>"env",_=>cmd.ToLowerInvariant()};
 /// <summary>Virtual file reader for in-terminal interactive editors (nano / vi / vim / notepad / edit).</summary>
 public static (string path,string displayPath,string content,bool exists,bool canWrite) ReadFileForEditor(SimEnvironment e,SimState state,string rawPath){
  Rules.Require(!string.IsNullOrWhiteSpace(rawPath),"اكتب اسم الملف بعد المحرر، مثال: nano notes.txt");
  var path=PathOf(rawPath.Trim(),state.Cwd,e.Engine);
  Rules.Require(path!="/","لا يمكن فتح المجلد الجذر في المحرر.");
  var existing=FileAt(state,path);
  if(existing!=null){
   Rules.Require(!existing.Directory,"المسار مجلد وليس ملفًا.");
   Rules.Require(((existing.Permissions[0]-'0')&4)!=0,"Permission denied: "+path);
   var canWrite=((existing.Permissions[0]-'0')&2)!=0;
   return(path,DisplayPath(path,e.Engine),existing.Content,true,canWrite);
  }
  var parent=path[..path.LastIndexOf('/')];if(parent=="")parent="/";
  Rules.Require(FileAt(state,parent)?.Directory==true,"المجلد الأب غير موجود: "+DisplayPath(parent,e.Engine));
  return(path,DisplayPath(path,e.Engine),"",false,true);
 }
 /// <summary>Virtual file writer for in-terminal interactive editors (nano / vi / vim / notepad / edit).</summary>
 public static (string path,int bytes) WriteFileFromEditor(SimEnvironment e,SimState state,string rawPath,string content){
  Rules.Require(!string.IsNullOrWhiteSpace(rawPath),"مسار الملف مطلوب.");
  Rules.Require(content!=null&&content.Length<=32768&&!content.Contains('\0'),"حجم الملف يتجاوز 32KiB أو يحتوي محارف غير صالحة.");
  var path=PathOf(rawPath.Trim(),state.Cwd,e.Engine);
  Write(state,path,content!,false);
  Rules.Require(state.Files.Count<=256&&state.Files.Sum(f=>f.Content.Length)<=220000,"تجاوزت حدود ملفات الجلسة الافتراضية.");
  var bytes=Encoding.UTF8.GetByteCount(content!);
  state.Transcript.Add(new(){Input="",Prompt="",Output=$"[ Saved {DisplayPath(path,e.Engine)} ({bytes} bytes) ]"});
  while(state.Transcript.Count>80||state.Transcript.Sum(t=>t.Input.Length+t.Output.Length)>64000)state.Transcript.RemoveAt(0);
  return(path,bytes);
 }
 public static string Execute(SimEnvironment e,SimState state,string input){
  Rules.Require(input.Length is >0 and <=2000&&!input.Any(c=>char.IsControl(c)&&c!='\t'),"الأمر من1إلى2000 محرف دون محارف تحكم.");
  var before=Json.Write(state);var prompt=Prompt(e,state);string result;
  try {
   var tokens=Tokenize(input);Rules.Require(tokens.Count>0,"اكتب أمرًا.");
   var pipes=tokens.Select((t,i)=>(t,i)).Where(x=>x.t=="|").Select(x=>x.i).ToList();Rules.Require(pipes.Count<=4,"الحد 4 أنابيب في الأمر.");
   var redir=tokens.FindIndex(t=>t is ">" or ">>");Rules.Require(e.Engine!="Router"||redir<0&&pipes.Count==0,"تحويل الملفات والأنابيب غير مدعومين في طرفية الراوتر.");string? output=null;bool append=false;
   if(redir>=0){Rules.Require(redir==tokens.Count-2&&!tokens.Take(redir).Any(t=>t is ">" or ">>"),"صيغة التحويل: command > file");output=PathOf(tokens[^1],state.Cwd,e.Engine);append=tokens[redir]==">>";tokens=tokens.Take(redir).ToList();}
   var stages=new List<List<string>>();var stage=new List<string>();foreach(var t in tokens){if(t=="|"){stages.Add(stage);stage=[];}else stage.Add(t);}stages.Add(stage);
   string? piped=null;foreach(var args in stages){Rules.Require(args.Count>0,"أمر فارغ في الأنبوب.");var raw=args[0];var allowed=e.Engine==CustomEngine.Key?SimRules.Commands(e):e.Commands.ToArray();
   var allowCheck=allowed.Contains(raw,StringComparer.OrdinalIgnoreCase);
   if(!allowCheck&&raw.Equals("sudo",StringComparison.OrdinalIgnoreCase)&&allowed.Contains("sudo",StringComparer.OrdinalIgnoreCase))allowCheck=true;
   Rules.Require(allowCheck,"الأمر غير مدعوم في هذا السيناريو. استخدم help.","SIM_COMMAND_UNSUPPORTED");
   var cmd=Alias(raw);
   if(piped!=null)Rules.Require(cmd is "grep" or "findstr" or "head" or "tail" or "wc" or "sort" or "uniq" or "cut" or "nl" or "tac" or "tee" or "base64" or "md5sum" or "sha256sum" or "strings" or "more" or "less","الأمر لا يقبل أنبوبًا (المدعومة: grep/findstr/head/tail/wc/sort/uniq/cut/nl/tac/tee/base64/md5sum/sha256sum/strings/more/less).");
   piped=SimulationAdapters.Require(e.Engine).ExecuteCommand(e,state,cmd,args.Skip(1).ToList(),piped);}
   result=piped??"";if(output!=null){Write(state,output,result+(result.EndsWith('\n')?"":"\n"),append);result="";}
   Rules.Require(state.Files.Count<=256&&state.Files.Sum(f=>f.Content.Length)<=220000,"تجاوزت حدود ملفات الجلسة الافتراضية.");
  }catch(DomainError ex){var old=Json.Read<SimState>(before);state.Files=old.Files;state.Cwd=old.Cwd;state.PreviousCwd=old.PreviousCwd;state.Env=old.Env;state.Devices=old.Devices;state.Device=old.Device;state.Mode=old.Mode;state.Interface=old.Interface;result="✕ "+ex.Message;}
  if(result.Length>12000)result=result[..12000]+"\n… تم اختصار المخرجات.";
  if(Alias(input.Trim()) is "clear" or "cls")state.Transcript.Clear();else state.Transcript.Add(new(){Input=input,Prompt=prompt,Output=result});
  while(state.Transcript.Count>80||state.Transcript.Sum(t=>t.Input.Length+t.Output.Length)>64000)state.Transcript.RemoveAt(0);
  return result;
 }
 static string HumanBytes(int n)=>n>=1024?$"{n/1024.0:0.#}K":n.ToString();
 static void BuildTree(SimState s,string path,string prefix,string linePrefix,bool root,StringBuilder sb){
  var name=root?path:path.Split('/').Last()+"/";
  sb.AppendLine(linePrefix+name);
  var dirPrefix=path=="/"?"/":path+"/";
  var children=s.Files.Where(x=>x.Path.StartsWith(dirPrefix)&&x.Path!=path&&!x.Path[dirPrefix.Length..].Contains('/')).OrderBy(x=>x.Path).ToList();
  for(int i=0;i<children.Count;i++){
   var c=children[i];var last=i==children.Count-1;var branch=last?"└── ":"├── ";var childPrefix=prefix+(last?"    ":"│   ");
   if(c.Directory)BuildTree(s,c.Path,childPrefix,prefix+branch,false,sb);
   else sb.AppendLine(prefix+branch+c.Path[dirPrefix.Length..]);
  }
 }
 static string HexHash(string data,bool sha256){
  var bytes=Encoding.UTF8.GetBytes(data);
  var hash=sha256?System.Security.Cryptography.SHA256.HashData(bytes):System.Security.Cryptography.MD5.HashData(bytes);
  return Convert.ToHexString(hash).ToLowerInvariant();
 }
 static string ApplyChmod(string current,string mode){
  if(Regex.IsMatch(mode,"^[0-7]{3}$"))return mode;
  var m=Regex.Match(mode,"^([ugoa]*)([+-=])([rwx]+)$");
  Rules.Require(m.Success,"استخدم مثل chmod 644 file أو chmod +x file");
  int mask=0;if(m.Groups[3].Value.Contains('r'))mask|=4;if(m.Groups[3].Value.Contains('w'))mask|=2;if(m.Groups[3].Value.Contains('x'))mask|=1;
  var who=m.Groups[1].Value;if(who.Length==0)who="a";
  int u=current[0]-'0',g=current[1]-'0',o=current[2]-'0';
  int Op(int cur)=>m.Groups[2].Value switch{"+"=>cur|mask,"-"=>cur&~mask,_=>mask};
  if(who.Contains('a')||who.Contains('u'))u=Op(u);
  if(who.Contains('a')||who.Contains('g'))g=Op(g);
  if(who.Contains('a')||who.Contains('o'))o=Op(o);
  return $"{u}{g}{o}";
 }
 static string RenderLs(SimEnvironment e,SimState s,string path,bool all,bool longView,bool human,bool recursive){
  var f=FileAt(s,path);Rules.Require(f!=null,"Path not found: "+path);
  if(!f!.Directory)return path.Split('/').Last();
  var prefix=path=="/"?"/":path+"/";
  var entries=s.Files.Where(x=>x.Path.StartsWith(prefix)&&x.Path!=path&&!x.Path[prefix.Length..].Contains('/')&&(all||!x.Path[prefix.Length..].StartsWith('.'))).OrderBy(x=>x.Path).ToList();
  var sb=new StringBuilder();
  if(recursive)sb.AppendLine(DisplayPath(path,e.Engine)+":");
  foreach(var x in entries){
   var name=x.Path[prefix.Length..]+(x.Directory?"/":"");
   if(longView){var size=human?HumanBytes(x.Content.Length):x.Content.Length.ToString();sb.AppendLine($"{(x.Directory?"d":"-")}{Permissions(x.Permissions)}  {e.Username,-10} {size,6}  {name}");}
   else sb.AppendLine(name);
  }
  if(recursive){
   foreach(var d in entries.Where(x=>x.Directory)){sb.AppendLine();sb.Append(RenderLs(e,s,d.Path,all,longView,human,true));}
  }
  return sb.ToString().TrimEnd('\n');
 }
 internal static string ExecuteFiles(SimEnvironment e,SimState s,string cmd,List<string> args,string? piped){
  string P(string p)=>PathOf(p,s.Cwd,e.Engine);var non=args.Where(a=>!a.StartsWith('-')).ToList();string Need(int i){Rules.Require(non.Count>i,"Missing argument.");return non[i];}
  bool HasFlag(char ch)=>args.Any(a=>a.StartsWith('-')&&!a.StartsWith("--")&&a.Skip(1).Contains(ch));
  switch(cmd){
   case "help":return "Supported commands (isolated simulation):\n"+string.Join("  ",e.Commands)+"\nInteractive editors: nano / vi / vim (Linux/Kali) · notepad / edit (Windows)\nSupports quotes, cd -, > / >>, and pipes (grep/head/tail/wc/sort/uniq/cut/nl/tac/tee/base64/md5sum/sha256sum/strings).";
   case "pwd":return DisplayPath(s.Cwd,e.Engine);
   case "whoami":return e.Username;
   case "id":return $"uid=1000({e.Username}) gid=1000({e.Username}) groups=1000({e.Username})";
   case "groups":return e.Username;
   case "uname":return HasFlag('a')?"Linux "+e.Hostname+" 6.6.0-rayat-amd64 #1 SMP SIMULATED x86_64 GNU/Linux":HasFlag('r')?"6.6.0-rayat-amd64":HasFlag('n')?e.Hostname:"Linux";
   case "ver":return "RayatSecure Windows educational simulation [engine 1]";
   case "systeminfo":return $"Host Name:      {e.Hostname}\nOS Name:        RayatSecure Simulated Windows 11\nOS Version:     10.0.22631 (Simulated)\nUser Name:      {e.Username}\nCurrent Path:   {DisplayPath(s.Cwd,e.Engine)}";
   case "date":return DateTime.UtcNow.ToString("ddd MMM dd HH:mm:ss 'UTC' yyyy");
   case "hostname":return e.Hostname;
   case "env":case "export":{
    if(cmd=="export"&&non.Count>0){
     foreach(var item in non){var eq=item.IndexOf('=');Rules.Require(eq>0&&Regex.IsMatch(item[..eq],"^[A-Za-z_][A-Za-z0-9_]*$"),"صيغة export: KEY=VALUE");Rules.Require(s.Env.Count<32||s.Env.ContainsKey(item[..eq]),"حد متغيرات الجلسة 32.");s.Env[item[..eq]]=item[(eq+1)..];}
     return "";
    }
    var baseEnv=new Dictionary<string,string>{["USER"]=e.Username,["HOME"]=e.Engine=="Windows"?"C:\\Users\\Student":"/home/student",["PWD"]=DisplayPath(s.Cwd,e.Engine),["HOSTNAME"]=e.Hostname,["SHELL"]="/bin/bash",["TERM"]="xterm-256color"};
    foreach(var kv in s.Env)baseEnv[kv.Key]=kv.Value;
    return string.Join('\n',baseEnv.Select(kv=>$"{kv.Key}={kv.Value}"));
   }
   case "which":{var q=Need(0);return e.Commands.Contains(q,StringComparer.OrdinalIgnoreCase)?$"/usr/bin/{q}":$"which: no {q} in (/usr/local/bin:/usr/bin:/bin)";}
   case "man":{var q=Need(0);return e.Commands.Contains(q,StringComparer.OrdinalIgnoreCase)?$"{q.ToUpperInvariant()}(1) — RayatSecure Simulated Manual\nUse '{q}' inside this isolated terminal. Editors: nano / vi / vim. Type 'help' for full command list.":$"No manual entry for {q}";}
   case "ps":case "tasklist":return e.Engine=="Windows"?"Image Name                 PID   Mem Usage\nsystem                       4   12,400 K\npowershell.exe            1042   48,200 K":"  PID TTY          TIME CMD\n    1 ?        00:00:00 init\n  102 pts/0    00:00:00 bash\n  148 pts/0    00:00:00 ps";
   case "ss":case "netstat":return "Proto Local Address           Foreign Address         State\ntcp   127.0.0.1:22            0.0.0.0:*               LISTEN\ntcp   127.0.0.1:80            0.0.0.0:*               LISTEN\n(simulated isolated loopback view)";
   case "ip":case "ifconfig":case "ipconfig":case "get-netipaddress":return e.Engine=="Windows"?cmd=="get-netipaddress"?"InterfaceAlias : Simulated0\nIPAddress      : 10.10.0.10\nPrefixLength   : 24\nAddressFamily  : IPv4\n(simulated isolated interface)":$"Windows IP Configuration\n\nEthernet adapter Simulated0:\n   IPv4 Address. . . . . . . . . . . : 10.10.0.10\n   Subnet Mask . . . . . . . . . . . : 255.255.255.0\n   Default Gateway . . . . . . . . . : 10.10.0.1":$"eth0: flags=4163<UP,BROADCAST,RUNNING,MULTICAST>  mtu 1500\n        inet 10.10.0.10  netmask 255.255.255.0  broadcast 10.10.0.255\nlo: flags=73<UP,LOOPBACK,RUNNING>  mtu 65536\n        inet 127.0.0.1  netmask 255.0.0.0\n(simulated isolated interface)";
   case "ping":return $"PING {non.FirstOrDefault()??"127.0.0.1"} (isolated simulation)\nReply from {non.FirstOrDefault()??"127.0.0.1"}: bytes=32 time<1ms TTL=64\nPackets: Sent = 1, Received = 1, Lost = 0 (0% loss) [no external network]";
   case "nmap":return $"Starting Nmap 7.94 (simulated isolated lab)\nNmap scan report for {non.LastOrDefault()??"127.0.0.1"}\nHost is up (0.0004s latency).\nPORT   STATE SERVICE\n22/tcp open  ssh\n80/tcp open  http\nNmap done: 1 IP address (1 host up) [offline simulation]";
   case "traceroute":return $"traceroute to {non.FirstOrDefault()??"127.0.0.1"} (simulated isolated lab), 30 hops max\n 1  gateway (10.10.0.1)  0.42 ms\n 2  {non.FirstOrDefault()??"127.0.0.1"}  0.88 ms [offline simulation]";
   case "dig":case "nslookup":{var host=non.FirstOrDefault()??"lab.local";return $"Server: 10.10.0.1\nAddress: 10.10.0.1#53\n\nName: {host}\nAddress: 10.10.0.10 [offline simulation]";}
   case "arp":return "Address        HWtype  HWaddress           Iface\n10.10.0.1      ether   02:00:00:00:00:01   eth0 [simulated]";
   case "route":return "Kernel IP routing table\nDestination     Gateway         Genmask         Iface\n0.0.0.0         10.10.0.1       0.0.0.0         eth0\n10.10.0.0       0.0.0.0         255.255.255.0   eth0 [simulated]";
   case "df":return "Filesystem      Size  Used Avail Use% Mounted on\n/dev/sim0        20G  3.2G   17G  16% /";
   case "free":return "               total        used        free\nMem:           2048M        512M       1536M (simulated)";
   case "uptime":return " 12:00:00 up 1 day,  2:14,  1 user,  load average: 0.08, 0.05, 0.01 (simulated)";
   case "curl":case "wget":return "الاتصال الخارجي معطّل في البيئة التعليمية المعزولة (offline simulation).";
   case "sudo":return args.Count==0?"usage: sudo <command>":ExecuteFiles(e,s,Alias(args[0]),args.Skip(1).ToList(),piped);
   case "clear":case "cls":case "exit":return "";
   case "history":return string.Join('\n',s.Transcript.Where(t=>t.Input.Length>0).Select((t,i)=>$"{i+1}  {t.Input}"));
   case "cd":{
    string p;
    if(args.Count==0||args[0]=="~")p=e.Engine=="Windows"?"/users/student":"/home/student";
    else if(args[0]=="-"){p=string.IsNullOrEmpty(s.PreviousCwd)?s.Cwd:s.PreviousCwd;}
    else p=P(args[0]);
    Rules.Require(FileAt(s,p)?.Directory==true,"Directory not found: "+p);
    var old=s.Cwd;s.Cwd=p;if(old!=p)s.PreviousCwd=old;
    return args.Count>0&&args[0]=="-"?DisplayPath(s.Cwd,e.Engine):"";
   }
   case "ls":case "ll":case "dir":{
    var path=P(non.FirstOrDefault()??".");
    return RenderLs(e,s,path,HasFlag('a')||cmd is "dir" or "ll",HasFlag('l')||cmd is "dir" or "ll",HasFlag('h'),HasFlag('R'));
   }
   case "tree":{var root=P(non.FirstOrDefault()??".");Rules.Require(FileAt(s,root)?.Directory==true,"Directory not found.");var sb=new StringBuilder();BuildTree(s,root,"","",true,sb);return sb.ToString().TrimEnd('\n');}
   case "stat":{var p=P(Need(0));var f=FileAt(s,p);Rules.Require(f!=null,"File not found: "+p);return $"  File: {DisplayPath(p,e.Engine)}\n  Size: {Encoding.UTF8.GetByteCount(f!.Content)}\tType: {(f.Directory?"directory":"regular file")}\nAccess: ({f.Permissions}/{(f.Directory?"d":"-")}{Permissions(f.Permissions)})   Uid: (1000/{e.Username})";}
   case "file":{var p=P(Need(0));var f=FileAt(s,p);Rules.Require(f!=null,"File not found: "+p);return $"{DisplayPath(p,e.Engine)}: {(f!.Directory?"directory":f.Content.Length==0?"empty":"UTF-8 Unicode text")}";}
   case "cat":case "type":case "more":case "less":return piped??string.Join('\n',non.Select(p=>Read(s,P(p))));
   case "tac":{var data=piped??Read(s,P(Need(0)));return string.Join('\n',data.TrimEnd('\n').Split('\n').Reverse());}
   case "nl":{var data=piped??Read(s,P(Need(0)));return string.Join('\n',data.TrimEnd('\n').Split('\n').Select((l,i)=>$"{i+1,6}\t{l}"));}
   case "mkdir":{foreach(var name in non){var p=P(name);Rules.Require(FileAt(s,p)==null,"Already exists.");if(args.Contains("-p"))Parents(s,p);else {var parent=p[..p.LastIndexOf('/')];Rules.Require(FileAt(s,parent==""?"/":parent)?.Directory==true,"Parent directory not found.");}s.Files.Add(new(){Path=p,Directory=true,Permissions="755"});}Rules.Require(non.Count>0,"Directory name required.");return "";}
   case "touch":{foreach(var name in non){var p=P(name);if(FileAt(s,p)==null)Write(s,p,"");}Rules.Require(non.Count>0,"File name required.");return "";}
   case "echo":case "printf":{
    var noNl=HasFlag('n');var interp=HasFlag('e');
    var text=string.Join(' ',args.Where(a=>!(a is "-n" or "-e" or "-ne" or "-en")));
    if(interp||cmd=="printf")text=text.Replace("\\n","\n").Replace("\\t","\t").Replace("\\\\","\\");
    return noNl?text:text;
   }
   case "tee":{var app=HasFlag('a');var data=piped??"";foreach(var target in non)Write(s,P(target),data+(data.EndsWith('\n')||data.Length==0?"":"\n"),app);return data;}
   case "set-content":case "add-content":{var app=cmd=="add-content";var pidx=args.FindIndex(a=>a.Equals("-Path",StringComparison.OrdinalIgnoreCase));var vidx=args.FindIndex(a=>a.Equals("-Value",StringComparison.OrdinalIgnoreCase));if(pidx>=0&&vidx>=0){Rules.Require(pidx+1<args.Count&&vidx+1<args.Count,"Set-Content -Path file -Value text");Write(s,P(args[pidx+1]),args[vidx+1]+"\n",app);}else Write(s,P(Need(0)),string.Join(' ',non.Skip(1))+"\n",app);return "";}
   case "new-item":{var idx=args.FindIndex(a=>a.Equals("-Path",StringComparison.OrdinalIgnoreCase));var p=P(idx>=0&&idx+1<args.Count?args[idx+1]:Need(0));if(args.Any(a=>a.Equals("Directory",StringComparison.OrdinalIgnoreCase))){Rules.Require(FileAt(s,p)==null,"Already exists.");Parents(s,p);s.Files.Add(new(){Path=p,Directory=true,Permissions="755"});}else Write(s,p,"");return DisplayPath(p,e.Engine);}
   case "test-path":return FileAt(s,P(Need(0)))!=null?"True":"False";
   case "cp":case "copy":case "mv":case "move":{
    var src=P(Need(0));var target=P(Need(1));var f=FileAt(s,src);Rules.Require(f!=null,"Source not found: "+src);
    if(f!.Directory){
     Rules.Require(HasFlag('r')||HasFlag('R')||cmd is "mv" or "move","cp: omitting directory (use cp -r).");
     Rules.Require(target!=src&&!target.StartsWith(src+"/"),"Cannot copy/move directory into itself.");
     var prefix=src+"/";var items=s.Files.Where(x=>x.Path==src||x.Path.StartsWith(prefix)).OrderBy(x=>x.Path.Length).ToList();
     foreach(var item in items){
      var dest=target+item.Path[src.Length..];
      if(item.Directory){if(FileAt(s,dest)==null)s.Files.Add(new(){Path=dest,Directory=true,Permissions=item.Permissions});}
      else {Write(s,dest,item.Content);FileAt(s,dest)!.Permissions=item.Permissions;}
     }
     if(cmd is "mv" or "move"){foreach(var item in items)s.Files.Remove(item);}
     return "";
    }
    if(FileAt(s,target)?.Directory==true)target=target.TrimEnd('/')+"/"+src.Split('/').Last();Write(s,target,Read(s,src));FileAt(s,target)!.Permissions=f.Permissions;if(cmd is "mv" or "move"&&target!=src)s.Files.Remove(f);return "";
   }
   case "rm":case "del":case "rmdir":{
    var path=P(Need(0));Rules.Require(path!="/"&&path!=s.Cwd&&!s.Cwd.StartsWith(path+"/"),"Cannot remove root or current directory.");var f=FileAt(s,path);Rules.Require(f!=null,"File not found.");var children=s.Files.Where(x=>x.Path.StartsWith(path+"/")).ToList();Rules.Require(children.Count==0||args.Any(a=>a is "-r" or "-rf" or "-fr" or "/s"),"Directory not empty; use -r.");foreach(var child in children)s.Files.Remove(child);s.Files.Remove(f!);return "";
   }
   case "chmod":{var mode=Need(0);var f=FileAt(s,P(Need(1)));Rules.Require(f!=null,"File not found.");f!.Permissions=ApplyChmod(f.Permissions,mode);return "";}
   case "find":{var root=P(non.FirstOrDefault()??".");var ni=args.IndexOf("-name");var ti=args.IndexOf("-type");var pattern=ni>=0&&ni+1<args.Count?args[ni+1]:"*";var ftype=ti>=0&&ti+1<args.Count?args[ti+1]:"";return string.Join('\n',s.Files.Where(f=>(f.Path==root||f.Path.StartsWith(root=="/"?"/":root+"/"))&&(ftype==""||(ftype=="d"&&f.Directory)||(ftype=="f"&&!f.Directory))&&Glob(f.Path.Split('/').Last(),pattern)).OrderBy(f=>f.Path).Select(f=>DisplayPath(f.Path,e.Engine)));}
   case "grep":case "findstr":{
    var needle=Need(0);var insensitive=HasFlag('i')||args.Contains("/i");var invert=HasFlag('v');var countOnly=HasFlag('c');var showLine=HasFlag('n');var recursive=HasFlag('r')||HasFlag('R');
    if(piped==null&&recursive&&non.Count>1){
     var root=P(non[1]);var matches=new List<string>();
     foreach(var f in s.Files.Where(x=>!x.Directory&&(x.Path==root||x.Path.StartsWith(root=="/"?"/":root+"/"))).OrderBy(x=>x.Path)){
      var lines=f.Content.Split('\n');
      for(int i=0;i<lines.Length;i++){var hit=lines[i].Contains(needle,insensitive?StringComparison.OrdinalIgnoreCase:StringComparison.Ordinal);if(invert?!hit:hit)matches.Add(showLine?$"{DisplayPath(f.Path,e.Engine)}:{i+1}:{lines[i]}":$"{DisplayPath(f.Path,e.Engine)}:{lines[i]}");}
     }
     return countOnly?matches.Count.ToString():string.Join('\n',matches);
    }
    var data=piped??string.Join('\n',non.Skip(1).Select(p=>Read(s,P(p))));Rules.Require(piped!=null||non.Count>1,"grep pattern file");
    var found=data.Split('\n').Select((line,i)=>(line,i)).Where(x=>{var hit=x.line.Contains(needle,insensitive?StringComparison.OrdinalIgnoreCase:StringComparison.Ordinal);return invert?!hit:hit;}).ToList();
    return countOnly?found.Count.ToString():string.Join('\n',found.Select(x=>showLine?$"{x.i+1}:{x.line}":x.line));
   }
   case "sort":{var data=piped??Read(s,P(Need(0)));var lines=data.TrimEnd('\n').Split('\n');IEnumerable<string> q=HasFlag('n')?lines.OrderBy(l=>double.TryParse(l.Trim(),out var v)?v:double.MaxValue):lines.OrderBy(l=>l,StringComparer.Ordinal);if(HasFlag('u'))q=q.Distinct(StringComparer.Ordinal);if(HasFlag('r'))q=q.Reverse();return string.Join('\n',q);}
   case "uniq":{var data=piped??Read(s,P(Need(0)));var lines=data.TrimEnd('\n').Split('\n');var outLines=new List<string>();var count=HasFlag('c');for(int i=0;i<lines.Length;){int j=i+1;while(j<lines.Length&&lines[j]==lines[i])j++;outLines.Add(count?$"{j-i,7} {lines[i]}":lines[i]);i=j;}return string.Join('\n',outLines);}
   case "cut":{var di=args.IndexOf("-d");var fi=args.IndexOf("-f");var delim=di>=0&&di+1<args.Count?args[di+1]:"\t";var field=fi>=0&&fi+1<args.Count&&int.TryParse(args[fi+1],out var fv)&&fv>0?fv:1;var skipNames=new HashSet<int>();if(di>=0)skipNames.Add(di+1);if(fi>=0)skipNames.Add(fi+1);var files=args.Where((a,i)=>!a.StartsWith('-')&&!skipNames.Contains(i)).ToList();var data=piped??Read(s,P(files.LastOrDefault()??""));return string.Join('\n',data.TrimEnd('\n').Split('\n').Select(l=>{var parts=l.Split(delim);return field<=parts.Length?parts[field-1]:"";}));}
   case "base64":{var decode=HasFlag('d');var data=piped??Read(s,P(Need(0)));if(decode){try{return Encoding.UTF8.GetString(Convert.FromBase64String(data.Trim()));}catch{throw new DomainError("SIM_INPUT_INVALID","بيانات base64 غير صالحة.");}}return Convert.ToBase64String(Encoding.UTF8.GetBytes(data));}
   case "md5sum":case "sha256sum":{var sha=cmd=="sha256sum";if(piped!=null)return $"{HexHash(piped,sha)}  -";var p=P(Need(0));return $"{HexHash(Read(s,p),sha)}  {non[0]}";}
   case "strings":{var data=piped??Read(s,P(Need(0)));return string.Join('\n',Regex.Matches(data,@"[ -~]{4,}").Select(m=>m.Value));}
   case "head":case "tail":{var n=10;var ni=args.IndexOf("-n");if(ni>=0){Rules.Require(ni+1<args.Count&&int.TryParse(args[ni+1],out n)&&n is >=0 and <=500,"-n must be 0–500");}var names=args.Where((a,i)=>!a.StartsWith('-')&&(ni<0||i!=ni+1)).ToList();var data=piped??Read(s,P(names.LastOrDefault()??""));var lines=data.TrimEnd('\n').Split('\n');return string.Join('\n',cmd=="head"?lines.Take(n):lines.TakeLast(n));}
   case "wc":{var data=piped??Read(s,P(Need(0)));return HasFlag('l')?data.Count(c=>c=='\n').ToString():HasFlag('w')?data.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries).Length.ToString():HasFlag('c')?Encoding.UTF8.GetByteCount(data).ToString():$"{data.Count(c=>c=='\n')} {data.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries).Length} {Encoding.UTF8.GetByteCount(data)}";}
   case "nano":case "vi":case "vim":case "notepad":case "edit":return "افتح الملف في المحرر التفاعلي داخل الطرفية باستخدام الصيغة: "+cmd+" <filename>";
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
    if(text.Equals("ip route",StringComparison.OrdinalIgnoreCase)){var routes=d.Interfaces.Where(p=>p.Up&&p.Address!="").Select(p=>$"C {p.Address} directly connected, {p.Name}").Concat(d.Routes.Select(r=>$"S {r.Destination} via {r.NextHop}")).ToList();return routes.Count>0?string.Join('\n',routes):"Gateway of last resort is not set\n(no active or static routes configured)";}
    if(text.Equals("version",StringComparison.OrdinalIgnoreCase))return $"RayatSecure IOS Software (Simulated), Version 17.4\nRouter {d.Name} uptime is 1 day, 4 hours";
    if(text.Equals("cdp neighbors",StringComparison.OrdinalIgnoreCase))return "Device ID    Local Intrfce    Port ID\n"+string.Join('\n',e.Links.Where(l=>l.From==d.Name||l.To==d.Name).Select(l=>l.From==d.Name?$"{l.To,-12} {l.FromPort,-16} {l.ToPort}":$"{l.From,-12} {l.ToPort,-16} {l.FromPort}"));
    if(text.Equals("vlan brief",StringComparison.OrdinalIgnoreCase))return "VLAN Name                             Status\n1    default                          active";
    throw new DomainError("SIM_COMMAND_UNSUPPORTED","show ip interface brief / show running-config / show ip route / show version / show cdp neighbors");
   }
   case "do":{Rules.Require(args.Count>0,"Usage: do show ...");return ExecuteRouter(e,s,args[0].ToLowerInvariant(),args.Skip(1).ToList());}
   case "write":case "copy":return "Building configuration...\n[OK] (simulated startup-config)";
   case "traceroute":Rules.Require(SimRules.Ipv4(text),"traceroute requires an IPv4 address.");return Reachable(e,s,d.Name,text)?$" 1 {text} 1 msec 1 msec 1 msec [simulated]":" 1 * * * [unreachable]";
   case "ping":Rules.Require(SimRules.Ipv4(text),"ping requires an IPv4 address.");return Reachable(e,s,d.Name,text)?"!!!!!\nSuccess rate is 100 percent (5/5) [simulated IPv4]":".....\nSuccess rate is 0 percent (0/5) [simulated IPv4]";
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
