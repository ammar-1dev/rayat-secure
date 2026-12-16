using System.Net.Mail;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;
public static class AccountDetails {
 public static string Email(string? raw){var text=(raw??"").Trim();Rules.Require(text.Length is >=3 and <=254&&!text.Any(char.IsWhiteSpace)&&MailAddress.TryCreate(text,out var parsed)&&parsed.Address==text&&text.Contains('.'),"أدخل بريدًا إلكترونيًا صحيحًا؛ البريد مطلوب للحساب الجديد وعند تعديل بياناته.","EMAIL_REQUIRED");return text.ToLowerInvariant();}
 public static async Task UniqueEmail(AppDb db,string email,Guid? except)=>Rules.Require(!await db.Users.AnyAsync(u=>u.Email==email&&u.Id!=except),"هذا البريد مستخدم لحساب آخر.","EMAIL_CONFLICT",409);
 public static async Task Apply(User u,UserPatch x,AppDb db){
  var editing=x.FullName!=null||x.Username!=null||x.Email!=null||x.UniversityId!=null||x.AcademicYear!=null||x.StudyProgram!=null;if(!editing)return;
  var username=(x.Username??u.Username).Trim();var name=(x.FullName??u.FullName).Trim();Security.UsernameForEdit(u.Username,username);Rules.Require(name.Length is >=3 and <=160,"الاسم الكامل من3إلى160محرفًا.");
  var email=Email(x.Email??u.Email);var university=u.UniversityId;
  if(u.Role=="Student"){university=(x.UniversityId??u.UniversityId??"").Trim().ToUpperInvariant();Rules.Require(university.Length is >=2 and <=64,"الرقم الجامعي مطلوب.");AcademicIdentity.Validate(x.StudyProgram??u.StudyProgram,x.AcademicYear??u.AcademicYear);}
  else Rules.Require(x.UniversityId==null&&x.AcademicYear==null&&x.StudyProgram==null,"البيانات الأكاديمية خاصة بالطالب.");
  await ExperienceEndpoints.EnsureIdentity(db,username,university,u.Id);await UniqueEmail(db,email,u.Id);
  u.Username=username.ToLowerInvariant();u.FullName=name;u.Email=email;u.UniversityId=university;if(u.Role=="Student"){u.AcademicYear=x.AcademicYear??u.AcademicYear;u.StudyProgram=x.StudyProgram??u.StudyProgram;}
 }
}
