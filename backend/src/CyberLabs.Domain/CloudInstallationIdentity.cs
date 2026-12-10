using System.Security.Cryptography;
using System.Text;
namespace CyberLabs.Domain;

/// <summary>بصمة مشتركة للتهيئة والتصدير: لا تُنقل مفاتيح مختلفة بالخطأ مع قاعدة عاملة.</summary>
public sealed record CloudInstallationIdentity(string Database,string Jwt,string Flags,bool Complete)
{
    public static CloudInstallationIdentity Create(string databaseIdentity,string jwt,string flags)
    {
        static string Hash(string s)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s)));
        return new(Hash(databaseIdentity),Hash(jwt),Hash(flags),false);
    }
    public void RequireMatch(CloudInstallationIdentity current,bool requireComplete=false)
    {
        if(Database!=current.Database||Jwt!=current.Jwt||Flags!=current.Flags||(requireComplete&&!Complete))
            throw new InvalidOperationException("Installation database/key identity differs or initialization is incomplete. Do not replace existing keys/data.");
    }
}
