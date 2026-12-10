using CyberLabs.Infrastructure;
using Microsoft.Extensions.Configuration;
namespace CyberLabs.Tests;
public class DeploymentSettingsTests
{
    static IConfiguration Config(params (string,string)[] entries)=>new ConfigurationBuilder().AddInMemoryCollection(entries.ToDictionary(x=>x.Item1,x=>(string?)x.Item2)).Build();
    [Theory]
    [InlineData("db.project.supabase.co",true)]
    [InlineData("aws-0-region.pooler.supabase.com",true)]
    [InlineData("localhost",false)]
    public void HostDetectionIsolated(string host,bool managed)
    {
        var cs=DeploymentSettings.Connection(Config(("DATABASE_URL",$"postgresql://postgres:example@{host}:5432/postgres")));
        Assert.Equal(managed?"cyberlabs":"public",cs.SearchPath);Assert.Equal(20,cs.MaxPoolSize);Assert.False(cs.IncludeErrorDetail);
    }
    [Theory][InlineData(6543)][InlineData(6432)]
    public void TransactionPoolerRejected(int port)=>Assert.Throws<InvalidOperationException>(()=>DeploymentSettings.Connection(Config(("DATABASE_URL",$"postgresql://postgres:example@host:{port}/postgres"))));
    [Fact]public void ProviderSelectionAndEscapedPassword()
    {
        var cs=DeploymentSettings.Connection(Config(("DATABASE_URL","postgresql://postgres.project:a%40b%3Ac%23d@host:5432/postgres"),("Database:Provider","Supabase"),("Database:Schema","public")));
        Assert.Equal("a@b:c#d",cs.Password);Assert.Equal("postgres.project",cs.Username);Assert.Equal("cyberlabs",cs.SearchPath);
    }
    [Theory][InlineData("http://host/project")][InlineData("postgresql://host/postgres")]
    public void InvalidDatabaseUrlRejected(string value)=>Assert.Throws<InvalidOperationException>(()=>DeploymentSettings.Connection(Config(("DATABASE_URL",value))));
    [Fact]public void RailwayVolumeWinsOverOldTemporaryOverride()
    {
        var c=Config(("RAILWAY_VOLUME_MOUNT_PATH","/var/data"),("Cloud:DataRoot","/tmp/data"));Assert.Equal(Path.GetFullPath("/var/data"),DeploymentSettings.DataRoot(c));
    }
    [Fact]public void UnsupportedProviderOrSchemaRejected()
    {
        Assert.Throws<InvalidOperationException>(()=>DeploymentSettings.Connection(Config()));
        Assert.Throws<InvalidOperationException>(()=>DeploymentSettings.Connection(Config(("ConnectionStrings:Database","Host=localhost"),("Database:Provider","typo"))));
        Assert.Throws<InvalidOperationException>(()=>DeploymentSettings.Connection(Config(("ConnectionStrings:Database","Host=localhost"),("Database:Schema","public; malicious"))));
    }
    [Fact]public void WireConnectionDoesNotSendSearchPathToPooler()
    {
        var cs=DeploymentSettings.Connection(Config(("DATABASE_URL","postgresql://postgres.project:example@pool.supabase.com:5432/postgres")));
        var wire=new Npgsql.NpgsqlConnectionStringBuilder(DeploymentSettings.WireConnection(cs));Assert.True(string.IsNullOrEmpty(wire.SearchPath));Assert.Equal("cyberlabs",cs.SearchPath);Assert.Equal(cs.Password,wire.Password);
    }
    [Fact]public void SchemaIdentityCannotCrossDatabases()
    {
        var cfg=Config(("Jwt:Key","jwt"),("Security:FlagKey","flags"));var cs=new Npgsql.NpgsqlConnectionStringBuilder("Host=localhost;Database=test;Username=app;Search Path=public");
        var publicId=DeploymentSettings.Identity(cfg,cs);cs.SearchPath="cyberlabs";Assert.Throws<InvalidOperationException>(()=>publicId.RequireMatch(DeploymentSettings.Identity(cfg,cs)));
    }
}
