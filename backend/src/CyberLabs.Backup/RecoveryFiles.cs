using System.Security.Cryptography;
using System.Text.Json;
using CyberLabs.Transfer;
namespace CyberLabs.Backup;
public record SupplementArchive(string Archive,string? InnerPassword=null,string? RarPrefix=null,string? Stamp=null);
public sealed class IncompleteBackupException(int count,string report):IOException("Missing "+count+" required files. See "+report){public int MissingCount{get;}=count;public string Report{get;}=report;}
public static class RecoveryFiles {
 public static async Task<PackageManifest> Open(string archive,string innerPassword,string prefix,string rar,string? stamp,string work,string payload,CancellationToken ct,ISet<string>? wanted=null){
  archive=Path.GetFullPath(archive);SafePackage.NoLinkedParents(Path.GetDirectoryName(archive)!);if(!File.Exists(archive)||(File.GetAttributes(archive)&FileAttributes.ReparsePoint)!=0)throw new IOException("Trusted regular archive required.");
  string encrypted;if(Path.GetExtension(archive).Equals(".rar",StringComparison.OrdinalIgnoreCase)){var password=BackupTools.RarPassword(prefix,stamp??BackupTools.StampFromArchive(archive));await BackupTools.RarTest(rar,archive,password,ct);encrypted=Path.Combine(work,"member.rayat");await BackupTools.RarRead(rar,archive,password,"*.rayat",encrypted,ct);}else if(Path.GetExtension(archive).Equals(".rayat",StringComparison.OrdinalIgnoreCase))encrypted=archive;else throw new InvalidDataException("Expected .rar or .rayat.");
  var zip=Path.Combine(work,"payload.zip");await BackupCrypto.Decrypt(encrypted,zip,innerPassword,ct);var m=SafePackage.ExtractVerified(zip,payload,wanted);if(!BackupRelease.LiveSupported(m.Release))throw new InvalidDataException("Unsupported release.");return m;
 }
 public static List<PlannedFile> Required(PortableBackup portable,PackageManifest manifest)=>portable.FilePlan??manifest.Files.Where(x=>x.Path.StartsWith("storage/",StringComparison.Ordinal)).Select(x=>new PlannedFile(x.Path,x.Bytes,x.Sha256,false,"Core",true)).ToList();
 public static async Task<bool> CopyMatching(PlannedFile target,PackageFile candidate,string source,string destination,CancellationToken ct){
  if(!target.Path.Equals(candidate.Path,StringComparison.Ordinal)||candidate.Bytes<target.Bytes||!target.Prefix&&candidate.Bytes!=target.Bytes)return false;
  if(candidate.Bytes==target.Bytes&&!candidate.Sha256.Equals(target.Sha256,StringComparison.OrdinalIgnoreCase))return false;
  if(File.Exists(destination))throw new IOException("Refusing to overwrite a verified base file.");Directory.CreateDirectory(Path.GetDirectoryName(destination)!);var temp=destination+"."+Guid.NewGuid().ToString("N")+".partial";
  try{using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);await using(var input=File.OpenRead(source))await using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None,131072,true)){var buffer=new byte[131072];long left=target.Bytes;while(left>0){DiskBudget.Ensure(destination);int n=await input.ReadAsync(buffer.AsMemory(0,(int)Math.Min(left,buffer.Length)),ct);if(n==0)throw new EndOfStreamException();await output.WriteAsync(buffer.AsMemory(0,n),ct);hash.AppendData(buffer,0,n);left-=n;}await output.FlushAsync(ct);}
   if(!Convert.ToHexString(hash.GetHashAndReset()).Equals(target.Sha256,StringComparison.OrdinalIgnoreCase))return false;File.Move(temp,destination,false);return true;
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 public static async Task<List<PlannedFile>> Complete(PortableBackup portable,PackageManifest manifest,string payload,string work,string rar,string inner,string prefix,IReadOnlyList<SupplementArchive>? supplements,CancellationToken ct){
  BackupSelection.ValidatePlan(portable,manifest);var missing=Required(portable,manifest).Where(x=>!File.Exists(Path.Combine(payload,x.Path))).ToList();if(supplements?.Count>20)throw new ArgumentException("At most20 supporting archives per operation.");
  foreach(var source in supplements??[]){if(missing.Count==0)break;var dir=Path.Combine(work,"support-"+Guid.NewGuid().ToString("N"));BackupState.PrivateDirectory(dir);try{
    var wanted=missing.Select(x=>x.Path).Append("portable-config.json").ToHashSet(StringComparer.Ordinal);var donorPayload=Path.Combine(dir,"payload");var donor=await Open(source.Archive,source.InnerPassword??inner,source.RarPrefix??prefix,rar,source.Stamp,dir,donorPayload,ct,wanted);
    var donorConfig=JsonSerializer.Deserialize<PortableBackup>(await File.ReadAllTextAsync(Path.Combine(donorPayload,"portable-config.json"),ct))??throw new InvalidDataException();
    if(donorConfig.JwtKey.Length<48||donorConfig.FlagKey.Length<48||BackupSelection.Identity(donorConfig)!=BackupSelection.Identity(portable))throw new InvalidDataException("Supporting archive belongs to a different installation.");
    var candidates=donor.Files.ToDictionary(x=>x.Path,StringComparer.Ordinal);
    foreach(var f in missing.ToArray()){if(candidates.TryGetValue(f.Path,out var candidate)&&File.Exists(Path.Combine(donorPayload,f.Path))&&await CopyMatching(f,candidate,Path.Combine(donorPayload,f.Path),Path.Combine(payload,f.Path),ct))missing.Remove(f);}
   }finally{try{Directory.Delete(dir,true);}catch{}}
  }return missing;
 }
}
