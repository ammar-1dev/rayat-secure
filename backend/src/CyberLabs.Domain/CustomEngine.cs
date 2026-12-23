using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
namespace CyberLabs.Domain;

/// <summary>
/// A command the author defines as DATA. The platform never executes it literally:
/// it matches a prefix and returns authored output. {argN} placeholders are substituted.
/// </summary>
public class SimCommand {
 public string Name {get;set;}="";
 /// <summary>Optional Arabic/English description shown by help.</summary>
 public string Description {get;set;}="";
 /// <summary>Fixed output returned for a match.</summary>
 public string Output {get;set;}="";
 /// <summary>Extra arguments required after the name (0 = name only).</summary>
 public int Arity {get;set;}
 /// <summary>Optional regex the arguments must satisfy.</summary>
 public string ArgPattern {get;set;}="";
 /// <summary>When true, the matching line is appended to the session transcript for monitoring.</summary>
 public bool Track {get;set;}=true;
 /// <summary>
 /// Arduino-style interaction. "Shell" (default) prints Output.
 /// "Compile" checks the accumulated sketch. "Upload" flashes the board.
 /// "Pin" sets a virtual pin. "Serial" appends to the serial monitor.
 /// </summary>
 public string Mode {get;set;}="Shell";
 /// <summary>Pin number for Mode=Pin.</summary>
 public int Pin {get;set;}
 /// <summary>Target pin value for Mode=Pin ("HIGH"/"LOW"/number).</summary>
 public string Value {get;set;}="";
 /// <summary>Required points before this command is accepted (0 = always).</summary>
 public decimal NeedPoints {get;set;}
}

/// <summary>A virtual component on the wiring diagram. Purely declarative.</summary>
public class SimComponent {
 public string Id {get;set;}="LED1";
 public string Type {get;set;}="LED";
 public int Pin {get;set;}
 public string Label {get;set;}="";
 /// <summary>Colour token used by the UI: red/green/blue/yellow/white/gray.</summary>
 public string Color {get;set;}="green";
 /// <summary>Runtime: the component is energised (also used for the authored initial state).</summary>
 public bool On {get;set;}
 /// <summary>Runtime: last written value (HIGH/LOW).</summary>
 public string Value {get;set;}="LOW";
}

/// <summary>An author-defined, per-student flag. Values are generated, never stored in the document.</summary>
public class SimFlag {
 public string Key {get;set;}="FLAG1";
 public string Title {get;set;}="الفلاغ الأول";
 public string Hint {get;set;}="";
 /// <summary>Where the flag value is planted inside the simulated filesystem.</summary>
 public string FilePath {get;set;}="/.vault/flag1.txt";
 /// <summary>Arduino: the flag is "burned" into the board and read with this serial command.</summary>
 public string SerialCommand {get;set;}="flag";
}

public static class CustomEngine {
 public const string Key="Custom";
 public static readonly string[] Builtins=["help","clear","cls","history"];

