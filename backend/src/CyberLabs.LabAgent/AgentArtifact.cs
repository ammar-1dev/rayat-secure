using System.Security.Cryptography;
using System.Text;
namespace CyberLabs.LabAgent;

// An approval binds to the entire OFFLINE template folder, not a mutable tag or a VMX alone.
public static class AgentArtifact {
 public static string Hash(string selectedFile){
  var root=Path.GetDirectoryName(Path.GetFullPath(selectedFile))!;
  if(!File.Exists(selectedFile)||new DirectoryInfo(root).LinkTarget!=null)throw new InvalidOperationException("TEMPLATE_MISSING_OR_LINKED");
  var files=new List<string>();
  void Walk(string dir){foreach(var item in new DirectoryInfo(dir).EnumerateFileSystemInfos().OrderBy(i=>i.Name,StringComparer.Ordinal)){
   if(item.LinkTarget!=null||(item.Attributes&FileAttributes.ReparsePoint)!=0)throw new InvalidOperationException("LINKED_TEMPLATE_FORBIDDEN");
   if(item is DirectoryInfo d)Walk(d.FullName);else files.Add(item.FullName);
   if(files.Count>10000)throw new InvalidOperationException("TEMPLATE_TOO_MANY_FILES");
  }}Walk(root);
  using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);var buffer=new byte[1024*1024];
  foreach(var file in files.OrderBy(f=>Path.GetRelativePath(root,f).Replace('\\','/'),StringComparer.Ordinal)){
   var relative=Path.GetRelativePath(root,file).Replace('\\','/');using var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read);
   hash.AppendData(Encoding.UTF8.GetBytes(relative+"\0"+stream.Length+"\0"));int n;while((n=stream.Read(buffer))>0)hash.AppendData(buffer.AsSpan(0,n));hash.AppendData([0]);
  }
  return Convert.ToHexString(hash.GetHashAndReset());
 }
}
