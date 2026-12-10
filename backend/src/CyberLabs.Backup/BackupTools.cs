using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Npgsql;
namespace CyberLabs.Backup;
public static class BackupTools {
 public static string Stamp(DateTime utc)=>utc.ToUniversalTime().AddHours(3).ToString("yyyyMMdd_HHmmss",System.Globalization.CultureInfo.InvariantCulture);
 public static string RarPassword(string prefix,string stamp){BackupCrypto.Password(prefix);if(prefix.Any(c=>c<33||c>126)||prefix.Length>96)throw new ArgumentException("RAR prefix: 16–96 printable ASCII characters without spaces.");if(!Regex.IsMatch(stamp,@"^\d{8}_\d{6}$"))throw new ArgumentException("Timestamp format.");return prefix+"_"+stamp;}
 public static string StampFromArchive(string path){var m=Regex.Match(Path.GetFileName(path),@"^RayatSecure_(\d{8}_\d{6})_[a-f0-9]{8}\.rar$",RegexOptions.CultureInvariant);if(!m.Success)throw new InvalidDataException("Keep the original archive filename, or supply its original timestamp explicitly.");return m.Groups[1].Value;}
 public static async Task Run(string tool,IEnumerable<string> args,NpgsqlConnectionStringBuilder? cs=null,string? stdin=null,CancellationToken ct=default,Stream? output=null){
  var s=new ProcessStartInfo(tool){UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,RedirectStandardInput=true,CreateNoWindow=true,StandardInputEncoding=new UTF8Encoding(false)};foreach(var a in args)s.ArgumentList.Add(a);s.Environment.Remove("RARINISWITCHES");
  if(cs!=null){foreach(var k in s.Environment.Keys.Where(k=>k.StartsWith("PG",StringComparison.Ordinal)).ToList())s.Environment.Remove(k);s.Environment["PGHOST"]=cs.Host;s.Environment["PGPORT"]=cs.Port.ToString();s.Environment["PGUSER"]=cs.Username;s.Environment["PGDATABASE"]=cs.Database;s.Environment["PGPASSWORD"]=cs.Password;s.Environment["PGSSLMODE"]=cs.SslMode==SslMode.Disable?"disable":"prefer";}
  using var p=Process.Start(s)??throw new IOException("Tool could not start.");using var tracked=CyberLabs.Infrastructure.ResourceBudget.Track(p);try{try{p.PriorityClass=ProcessPriorityClass.BelowNormal;}catch{}var err=p.StandardError.BaseStream.CopyToAsync(Stream.Null,ct);var stdout=p.StandardOutput.BaseStream.CopyToAsync(output??Stream.Null,ct);if(stdin!=null)await p.StandardInput.WriteAsync(stdin.AsMemory(),ct);p.StandardInput.Close();await p.WaitForExitAsync(ct);await stdout;await err;if(p.ExitCode!=0)throw new IOException("External tool failed; passwords and raw diagnostic output were not logged. Exit "+p.ExitCode);}catch{try{if(!p.HasExited)p.Kill(true);}catch{}throw;}
 }
 public static Task RarCreate(string rar,string archive,string input,string password,CancellationToken ct)=>Run(rar,["a","-cfg-","-ma5","-hp","-m0","-mt1","-ep","-idq","-y",archive,input],stdin:password+"\n"+password+"\n",ct:ct);
 public static Task RarTest(string rar,string archive,string password,CancellationToken ct)=>Run(rar,["t","-cfg-","-p","-idq",archive],stdin:password+"\n",ct:ct);
 // Stream only the known member. Never let RAR extract untrusted paths/symlinks.
 public static async Task RarRead(string rar,string archive,string password,string member,string dst,CancellationToken ct){await using var o=new FileStream(dst,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,true);using var bounded=new BackupOutput(o,dst);await Run(rar,["p","-cfg-","-p","-inul",archive,member],stdin:password+"\n",ct:ct,output:bounded);}
 public static async Task<string> Hash(string path,CancellationToken ct=default){await using var s=File.OpenRead(path);return Convert.ToHexString(await SHA256.HashDataAsync(s,ct));}
}

public static class DiskBudget { public static void Ensure(string path){if(new DriveInfo(Path.GetPathRoot(Path.GetFullPath(path))!).AvailableFreeSpace<512L*1024*1024)throw new BackupFaultException("DISK_RESERVE","أوقفنا النسخ لحماية احتياطي القرص: المساحة الحرة أقل من 512MiB. النسخ السابقة محفوظة.");}}

sealed class BackupOutput(Stream target,string path):Stream{
 long written;public override bool CanRead=>false;public override bool CanSeek=>false;public override bool CanWrite=>true;public override long Length=>written;public override long Position{get=>written;set=>throw new NotSupportedException();}
 void Check(int n){written=checked(written+n);if(written>512L*1024*1024*1024+64L*1024*1024)throw new InvalidDataException("Encrypted member too large.");if(written%(32L*1024*1024)<n)DiskBudget.Ensure(path);}
 public override void Write(byte[] b,int o,int n){Check(n);target.Write(b,o,n);}public override async ValueTask WriteAsync(ReadOnlyMemory<byte> b,CancellationToken ct=default){Check(b.Length);await target.WriteAsync(b,ct);}public override Task WriteAsync(byte[] b,int o,int n,CancellationToken ct)=>WriteAsync(b.AsMemory(o,n),ct).AsTask();public override void Flush()=>target.Flush();public override int Read(byte[] b,int o,int n)=>throw new NotSupportedException();public override long Seek(long o,SeekOrigin x)=>throw new NotSupportedException();public override void SetLength(long n)=>throw new NotSupportedException();
}

public sealed class BackupFaultException(string code,string message):IOException(message){public string Code{get;}=code;}
