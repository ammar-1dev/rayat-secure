using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
namespace CyberLabs.Backup;
/// <summary>Versioned streaming envelope. AES-GCM authenticates the entire header,
/// frame position and length. No plaintext is trusted until all frames verify.</summary>
public static class BackupCrypto {
 public const int Chunk=1024*1024,Iterations=600000;
 const int HeaderSize=64;const long Max=512L*1024*1024*1024;
 static readonly byte[] Magic=Encoding.ASCII.GetBytes("RSecBK01");
 public static void Password(string p){_ = new UTF8Encoding(false,true).GetByteCount(p);if(p.Length<16||p.Length>128||p.Any(char.IsControl))throw new ArgumentException("Use a backup passphrase of 16–128 characters, without control characters.");}
 public static async Task Encrypt(string src,string dst,string password,CancellationToken ct=default){
  Password(password);await using var input=File.OpenRead(src);if(input.Length>Max)throw new InvalidDataException("Payload limit.");
  var h=new byte[HeaderSize];Magic.CopyTo(h,0);BinaryPrimitives.WriteInt32LittleEndian(h.AsSpan(8),Iterations);BinaryPrimitives.WriteInt64LittleEndian(h.AsSpan(12),input.Length);RandomNumberGenerator.Fill(h.AsSpan(20,32));RandomNumberGenerator.Fill(h.AsSpan(52,8));BinaryPrimitives.WriteInt32LittleEndian(h.AsSpan(60),Chunk);
  var key=Rfc2898DeriveBytes.Pbkdf2(password,h.AsSpan(20,32),Iterations,HashAlgorithmName.SHA256,32);
  var created=false;try {using var aes=new AesGcm(key,16);await using var output=new FileStream(dst,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,true);created=true;await output.WriteAsync(h,ct);
   var plain=new byte[Chunk];var cipher=new byte[Chunk];var tag=new byte[16];var nonce=new byte[12];h.AsSpan(52,8).CopyTo(nonce);var aad=new byte[72];h.CopyTo(aad,0);uint index=0;long remaining=input.Length;
   do {if(index%32==0)DiskBudget.Ensure(dst);var n=(int)Math.Min(remaining,Chunk);await input.ReadExactlyAsync(plain.AsMemory(0,n),ct);BinaryPrimitives.WriteUInt32LittleEndian(nonce.AsSpan(8),index);BinaryPrimitives.WriteUInt32LittleEndian(aad.AsSpan(64),index++);BinaryPrimitives.WriteInt32LittleEndian(aad.AsSpan(68),n);aes.Encrypt(nonce,plain.AsSpan(0,n),cipher.AsSpan(0,n),tag,aad);await output.WriteAsync(cipher.AsMemory(0,n),ct);await output.WriteAsync(tag,ct);remaining-=n;}while(remaining>0);
   CryptographicOperations.ZeroMemory(plain);await output.FlushAsync(ct);output.Flush(true);
  }catch{if(created&&File.Exists(dst))File.Delete(dst);throw;}finally{CryptographicOperations.ZeroMemory(key);}
 }
 public static async Task Decrypt(string src,string dst,string password,CancellationToken ct=default){
  Password(password);await using var input=File.OpenRead(src);var h=new byte[HeaderSize];await input.ReadExactlyAsync(h,ct);
  if(!h.AsSpan(0,8).SequenceEqual(Magic)||BinaryPrimitives.ReadInt32LittleEndian(h.AsSpan(8))!=Iterations||BinaryPrimitives.ReadInt32LittleEndian(h.AsSpan(60))!=Chunk)throw new InvalidDataException("Unsupported encrypted format.");
  var size=BinaryPrimitives.ReadInt64LittleEndian(h.AsSpan(12));if(size<0||size>Max)throw new InvalidDataException("Invalid payload length.");var frames=Math.Max(1,(size+Chunk-1)/Chunk);if(input.Length!=HeaderSize+size+16*frames)throw new InvalidDataException("Truncated or extended envelope.");
  var key=Rfc2898DeriveBytes.Pbkdf2(password,h.AsSpan(20,32),Iterations,HashAlgorithmName.SHA256,32);
  var created=false;try {using var aes=new AesGcm(key,16);await using var output=new FileStream(dst,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,true);created=true;var plain=new byte[Chunk];var cipher=new byte[Chunk];var tag=new byte[16];var nonce=new byte[12];h.AsSpan(52,8).CopyTo(nonce);var aad=new byte[72];h.CopyTo(aad,0);long remaining=size;
   for(uint i=0;i<frames;i++){if(i%32==0)DiskBudget.Ensure(dst);var n=(int)Math.Min(remaining,Chunk);await input.ReadExactlyAsync(cipher.AsMemory(0,n),ct);await input.ReadExactlyAsync(tag,ct);BinaryPrimitives.WriteUInt32LittleEndian(nonce.AsSpan(8),i);BinaryPrimitives.WriteUInt32LittleEndian(aad.AsSpan(64),i);BinaryPrimitives.WriteInt32LittleEndian(aad.AsSpan(68),n);aes.Decrypt(nonce,cipher.AsSpan(0,n),tag,plain.AsSpan(0,n),aad);await output.WriteAsync(plain.AsMemory(0,n),ct);remaining-=n;}
   CryptographicOperations.ZeroMemory(plain);await output.FlushAsync(ct);output.Flush(true);
  }catch{if(created&&File.Exists(dst))File.Delete(dst);throw;}finally{CryptographicOperations.ZeroMemory(key);}
 }
}
