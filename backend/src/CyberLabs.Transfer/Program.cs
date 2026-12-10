using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using CyberLabs.Transfer;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Microsoft.EntityFrameworkCore;

// أداة إدارية محلية/SSH فقط. لا يوجد endpoint لتنزيل قاعدة البيانات أو أسرارها.
Console.InputEncoding=new UTF8Encoding(false); // كلمة مرور PostgreSQL تصل من أنبوب PowerShell بترميز UTF-8.
return await Transfer.Run(args);
public static class Transfer
{
    static string stage="starting";
    public static async Task<int> Run(string[] args)
    {
        try
        {
            if(args.Length==0){Console.WriteLine("Commands: maintenance-on | maintenance-off | export | verify --archive FILE --identity KEY --root PROJECT | restore --archive FILE --identity KEY --root PROJECT --pg-user postgres --pg-port 5432 --confirm NEW_DATABASE");return 0;}
            var options=new Dictionary<string,string>(StringComparer.Ordinal);
            for(int i=1;i<args.Length;i+=2){if(i+1>=args.Length||!args[i].StartsWith("--")||!options.TryAdd(args[i],args[i+1]))throw new ArgumentException("Invalid options.");}
            if(args[0] is "restore" or "verify")await Restore(options,args[0]=="verify");
            else
            {
                var cfg=Config();if(!cfg.GetValue<bool>("Cloud:Enabled"))throw new InvalidOperationException("Cloud commands require the cloud environment. Local backups are configured from /owner/backups in 0.6.");
                var root=DeploymentSettings.DataRoot(cfg);var gate=new OperationGate(Path.Combine(root,"control"));
                if(args[0] is "maintenance-on" or "maintenance-off") { stage="changing maintenance";await gate.SetMaintenance(args[0]=="maintenance-on");Console.WriteLine(args[0]+": complete. Database and teaching files unchanged."); }
                else if(args[0]=="export")await Export(cfg,root,gate);
                else throw new ArgumentException("Unknown command.");
            }
            return 0;
        }
        catch(Exception e)
        {
            // لا نطبع سلاسل الاتصال أو SQL أو stderr الذي قد يحوي بيانات شخصية.
            Console.Error.WriteLine($"FAILED at {stage} ({e.GetType().Name}). No existing database was dropped. Check the guide; partial NEW restore resources, if created, were retained. Private work is not published.");return 1;
        }
    }
    static IConfigurationRoot Config()=>new ConfigurationBuilder().SetBasePath(Directory.GetCurrentDirectory()).AddJsonFile("appsettings.json",true).AddJsonFile("appsettings.Local.json",true).AddEnvironmentVariables().Build();
    static NpgsqlConnectionStringBuilder SourceConnection(IConfiguration c)=>DeploymentSettings.Connection(c);
    static string Tool(string name)
    {
        var variable=Environment.GetEnvironmentVariable(name=="age"?"TRANSFER_AGE":"TRANSFER_PG_BIN");
        if(name=="age"&&!string.IsNullOrEmpty(variable))return Path.GetFullPath(variable);
        if(name!="age"&&!string.IsNullOrEmpty(variable))return Path.Combine(variable,name+(OperatingSystem.IsWindows()?".exe":""));
        return name+(OperatingSystem.IsWindows()?".exe":"");
    }
    static async Task External(string name,IEnumerable<string> args,NpgsqlConnectionStringBuilder? cs=null)
    {
        var start=new ProcessStartInfo(Tool(name)){UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true};foreach(var arg in args)start.ArgumentList.Add(arg);
        if(cs!=null)
        {
            foreach(var key in start.Environment.Keys.Where(x=>x.StartsWith("PG",StringComparison.Ordinal)).ToList())start.Environment.Remove(key);
            start.Environment["PGHOST"]=cs.Host;start.Environment["PGPORT"]=cs.Port.ToString();start.Environment["PGUSER"]=cs.Username;start.Environment["PGDATABASE"]=cs.Database;start.Environment["PGPASSWORD"]=cs.Password;start.Environment["PGSSLMODE"]=cs.SslMode==SslMode.Disable?"disable":cs.SslMode==SslMode.VerifyFull?"verify-full":cs.SslMode==SslMode.Require?"require":"prefer";
        }
        using var proc=Process.Start(start)??throw new IOException("Tool did not start.");var output=proc.StandardOutput.ReadToEndAsync();var error=proc.StandardError.ReadToEndAsync();await proc.WaitForExitAsync();await output;await error;
        if(proc.ExitCode!=0)throw new IOException("External tool failed.");
    }
    static void PrivateDirectory(string path){Directory.CreateDirectory(path);if(!OperatingSystem.IsWindows())File.SetUnixFileMode(path,UnixFileMode.UserRead|UnixFileMode.UserWrite|UnixFileMode.UserExecute);}
    static string Secret()=>Convert.ToHexString(RandomNumberGenerator.GetBytes(48));
    static async Task<int> Major(NpgsqlConnectionStringBuilder cs){await using var c=new NpgsqlConnection(DeploymentSettings.WireConnection(cs));await c.OpenAsync();await using var cmd=new NpgsqlCommand("SHOW server_version_num",c);return int.Parse((string)(await cmd.ExecuteScalarAsync())!)/10000;}
    static async Task Export(IConfiguration cfg,string root,OperationGate gate)
    {
        stage="checking backup recipient and maintenance";
        var recipient=cfg["Backup:Recipient"]??"";if(!System.Text.RegularExpressions.Regex.IsMatch(recipient,"^age1[a-z0-9]{58}$"))throw new InvalidOperationException("Set the public age recipient, not a private key.");
        if(!gate.Maintenance)throw new InvalidOperationException("Enable maintenance first.");
        using var held=await gate.Exclusive();if(!gate.Maintenance)throw new InvalidOperationException("Maintenance ended.");
        stage="verifying installation identity";
        var cs=SourceConnection(cfg);
        var identity=DeploymentSettings.Identity(cfg,cs);
        var saved=JsonSerializer.Deserialize<CloudInstallationIdentity>(File.ReadAllText(Path.Combine(gate.Root!,"cloud-installation.json")))??throw new InvalidDataException();
        saved.RequireMatch(identity,true);
        var storage=Path.Combine(root,"storage");if(!Directory.Exists(storage))throw new DirectoryNotFoundException();
        var backups=Path.Combine(root,"backups");PrivateDirectory(backups);var work=Path.Combine(root,"work",Guid.NewGuid().ToString("N"));PrivateDirectory(work);
        var output=Path.Combine(backups,"CyberLabs-0.6-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N")[..8]+".clbackup.age");
        try
        {
            stage="database dump";var major=await Major(cs);if(major is <13 or >18)throw new InvalidOperationException("Supported PostgreSQL major versions:13–18.");
            var dumpArgs=new List<string>{"--format=custom","--no-owner","--no-privileges","--file",Path.Combine(work,"database.dump")};
            if(DeploymentSettings.Schema(cs)=="cyberlabs")dumpArgs.AddRange(["--schema=cyberlabs","--strict-names"]);
            await External("pg_dump",dumpArgs,cs);
            var portable=new PortableConfig(cfg["Jwt:Key"]??"",cfg["Security:FlagKey"]??"",cfg["Reports:QuestPdfLicense"]??"Community",cfg["Cloud:PublicOrigin"]??cfg["RENDER_EXTERNAL_URL"]??(cfg["RAILWAY_PUBLIC_DOMAIN"] is {} domain?"https://"+domain:""),cs.ConnectionString,DeploymentSettings.Schema(cs));
            if(portable.JwtKey.Length<48||portable.FlagKey.Length<48)throw new InvalidOperationException("Missing keys.");
            File.WriteAllText(Path.Combine(work,"portable-config.json"),JsonSerializer.Serialize(portable));
            stage="packing and hashing storage";SafePackage.Create(Path.Combine(work,"payload.zip"),Path.Combine(work,"database.dump"),Path.Combine(work,"portable-config.json"),storage,major);
            stage="age encryption";await External("age",["-r",recipient,"-o",output+".partial",Path.Combine(work,"payload.zip")]);File.Move(output+".partial",output);
            using var input=File.OpenRead(output);var hash=Convert.ToHexString(await SHA256.HashDataAsync(input));File.WriteAllText(output+".sha256",hash+"  "+Path.GetFileName(output)+"\n");
            Console.WriteLine("Encrypted backup: "+output);Console.WriteLine("SHA256: "+hash);Console.WriteLine("Maintenance REMAINS ON. Download and verify, then run maintenance-off. Keep the private recovery key separately.");
        }
        finally { if(File.Exists(output+".partial"))File.Delete(output+".partial");if(Directory.Exists(work))Directory.Delete(work,true); }
    }
    static string Required(Dictionary<string,string> o,string key)=>o.TryGetValue(key,out var v)&&!string.IsNullOrWhiteSpace(v)?v:throw new ArgumentException("Missing option.");
    static async Task Restore(Dictionary<string,string> options,bool verifyOnly)
    {
        var root=Path.GetFullPath(Required(options,"--root"));var archive=Path.GetFullPath(Required(options,"--archive"));var identity=Path.GetFullPath(Required(options,"--identity"));
        var cfgPath=Path.Combine(root,"runtime","appsettings.Local.json");
        stage="destination preflight";
        SafePackage.NoLinkedParents(root);SafePackage.NoLinkedParents(Path.Combine(root,"runtime"));SafePackage.NoLinkedParents(Path.Combine(root,".local"));
        if(!File.Exists(Path.Combine(root,"runtime","CyberLabs.Api.dll"))||!File.Exists(archive)||!File.Exists(identity))throw new IOException("Required input missing.");
        if(!CyberLabs.Backup.BackupRelease.RuntimeMatches(Path.Combine(root,"runtime","CyberLabs.Api.dll")))throw new InvalidDataException("Destination application version mismatch.");
        if(!verifyOnly&&(File.Exists(cfgPath)||Required(options,"--confirm")!="NEW_DATABASE"))throw new InvalidOperationException("Only a fresh destination without local configuration is allowed.");
        var local=Path.Combine(root,".local");PrivateDirectory(local);
        using var importLock=new FileStream(Path.Combine(local,"transfer.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        var pending=Path.Combine(local,"restore-in-progress.json");if(!verifyOnly&&File.Exists(pending))throw new IOException("Prior incomplete restore needs operator review.");
        var work=Path.Combine(local,"transfer-work-"+Guid.NewGuid().ToString("N"));PrivateDirectory(work);
        try
        {
            stage="decrypting with local recovery key";await External("age",["-d","-i",identity,"-o",Path.Combine(work,"payload.zip"),archive]);
            stage="verifying complete package";var payload=Path.Combine(work,"payload");var manifest=SafePackage.ExtractVerified(Path.Combine(work,"payload.zip"),payload);
            var portable=JsonSerializer.Deserialize<PortableConfig>(File.ReadAllText(Path.Combine(payload,"portable-config.json")))??throw new InvalidDataException();
            if(portable.JwtKey.Length<48||portable.FlagKey.Length<48||portable.Schema is not ("public" or "cyberlabs")||portable.QuestPdfLicense is not ("Community" or "Professional" or "Enterprise"))throw new InvalidDataException("Invalid configuration.");
            if(verifyOnly){Console.WriteLine($"Verified {manifest.Files.Count} entries, release {manifest.Release}; database was not contacted.");return;}
            // لا يُقبل عنوان خادم بعيد للاستعادة: PostgreSQL المحلي فقط، وقاعدة مولدة جديدة فقط.
            stage="local database preflight";var password=await Console.In.ReadLineAsync()??throw new InvalidOperationException("Admin password expected through standard input.");
            var port=int.Parse(options.GetValueOrDefault("--pg-port","5432"));if(port is <1 or >65535)throw new ArgumentException();
            var admin=new NpgsqlConnectionStringBuilder{Host="127.0.0.1",Port=port,Database="postgres",Username=options.GetValueOrDefault("--pg-user","postgres"),Password=password,SslMode=SslMode.Prefer,Pooling=false};
            var localMajor=await Major(admin);if(localMajor<manifest.PostgreSqlMajor||localMajor>18)throw new InvalidOperationException("Local PostgreSQL must be the same major or newer, at most18.");
            var suffix=DateTime.UtcNow.ToString("yyyyMMddHHmmss")+"_"+Guid.NewGuid().ToString("N")[..8];var database="cyberlabs_restore_"+suffix;var role="cyberlabs_copy_"+suffix;var rolePassword=Secret();
            var restored=Path.Combine(local,database);PrivateDirectory(restored);var storage=Path.Combine(restored,"storage");
            var appCs=new NpgsqlConnectionStringBuilder{Host="127.0.0.1",Port=port,Database=database,Username=role,Password=rolePassword,SslMode=SslMode.Prefer,SearchPath=portable.Schema};
            var config=new {Database=new{Schema=portable.Schema},ConnectionStrings=new{Database=appCs.ConnectionString},Jwt=new{Key=portable.JwtKey},Security=new{FlagKey=portable.FlagKey},Reports=new{QuestPdfLicense=portable.QuestPdfLicense},Storage=new{Root=storage},Cloud=new{Enabled=false},AllowedHosts="*",Setup=new{PgPort=port,Database=database,Username=role,InstallationMode="CloudRestore-0.6",Complete=true}};
            var pendingConfig=Path.Combine(restored,"connection.pending.json");File.WriteAllText(pendingConfig,JsonSerializer.Serialize(config,new JsonSerializerOptions{WriteIndented=true}));
            File.WriteAllText(pending,JsonSerializer.Serialize(new{database,role,privateRecovery=pendingConfig}));
            Console.WriteLine("Creating NEW database: "+database);Console.WriteLine("Private recovery configuration: "+pendingConfig);
            await using(var connection=new NpgsqlConnection(admin.ConnectionString))
            {
                await connection.OpenAsync();stage="creating fresh role/database";
                await using(var cmd=new NpgsqlCommand($"CREATE ROLE \"{role}\" LOGIN PASSWORD '{rolePassword}' NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION",connection))await cmd.ExecuteNonQueryAsync();
                await using(var cmd=new NpgsqlCommand($"CREATE DATABASE \"{database}\" OWNER \"{role}\" TEMPLATE template0 ENCODING 'UTF8'",connection))await cmd.ExecuteNonQueryAsync();
            }
            stage="restoring as unprivileged new application role";await External("pg_restore",["--dbname",database,"--no-owner","--no-privileges","--exit-on-error","--single-transaction",Path.Combine(payload,"database.dump")],appCs);
            await using(var upgrade=new AppDb(new DbContextOptionsBuilder<AppDb>().UseNpgsql(appCs.ConnectionString,n=>n.MigrationsHistoryTable("__EFMigrationsHistory",portable.Schema)).Options))await upgrade.Database.MigrateAsync();
            stage="isolating copied sessions";
            await using(var connection=new NpgsqlConnection(appCs.ConnectionString))
            {
                await connection.OpenAsync();await using var transaction=await connection.BeginTransactionAsync();
                await using var cmd=new NpgsqlCommand("UPDATE \"Sessions\" SET \"Revoked\"=true; UPDATE \"Users\" SET \"AuthVersion\"=\"AuthVersion\"+1; UPDATE \"CaptchaSettings\" SET \"Version\"=\"Version\"+1; INSERT INTO \"Audits\" (\"Id\",\"CreatedAt\",\"ActorId\",\"Action\",\"Target\",\"Detail\") VALUES (@id,now(),NULL,'CloudRestoredLocally',@db,'New local database; copied sessions revoked; passwords, flag key and teaching results preserved');",connection,transaction);
                cmd.Parameters.AddWithValue("id",Guid.NewGuid());cmd.Parameters.AddWithValue("db",database);await cmd.ExecuteNonQueryAsync();await transaction.CommitAsync();
            }
            stage="installing private storage and local configuration";
            if(Directory.Exists(Path.Combine(payload,"storage")))Directory.Move(Path.Combine(payload,"storage"),storage);else Directory.CreateDirectory(storage);
            if(File.Exists(cfgPath))throw new IOException("Destination configuration appeared concurrently; refusing overwrite.");
            CyberLabs.Backup.BackupState.ProtectFile(pendingConfig);File.Move(pendingConfig,cfgPath);File.Delete(pending);
            Console.WriteLine("Restore complete. Original databases/cloud were not changed. Run START-LOCAL.cmd here; keep the encrypted archive and private recovery key. Do not run SETUP. Never merge future cloud dumps over live student results.");
        }
        finally {if(Directory.Exists(work))Directory.Delete(work,true);}
    }
    public record PortableConfig(string JwtKey,string FlagKey,string QuestPdfLicense,string SourceOrigin,string SourceConnectionString,string Schema="public");
}
