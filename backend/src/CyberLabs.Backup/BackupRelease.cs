using System.Reflection;
namespace CyberLabs.Backup;

// The envelope remains format 1; this release tag prevents an old restore tool
// from silently accepting a database with capabilities it cannot understand.
public static class BackupRelease {
 public const string Current="0.14.0";
 public static bool Supported(string? release)=>release is "0.5.7" or "0.5.8" or "0.6.0" or "0.6.1" or "0.7.0" or "0.11.0" or "0.12.0" or "0.13.0" or Current;
 public static bool LiveSupported(string? release)=>release is "0.6.0" or "0.6.1" or "0.7.0" or "0.11.0" or "0.12.0" or "0.13.0" or Current;
 public static bool RuntimeMatches(AssemblyName actual)=>actual.Name=="CyberLabs.Api"&&actual.Version==typeof(BackupRelease).Assembly.GetName().Version;
 public static bool RuntimeMatches(string path){
  try{return File.Exists(path)&&RuntimeMatches(AssemblyName.GetAssemblyName(path));}
  catch(Exception ex)when(ex is IOException or BadImageFormatException or UnauthorizedAccessException){return false;}
 }
}
