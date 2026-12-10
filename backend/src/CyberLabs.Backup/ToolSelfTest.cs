using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Security.AccessControl;
using System.Security.Principal;
namespace CyberLabs.Backup;
public static class ToolSelfTest {
 public static async Task<string> Run(string root,string rar,CancellationToken ct=default){
  if(!OperatingSystem.IsWindows())throw new PlatformNotSupportedException("Run this acceptance check on the actual Windows server.");
  if(!File.Exists(rar))throw new FileNotFoundException("Installed RAR tool not found.");
  var parent=Path.Combine(Path.GetFullPath(root),".local","backup-tool-check");BackupState.PrivateDirectory(parent);var work=Path.Combine(parent,Guid.NewGuid().ToString("N"));BackupState.PrivateDirectory(work);
  try{
   var acl=new DirectoryInfo(work).GetAccessControl(AccessControlSections.Access);var allowed=new HashSet<string>{WindowsIdentity.GetCurrent().User!.Value,new SecurityIdentifier(WellKnownSidType.LocalSystemSid,null).Value};
   if(!acl.AreAccessRulesProtected)throw new UnauthorizedAccessException("Private directory ACL verification failed.");foreach(FileSystemAccessRule rule in acl.GetAccessRules(true,true,typeof(SecurityIdentifier))){if(rule.AccessControlType==AccessControlType.Allow&&!allowed.Contains(rule.IdentityReference.Value))throw new UnauthorizedAccessException("Unexpected directory ACL principal.");}
   var clear=RandomNumberGenerator.GetBytes(48);var protectedBytes=ProtectedData.Protect(clear,null,DataProtectionScope.CurrentUser);var recovered=ProtectedData.Unprotect(protectedBytes,null,DataProtectionScope.CurrentUser);if(!CryptographicOperations.FixedTimeEquals(clear,recovered))throw new CryptographicException("DPAPI roundtrip.");CryptographicOperations.ZeroMemory(clear);CryptographicOperations.ZeroMemory(recovered);
   var password=Convert.ToHexString(RandomNumberGenerator.GetBytes(24));var prefix=Convert.ToHexString(RandomNumberGenerator.GetBytes(24));var stamp=BackupTools.Stamp(DateTime.UtcNow);var rarPassword=BackupTools.RarPassword(prefix,stamp);var plain=Path.Combine(work,"sample");var encrypted=Path.Combine(work,"sample.rayat");var output=Path.Combine(work,"decoded");var archive=Path.Combine(work,"sample.rar");
   await File.WriteAllBytesAsync(plain,RandomNumberGenerator.GetBytes(8193),ct);await BackupCrypto.Encrypt(plain,encrypted,password,ct);await BackupCrypto.Decrypt(encrypted,output,password,ct);if(await BackupTools.Hash(plain,ct)!=await BackupTools.Hash(output,ct))throw new InvalidDataException("AES roundtrip.");
   await BackupTools.RarCreate(rar,archive,encrypted,rarPassword,ct);await BackupTools.RarTest(rar,archive,rarPassword,ct);var fromRar=Path.Combine(work,"member.rayat");await BackupTools.RarRead(rar,archive,rarPassword,"sample.rayat",fromRar,ct);if(await BackupTools.Hash(fromRar,ct)!=await BackupTools.Hash(encrypted,ct))throw new InvalidDataException("Native RAR stdin/password roundtrip.");
   await using(var reader=new FileStream(plain,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){await using var writer=new FileStream(plain,FileMode.Open,FileAccess.Write,FileShare.Read);writer.Position=writer.Length;await writer.WriteAsync(new byte[]{42},ct);}
   var report=Path.Combine(parent,"latest-result.json");await File.WriteAllTextAsync(report,JsonSerializer.Serialize(new{release=BackupRelease.Current,timeUtc=DateTime.UtcNow,os=System.Runtime.InteropServices.RuntimeInformation.OSDescription,rarVersion=System.Diagnostics.FileVersionInfo.GetVersionInfo(rar).FileVersion,dpapi="PASS",privateDirectoryAcl="PASS",aesGcmRoundtrip="PASS",rarHiddenPasswordInputAndRoundtrip="PASS",concurrentFileSharing="PASS",databaseContacted=false,scope="Native prerequisites only; perform Recovery Center option 2 for a real database restore test."},new JsonSerializerOptions{WriteIndented=true}),ct);return report;
  }catch(Exception e){try{await File.WriteAllTextAsync(Path.Combine(parent,"latest-result.json"),JsonSerializer.Serialize(new{release=BackupRelease.Current,timeUtc=DateTime.UtcNow,status="FAILED",errorType=e.GetType().Name,databaseContacted=false}),CancellationToken.None);}catch{}throw;}finally{try{Directory.Delete(work,true);}catch{}}
 }
}
