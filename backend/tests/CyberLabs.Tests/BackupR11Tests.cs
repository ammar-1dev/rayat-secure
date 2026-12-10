using System.IO.Compression;
using System.Reflection;
using System.Text.Json;
using CyberLabs.Api;
using CyberLabs.Backup;
using CyberLabs.Transfer;
namespace CyberLabs.Tests;

public sealed class BackupR11Tests:IDisposable {
 readonly string root=Path.Combine(Path.GetTempPath(),"rayat-backup-r11-"+Guid.NewGuid().ToString("N"));
 public BackupR11Tests()=>Directory.CreateDirectory(root);
 public void Dispose()=>Directory.Delete(root,true);
 string Package(){
  var dump=Path.Combine(root,"source.dump");File.WriteAllText(dump,"synthetic database payload");
  var config=Path.Combine(root,"config.json");File.WriteAllText(config,"{}");
  var storage=Path.Combine(root,"storage");Directory.CreateDirectory(storage);File.WriteAllText(Path.Combine(storage,"sample.txt"),"snapshot");
  var zip=Path.Combine(root,"package.zip");SafePackage.Create(zip,dump,config,storage,17);return zip;
 }
 static void Release(string path,string release){
  using var zip=ZipFile.Open(path,ZipArchiveMode.Update);var entry=zip.GetEntry("manifest.json")!;PackageManifest manifest;
  using(var input=entry.Open())manifest=JsonSerializer.Deserialize<PackageManifest>(input)!;
  entry.Delete();using var output=zip.CreateEntry("manifest.json").Open();JsonSerializer.Serialize(output,manifest with{Release=release});
 }
 [Fact]public void New_backups_explicitly_identify_the_current_schema_capabilities(){var path=Package();var result=SafePackage.ExtractVerified(path,Path.Combine(root,"restored"));Assert.Equal("0.14.0",result.Release);Assert.Equal(1,result.Format);Assert.Equal("snapshot",File.ReadAllText(Path.Combine(root,"restored","storage","sample.txt")));}
 [Theory][InlineData("0.6.0")][InlineData("0.6.1")][InlineData("0.7.0")][InlineData("0.11.0")][InlineData("0.12.0")][InlineData("0.13.0")]
 public void Current_reader_keeps_supported_historical_backups(string release){var path=Package();Release(path,release);Assert.Equal(release,SafePackage.ExtractVerified(path,Path.Combine(root,"restored")).Release);Assert.True(BackupRelease.LiveSupported(release));}
 [Theory][InlineData("0.5.7")][InlineData("0.5.8")]
 public void Legacy_transfer_versions_are_not_misrepresented_as_live_snapshots(string release){Assert.True(BackupRelease.Supported(release));Assert.False(BackupRelease.LiveSupported(release));}
 [Theory][InlineData("99.0.0")][InlineData("0.11.0-malicious")][InlineData("")]
 public void Unknown_release_is_rejected_before_extracting_payload(string release){var path=Package();Release(path,release);var dest=Path.Combine(root,"restored");Assert.Throws<InvalidDataException>(()=>SafePackage.ExtractVerified(path,dest));Assert.False(Directory.Exists(dest));}
 [Fact]public void Recovery_and_transfer_accept_the_matching_current_runtime(){Assert.True(BackupRelease.RuntimeMatches(typeof(SimulationService).Assembly.GetName()));Assert.True(BackupRelease.RuntimeMatches(typeof(SimulationService).Assembly.Location));}
 [Fact]public void Recovery_rejects_an_old_destination_or_a_different_assembly(){Assert.False(BackupRelease.RuntimeMatches(new AssemblyName("CyberLabs.Api, Version=0.7.0.0")));Assert.False(BackupRelease.RuntimeMatches(typeof(BackupRelease).Assembly.GetName()));}
 [Fact]public void Missing_or_non_managed_destination_is_not_a_runtime(){Assert.False(BackupRelease.RuntimeMatches(Path.Combine(root,"missing.dll")));var bad=Path.Combine(root,"invalid.dll");File.WriteAllText(bad,"not a runtime");Assert.False(BackupRelease.RuntimeMatches(bad));}
}
