using System.Text.Json;
using CyberLabs.Api.Auditing;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;
public record PlatformPolicy(string Operator,string Country,string Contact,string Terms,string Privacy,bool Published,string Version="");
public record PolicyAcceptance(string Version,bool Accept);
public static class PolicyEndpoints {
 public static readonly PlatformPolicy Draft=new("","","","تُستخدم RayatSecure للتعلّم والتدريب على البيئات المصرح بها فقط. يمنع مهاجمة أنظمة الغير أو نشر بياناتهم أو مشاركة الحسابات والحلول بغير إذن. حقوق المحتوى لأصحابه، ويلتزم المشغل بالحصول على حقوق المواد المنشورة. تُحدد درجات التقييم ومحاولاته وتكاليف كشف التوضيح قبل استخدامها. تخضع هذه المسودة لاعتماد الجهة المشغلة قبل فتح التسجيل.","نعالج الاسم والبريد الإلكتروني ومعرف الحساب والرقم الأكاديمي وسنة الدراسة ونتائج الاختبارات وتقدم الأنشطة وسجلات الاستخدام اللازمة للتشغيل والحماية. يُسجل تقدم الفيديو للتحقق من الإنجاز لا لإثبات الانتباه. لا يوجد ربط نشط بخدمة ذكاء اصطناعي. يقتصر الوصول على الصلاحيات المعتمدة، وقد تظهر أسماء الحسابات في ترتيب المنصة والغرف. لا تُحذف سجلات الدراسة تلقائيًا قبل اعتماد سياسة احتفاظ. يراجع المشغل طلبات التصحيح والخصوصية عبر وسيلة التواصل المنشورة، ويحدد التزامات بلده وإجراءات النسخ والاستعادة قبل النشر.",false);
 // Operational audit envelopes share the PolicyPublished action name but are NOT policy documents.
 // Exclude them before choosing the current version; never serialize their missing fields as a policy.
 public static async Task<PlatformPolicy> Current(AppDb db){var a=await db.Audits.AsNoTracking().Where(a=>a.Action=="PolicyPublished"&&!a.Detail.Contains(AuditEnvelope.Marker)).OrderByDescending(a=>a.CreatedAt).ThenByDescending(a=>a.Id).FirstOrDefaultAsync();return a==null?Draft:ParseDocument(a.Detail);}
 public static PlatformPolicy ParseDocument(string detail){
  try{var p=Json.Read<PlatformPolicy>(detail);if(p is null||p.Operator is null||p.Country is null||p.Contact is null||p.Terms is null||p.Privacy is null||p.Version is null)return Draft;
   if(p.Published&&(string.IsNullOrWhiteSpace(p.Version)||string.IsNullOrWhiteSpace(p.Operator)||string.IsNullOrWhiteSpace(p.Contact)||string.IsNullOrWhiteSpace(p.Terms)||string.IsNullOrWhiteSpace(p.Privacy)))return Draft;
   return p;
  }catch(JsonException){return Draft;}catch(ArgumentException){return Draft;}
 }
 public static async Task Accept(AppDb db,Guid user,string? version,bool accept){var p=await Current(db);Rules.Require(p.Published,"لم تعتمد الإدارة بيانات الجهة وسياسات المنصة بعد.","POLICY_NOT_READY",409);Rules.Require(accept&&version==p.Version,"اقرأ النسخة الحالية ووافق عليها صراحةً.","POLICY_ACCEPTANCE_REQUIRED",409);db.Log(user,"PolicyAccepted",p.Version);}
 public static void Map(WebApplication app){
  app.MapGet("/api/policy",async(AppDb db,HttpContext c)=>{c.Response.Headers.CacheControl="no-store";return await Current(db);});
  app.MapGet("/api/policy/status",async(AppDb db,HttpContext c)=>{var u=await c.Actor(db);var p=await Current(db);return new{policy=p,accepted=p.Published&&await db.Audits.AnyAsync(a=>a.ActorId==u.Id&&a.Action=="PolicyAccepted"&&a.Target==p.Version)};}).RequireAuthorization();
  app.MapPost("/api/policy/accept",async(PolicyAcceptance x,AppDb db,HttpContext c)=>{var u=await c.Actor(db);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(u.Id);await Accept(db,u.Id,x.Version,x.Accept);await db.SaveChangesAsync();await tx.CommitAsync();return Results.Ok();}).RequireAuthorization().RequireRateLimiting("auth");
  app.MapPut("/api/policy",async(PlatformPolicy x,AppDb db,HttpContext c)=>{var u=await c.Actor(db);Security.Owner(u);Rules.Require(x.Operator.Trim().Length is >=2 and <=200&&x.Country.Trim().Length is >=2 and <=100&&x.Contact.Trim().Length is >=3 and <=300&&x.Terms.Trim().Length is >=50 and <=20000&&x.Privacy.Trim().Length is >=50 and <=20000,"أكمل بيانات الجهة والتواصل ونصوص السياسات ضمن الحدود قبل اعتمادها.");var p=x with{Version=Guid.NewGuid().ToString("N")};db.Log(u.Id,"PolicyPublished",p.Version,Json.Write(p));await db.SaveChangesAsync();return p;}).RequireAuthorization();
 }
}
public sealed class PolicyFilter:IEndpointFilter {
 public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context,EndpointFilterDelegate next){var c=context.HttpContext;var db=c.RequestServices.GetRequiredService<AppDb>();var u=await c.Actor(db);if(u.Role=="Student"){var p=await PolicyEndpoints.Current(db);Rules.Require(p.Published&&await db.Audits.AnyAsync(a=>a.ActorId==u.Id&&a.Action=="PolicyAccepted"&&a.Target==p.Version),"يجب اعتماد وموافقة سياسة المنصة الحالية قبل الدراسة.","POLICY_ACCEPTANCE_REQUIRED",409);}return await next(context);}
}
