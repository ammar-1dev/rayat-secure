using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
namespace CyberLabs.Domain;
public class CourseworkSettings { public int Id{get;set;}=1; public bool Enabled{get;set;} public int Version{get;set;} }
public class Coursework:Entity { public Guid? AudienceId{get;set;} public Guid DoctorId{get;set;} public string Subject{get;set;}=""; public string Title{get;set;}=""; public string Level{get;set;}=""; public string Kind{get;set;}="Report"; public string Instructions{get;set;}=""; public DateTime OpensAt{get;set;} public DateTime ClosesAt{get;set;} public string Status{get;set;}="Draft"; public string CodeHash{get;set;}=""; public int Revision{get;set;} }
public class CourseworkAccess { public Guid AssignmentId{get;set;} public Guid StudentId{get;set;} public DateTime JoinedAt{get;set;}=DateTime.UtcNow; }
// Staging is separate from the immutable final receipt. Cancellation never deletes a final submission.
public class CourseworkUpload:Entity { public Guid AssignmentId{get;set;} public Guid StudentId{get;set;} public string FullName{get;set;}=""; public string UniversityId{get;set;}=""; public string FileName{get;set;}=""; public long Bytes{get;set;} public long Received{get;set;} public string State{get;set;}="Uploading"; }
public class CourseworkSubmission:Entity { public Guid AssignmentId{get;set;} public Guid StudentId{get;set;} public Guid UploadId{get;set;} public string FullName{get;set;}=""; public string UniversityId{get;set;}=""; public string FileName{get;set;}=""; public long Bytes{get;set;} public string Sha256{get;set;}=""; public DateTime SubmittedAt{get;set;}=DateTime.UtcNow; }
public class CourseworkExport:Entity { public Guid AssignmentId{get;set;} public string Status{get;set;}="Queued"; public string Phase{get;set;}="Queued"; public Guid LeaseToken{get;set;} public DateTime UpdatedAt{get;set;}=DateTime.UtcNow; public string StorageKey{get;set;}=""; public string Error{get;set;}=""; public int TotalFiles{get;set;} public int CompletedFiles{get;set;} public long TotalBytes{get;set;} public long CopiedBytes{get;set;} public long ReservedBytes{get;set;} public long Bytes{get;set;} public string Sha256{get;set;}=""; }
public static class CourseworkRules {
 public const long MaxBytes=250L*1000*1000; public const int ChunkBytes=4*1024*1024;
 public static readonly string[] Kinds=["Report","Project","Practical","Research","Other"];
 public static string NormalizeName(string value)=>Regex.Replace(new string(value.Normalize(NormalizationForm.FormKC).Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.Format).ToArray()).Trim(),@"\s+"," ");
 public static string Extension(string name)=>name.EndsWith(".tar.gz",StringComparison.OrdinalIgnoreCase)?".tar.gz":Path.GetExtension(name).ToLowerInvariant();
 public static bool ValidCode(string code)=>Regex.IsMatch(code,@"\A[0-9]{10}\z");
 public static bool IsOpen(Coursework a,DateTime now)=>a.Status=="Published"&&a.OpensAt<=now&&now<a.ClosesAt;
 public static string CheckFile(string fullName,string name,long bytes){
  var expected=NormalizeName(fullName);var ext=Extension(name);
  Rules.Require(expected.Length is >=3 and <=160&&!expected.Any(c=>char.IsControl(c)||"/\\:*?\"<>|".Contains(c))&&!Regex.IsMatch(expected,@"\A(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\.|$)",RegexOptions.IgnoreCase),"راجع اسمك الكامل في الملف الشخصي؛ يجب أن يصلح لتسمية ملف.");
  Rules.Require(bytes>0&&bytes<=MaxBytes,"حجم ملف التكليف يجب أن يكون حتى 250MB.","FILE_TOO_LARGE",413);
  Rules.Require(new[]{".zip",".rar",".7z",".tar",".tar.gz",".tgz"}.Contains(ext),"ارفع ZIP أو RAR أو 7Z أو TAR أو TAR.GZ أو TGZ.","FILE_TYPE",415);
  Rules.Require(name.Length<=200&&!name.Any(c=>char.IsControl(c)||"/\\:*?\"<>|".Contains(c))&&string.Equals(NormalizeName(name[..^ext.Length]),expected,StringComparison.OrdinalIgnoreCase),"اسم الملف يجب أن يطابق اسمك المسجل: "+expected+ext,"STUDENT_FILENAME",400);
  return expected+ext;
 }
 public static void Validate(Coursework a){Rules.Require(a.Subject.Trim().Length is >=2 and <=160&&a.Title.Trim().Length is >=2 and <=160&&a.Level.Trim().Length is >=1 and <=100&&Kinds.Contains(a.Kind),"أكمل المادة والعنوان والسنة/المستوى ونوع التكليف.");Rules.Require(a.Instructions.Length<=50000&&RichTextContent.HasText(a.Instructions),"اكتب تعليمات التكليف ضمن 50000 محرف.");Rules.Require(a.OpensAt<a.ClosesAt&&a.ClosesAt>DateTime.UtcNow,"وقت الإغلاق يجب أن يكون بعد الفتح وفي المستقبل.");}
 public static string SafeSegment(string s,int max=60){var clean=new string(NormalizeName(s).Select(c=>char.IsLetterOrDigit(c)||c is ' ' or '_' or '-' or '.'?c:'_').ToArray()).Trim(' ','.');return clean.Length==0?"student":clean[..Math.Min(clean.Length,max)];}
 public static string Csv(string s){if(s.Length>0&&"=+-@\t\r\n".Contains(s[0]))s="'"+s;return "\""+s.Replace("\"","\"\"")+"\"";}
}
