using System.Text;
using System.Text.RegularExpressions;
namespace CyberLabs.LabAgent;

/// <summary>Trusted offline VM templates still cannot reference unhashed host disks or carry bypass listeners/devices into a clone.</summary>
public static partial class VmwareTemplate {
 [GeneratedRegex("^\\s*([A-Za-z0-9_.:-]+)\\s*=\\s*\"([^\"]*)\"",RegexOptions.IgnoreCase)]private static partial Regex Setting();
 static void LocalReference(string root,string value){
  if(value.Length==0)return;
  if(Path.IsPathRooted(value)||Regex.IsMatch(value,@"\A[A-Za-z]:[\\/]")||value.StartsWith('\\'))throw new InvalidOperationException("VM_EXTERNAL_RESOURCE_FORBIDDEN");
  AgentSecurity.Within(root,value);
 }
 public static void Validate(string source){
  var root=Path.GetDirectoryName(Path.GetFullPath(source))!;
  foreach(var line in File.ReadLines(source)){
   var m=Setting().Match(line);if(!m.Success)continue;var key=m.Groups[1].Value;var value=m.Groups[2].Value;
   if(key.EndsWith(".deviceType",StringComparison.OrdinalIgnoreCase)&&value.Contains("raw",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("VM_RAW_DEVICE_FORBIDDEN");
   if(new[]{".vmdk",".nvram",".vmxf",".vmsn",".vmss",".vmem",".iso",".flp"}.Any(ext=>value.EndsWith(ext,StringComparison.OrdinalIgnoreCase)))LocalReference(root,value);
   if(key.EndsWith(".fileName",StringComparison.OrdinalIgnoreCase)&&key.StartsWith("scsi",StringComparison.OrdinalIgnoreCase)&&value.StartsWith("\\\\.\\",StringComparison.Ordinal))throw new InvalidOperationException("VM_RAW_DEVICE_FORBIDDEN");
  }
  foreach(var disk in Directory.EnumerateFiles(root,"*.vmdk",SearchOption.AllDirectories)){
   AgentSecurity.Within(root,disk);using var stream=File.OpenRead(disk);var bytes=new byte[(int)Math.Min(stream.Length,1024*1024)];stream.ReadExactly(bytes);var text=Encoding.ASCII.GetString(bytes);
   foreach(Match m in Regex.Matches(text,"(?m)^\\s*(?:parentFileNameHint\\s*=\\s*|(?:RW|RDONLY|NOACCESS)\\s+\\d+\\s+[A-Z0-9_]+\\s+)\"([^\"]+)\""))LocalReference(Path.GetDirectoryName(disk)!,m.Groups[1].Value);
  }
 }
 public static List<string> Sanitize(IEnumerable<string> original,string network,int memoryMiB,int cpus,string seed,bool preserveSizing=false){
  if(!Regex.IsMatch(network,@"\AVMnet(?:[2-7]|9|1[0-9])\z")||!Uri.TryCreate(seed,UriKind.Absolute,out var uri)||uri.Scheme!="https"||seed.Contains('"'))throw new InvalidOperationException("INVALID_PRIVATE_VM_SETTINGS");
  var result=original.Where(l=>!Regex.IsMatch(l,@"^\s*(ethernet\d+\.|sharedFolder|guestinfo\.rayat|isolation\.tools\.|memsize\s*=|numvcpus\s*=|RemoteDisplay\.|vmci\d*\.|usb(?:_xhci)?\d*\.|ehci\d*\.|serial\d+\.|parallel\d+\.|floppy\d*\.|sound\.)",RegexOptions.IgnoreCase)).ToList();
  result.AddRange(["ethernet0.present = \"TRUE\"","ethernet0.connectionType = \"custom\"","ethernet0.vnet = \""+network+"\"","ethernet0.virtualDev = \"e1000e\"","ethernet0.addressType = \"generated\"","ethernet0.startConnected = \"TRUE\"","sharedFolder.maxNum = \"0\"","isolation.tools.hgfs.disable = \"TRUE\"","isolation.tools.copy.disable = \"TRUE\"","isolation.tools.paste.disable = \"TRUE\"","isolation.tools.dnd.disable = \"TRUE\"","RemoteDisplay.vnc.enabled = \"FALSE\"","vmci0.present = \"FALSE\"","usb.present = \"FALSE\"","ehci.present = \"FALSE\"","usb_xhci.present = \"FALSE\"","floppy0.present = \"FALSE\"","sound.present = \"FALSE\"","memsize = \""+memoryMiB+"\"","numvcpus = \""+Math.Clamp(cpus,1,2)+"\"","guestinfo.rayat.seed = \""+seed+"\""]);
  if(preserveSizing){result.RemoveAll(l=>l.StartsWith("memsize = ",StringComparison.Ordinal)||l.StartsWith("numvcpus = ",StringComparison.Ordinal));result.AddRange(original.Where(l=>Regex.IsMatch(l,@"^\s*(memsize|numvcpus)\s*=",RegexOptions.IgnoreCase)));}
  for(var i=0;i<8;i++){result.Add($"serial{i}.present = \"FALSE\"");result.Add($"parallel{i}.present = \"FALSE\"");}
  return result;
 }
}
