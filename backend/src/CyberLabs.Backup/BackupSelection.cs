using System.Security.Cryptography;
using System.Text;
using CyberLabs.Transfer;
namespace CyberLabs.Backup;
public record FileSelection(bool Library=true,bool Coursework=true,bool Labs=true){
 public static FileSelection All=>new();public static FileSelection None=>new(false,false,false);
 [System.Text.Json.Serialization.JsonIgnore] public bool Any=>Library||Coursework||Labs;
 public bool Includes(string group)=>group switch{"Core"=>true,"Library"=>Library,"Coursework"=>Coursework,"Labs"=>Labs,_=>throw new InvalidDataException("Unknown file group.")};
 [System.Text.Json.Serialization.JsonIgnore] public string[] Groups=>new[]{"Library","Coursework","Labs"}.Where(Includes).ToArray();
}
public record PlannedFile(string Path,long Bytes,string Sha256,bool Prefix,string Group,bool Included);
public record FileReminder(string Group,DateTime? LastSuccessfulAt,int? DaysSince,bool Due,bool ArchiveMissing);
public static class BackupSelection {
 public static string AssetGroup(string purpose)=>purpose is "Avatar" or "Background" or "Badge"?"Core":"Labs";
 public static string Identity(PortableBackup p)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(p.JwtKey+"\n"+p.FlagKey)));
 public static bool ProtectedArchive(BackupRecord record)=>record.Kind!="Light"||(record.IncludedGroups?.Any??false);
 public static List<FileReminder> Reminders(IEnumerable<BackupRecord> history,DateTime now,int days,Func<BackupRecord,bool> exists){
  var success=history.Where(x=>x.Status=="Succeeded"&&x.Retained).ToList();var result=new List<FileReminder>();
  foreach(var group in new[]{"Library","Coursework","Labs"}){
   var candidates=success.Where(x=>(x.IncludedGroups??FileSelection.All).Includes(group)).OrderByDescending(x=>x.SnapshotAt??x.StartedAt).ToList();
   var last=candidates.FirstOrDefault(exists);var at=last?.SnapshotAt??last?.StartedAt;int? elapsed=at.HasValue?(int)Math.Floor((now-at.Value).TotalDays):null;
   result.Add(new(group,at,elapsed,!at.HasValue||elapsed>=days||at>now.AddMinutes(5),candidates.Count>0&&last==null));
  }return result;
 }
 public static void ValidatePlan(PortableBackup portable,PackageManifest manifest){
  if(portable.FilePlan==null)return;
  if(portable.FilePlan.Count>99990)throw new InvalidDataException("File plan limit.");var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var present=manifest.Files.Where(x=>x.Path.StartsWith("storage/",StringComparison.Ordinal)).ToDictionary(x=>x.Path,StringComparer.OrdinalIgnoreCase);long total=0;
  foreach(var f in portable.FilePlan){if(f==null||!SafePackage.SafePath(f.Path)||!f.Path.StartsWith("storage/",StringComparison.Ordinal)||!seen.Add(f.Path)||f.Bytes<0||!System.Text.RegularExpressions.Regex.IsMatch(f.Sha256??"","^[a-fA-F0-9]{64}$")||f.Group is not("Core" or "Library" or "Coursework" or "Labs")||f.Group=="Core"&&!f.Included)throw new InvalidDataException("Invalid file plan.");total=checked(total+f.Bytes);if(total>SafePackage.MaxTotalBytes)throw new InvalidDataException("Planned size limit.");
   var found=present.TryGetValue(f.Path,out var stored);if(found!=f.Included||found&&(stored!.Bytes!=f.Bytes||!stored.Sha256.Equals(f.Sha256,StringComparison.OrdinalIgnoreCase)))throw new InvalidDataException("File plan and archive disagree.");
  }
  if(present.Keys.Any(k=>!seen.Contains(k)))throw new InvalidDataException("Unexpected file outside plan.");
 }
}
