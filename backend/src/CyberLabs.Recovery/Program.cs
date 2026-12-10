using System.Text;
using System.Text.Json;
using CyberLabs.Backup;
Console.InputEncoding=new UTF8Encoding(false);
try{
 if(args.Length==0){Console.WriteLine("Modes: verify | test | restore. Start RECOVERY-CENTER.cmd for guided use. Passwords arrive through stdin, never command arguments.");return 0;}
 var o=new Dictionary<string,string>();for(int i=1;i<args.Length;i+=2){if(i+1>=args.Length||!args[i].StartsWith("--")||!o.TryAdd(args[i],args[i+1]))throw new ArgumentException();}
 string Get(string k)=>o.TryGetValue(k,out var v)?v:throw new ArgumentException("Missing "+k);
 if(args[0]=="self-test"){using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(2));Console.WriteLine(await ToolSelfTest.Run(Get("--root"),Get("--rar"),timeout.Token));Console.WriteLine("Native tool checks passed; no database was contacted or changed.");return 0;}
 if(args[0] is "test" or "restore"&&Get("--confirm")!="NEW_DATABASE")throw new InvalidOperationException("Explicit new database consent is required.");
 var inner=await Console.In.ReadLineAsync()??"";var prefix=await Console.In.ReadLineAsync()??"";var pgPassword=await Console.In.ReadLineAsync()??"";var supportLine=await Console.In.ReadLineAsync();var supplements=string.IsNullOrWhiteSpace(supportLine)?null:JsonSerializer.Deserialize<List<SupplementArchive>>(supportLine);
 using var cancellation=new CancellationTokenSource(TimeSpan.FromHours(6));
 var r=await RecoveryEngine.Run(args[0],Get("--root"),Get("--archive"),inner,prefix,Get("--rar"),o.GetValueOrDefault("--pg-bin",""),o.GetValueOrDefault("--pg-user","postgres"),int.Parse(o.GetValueOrDefault("--pg-port","5432")),pgPassword,o.GetValueOrDefault("--stamp"),cancellation.Token,supplements);
 Console.WriteLine(JsonSerializer.Serialize(r,new JsonSerializerOptions{WriteIndented=true}));if(args[0]=="verify"&&!r.Complete&&o.GetValueOrDefault("--require-complete")=="YES"){Console.Error.WriteLine("Complete backup required; no database was contacted.");return 2;}Console.WriteLine(args[0]=="verify"?(r.Complete?"Verified and complete for the selected snapshot; no database connection was made.":"PARTIAL BACKUP: archive is valid, but required files are missing. Supply matching supporting archives; no complete restore is approved."):args[0]=="test"?"Isolated restore test passed. Existing application settings are unchanged. NEW test data is retained; no automatic database deletion.":"Restored into a NEW database and storage. Start START-LOCAL.cmd from this folder; do not run SETUP.");return 0;
}catch(IncompleteBackupException e){Console.Error.WriteLine("RESTORE BLOCKED: "+e.Message+". No database connection or creation was attempted.");return 2;}catch(Exception e){Console.Error.WriteLine("Recovery failed safely ("+e.GetType().Name+"). No existing database was dropped or overwritten. If a NEW restore database was already created, its private recovery-status.json identifies it. Never use an untrusted archive.");return 1;}
