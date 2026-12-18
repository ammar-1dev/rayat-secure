using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
namespace CyberLabs.Api;
public static class Security {
 public static string Hash(string x)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(x)));
 public static string HashFlag(string key,string flag)=>Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(key),Encoding.UTF8.GetBytes(flag.Trim())));
 public static Guid Id(this HttpContext c)=>Guid.Parse(c.User.FindFirstValue(ClaimTypes.NameIdentifier)!);
 public static async Task<User> Actor(this HttpContext c,AppDb db)=>await db.Users.SingleAsync(u=>u.Id==c.Id());
 public static void Admin(User u)=>Rules.Require(u.Role is "Admin" or "SuperAdmin","هذه العملية للإدارة فقط.","FORBIDDEN",403);
 public static void Owner(User u)=>Rules.Require(u.Role=="SuperAdmin","هذه العملية لمالك المنصة فقط.","FORBIDDEN",403);
 public static void Catalog(User u){Admin(u);Rules.Require(u.Role=="SuperAdmin"||u.Catalog,"لا تملك صلاحية إدارة الكتالوج.","FORBIDDEN",403);}
 public static void Student(User u)=>Rules.Require(u.Role=="Student"&&u.Approval=="Approved"&&u.Active,"يتطلب طالبًا نشطًا ومعتمدًا.","STUDENT_NOT_APPROVED",403);
 public static void ManageRoom(User u,Room r)=>Rules.Require(u.Role is "Admin" or "SuperAdmin" || u.Role=="Doctor"&&r.DoctorId==u.Id,"لا تملك هذه الغرفة.","FORBIDDEN",403);
 public static void RoomOpen(Room r)=>Rules.Require(r.Status=="Active"&&r.ExpiresAt>DateTime.UtcNow,"الغرفة غير نشطة أو انتهت مدتها.","ROOM_CLOSED",409);
 public static object Profile(User u)=>Profile(u,true);
 public static object Profile(User u,bool includeEmail)=>new{email=includeEmail?u.Email:null,u.Id,u.Username,u.FullName,u.UniversityId,u.AcademicYear,u.StudyProgram,academicIdentityNeedsReview=u.Role=="Student"&&!AcademicIdentity.Valid(u.StudyProgram,u.AcademicYear),u.Role,u.Approval,u.Active,u.Catalog,u.MustChangePassword,u.AvatarAssetId,u.BackgroundId};
 public static void SameOrigin(HttpContext c){
 Rules.Require(c.Request.Headers["X-CyberLabs"]=="1","ترويسة الحماية مطلوبة.","CSRF_REJECTED",403);
 var origin=c.Request.Headers.Origin.ToString();
 if(origin!="")Rules.Require(Uri.TryCreate(origin,UriKind.Absolute,out var uri)&&uri.Scheme.Equals(c.Request.Scheme,StringComparison.OrdinalIgnoreCase)&&uri.Authority.Equals(c.Request.Host.Value,StringComparison.OrdinalIgnoreCase),"مصدر الطلب غير مسموح.","CSRF_REJECTED",403);
 }
 public static string Token(User u,IConfiguration cfg,Guid sessionId){
 var claims=new[]{new Claim(ClaimTypes.NameIdentifier,u.Id.ToString()),new Claim(ClaimTypes.Role,u.Role),new Claim("version",u.AuthVersion.ToString()),new Claim("session_id",sessionId.ToString())};
 return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken("CyberLabs","CyberLabs",claims,expires:DateTime.UtcNow.AddMinutes(10),signingCredentials:new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(cfg["Jwt:Key"]!)),SecurityAlgorithms.HmacSha256)));
 }
 public static async Task<object> Issue(User u,AppDb db,HttpContext c,IConfiguration cfg,Guid? family=null){
 var now=DateTime.UtcNow;var started=family.HasValue?await db.Sessions.Where(s=>s.Family==family.Value).MinAsync(s=>s.CreatedAt):now;
 var expires=CaptchaRules.FamilyExpiry(started);Rules.Require(expires>now,"انتهت مدة الجلسة؛ سجّل الدخول مجددًا.","UNAUTHORIZED",401);
 var device=await BrowserSecurity.Ensure(c,db);c.Items["browserHash"]=device.TokenHash;if(!family.HasValue&&BrowserSecurity.Enforced(cfg))await db.Sessions.Where(x=>x.UserId==u.Id&&!x.Revoked).ExecuteUpdateAsync(p=>p.SetProperty(x=>x.Revoked,true));
 var token=Convert.ToHexString(RandomNumberGenerator.GetBytes(48));var s=new Session{BrowserId=device.Id,UserId=u.Id,Hash=Hash(token),ExpiresAt=expires,Family=family??Guid.NewGuid()};db.Sessions.Add(s);await db.SaveChangesAsync();
 c.Response.Cookies.Append("cyberlabs_refresh",token,new CookieOptions{HttpOnly=true,Secure=!c.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment(),SameSite=SameSiteMode.Strict,Path="/api/auth",Expires=s.ExpiresAt});
 var access=Token(u,cfg,s.Id);c.Response.Cookies.Append("cyberlabs_media",access,new CookieOptions{HttpOnly=true,Secure=!c.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment(),SameSite=SameSiteMode.Strict,Path="/api/assets",MaxAge=TimeSpan.FromMinutes(10)});c.Response.Cookies.Append("cyberlabs_library",access,new CookieOptions{HttpOnly=true,Secure=!c.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment(),SameSite=SameSiteMode.Strict,Path="/api/library/files",MaxAge=TimeSpan.FromMinutes(10)});c.Response.Cookies.Append("cyberlabs_coursework",access,new CookieOptions{HttpOnly=true,Secure=!c.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment(),SameSite=SameSiteMode.Strict,Path="/api/assignments/files",MaxAge=TimeSpan.FromMinutes(10)});c.Response.Cookies.Append("cyberlabs_transfer",access,new CookieOptions{HttpOnly=true,Secure=!c.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment(),SameSite=SameSiteMode.Strict,Path="/api/lab-transfer",MaxAge=TimeSpan.FromMinutes(10)});return new{accessToken=access,user=Profile(u)};
 }
 public static void Username(string s)=>Rules.Require(System.Text.RegularExpressions.Regex.IsMatch(s,"^[a-zA-Z0-9_]{3}$"),"اسم المستخدم: 3 محارف بالضبط من الأحرف الإنجليزية أو الأرقام أو _. ");
 public static void UsernameForEdit(string current,string next){if(!string.Equals(current,next,StringComparison.OrdinalIgnoreCase))Username(next);}
 public static PasswordHasher<User> Hasher {get;}=new(Microsoft.Extensions.Options.Options.Create(new PasswordHasherOptions{IterationCount=210000}));
}
public record RegisterDto(string Username,string FullName,string UniversityId,int AcademicYear,string Password,string ConfirmPassword,string? PolicyVersion=null,bool AcceptPolicy=false,CaptchaProof? Captcha=null,string StudyProgram="Bachelor",string? Email=null);
public record LoginDto(string Username,string Password,CaptchaProof? Captcha=null);
public record PasswordDto(string CurrentPassword,string NewPassword);
public record StaffDto(string Username,string FullName,string Role,string Password,string? Email=null);
public record UserPatch(string? Approval=null,bool? Active=null,bool? Catalog=null,string? FullName=null,string? Username=null,string? Email=null,string? UniversityId=null,int? AcademicYear=null,string? StudyProgram=null);
public record IdentityDto(string UniversityId,int AcademicYear,string StudyProgram="Bachelor");
public record DecisionDto(bool Approve);
public record ResetDto(string Password);
public record LabDto(string Name,string Description,string Kind,decimal TotalPoints,int Minutes,Definition Definition,int Revision);
public record PublishDto(bool Published);
public record FlagDto(string Flag);
public record RoomDto(string Name,bool ShowTopThree,List<Guid> LabIds,List<Guid> StudentIds,List<Guid>? GroupIds=null,Dictionary<Guid,int>? GroupRevisions=null,bool BindBrowser=false,int DurationMinutes=120,string LabOrder="Free");
public record JoinDto(string Code);
public record StartDto(Guid? RoomId);
public record AnswerDto(Dictionary<Guid,List<Guid>> Answers,List<Guid>? ReviewQuestionIds=null,Guid? CurrentQuestionId=null);
public record CollectionDto(string Name,string Description,bool Active,List<Guid> LabIds);
public record AchievementDto(string Name,string Description,string Rule,int Threshold,bool Active,string Scope="Platform",Guid? ScopeId=null,Guid? BadgeAssetId=null);
