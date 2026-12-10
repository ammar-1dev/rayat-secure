using System.Security.Cryptography;
using System.Text;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;

public record AssistanceIssueDto(string Username,string Password);
/// <summary>
/// Accessible alternative to image transcription: a one-use, owner-issued credential, still requiring the account password.
/// Codes are delivered over an approved out-of-band channel. They never grant a session or bypass account/window policy.
/// </summary>
public static class AccessibleAuthentication
{
    public const int LifetimeMinutes=10;
    public static bool Usable(AuthAssistance code,DateTime now)=>code.ConsumedAt==null&&code.ExpiresAt>now;
    public static string Fingerprint(string value,IConfiguration cfg)=>Security.HashFlag(cfg["Security:FlagKey"]!,"accessible-login:"+value);
    public static async Task Consume(string identity,string code,AppDb db,HttpContext context,IConfiguration cfg)
    {
        Rules.Require(!string.IsNullOrWhiteSpace(identity)&&identity.Trim().Length is >=2 and <=64,"بيانات التحقق غير صالحة.","ASSISTANCE_INVALID",400);var normalized=identity.Trim().ToUpperInvariant();
        await CaptchaEndpoints.Budget(db,cfg,"assisted-login:"+normalized,5);
        Rules.Require(code.Length==64&&code.All(Uri.IsHexDigit),"رمز المساعدة غير صالح أو منتهٍ. اطلب رمزًا جديدًا من الإدارة.","ASSISTANCE_INVALID",400);
        var hash=Fingerprint(code.ToUpperInvariant(),cfg);
        await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(CaptchaEndpoints.Gate);
        await db.Lock(new Guid(Convert.FromHexString(hash)[..16]));
        var row=await db.AuthAssistances.SingleOrDefaultAsync(x=>x.TokenHash==hash);
        var user=row==null?null:await db.Users.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==row.UserId&&x.Active);
        Rules.Require(row!=null&&user!=null&&Usable(row,DateTime.UtcNow)&&
            (user.Username.ToUpperInvariant()==normalized||user.UniversityId==normalized),
            "رمز المساعدة غير صالح أو منتهٍ. اطلب رمزًا جديدًا من الإدارة.","ASSISTANCE_INVALID",400);
        row!.ConsumedAt=DateTime.UtcNow;db.Log(user!.Id,"AccessibleLoginCodeConsumed",row.Id,"OneUse;PasswordStillRequired;CodeNeverLogged");
        await db.SaveChangesAsync();await tx.CommitAsync();
    }
    public static void Map(WebApplication app)
    {
        app.MapPost("/api/owner/security/assistance",async(AssistanceIssueDto x,HttpContext c,AppDb db,IConfiguration cfg)=>{
            var actor=await c.Actor(db);Security.Owner(actor);
            await CaptchaEndpoints.Reauthenticate(actor,x.Password,db,cfg);
            var name=(x.Username??"").Trim();Rules.Require(name.Length is >=2 and <=64,"اكتب اسم المستخدم أو الرقم الأكاديمي.");
            var target=await db.Users.SingleOrDefaultAsync(u=>u.Active&&(u.Username==name.ToLowerInvariant()||u.UniversityId==name.ToUpperInvariant()))
                ??throw new DomainError("NOT_FOUND","الحساب غير موجود أو معطل.",404);
            await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(CaptchaEndpoints.Gate);await db.Lock(target.Id);
            var now=DateTime.UtcNow;
            await db.AuthAssistances.Where(x=>x.UserId==target.Id&&x.ConsumedAt==null).ExecuteUpdateAsync(p=>p.SetProperty(x=>x.ConsumedAt,now));
            var code=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            var row=new AuthAssistance{UserId=target.Id,IssuedBy=actor.Id,TokenHash=Fingerprint(code,cfg),ExpiresAt=now.AddMinutes(LifetimeMinutes)};
            db.AuthAssistances.Add(row);db.Log(actor.Id,"AccessibleLoginCodeIssued",row.Id,Json.Write(new{targetId=target.Id,expiresAt=row.ExpiresAt,codeNeverLogged=true}));
            await db.SaveChangesAsync();await tx.CommitAsync();return Results.Ok(new{row.Id,code,row.ExpiresAt,username=target.Username});
        }).RequireAuthorization().RequireRateLimiting("play");
        app.MapDelete("/api/owner/security/assistance/{id:guid}",async(Guid id,HttpContext c,AppDb db)=>{
            var actor=await c.Actor(db);Security.Owner(actor);
            await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(CaptchaEndpoints.Gate);
            var row=await db.AuthAssistances.SingleOrDefaultAsync(x=>x.Id==id)??throw new DomainError("NOT_FOUND","الرمز غير موجود.",404);
            row.ConsumedAt??=DateTime.UtcNow;db.Log(actor.Id,"AccessibleLoginCodeRevoked",id);await db.SaveChangesAsync();await tx.CommitAsync();return Results.Ok();
        }).RequireAuthorization().RequireRateLimiting("play");
    }
}
