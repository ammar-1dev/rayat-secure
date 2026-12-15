using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using CyberLabs.Api.Auditing;
namespace CyberLabs.Api;
public static class AuthEndpoints {
 public static void Map(WebApplication app){
 var a=app.MapGroup("/api/auth").RequireRateLimiting("auth");
 a.MapPost("/register",async(RegisterDto x,AppDb db,HttpContext c,IConfiguration cfg)=>{
 await CaptchaEndpoints.Consume(db,c,cfg,"Register",x.Captcha);
 await CaptchaEndpoints.Budget(db,cfg,"register:"+(c.Connection.RemoteIpAddress?.ToString()??"unknown"),350);
 await using var registration=await db.Database.BeginTransactionAsync();await db.Lock(ExperienceEndpoints.IdentityLock);await ExperienceEndpoints.EnsureIdentity(db,x.Username,x.UniversityId,null);Security.Username(x.Username);Rules.Password(x.Password);Rules.Require(x.Password==x.ConfirmPassword,"تأكيد كلمة المرور غير مطابق.");Rules.Require(x.FullName.Trim().Length is >=3 and <=160&&x.UniversityId.Trim().Length is >=2 and <=64 ,"الاسم والرقم الجامعي مطلوبان.");AcademicIdentity.Validate(x.StudyProgram,x.AcademicYear);
 var email=AccountDetails.Email(x.Email);await AccountDetails.UniqueEmail(db,email,null);
 var u=new User{Email=email,Username=x.Username.ToLowerInvariant(),FullName=x.FullName.Trim(),UniversityId=x.UniversityId.Trim().ToUpperInvariant(),AcademicYear=x.AcademicYear,StudyProgram=x.StudyProgram};u.PasswordHash=Security.Hasher.HashPassword(u,x.Password);db.Users.Add(u);await PolicyEndpoints.Accept(db,u.Id,x.PolicyVersion,x.AcceptPolicy);db.Log(u.Id,"StudentRegistered",u.Id);AuditLog.Emit(AuditActions.RegistrationAttempt,new{userId=u.Id,approval="Pending",captchaConsumed=true,passwordNeverLogged=true},target:u.Id.ToString(),context:c,outcome:AuditOutcomes.Success,severity:AuditSeverities.Info);await db.SaveChangesAsync();await registration.CommitAsync();return Results.Ok(new{message="تم إنشاء الحساب، بانتظار موافقة الإدارة."});});
 a.MapPost("/login",async(LoginDto x,AppDb db,HttpContext c,IConfiguration cfg)=>{
 await CaptchaEndpoints.Consume(db,c,cfg,"Login",x.Captcha,x.Username);
 Rules.Require(x.Username.Trim().Length<=64&&x.Password.Length<=128,"بيانات الدخول غير صحيحة.","INVALID_CREDENTIALS",401);
 var login=x.Username.Trim();var matches=await db.Users.Where(u=>u.Username==login.ToLowerInvariant()||(u.UniversityId!=null&&u.UniversityId==login.ToUpperInvariant())).OrderBy(u=>u.Id).Take(2).ToListAsync();var u=matches.Count==1?matches[0]:null;
 await CaptchaEndpoints.Budget(db,cfg,"login:"+(u?.Id.ToString()??login.ToUpperInvariant()),12);
 await using var loginTx=await db.Database.BeginTransactionAsync();if(u!=null){await db.Lock(u.Id);await db.Entry(u).ReloadAsync();}
 var dummy=new User();var hash=u?.PasswordHash??DummyHash;var check=Security.Hasher.VerifyHashedPassword(u??dummy,hash,x.Password);
 Rules.Require(u!=null&&check!=PasswordVerificationResult.Failed&&u.Active,"بيانات الدخول غير صحيحة أو الحساب معطّل.","INVALID_CREDENTIALS",401);
 c.Items["loginUser"]=u!.Id;
 if(BrowserSecurity.Enforced(cfg)){var presence=await db.AccountPresences.AsNoTracking().SingleOrDefaultAsync(p=>p.UserId==u.Id);Rules.Require(presence==null||presence.UntilUtc<=DateTime.UtcNow||!await db.Sessions.AnyAsync(s=>s.Family==presence.Family&&!s.Revoked&&s.ExpiresAt>DateTime.UtcNow),"الحساب مستخدم الآن في صفحة أخرى؛ لا نطرد الصفحة الأولى.","ACCOUNT_ALREADY_ACTIVE",409);}
 if(check==PasswordVerificationResult.SuccessRehashNeeded)u!.PasswordHash=Security.Hasher.HashPassword(u,x.Password);
 var issued=await Security.Issue(u!,db,c,cfg);await loginTx.CommitAsync();return issued;
 }).AddEndpointFilter<LoginAuditFilter>();
 a.MapPost("/refresh",async(AppDb db,HttpContext c,IConfiguration cfg)=>{
 Security.SameOrigin(c);var raw=c.Request.Cookies["cyberlabs_refresh"]??"";var hash=Security.Hash(raw);
 await using var tx=await db.Database.BeginTransactionAsync();
 var s=await db.Sessions.AsNoTracking().SingleOrDefaultAsync(s=>s.Hash==hash);Rules.Require(s!=null,"انتهت الجلسة.","UNAUTHORIZED",401);
 if(BrowserSecurity.Enforced(cfg)){var device=await BrowserSecurity.Current(c,db);Rules.Require(s!.BrowserId==device.Id,"المتصفح غير مطابق للجلسة.","BROWSER_MISMATCH",401);}
 await db.Lock(s!.UserId);await db.Lock(s.Family);s=await db.Sessions.SingleAsync(x=>x.Id==s.Id);
 if(s.Revoked){await db.Sessions.Where(x=>x.Family==s.Family).ExecuteUpdateAsync(p=>p.SetProperty(x=>x.Revoked,true));await tx.CommitAsync();throw new DomainError("SESSION_REUSED","أُبطلت الجلسة لحمايتها؛ سجّل الدخول مجددًا.",401);}
 Rules.Require(s.ExpiresAt>DateTime.UtcNow,"انتهت الجلسة.","UNAUTHORIZED",401);var u=await db.Users.SingleAsync(u=>u.Id==s.UserId);Rules.Require(u.Active,"الحساب معطل.","UNAUTHORIZED",401);
 s.Revoked=true;var result=await Security.Issue(u,db,c,cfg,s.Family);await tx.CommitAsync();return result;
 }).RequireRateLimiting("auth-session");
 a.MapPost("/logout",async(AppDb db,HttpContext c)=>{Security.SameOrigin(c);var hash=Security.Hash(c.Request.Cookies["cyberlabs_refresh"]??"");var s=await db.Sessions.AsNoTracking().SingleOrDefaultAsync(s=>s.Hash==hash);if(s!=null){await using var logoutTx=await db.Database.BeginTransactionAsync();await db.Lock(s.Family);await db.Sessions.Where(x=>x.Family==s.Family).ExecuteUpdateAsync(p=>p.SetProperty(x=>x.Revoked,true));await logoutTx.CommitAsync();}c.Response.Cookies.Delete("cyberlabs_refresh",new(){Path="/api/auth"});c.Response.Cookies.Delete("cyberlabs_media",new(){Path="/api/assets"});c.Response.Cookies.Delete("cyberlabs_library",new(){Path="/api/library/files"});c.Response.Cookies.Delete("cyberlabs_coursework",new(){Path="/api/assignments/files"});c.Response.Cookies.Delete("cyberlabs_transfer",new(){Path="/api/lab-transfer"});return Results.Ok();});
 a.MapGet("/me",async(AppDb db,HttpContext c)=>Security.Profile(await c.Actor(db))).RequireAuthorization();
 a.MapPost("/password",async(PasswordDto x,AppDb db,HttpContext c,IConfiguration cfg)=>{
 await CaptchaEndpoints.Budget(db,cfg,"change-password:"+c.Id(),5);await using var passwordTx=await db.Database.BeginTransactionAsync();await db.Lock(c.Id());var u=await c.Actor(db);Rules.Require(x.CurrentPassword.Length<=128&&Security.Hasher.VerifyHashedPassword(u,u.PasswordHash,x.CurrentPassword)!=PasswordVerificationResult.Failed,"كلمة المرور الحالية غير صحيحة.");Rules.Password(x.NewPassword);Rules.Require(x.NewPassword!=x.CurrentPassword,"اختر كلمة مرور مختلفة.");u.PasswordHash=Security.Hasher.HashPassword(u,x.NewPassword);u.MustChangePassword=false;u.AuthVersion++;await db.Sessions.Where(s=>s.UserId==u.Id).ExecuteUpdateAsync(p=>p.SetProperty(s=>s.Revoked,true));db.Log(u.Id,"PasswordChanged",u.Id);AuditLog.Emit(AuditActions.PasswordChanged,new{userId=u.Id,method="SelfService",sessionsRevoked=true,passwordNeverLogged=true},target:u.Id.ToString(),context:c,outcome:AuditOutcomes.Success,severity:AuditSeverities.Warning);await db.SaveChangesAsync();await passwordTx.CommitAsync();return Results.Ok(new{message="تم التغيير؛ سجّل الدخول بكلمة المرور الجديدة."});}).RequireAuthorization();
 var g=app.MapGroup("/api/users").RequireAuthorization().RequireRateLimiting("play");
 g.MapGet("",async(AppDb db,HttpContext c,string? search,int? page,string? role,string? approval,bool? online)=>{
  var actor=await c.Actor(db);
  Rules.Require(actor.Role is "Doctor" or "Admin" or "SuperAdmin","غير مصرح.","FORBIDDEN",403);
  if(online.HasValue)Security.Admin(actor);
  var now=DateTime.UtcNow;
  var activeSessions=db.Sessions.AsNoTracking().Where(s=>!s.Revoked&&s.ExpiresAt>now);
  var livePresence=db.AccountPresences.AsNoTracking().Where(p=>p.UntilUtc>now)
   .Join(activeSessions.Where(s=>s.BrowserId.HasValue),p=>new{p.UserId,p.Family,p.BrowserId},s=>new{s.UserId,s.Family,BrowserId=s.BrowserId!.Value},(p,s)=>p.UserId).Distinct()
   .Where(id=>db.Users.Any(account=>account.Id==id&&account.Active));
  var q=db.Users.AsNoTracking().AsQueryable();
  if(actor.Role=="Doctor")q=q.Where(x=>x.Role=="Student"&&x.Approval=="Approved"&&x.Active);
  if(!string.IsNullOrWhiteSpace(search)){var term=search.Trim().ToLowerInvariant();q=q.Where(x=>x.Username.Contains(term)||x.FullName.Contains(term)||(x.UniversityId!=null&&x.UniversityId.Contains(term.ToUpper())));}
  if(role!=null)q=q.Where(x=>x.Role==role);
  if(approval!=null)q=q.Where(x=>x.Approval==approval);
  if(online==true)q=q.Where(x=>livePresence.Contains(x.Id));else if(online==false)q=q.Where(x=>!livePresence.Contains(x.Id));
  var total=await q.CountAsync();
  var users=await q.OrderBy(x=>x.Username).Skip((Math.Clamp(page??1,1,100000)-1)*30).Take(30).ToListAsync();
  var presenceByUser=new Dictionary<Guid,LiveAccountPresence>();
  if(actor.Role is "Admin" or "SuperAdmin"){
   var userIds=users.Select(x=>x.Id).ToArray();
   var rows=await(from p in db.AccountPresences.AsNoTracking()
    join s in db.Sessions.AsNoTracking().Where(s=>s.BrowserId.HasValue) on new{p.UserId,p.Family,p.BrowserId} equals new{s.UserId,s.Family,BrowserId=s.BrowserId!.Value}
    join d in db.BrowserDevices.AsNoTracking() on p.BrowserId equals d.Id
    where userIds.Contains(p.UserId)&&p.UntilUtc>now&&!s.Revoked&&s.ExpiresAt>now&&db.Users.Any(account=>account.Id==p.UserId&&account.Active)
    select new{p.UserId,p.UpdatedAt,p.BrowserId,d.Agent}).ToListAsync();
   foreach(var row in rows.GroupBy(x=>x.UserId).Select(g=>g.OrderByDescending(x=>x.UpdatedAt).First()))presenceByUser[row.UserId]=new(row.UpdatedAt,row.BrowserId,row.Agent);
  }
  return new{total,items=users.Select(target=>{
   var onlineNow=presenceByUser.TryGetValue(target.Id,out var presence);
   return new{email=actor.Role!="Doctor"?target.Email:null,target.Id,target.Username,target.FullName,target.UniversityId,target.AcademicYear,target.StudyProgram,academicIdentityNeedsReview=target.Role=="Student"&&!AcademicIdentity.Valid(target.StudyProgram,target.AcademicYear),target.Role,target.Approval,target.Active,target.Catalog,target.MustChangePassword,target.AvatarAssetId,target.BackgroundId,isOnline=onlineNow,lastSeenAt=onlineNow?(DateTime?)presence!.UpdatedAt:null,browserId=onlineNow?(Guid?)presence!.BrowserId:null,browserAgent=onlineNow?presence!.Agent:null};
  })};
 });
 g.MapPost("/accounts",AccountProvisioning.Create);
 g.MapPost("/staff",AccountProvisioning.CreateStaff);
 g.MapPatch("/{id:guid}",async(Guid id,UserPatch x,AppDb db,HttpContext c)=>{
 var actor=await c.Actor(db);Security.Admin(actor);await using var userTx=await db.Database.BeginTransactionAsync();await db.Lock(ExperienceEndpoints.IdentityLock);await db.Lock(id);var u=await db.Users.SingleOrDefaultAsync(u=>u.Id==id)??throw new DomainError("NOT_FOUND","الحساب غير موجود.",404);Rules.Require(u.Role!="SuperAdmin"&&u.Id!=actor.Id,"لا يمكن تعديل المالك أو حسابك بهذا المسار.","FORBIDDEN",403);if(u.Role!="Student")Security.Owner(actor);
 await AccountDetails.Apply(u,x,db);
 if(x.Catalog!=null){Security.Owner(actor);Rules.Require(u.Role=="Admin","صلاحية الكتالوج خاصة بالمشرف.");u.Catalog=x.Catalog.Value;}
 if(x.Active!=null)u.Active=x.Active.Value;
 if(x.Approval!=null){Rules.Require(u.Role=="Student"&&x.Approval is "Approved" or "Rejected" or "Pending","حالة الموافقة غير صحيحة.");u.Approval=x.Approval;}
 u.AuthVersion++;await db.Sessions.Where(s=>s.UserId==u.Id).ExecuteUpdateAsync(p=>p.SetProperty(s=>s.Revoked,true));db.Log(actor.Id,"UserUpdated",u.Id,Json.Write(x));await db.SaveChangesAsync();await userTx.CommitAsync();return Security.Profile(u);
 });
 g.MapPost("/{id:guid}/reset-password",async(Guid id,ResetDto x,AppDb db,HttpContext c)=>{var actor=await c.Actor(db);Security.Admin(actor);await using var resetTx=await db.Database.BeginTransactionAsync();await db.Lock(id);var u=await db.Users.SingleOrDefaultAsync(x=>x.Id==id)??throw new DomainError("NOT_FOUND","غير موجود.",404);Rules.Require(u.Role!="SuperAdmin","لا يسمح بإعادة تعيين كلمة مرور المالك هنا.","FORBIDDEN",403);if(u.Role!="Student")Security.Owner(actor);Rules.Password(x.Password);u.PasswordHash=Security.Hasher.HashPassword(u,x.Password);u.MustChangePassword=true;u.AuthVersion++;await db.Sessions.Where(s=>s.UserId==u.Id).ExecuteUpdateAsync(p=>p.SetProperty(s=>s.Revoked,true));db.Log(actor.Id,"PasswordReset",id);AuditLog.Emit(AuditActions.PasswordReset,new{targetUserId=id,resetBy=actor.Id,mustChangePassword=true,passwordNeverLogged=true},target:id.ToString(),context:c,outcome:AuditOutcomes.Success,severity:AuditSeverities.Warning);await db.SaveChangesAsync();await resetTx.CommitAsync();return Results.Ok();});
 g.MapPost("/identity-requests",async(IdentityDto x,AppDb db,HttpContext c)=>{var u=await c.Actor(db);StudentProfilePolicy.RequireIdentityRequest(u);Security.Student(u);Rules.Require(x.UniversityId.Trim().Length is >=2 and <=64 ,"الهوية الأكاديمية غير صحيحة.");AcademicIdentity.Validate(x.StudyProgram,x.AcademicYear);var r=new IdentityRequest{StudentId=u.Id,UniversityId=x.UniversityId.Trim().ToUpperInvariant(),AcademicYear=x.AcademicYear,StudyProgram=x.StudyProgram};db.IdentityRequests.Add(r);await db.SaveChangesAsync();return r;});
 g.MapGet("/identity-requests",async(AppDb db,HttpContext c)=>{Security.Admin(await c.Actor(db));return await db.IdentityRequests.Where(x=>x.Status=="Pending").Join(db.Users,r=>r.StudentId,u=>u.Id,(r,u)=>new{r.Id,u.Username,r.UniversityId,r.AcademicYear,r.StudyProgram,r.CreatedAt}).OrderBy(x=>x.CreatedAt).ToListAsync();});
 g.MapPost("/identity-requests/{id:guid}",async(Guid id,DecisionDto x,AppDb db,HttpContext c)=>{var a=await c.Actor(db);Security.Admin(a);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(id);var r=await db.IdentityRequests.SingleOrDefaultAsync(r=>r.Id==id)??throw new DomainError("NOT_FOUND","الطلب غير موجود.",404);Rules.Require(r.Status=="Pending","تمت مراجعة الطلب.","CONFLICT",409);r.Status=x.Approve?"Approved":"Rejected";if(x.Approve){AcademicIdentity.Validate(r.StudyProgram,r.AcademicYear);var u=await db.Users.SingleAsync(u=>u.Id==r.StudentId);await db.Lock(ExperienceEndpoints.IdentityLock);await ExperienceEndpoints.EnsureIdentity(db,u.Username,r.UniversityId,u.Id);u.UniversityId=r.UniversityId;u.AcademicYear=r.AcademicYear;u.StudyProgram=r.StudyProgram;}db.Log(a.Id,"IdentityReviewed",id,r.Status);await db.SaveChangesAsync();await tx.CommitAsync();return Results.Ok();});
 }
 private sealed record LiveAccountPresence(DateTime UpdatedAt,Guid BrowserId,string Agent);
 static readonly string DummyHash=Security.Hasher.HashPassword(new User(),"DummyPassword934!NeverUsed");
}