 /// <summary>
 /// Deterministic per-session flag. The session secret is the per-attempt base flag the platform
 /// already generates; re-deriving from it keeps every reset identical (Create runs again on Reset).
 /// </summary>
 public static string FlagValue(string secret,string key){
  var hex=Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret),Encoding.UTF8.GetBytes("custom-r1:"+key.ToUpperInvariant())))[..32].ToLowerInvariant();
  var open=secret.IndexOf('{');var prefix=open>0?secret[..open]:"RAYAT";
  return FlagStandard.IsValidPrefix(prefix)?FlagStandard.Compose(prefix,hex):"RAYAT{"+hex+"}";
 }

 /// <summary>Returns the flag value the student must find, for a given key ("" = the legacy single flag).</summary>
 /// <summary>
 /// Substitutes {{FLAGn}} / {{FLAG}} / {{KEY}} placeholders inside authored command output,
 /// so a flag planted in a command's text is revealed as the student's own per-attempt value.
 /// </summary>
 public static string Fill(SimState s,string text){
  if(string.IsNullOrEmpty(text)||!text.Contains("{{"))return text;
  foreach(var kv in s.Flags)text=text.Replace("{{"+kv.Key+"}}",kv.Value,StringComparison.OrdinalIgnoreCase);
  return text.Replace("{{FLAG}}",s.Flag,StringComparison.OrdinalIgnoreCase);
 }

 public static string Resolve(SimState s,string key){
  if(string.IsNullOrEmpty(key))return s.Flag;
  return s.Flags.TryGetValue(key.ToUpperInvariant(),out var v)?v:s.Flag;
 }

 public static string Execute(SimEnvironment e,SimState s,string cmd,List<string> args,string? piped){
  Rules.Require(piped==null,"الأنابيب غير مدعومة في المحرك المرن.");
  var lower=cmd.ToLowerInvariant();
  if(lower is "help"){
   var lines=e.Catalog.Select(c=>"  "+(c.Arity==0?c.Name:c.Name+" <arg>")+(c.Description.Length>0?"  —  "+c.Description:"")).ToList();
   return "الأوامر المتاحة في هذه المحاكاة ("+e.Catalog.Count+"):\n"+string.Join('\n',lines)+"\n  clear · history";
  }
  if(lower is "clear" or "cls")return "";
  if(lower is "history")return string.Join('\n',s.Transcript.Where(t=>t.Input.Length>0).Select((t,i)=>(i+1)+"  "+t.Input));
  var entry=e.Catalog.FirstOrDefault(c=>c.Name.Equals(cmd,StringComparison.OrdinalIgnoreCase))
    ?? throw new DomainError("SIM_COMMAND_UNSUPPORTED","الأمر غير مدعوم في هذه المحاكاة. استخدم help.");
  Rules.Require(args.Count==entry.Arity,"هذا الأمر يتطلب "+entry.Arity+" معاملًا.");
  if(entry.ArgPattern.Length>0&&args.Count>0){
   var joined=string.Join(' ',args);
   Rules.Require(Regex.IsMatch(joined,entry.ArgPattern,RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(50)),"معاملات الأمر لا تطابق الصيغة المطلوبة.");
  }
  var output=entry.Output;
  for(var i=0;i<args.Count;i++)output=output.Replace("{arg"+(i+1)+"}",args[i]);
  return Fill(s,output);
 }

 /// <summary>
 /// Submits one flag value. Returns the flag KEY that matched, or "" when nothing matched.
 /// Called once per Submit from the session endpoint; appends to Solved for idempotency.
 /// </summary>
 public static string Submit(SimEnvironment e,SimState s,string value){
  value=(value??"").Trim();
  s.SubmittedFlag=value;
  var flagGoals=e.Flags.Select(f=>f.Key).ToList();
  if(flagGoals.Count==0)flagGoals.Add("");
  foreach(var key in flagGoals){
   var expected=e.Flags.Count==0?s.Flag:Resolve(s,key);
   if(expected.Length>0&&string.Equals(value,expected,StringComparison.Ordinal)&&!s.Solved.Contains(key,StringComparer.OrdinalIgnoreCase)){
    s.Solved.Add(key.Length==0?"FLAG1":key);
    return key.Length==0?"FLAG1":key;
   }
  }
  return "";
 }

 public static bool EvaluateGoal(SimGoal g,SimEnvironment e,SimState s){
  if(g.Kind=="Flag"){
   var key=g.Flag.Length>0?g.Flag.ToUpperInvariant():(e.Flags.Count>0?e.Flags[0].Key:"");
   if(key.Length>0&&s.Solved.Contains(key,StringComparer.OrdinalIgnoreCase))return true;
   var expected=Resolve(s,key);
   return expected.Length>0&&string.Equals(s.SubmittedFlag,expected,StringComparison.Ordinal);
  }
  if(g.Kind=="CommandUsed")return s.Transcript.Any(t=>t.Input.Trim().Equals(g.Expected.Trim(),StringComparison.OrdinalIgnoreCase)||t.Input.Trim().StartsWith(g.Expected.Trim()+" ",StringComparison.OrdinalIgnoreCase));
  if(g.Kind=="CommandCount")return int.TryParse(g.Expected,out var n)&&s.Transcript.Count(t=>t.Input.Trim().Length>0)>=n;
  return false;
 }
}

