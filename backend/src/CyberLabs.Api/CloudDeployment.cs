using System.Text.Json;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Npgsql;
namespace CyberLabs.Api;

/// <summary>تهيئة اختيارية لـRender. النسخة المحلية لا تدخل هذا المسار.</summary>
public static class CloudDeployment
{
    public static bool Enabled(IConfiguration c)=>c.GetValue<bool>("Cloud:Enabled");
    public static void Configure(WebApplicationBuilder b)
    {
        if(!Enabled(b.Configuration)) { b.Services.AddSingleton(new OperationGate(null)); return; }
        var c=b.Configuration;
        if(b.Environment.IsDevelopment())throw new InvalidOperationException("Cloud requires Production.");
        var origin=c["Cloud:PublicOrigin"]??c["RENDER_EXTERNAL_URL"]??(string.IsNullOrWhiteSpace(c["RAILWAY_PUBLIC_DOMAIN"])?"":"https://"+c["RAILWAY_PUBLIC_DOMAIN"]);
        if(!Uri.TryCreate(origin,UriKind.Absolute,out var uri)||uri.Scheme!="https"||uri.AbsolutePath!="/"||uri.Query!=""||uri.Fragment!=""||uri.UserInfo!="")throw new InvalidOperationException("Set Cloud__PublicOrigin to the HTTPS origin (no path).");
        c["Cloud:PublicOrigin"]=uri.GetLeftPart(UriPartial.Authority);
        var disk=DeploymentSettings.DataRoot(c);
        c["Cloud:DataRoot"]=disk;c["Storage:Root"]=Path.Combine(disk,"storage");
        Directory.CreateDirectory(c["Storage:Root"]!);
        b.Services.AddSingleton(new OperationGate(Path.Combine(disk,"control")));
        var connection=DeploymentSettings.Connection(c);
        c["ConnectionStrings:Database"]=connection.ConnectionString;
        c["Database:Schema"]=DeploymentSettings.Schema(connection);
        c["AllowedHosts"]="*"; // نتحقق من المضيف المحدد أدناه، مع السماح لمسبار الصحة الداخلي.
    }
    public static async Task Initialize(WebApplication app)
    {
        var c=app.Configuration;if(!Enabled(c))return;
        var gate=app.Services.GetRequiredService<OperationGate>();using var held=await gate.Exclusive();
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<AppDb>();
        var marker=Path.Combine(gate.Root!,"cloud-installation.json");
        var cs=new NpgsqlConnectionStringBuilder(c.GetConnectionString("Database"));
        var identity=DeploymentSettings.Identity(c,cs);
        var schema=DeploymentSettings.Schema(cs);
        Console.WriteLine("CYBERLABS_RELEASE="+typeof(CloudDeployment).Assembly.GetName().Version!.ToString(3)+"; CLOUD_SCHEMA="+schema);
        if(File.Exists(marker))
        {
            var saved=JsonSerializer.Deserialize<CloudInstallationIdentity>(File.ReadAllText(marker))??throw new InvalidOperationException("Invalid installation marker.");
            saved.RequireMatch(identity);
            identity=saved;
        }
        else
        {
            if(c["Cloud:Initialize"]!="EMPTY_ONLY")throw new InvalidOperationException("Explicit Cloud__Initialize=EMPTY_ONLY required for first start.");
            await using var connection=new NpgsqlConnection(DeploymentSettings.WireConnection(cs));await connection.OpenAsync();
            // في Supabase نتحقق من مساحة التطبيق فقط؛ auth/storage/public لا نلمسها.
            await using var command=new NpgsqlCommand(schema=="cyberlabs"
                ?"SELECT count(*) FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname='cyberlabs' AND c.relkind IN ('r','p','v','m','S','f')"
                :"SELECT count(*) FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname NOT LIKE 'pg_%' AND n.nspname<>'information_schema' AND c.relkind IN ('r','p','v','m','S','f')",connection);
            if(Convert.ToInt64(await command.ExecuteScalarAsync())!=0)throw new InvalidOperationException("CLOUD_DATABASE_NOT_EMPTY: application schema is populated but installation marker is absent. Preserve database, files and keys; do not force initialization.");
            if(Directory.EnumerateFileSystemEntries(c["Storage:Root"]!).Any())throw new InvalidOperationException("CLOUD_STORAGE_NOT_EMPTY: storage contains files but installation marker is absent. Do not delete them to bypass protection.");
            var password=c["Bootstrap:Password"]??"";Rules.Password(password);Security.Username(c["Bootstrap:Username"]??"owner");
            Save(marker,identity); // يحفظ النية قبل الترحيل ليستأنف فشلاً جزئياً دون تبديل المفاتيح.
        }
        if(schema=="cyberlabs")await SecureSchema(cs,true);
        await db.Database.MigrateAsync();
        if(schema=="cyberlabs")await SecureSchema(cs,false);
        if(!identity.Complete)
        {
            if(!await db.Users.AnyAsync(u=>u.Role=="SuperAdmin"))
            {
                var password=c["Bootstrap:Password"]??"";Rules.Password(password);
                var username=c["Bootstrap:Username"]??"owner";Security.Username(username);
                var u=new User{Username=username.ToLowerInvariant(),FullName="مالك المنصة",Role="SuperAdmin",Approval="Approved"};
                u.PasswordHash=Security.Hasher.HashPassword(u,password);db.Users.Add(u);await db.SaveChangesAsync();
            }
            Save(marker,identity with{Complete=true});
        }
    }
    // صلاحيات مساحة التطبيق وحدها: لا تغيير لأدوار/مخططات Supabase الأخرى أو سياساتها.
    public static async Task SecureSchema(NpgsqlConnectionStringBuilder cs,bool beforeMigrations)
    {
        await using var connection=new NpgsqlConnection(DeploymentSettings.WireConnection(cs));await connection.OpenAsync();
        await using var tx=await connection.BeginTransactionAsync();
        async Task Execute(string sql){await using var cmd=new NpgsqlCommand(sql,connection,tx);await cmd.ExecuteNonQueryAsync();}
        await Execute("CREATE SCHEMA IF NOT EXISTS cyberlabs");
        var roles=new List<string>{"PUBLIC"};
        await using(var cmd=new NpgsqlCommand("SELECT rolname FROM pg_roles WHERE rolname IN ('anon','authenticated','service_role','authenticator')",connection,tx))
        await using(var reader=await cmd.ExecuteReaderAsync())while(await reader.ReadAsync())roles.Add(reader.GetString(0));
        foreach(var role in roles)
        {
            var quoted=role=="PUBLIC"?"PUBLIC":"\""+role+"\"";
            await Execute("REVOKE ALL ON SCHEMA cyberlabs FROM "+quoted);
            if(!beforeMigrations)
            {
                await Execute("REVOKE ALL ON ALL TABLES IN SCHEMA cyberlabs FROM "+quoted);
                await Execute("REVOKE ALL ON ALL SEQUENCES IN SCHEMA cyberlabs FROM "+quoted);
                await Execute("REVOKE ALL ON ALL FUNCTIONS IN SCHEMA cyberlabs FROM "+quoted);
            }
        }
        if(!beforeMigrations)
        {
            var tables=new List<string>();
            await using(var cmd=new NpgsqlCommand("SELECT tablename FROM pg_tables WHERE schemaname='cyberlabs'",connection,tx))
            await using(var reader=await cmd.ExecuteReaderAsync())while(await reader.ReadAsync())tables.Add(reader.GetString(0));
            foreach(var name in tables)await Execute("ALTER TABLE cyberlabs.\""+name.Replace("\"","\"\"")+"\" ENABLE ROW LEVEL SECURITY");
        }
        foreach(var role in roles.Where(r=>r!="PUBLIC"))
        {
            await using var check=new NpgsqlCommand("SELECT has_schema_privilege(@role,'cyberlabs','USAGE')",connection,tx);check.Parameters.AddWithValue("role",role);
            if((bool)(await check.ExecuteScalarAsync())!)throw new InvalidOperationException("CLOUD_SCHEMA_EXPOSED: a Supabase API role inherits access to the private application schema. Review role grants before starting.");
        }
        await tx.CommitAsync();
    }
    static void Save(string path,CloudInstallationIdentity identity){var temporary=path+".tmp";File.WriteAllText(temporary,JsonSerializer.Serialize(identity));File.Move(temporary,path,true);}
    public static void Use(WebApplication app)
    {
        if(!Enabled(app.Configuration))return;
        var origin=new Uri(app.Configuration["Cloud:PublicOrigin"]!);var gate=app.Services.GetRequiredService<OperationGate>();
        app.Use(async(c,next)=>
        {
            if(c.Request.Path=="/api/health"&&c.Request.Method=="GET"){await next();return;}
            if(!string.Equals(c.Request.Host.Value,origin.Authority,StringComparison.OrdinalIgnoreCase)){c.Response.StatusCode=400;await c.Response.WriteAsJsonAsync(new{code="HOST_REJECTED",message="عنوان الموقع غير مطابق لإعداد الاستضافة."});return;}
            // أصل HTTPS ثابت من إعداد المشغل، وليس من X-Forwarded-* القابلة للحقن.
            // لا نستعمل X-Forwarded-For لتجاوز حدود IP. قد يجمع حد IP زوار بوابة الاستضافة.
            c.Request.Scheme="https";
            using var lease=gate.TryRead();
            if(lease is null||gate.Maintenance)
            {
                c.Response.StatusCode=503;c.Response.Headers.RetryAfter="60";c.Response.Headers.CacheControl="no-store";
                if(c.Request.Path.StartsWithSegments("/api"))await c.Response.WriteAsJsonAsync(new{code="MAINTENANCE",message="المنصة في صيانة لنسخ البيانات بأمان. حاول لاحقًا."});
                else {c.Response.ContentType="text/html; charset=utf-8";await c.Response.WriteAsync("<!doctype html><html lang='ar' dir='rtl'><meta charset='utf-8'><title>صيانة مؤقتة</title><body style='font:20px Tahoma;padding:8%;background:#f4f6fb;color:#18324e'><h1>صيانة مؤقتة</h1><p>نجري نسخة آمنة للبيانات والملفات. العمل محفوظ؛ حاول لاحقًا.</p></body></html>");}
                return;
            }
            await next();
        });
    }
}
