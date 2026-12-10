using CyberLabs.Domain;
using CyberLabs.Infrastructure;
namespace CyberLabs.Api;

// Administrative creation does not impersonate student policy consent.
// Reuse the identity lock also used by public registration and identity approvals.
public static class AccountProvisioning {
 public static bool CanCreate(string actorRole,string targetRole)=>
  actorRole=="SuperAdmin" && targetRole is "Student" or "Doctor" or "Admin" ||
  actorRole=="Admin" && targetRole is "Student" or "Doctor";
 public static User Prepare(User actor,CreateAccountDto x){
  Security.Admin(actor);
  Rules.Require(CanCreate(actor.Role,x.Role),"لا تملك صلاحية إنشاء هذا النوع من الحسابات. إنشاء المشرفين متاح للمالك فقط.","ACCOUNT_ROLE_FORBIDDEN",403);
  var username=(x.Username??"").Trim();var fullName=(x.FullName??"").Trim();var password=x.Password??"";
  Security.Username(username);Rules.Password(password);
  Rules.Require(password==x.ConfirmPassword,"تأكيد كلمة المرور غير مطابق.");
  Rules.Require(fullName.Length is >=3 and <=160,"الاسم الكامل يجب أن يكون من 3 إلى 160 محرفًا.");
  string? academic=null;var year=1;
  if(x.Role=="Student"){
   academic=(x.UniversityId??"").Trim().ToUpperInvariant();
   Rules.Require(academic.Length is >=2 and <=64,"الرقم الأكاديمي مطلوب للطالب.");
   AcademicIdentity.Validate(x.StudyProgram,x.AcademicYear);year=x.AcademicYear!.Value;
  }else Rules.Require(string.IsNullOrWhiteSpace(x.UniversityId)&&x.AcademicYear==null,"البيانات الأكاديمية مخصصة لحساب الطالب فقط.");
  var email=AccountDetails.Email(x.Email);
  var u=new User{Email=email,Username=username.ToLowerInvariant(),FullName=fullName,Role=x.Role,UniversityId=academic,AcademicYear=year,StudyProgram=x.StudyProgram,Approval="Approved",Active=true,MustChangePassword=true,Catalog=false};
  u.PasswordHash=Security.Hasher.HashPassword(u,password);return u;
 }
 public static async Task<object> Create(CreateAccountDto x,AppDb db,HttpContext c){
  var actor=await c.Actor(db);var u=Prepare(actor,x);
  await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(ExperienceEndpoints.IdentityLock);
  await ExperienceEndpoints.EnsureIdentity(db,u.Username,u.UniversityId,null);await AccountDetails.UniqueEmail(db,u.Email!,null);
  db.Users.Add(u);db.Log(actor.Id,u.Role=="Student"?"StudentCreatedByAdmin":"StaffCreated",u.Id,Json.Write(new{u.Role,u.Approval,u.MustChangePassword}));
  await db.SaveChangesAsync();await tx.CommitAsync();return Security.Profile(u);
 }
 public static Task<object> CreateStaff(StaffDto x,AppDb db,HttpContext c)=>Create(new(x.Username,x.FullName,x.Role,x.Password,x.Password,Email:x.Email),db,c);
}
public record CreateAccountDto(string Username,string FullName,string Role,string Password,string ConfirmPassword,string? UniversityId=null,int? AcademicYear=null,string StudyProgram="Bachelor",string? Email=null);