/// <summary>
/// Arduino / ESP board model. Everything is virtual: no USB, no serial port, no compiler.
/// The author declares commands; the platform counts them, accumulates points and reveals the flag.
/// Per-student flags are injected by the platform and read via the serial command.
/// </summary>
public static class ArduinoEngine {
 public static readonly string[] Builtins=["help","clear","cls","history","new","sketch","pins"];

 /// <summary>
 /// Never lowers the accumulator: AwardFor already credited each command once.
 /// A Points goal (Kind=Points) can also top the accumulator up on its own.
 /// </summary>
 public static void Settle(SimEnvironment e,SimState s,SimActivity a){
  var fromGoals=a.App.Goals.Where(g=>g.Points>0&&CustomEngine.EvaluateGoal(g,e,s)).Sum(g=>g.Points);
  s.Earned=Math.Round(Math.Max(s.Earned,fromGoals),2);
  if(e.UnlockPoints<=0||s.Earned>=e.UnlockPoints)s.Unlocked=true;
 }

 /// <summary>Points a single command awards the first time it matches a Points goal.</summary>
 public static decimal AwardFor(SimGoal[] goals,SimEnvironment e,SimState s,string input){
  var trimmed=input.Trim();
  var goal=goals.FirstOrDefault(g=>!s.Awarded.Contains(g.Id)&&g.Kind=="CommandUsed"&&g.Points>0&&
     (trimmed.Equals(g.Expected.Trim(),StringComparison.OrdinalIgnoreCase)||trimmed.StartsWith(g.Expected.Trim()+" ",StringComparison.OrdinalIgnoreCase)));
  if(goal==null)return 0m;
  s.Awarded.Add(goal.Id);
  return goal.Points;
 }

