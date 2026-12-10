using CyberLabs.Domain;
using Microsoft.Extensions.Configuration;
using Npgsql;
namespace CyberLabs.Infrastructure;

// عقد مشترك بين API وأداة النقل: لا نصدّر مخططات Supabase الداخلية أو نخلط مسارات القرص.
public static class DeploymentSettings
{
    public static string DataRoot(IConfiguration c)=>Path.GetFullPath(c["RAILWAY_VOLUME_MOUNT_PATH"]??c["Cloud:DataRoot"]??"/var/data");
    public static NpgsqlConnectionStringBuilder Connection(IConfiguration c)
    {
        NpgsqlConnectionStringBuilder cs;
        var raw=c["DATABASE_URL"];
        if(!string.IsNullOrWhiteSpace(raw))
        {
            if(!Uri.TryCreate(raw,UriKind.Absolute,out var u)||u.Scheme is not ("postgres" or "postgresql"))throw new InvalidOperationException("DATABASE_URL must be a PostgreSQL connection, not an API URL/key.");
            var user=u.UserInfo.Split(':',2);if(user.Length!=2)throw new InvalidOperationException("Database username/password required.");
            cs=new(){Host=u.Host,Port=u.IsDefaultPort?5432:u.Port,Database=Uri.UnescapeDataString(u.AbsolutePath.TrimStart('/')),Username=Uri.UnescapeDataString(user[0]),Password=Uri.UnescapeDataString(user[1]),SslMode=SslMode.Require};
        }
        else cs=new(c.GetConnectionString("Database"));
        if(cs.Port is 6543 or 6432)throw new InvalidOperationException("Use Direct connection or Session pooler, not Transaction pooler (6543/6432).");
        var provider=c["Database:Provider"];
        if(provider is not (null or "" or "Supabase" or "PostgreSQL"))throw new InvalidOperationException("Database__Provider must be Supabase or PostgreSQL.");
        var host=cs.Host??throw new InvalidOperationException("A PostgreSQL database host is required.");
        var supabase=provider=="Supabase"||host.EndsWith(".supabase.co",StringComparison.OrdinalIgnoreCase)||host.EndsWith(".supabase.com",StringComparison.OrdinalIgnoreCase);
        var schema=supabase?"cyberlabs":c["Database:Schema"]??"public";
        if(schema is not ("public" or "cyberlabs"))throw new InvalidOperationException("Unsupported application schema.");
        cs.SearchPath=schema;
        cs.MaxPoolSize=20; // نترك اتصالات للنسخ والإدارة بدلاً من استهلاك حد قاعدة صغيرة بالكامل.
        cs.IncludeErrorDetail=false;
        return cs;
    }
    public static string WireConnection(NpgsqlConnectionStringBuilder cs){var wire=new NpgsqlConnectionStringBuilder(cs.ConnectionString);wire.Remove("Search Path");return wire.ConnectionString;}
    public static string Schema(NpgsqlConnectionStringBuilder cs)=>cs.SearchPath=="cyberlabs"?"cyberlabs":"public";
    public static CloudInstallationIdentity Identity(IConfiguration c,NpgsqlConnectionStringBuilder cs)=>CloudInstallationIdentity.Create(cs.Host+":"+cs.Port+":"+cs.Database+":"+cs.Username+(Schema(cs)=="public"?"":"|schema=cyberlabs"),c["Jwt:Key"]??"",c["Security:FlagKey"]??"");
}
