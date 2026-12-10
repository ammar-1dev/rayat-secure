using CyberLabs.Domain;
using CyberLabs.Transfer;
using System.IO.Compression;
using System.Text.Json;
namespace CyberLabs.Tests;
public class CloudTransferTests
{
    [Fact] public void InstallationIdentityProtectsMatchingKeysAndCompletedExport()
    {
        var id=CloudInstallationIdentity.Create("db:5432:catalog:role","jwt","flags");
        id.RequireMatch(id);Assert.Throws<InvalidOperationException>(()=>id.RequireMatch(id,true));
        (id with{Complete=true}).RequireMatch(id,true);
        Assert.Throws<InvalidOperationException>(()=>id.RequireMatch(CloudInstallationIdentity.Create("other","jwt","flags")));
        Assert.Throws<InvalidOperationException>(()=>id.RequireMatch(CloudInstallationIdentity.Create("db:5432:catalog:role","changed","flags")));
        Assert.Throws<InvalidOperationException>(()=>id.RequireMatch(CloudInstallationIdentity.Create("db:5432:catalog:role","jwt","changed")));
    }
    [Fact] public void LinkedStorageAndRestoreParentsAreRejected()
    {
        if(OperatingSystem.IsWindows())return; // يتطلب إنشاء symlink صلاحية إضافية على Windows.
        var dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());Directory.CreateDirectory(dir);
        try{var actual=Path.Combine(dir,"actual");Directory.CreateDirectory(actual);var link=Path.Combine(dir,"link");Directory.CreateSymbolicLink(link,actual);Assert.Throws<IOException>(()=>SafePackage.NoLinkedParents(Path.Combine(link,"child")));Assert.Throws<IOException>(()=>SafePackage.StorageFiles(link).ToList());}
        finally{Directory.Delete(dir,true);}
    }
    [Theory]
    [InlineData("database.dump",true)] [InlineData("portable-config.json",true)] [InlineData("storage/captcha/a.webp",true)]
    [InlineData("../secret",false)] [InlineData("storage/../../secret",false)] [InlineData("/storage/a",false)]
    [InlineData("storage\\a",false)] [InlineData("storage/C:evil",false)] [InlineData("storage/CON.txt",false)]
    [InlineData("storage/NUL",false)] [InlineData("storage/COM1.txt",false)] [InlineData("storage/a.",false)]
    [InlineData("storage/a ",false)] [InlineData("storage//a",false)] [InlineData("storage/a\n",false)]
    [InlineData(".local/config",false)] [InlineData("storage",false)]
    public void PortablePaths(string path,bool allowed)=>Assert.Equal(allowed,SafePackage.SafePath(path));
    [Fact] public async Task MaintenanceDrainsAndBlocks()
    {
        var dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());try{
            var gate=new OperationGate(dir);var other=new OperationGate(dir);
            using(var lease=gate.TryRead()){Assert.NotNull(lease);using var second=other.TryRead();Assert.NotNull(second);using var cancel=new CancellationTokenSource(150);await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>other.Exclusive(cancel.Token));}
            await gate.SetMaintenance(true);Assert.True(other.Maintenance);
            using(var exclusive=await other.Exclusive())Assert.Null(gate.TryRead());
            await gate.SetMaintenance(false);Assert.False(other.Maintenance);
        }finally{Directory.Delete(dir,true);}
    }
    [Fact] public void RoundtripHashesAndOpaqueArchives()
    {
        var dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());Directory.CreateDirectory(dir);
        try{var storage=Path.Combine(dir,"storage");Directory.CreateDirectory(storage);File.WriteAllText(Path.Combine(storage,"a.zip"),"opaque archive, never extracted");File.WriteAllText(Path.Combine(dir,"db"),"db");File.WriteAllText(Path.Combine(dir,"cfg"),"{}");var zip=Path.Combine(dir,"backup.zip");var m=SafePackage.Create(zip,Path.Combine(dir,"db"),Path.Combine(dir,"cfg"),storage,17);Assert.Equal(3,m.Files.Count);var result=Path.Combine(dir,"restored");SafePackage.ExtractVerified(zip,result);Assert.Equal("opaque archive, never extracted",File.ReadAllText(Path.Combine(result,"storage","a.zip")));}
        finally{Directory.Delete(dir,true);}
    }
    [Theory][InlineData("traversal")][InlineData("duplicate")][InlineData("hash")][InlineData("version")][InlineData("extra")]
    public void MalformedPackageRejected(string mode)
    {
        var dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());Directory.CreateDirectory(dir);
        try{var zip=Path.Combine(dir,"bad.zip");using(var z=ZipFile.Open(zip,ZipArchiveMode.Create)){
            using(var s=new StreamWriter(z.CreateEntry("database.dump").Open()))s.Write("x");using(var s=new StreamWriter(z.CreateEntry("portable-config.json").Open()))s.Write("{}");
            if(mode=="traversal")z.CreateEntry("storage/../../escape");if(mode=="duplicate")z.CreateEntry("DATABASE.DUMP");if(mode=="extra")z.CreateEntry("storage/extra.bin");
            var m=new PackageManifest(1,mode=="version"?"9.0":"0.5.7",17,DateTime.UtcNow,[new("database.dump",1,new string('0',64)),new("portable-config.json",2,new string('0',64))]);using var dst=z.CreateEntry("manifest.json").Open();JsonSerializer.Serialize(dst,m);}
            Assert.Throws<InvalidDataException>(()=>SafePackage.ExtractVerified(zip,Path.Combine(dir,"restored")));Assert.False(File.Exists(Path.Combine(dir,"escape")));
        }finally{Directory.Delete(dir,true);}
    }
}