 public static string Execute(SimEnvironment e,SimState s,string cmd,List<string> args,string? piped){
  Rules.Require(piped==null,"الأنابيب غير مدعومة في لوحة Arduino.");
  var lower=cmd.ToLowerInvariant();
  switch(lower){
   case "help":{
    var rows=e.Catalog.Select(c=>"  "+(c.Arity>0?c.Name+" <arg>":c.Name)+(c.Description.Length>0?"  —  "+c.Description:"")+(c.NeedPoints>0?"  · يتطلب "+c.NeedPoints+" نقطة":"")).ToList();
    var unlock=e.UnlockPoints>0?"\n\nالفلاغ يُفتح عند "+e.UnlockPoints+" نقطة · مجموع نقاطك الآن "+s.Earned+".":"";
    return "Arduino / ESP simulator — لوحة افتراضية، بلا USB أو مترجم حقيقي.\n"+string.Join('\n',rows)+"\n  new · sketch · pins · clear · history"+unlock;
   }
   case "clear":case "cls":return "";
   case "history":return string.Join('\n',s.Transcript.Where(x=>x.Input.Length>0).Select((x,i)=>(i+1)+"  "+x.Input));
   case "new":s.Sketch.Clear();s.Compiled=false;s.Uploaded=false;return "بداية سكتش جديد.";
   case "sketch":return s.Sketch.Count==0?"(السكتش فارغ)":string.Join('\n',s.Sketch.Select((l,i)=>(i+1).ToString().PadLeft(3)+" | "+l));
   case "pins":return string.Join('\n',(e.Components??[]).Select(c=>string.Format("D{0,-4} {1,-8} {2,-18} {3}",c.Pin,c.Type,c.Label,c.Color)))
     +(s.Components.Count==0?"":"\n"+string.Join('\n',s.Components.Select(c=>"  ● D"+c.Pin+" = "+c.Value)));
  }
  var entry=e.Catalog.FirstOrDefault(c=>c.Name.Equals(cmd,StringComparison.OrdinalIgnoreCase))
    ?? throw new DomainError("ARDUINO_COMMAND_UNKNOWN","أمر غير معروف في هذه اللوحة. استخدم help.");
  Rules.Require(s.Earned>=entry.NeedPoints,"هذا الأمر مغلق حتى تصل إلى "+entry.NeedPoints+" نقطة (لديك "+s.Earned+").");
  switch(entry.Mode){
   case "Compile":
    s.Sketch.AddRange(args.Count>0?args:[entry.Name]);
    s.Compiled=true;
    return "Compiling sketch...\n"+s.Sketch.Count+" lines · no errors.\n(تحقق افتراضي؛ لا مترجم حقيقي هنا)";
   case "Upload":
    Rules.Require(s.Compiled,"ارفع كودًا مُترجمًا أولًا (compile).");
    s.Uploaded=true;
    return "Uploading to ESP32-DEV...\nWriting flash 100%\nUpload complete.";
   case "Pin":{
    var target=s.Components.FirstOrDefault(c=>c.Pin==entry.Pin);
    Rules.Require(target!=null,"لا يوجد مكوّن على المنفذ D"+entry.Pin+".");
    target!.On=entry.Value.ToUpperInvariant() is "HIGH" or "1" or "ON";
    target.Value=entry.Value.ToUpperInvariant();
    return "D"+entry.Pin+" → "+target.Value;
   }
   case "Serial":
    return CustomEngine.Fill(s,entry.Output.Replace("{arg1}",args.Count>0?args[0]:"").Replace("{earned}",s.Earned.ToString("0.##")));
  }
  Rules.Require(args.Count==entry.Arity,"هذا الأمر يتطلب "+entry.Arity+" معاملًا.");
  if(entry.ArgPattern.Length>0&&args.Count>0)
   Rules.Require(Regex.IsMatch(string.Join(' ',args),entry.ArgPattern,RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(50)),"معاملات الأمر لا تطابق الصيغة المطلوبة.");
  var output=entry.Output;
  for(var i=0;i<args.Count;i++)output=output.Replace("{arg"+(i+1)+"}",args[i]);
  return CustomEngine.Fill(s,output.Replace("{earned}",s.Earned.ToString("0.##")));
 }

 /// <summary>Reads a per-student flag from the board's serial monitor once the threshold is met.</summary>
 public static string ReadFlag(SimEnvironment e,SimState s,string command){
  Rules.Require(e.UnlockPoints<=0||s.Unlocked,"الفلاغ مقفل. اجمع "+e.UnlockPoints+" نقطة (لديك "+s.Earned+").");
  var flag=e.Flags.FirstOrDefault(f=>f.SerialCommand.Equals(command,StringComparison.OrdinalIgnoreCase));
  Rules.Require(flag!=null,"لا يوجد فلاغ مرتبط بالأمر "+command+".");
  var key=flag!.Key.ToUpperInvariant();
  if(!s.Flags.TryGetValue(key,out var value)){value=s.Flag;s.Flags[key]=value;}
  return value;
 }

 public static bool EvaluateGoal(SimGoal g,SimEnvironment e,SimState s)=>g.Kind switch{
  "Compiled"=>s.Compiled,
  "Uploaded"=>s.Uploaded,
  "PinState"=>int.TryParse(g.Path,out var pin)&&s.Components.Any(c=>c.Pin==pin&&c.On==(g.Expected.Trim().ToUpperInvariant() is "HIGH" or "1" or "ON")),
  "SketchHas"=>s.Sketch.Any(l=>l.Contains(g.Expected,StringComparison.OrdinalIgnoreCase)),
  "Points"=>s.Earned>=(decimal.TryParse(g.Expected,out var n)?n:0m),
  _=>CustomEngine.EvaluateGoal(g,e,s)
 };
}
