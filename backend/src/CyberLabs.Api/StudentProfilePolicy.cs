using CyberLabs.Domain;
namespace CyberLabs.Api;
// Administrative edits and security actions are intentionally outside this self-service policy.
public static class StudentProfilePolicy {
 public static bool Locked(User u)=>u.Role=="Student"&&u.Approval=="Approved";
 public static void RequireIdentityRequest(User u)=>Rules.Require(!Locked(u),"بياناتك مقفلة بعد الاعتماد. تواصل مع الإدارة لتصحيحها.","STUDENT_PROFILE_LOCKED",403);
 public static void RequirePersonalUpload(User u,string purpose)=>Rules.Require(u.Role!="Student"||purpose is not ("Avatar" or "Background"),"لا يرفع الطالب صور حساب أو خلفيات شخصية؛ الخلفية تُختار من القائمة التي توفرها الإدارة فقط.","STUDENT_MEDIA_UPLOAD_FORBIDDEN",403);
 public static void RequireSelfProfile(User u,ProfileDto x){
  if(u.Role!="Student")return;
  Rules.Require(x.Username==null&&x.Email==null&&x.UniversityId==null&&x.AcademicYear==null&&x.StudyProgram==null,"تعديل بيانات الهوية من صلاحية الإدارة فقط.","STUDENT_PROFILE_LOCKED",403);
  Rules.Require(x.AvatarAssetId==u.AvatarAssetId,"صورة الحساب المسجلة للطالب للعرض فقط؛ لا يمكن استبدالها أو حذفها من هذا المسار.","STUDENT_PROFILE_LOCKED",403);
  if(Locked(u))Rules.Require(string.Equals(x.FullName?.Trim(),u.FullName,StringComparison.Ordinal),"الاسم وبيانات الطالب مقفلة بعد الاعتماد؛ عدّل الخلفية المعتمدة فقط أو تواصل مع الإدارة.","STUDENT_PROFILE_LOCKED",403);
 }
}
