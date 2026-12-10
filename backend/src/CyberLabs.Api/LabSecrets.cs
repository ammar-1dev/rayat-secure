using System.Security.Cryptography;
using System.Text;
using CyberLabs.Domain;
namespace CyberLabs.Api;
public static class LabSecrets {
 static byte[] Key(IConfiguration cfg)=>SHA256.HashData(Encoding.UTF8.GetBytes("RayatSecure/0.7/private-wrap\n"+(cfg["Security:FlagKey"]??throw new InvalidOperationException())));
 public static string Protect(string value,string context,IConfiguration cfg){var key=Key(cfg);try{var nonce=RandomNumberGenerator.GetBytes(12);var raw=Encoding.UTF8.GetBytes(value);var cipher=new byte[raw.Length];var tag=new byte[16];using var aes=new AesGcm(key,16);aes.Encrypt(nonce,raw,cipher,tag,Encoding.UTF8.GetBytes(context));CryptographicOperations.ZeroMemory(raw);return Convert.ToBase64String([..nonce,..tag,..cipher]);}finally{CryptographicOperations.ZeroMemory(key);}}
 public static string Open(string value,string context,IConfiguration cfg){var b=Convert.FromBase64String(value);if(b.Length<28||b.Length>4096)throw new InvalidDataException();var key=Key(cfg);var plain=new byte[b.Length-28];try{using var aes=new AesGcm(key,16);aes.Decrypt(b.AsSpan(0,12),b.AsSpan(28),b.AsSpan(12,16),plain,Encoding.UTF8.GetBytes(context));return Encoding.UTF8.GetString(plain);}finally{CryptographicOperations.ZeroMemory(key);CryptographicOperations.ZeroMemory(plain);}}
 public static string New(Guid lab,IConfiguration cfg)=>Protect(Convert.ToHexString(RandomNumberGenerator.GetBytes(32)),"lab:"+lab,cfg);
 public static string Verifier(Lab l,IConfiguration cfg)=>l.VerificationSecret==null?cfg["Security:FlagKey"]!:Open(l.VerificationSecret,"lab:"+l.Id,cfg);
 public static IConfiguration For(Lab l,IConfiguration cfg)=>new ConfigurationBuilder().AddConfiguration(cfg).AddInMemoryCollection(new Dictionary<string,string?>{{"Security:FlagKey",Verifier(l,cfg)}}).Build();
}
