namespace CyberLabs.Infrastructure;
/// <summary>Single local application instance. Defers physical deletion of storage
/// files during a logical snapshot; it never blocks teaching DB writes.</summary>
public static class BackupFileFence {
 static readonly object Sync=new();static int readers;static string? root;static readonly HashSet<string> pending=new(StringComparer.OrdinalIgnoreCase);
 public static void Configure(string path){lock(Sync){if(readers!=0)throw new InvalidOperationException();root=Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;}}
 public static IDisposable Begin(){lock(Sync){if(root==null)throw new InvalidOperationException("Storage fence not configured.");readers++;return new Lease();}}
 public static void Delete(string path){lock(Sync){var p=Path.GetFullPath(path);var protect=root!=null&&p.StartsWith(root,StringComparison.OrdinalIgnoreCase)&&!p.EndsWith(".part",StringComparison.OrdinalIgnoreCase)&&!p.Contains("library-parts"+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase);if(readers>0&&protect){pending.Add(p);return;}File.Delete(p);}}
 sealed class Lease:IDisposable{bool disposed;public void Dispose(){lock(Sync){if(disposed)return;disposed=true;if(--readers!=0)return;foreach(var p in pending.ToArray()){try{File.Delete(p);pending.Remove(p);}catch(IOException){}catch(UnauthorizedAccessException){}}}}}
}
