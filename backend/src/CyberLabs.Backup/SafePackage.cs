using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace CyberLabs.Transfer;
public record PackageFile(string Path,long Bytes,string Sha256);
public record PackageManifest(int Format,string Release,int PostgreSqlMajor,DateTime CreatedAtUtc,List<PackageFile> Files);
public static class SafePackage
{
    public const long MaxTotalBytes=512L*1024*1024*1024;
    public static bool SafePath(string path)
    {
        if(string.IsNullOrWhiteSpace(path)||path.Length>800||path.Contains('\\')||path.StartsWith('/')||path.Contains(':'))return false;
        foreach(var s in path.Split('/'))
        {
            if(s is "" or "." or ".."||s.EndsWith(' ')||s.EndsWith('.')||s.Any(c=>c<32||"<>\"|?*".Contains(c)))return false;
            var stem=s.Split('.')[0].ToUpperInvariant();
            if(stem is "CON" or "PRN" or "AUX" or "NUL"||System.Text.RegularExpressions.Regex.IsMatch(stem,@"^(COM|LPT)[1-9]$"))return false;
        }
        return path is "database.dump" or "portable-config.json"||path.StartsWith("storage/",StringComparison.Ordinal);
    }
    public static void NoLinkedParents(string path)
    {
        for(var d=new DirectoryInfo(Path.GetFullPath(path));d!=null;d=d.Parent)
            if(d.Exists&&(d.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked destination directories are refused.");
    }
    public static IEnumerable<string> StorageFiles(string root)
    {
        NoLinkedParents(root);
        foreach(var item in new DirectoryInfo(root).EnumerateFileSystemInfos())
        {
            if((item.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("Storage links are not portable; refusing backup.");
            if(item is DirectoryInfo)foreach(var file in StorageFiles(item.FullName))yield return file;
            else yield return item.FullName;
        }
    }
    public static PackageManifest Create(string zipPath,string dump,string config,string storage,int pgMajor)
    {
        var files=new List<PackageFile>();long total=0;
        using var output=new FileStream(zipPath,FileMode.CreateNew,FileAccess.Write,FileShare.None);
        using var zip=new ZipArchive(output,ZipArchiveMode.Create);
        void Add(string name,string source)
        {
            if(!SafePath(name)||files.Count>=100000)throw new InvalidDataException("Unsafe path or too many backup files.");
            using var input=new FileStream(source,FileMode.Open,FileAccess.Read,FileShare.Read);
            total=checked(total+input.Length);if(total>MaxTotalBytes)throw new InvalidDataException("Backup exceeds 512 GiB transfer limit.");
            var entry=zip.CreateEntry(name,CompressionLevel.Fastest);using var target=entry.Open();using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer=new byte[81920];int read;long length=0;while((read=input.Read(buffer))>0){target.Write(buffer,0,read);hash.AppendData(buffer,0,read);length+=read;}
            files.Add(new(name,length,Convert.ToHexString(hash.GetHashAndReset())));
        }
        Add("database.dump",dump);Add("portable-config.json",config);
        foreach(var f in StorageFiles(storage).Order(StringComparer.Ordinal))Add("storage/"+Path.GetRelativePath(storage,f).Replace('\\','/'),f);
        var manifest=new PackageManifest(1,CyberLabs.Backup.BackupRelease.Current,pgMajor,DateTime.UtcNow,files);
        using(var writer=zip.CreateEntry("manifest.json").Open())JsonSerializer.Serialize(writer,manifest);
        return manifest;
    }
    // نتحقق من جميع الأسماء والبصمات قبل إنشاء قاعدة أو دور. لا نستخرج أرشيفات الطلاب الداخلية.
    public static PackageManifest ExtractVerified(string zipPath,string destination,ISet<string>? selected=null)
    {
        using var zip=ZipFile.OpenRead(zipPath);
        if(zip.Entries.Count>100001)throw new InvalidDataException("Too many package entries.");
        var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var e in zip.Entries)if(!names.Add(e.FullName)||e.FullName!="manifest.json"&&!SafePath(e.FullName))throw new InvalidDataException("Duplicate or unsafe package path.");
        var me=zip.GetEntry("manifest.json")??throw new InvalidDataException("Missing manifest.");
        if(me.Length>32*1024*1024)throw new InvalidDataException("Manifest too large.");
        // لا نثق بحجم manifest الموجود في دليل ZIP وحده: نحد البايتات الفعلية قبل محلل JSON.
        using var stream=me.Open();using var bounded=new MemoryStream();var chunk=new byte[81920];int read;
        while((read=stream.Read(chunk))>0){if(bounded.Length+read>32*1024*1024)throw new InvalidDataException("Expanded manifest too large.");bounded.Write(chunk,0,read);}
        bounded.Position=0;var m=JsonSerializer.Deserialize<PackageManifest>(bounded)??throw new InvalidDataException("Invalid manifest.");
        if(m.Format!=1||!CyberLabs.Backup.BackupRelease.Supported(m.Release)||m.Files is null||m.Files.Count>100000||m.PostgreSqlMajor is <13 or >18)throw new InvalidDataException("Unsupported backup version; use its matching application release.");
        var listed=new HashSet<string>(StringComparer.OrdinalIgnoreCase);long total=0;
        foreach(var f in m.Files)
        {
            if(f is null||!SafePath(f.Path)||!listed.Add(f.Path)||f.Bytes<0||!System.Text.RegularExpressions.Regex.IsMatch(f.Sha256??"", "^[A-Fa-f0-9]{64}$"))throw new InvalidDataException("Invalid manifest entry.");
            total=checked(total+f.Bytes);if(total>MaxTotalBytes)throw new InvalidDataException("Package too large.");
            var entry=zip.GetEntry(f.Path)??throw new InvalidDataException("Missing package entry.");if(entry.Length!=f.Bytes)throw new InvalidDataException("Size mismatch.");
        }
        if(!listed.Contains("database.dump")||!listed.Contains("portable-config.json")||zip.Entries.Count!=m.Files.Count+1)throw new InvalidDataException("Incomplete or unexpected entries.");
        Directory.CreateDirectory(destination);
        foreach(var f in m.Files)
        {
            if(selected!=null&&!selected.Contains(f.Path))continue;
            var file=Path.GetFullPath(Path.Combine(destination,f.Path));if(!file.StartsWith(Path.GetFullPath(destination)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Escaping path.");
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            using var input=zip.GetEntry(f.Path)!.Open();using var output=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None);
            using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);var buffer=new byte[81920];int n;long length=0;
            while((n=input.Read(buffer))>0){if(length%(32L*1024*1024)<buffer.Length)CyberLabs.Backup.DiskBudget.Ensure(file);length+=n;if(length>f.Bytes)throw new InvalidDataException("Expanded entry too large.");output.Write(buffer,0,n);hash.AppendData(buffer,0,n);}
            if(length!=f.Bytes||!Convert.ToHexString(hash.GetHashAndReset()).Equals(f.Sha256,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Package hash mismatch.");
        }
        return m;
    }
}
