using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using CyberLabs.Api;
using CyberLabs.Api.Auditing;
using CyberLabs.Api.Studio;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
if(args.Length==3&&args[0]=="--reference-extract"){await ReferencePdfExtraction.Run(args[1],args[2]);return;}
var b=WebApplication.CreateBuilder(args);
b.Configuration.AddJsonFile("appsettings.Local.json",optional:true).AddEnvironmentVariables();
SimulationRuntimeAvailability.EnforceProductionLock(b.Configuration,b.Environment.IsProduction());
CloudDeployment.Configure(b);
var key=b.Configuration["Jwt:Key"]??"";
if(key.Length<48)throw new InvalidOperationException("Jwt:Key must contain at least 48 characters. Run scripts/setup.ps1.");
if((b.Configuration["Security:FlagKey"]??"").Length<48)throw new InvalidOperationException("Security:FlagKey missing.");
b.Services.AddDbContext<AppDb>(o=>{
 var privateSchema=b.Configuration["Database:Schema"]=="cyberlabs";
 var connection=b.Configuration.GetConnectionString("Database");
 if(privateSchema){connection=DeploymentSettings.WireConnection(new NpgsqlConnectionStringBuilder(connection));o.AddInterceptors(new PrivateSchemaInterceptor());}
 o.UseNpgsql(connection,n=>{n.MigrationsAssembly("CyberLabs.Infrastructure");if(privateSchema)n.MigrationsHistoryTable("__EFMigrationsHistory","cyberlabs");});
});
b.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o=>{
 o.TokenValidationParameters=new(){ValidateIssuer=true,ValidIssuer="CyberLabs",ValidateAudience=true,ValidAudience="CyberLabs",ValidateLifetime=true,ValidateIssuerSigningKey=true,IssuerSigningKey=new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),ValidAlgorithms=[SecurityAlgorithms.HmacSha256],ClockSkew=TimeSpan.FromSeconds(5)};
 o.Events=new JwtBearerEvents{OnMessageReceived=c=>{if(!c.Request.Headers.ContainsKey("Authorization")&&c.Request.Method=="GET"&&(c.Request.Path.StartsWithSegments("/api/assets")||c.Request.Path.StartsWithSegments("/api/library/files")||c.Request.Path.StartsWithSegments("/api/assignments/files")||c.Request.Path.StartsWithSegments("/api/lab-transfer"))&&(c.Request.Path.Value!.EndsWith("/content")||c.Request.Path.Value.EndsWith("/download")))c.Token=c.Request.Cookies[c.Request.Path.StartsWithSegments("/api/lab-transfer")?"cyberlabs_transfer":c.Request.Path.StartsWithSegments("/api/assignments/files")?"cyberlabs_coursework":c.Request.Path.StartsWithSegments("/api/library/files")?"cyberlabs_library":"cyberlabs_media"];return Task.CompletedTask;},OnTokenValidated=async c=>{var db=c.HttpContext.RequestServices.GetRequiredService<AppDb>();if(!Guid.TryParse(c.Principal!.FindFirstValue(ClaimTypes.NameIdentifier),out var id)){c.Fail("Invalid subject");return;}var u=await db.Users.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id);var validSession=Guid.TryParse(c.Principal!.FindFirstValue("session_id"),out var sessionId)&&await db.Sessions.AnyAsync(s=>s.Id==sessionId&&s.UserId==id&&!s.Revoked&&s.ExpiresAt>DateTime.UtcNow);if(BrowserSecurity.Enforced(b.Configuration)){var browserHash=BrowserSecurity.Hash(c.HttpContext);validSession=validSession&&browserHash!=null&&await db.Sessions.AnyAsync(s=>s.Id==sessionId&&db.BrowserDevices.Any(d=>d.Id==s.BrowserId&&d.TokenHash==browserHash));}if(u==null||!u.Active||!validSession||u.Role!=c.Principal!.FindFirstValue(ClaimTypes.Role)||u.AuthVersion.ToString()!=c.Principal!.FindFirstValue("version"))c.Fail("Revoked");},OnChallenge=c=>{c.HandleResponse();c.Response.StatusCode=401;return c.Response.WriteAsJsonAsync(new{code="UNAUTHORIZED",message="سجّل الدخول للمتابعة."});},OnForbidden=c=>{c.Response.StatusCode=403;return c.Response.WriteAsJsonAsync(new{code="FORBIDDEN",message="غير مصرح."});}};
});
b.Services.ConfigureHttpJsonOptions(o=>{o.SerializerOptions.MaxDepth=32;o.SerializerOptions.RespectNullableAnnotations=true;});
b.Services.AddAuthorization();
b.Services.AddCyberLabsAuditing(b.Configuration,b.Environment);
b.Services.AddSingleton<FileVault>();
b.Services.AddSingleton<ManagedAgentClient>();b.Services.AddHostedService<ManagedEnvironmentWorker>();
b.Services.AddSingleton<LocalReferenceService>();b.Services.AddSingleton<LocalAssistantGate>();b.Services.AddSingleton<ReferenceWorker>();b.Services.AddHostedService(sp=>sp.GetRequiredService<ReferenceWorker>());
b.Services.AddSingleton<StudioStore>();
b.Services.AddSingleton(sp=>new CyberLabs.Backup.BackupState(CloudDeployment.Enabled(b.Configuration)?DeploymentSettings.DataRoot(b.Configuration):b.Configuration["Backup:ProjectRoot"]??Path.GetFullPath(Path.Combine(b.Environment.ContentRootPath,".."))));
b.Services.AddSingleton<IBackupSecretsProvider,WindowsBackupSecretsProvider>();
b.Services.AddSingleton<IBackupSnapshotObserver,BackupSnapshotObserver>();
b.Services.AddSingleton<ResourceGovernor>();b.Services.AddSingleton<LabTransferStore>();
b.Services.AddSingleton<LocalBackupService>();
b.Services.AddHostedService(sp=>sp.GetRequiredService<LocalBackupService>());b.Services.AddHostedService<LabTransferWorker>();
b.Services.AddHostedService<LifecycleWorker>();b.Services.AddHostedService<SimulationLifecycle>();
b.Services.AddHostedService<CourseworkExportWorker>();
b.Services.AddSingleton<ReportJobsR14>();b.Services.AddHostedService<ReportWorkerR14>();
b.Services.AddRateLimiter(o=>{
 o.RejectionStatusCode=429;
 o.AddPolicy("reporting-read",c=>RateLimitPartition.GetFixedWindowLimiter(c.User.FindFirstValue(ClaimTypes.NameIdentifier)??"unknown",_=>new(){PermitLimit=180,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
 o.AddPolicy("reporting-create",c=>RateLimitPartition.GetFixedWindowLimiter(c.User.FindFirstValue(ClaimTypes.NameIdentifier)??"unknown",_=>new(){PermitLimit=30,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
 o.AddPolicy("backup-sensitive",c=>RateLimitPartition.GetFixedWindowLimiter(c.User.FindFirstValue(ClaimTypes.NameIdentifier)??"unknown",_=>new(){PermitLimit=6,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
 o.AddPolicy("auth",c=>RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString()??"unknown",_=>new(){PermitLimit=1200,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
 o.AddPolicy("auth-session",c=>RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString()??"unknown",_=>new(){PermitLimit=1800,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
 o.AddPolicy("captcha",c=>RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString()??"unknown",_=>new(){PermitLimit=2400,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
 o.AddPolicy("assignment-join",c=>RateLimitPartition.GetFixedWindowLimiter(c.User.FindFirstValue(ClaimTypes.NameIdentifier)??"unknown",_=>new(){PermitLimit=10,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
 o.AddPolicy("assignment-chunks",c=>RateLimitPartition.GetFixedWindowLimiter(c.User.FindFirstValue(ClaimTypes.NameIdentifier)??"unknown",_=>new(){PermitLimit=300,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
 o.AddPolicy("library-chunks",c=>RateLimitPartition.GetFixedWindowLimiter(c.User.FindFirstValue(ClaimTypes.NameIdentifier)??"unknown",_=>new(){PermitLimit=300,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
 o.AddPolicy("upload",c=>RateLimitPartition.GetFixedWindowLimiter(c.User.FindFirstValue(ClaimTypes.NameIdentifier)??"unknown",_=>new(){PermitLimit=8,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
 o.AddPolicy("play",c=>RateLimitPartition.GetFixedWindowLimiter(c.User.FindFirstValue(ClaimTypes.NameIdentifier)??c.Connection.RemoteIpAddress?.ToString()??"unknown",_=>new(){PermitLimit=180,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
 o.OnRejected=async(c,t)=>{var wait=c.Lease.TryGetMetadata(MetadataName.RetryAfter,out var actual)?actual:TimeSpan.FromSeconds(60);var seconds=Math.Max(1,(int)Math.Ceiling(wait.TotalSeconds));c.HttpContext.Response.Headers.RetryAfter=seconds.ToString();await c.HttpContext.Response.WriteAsJsonAsync(new{code="RATE_LIMITED",message="طلبات كثيرة؛ انتظر انتهاء العداد.",retryAt=DateTime.UtcNow.AddSeconds(seconds),retryAfterSeconds=seconds,serverTime=DateTime.UtcNow},t);};
});
b.WebHost.ConfigureKestrel(o=>{o.AddServerHeader=false;o.Limits.MaxRequestBodySize=2*1024*1024;});
b.Services.AddResponseCompression(o=>{o.EnableForHttps=true;o.MimeTypes=new[]{"text/html","text/css","application/javascript","text/javascript","image/svg+xml","application/json"};});
var app=b.Build();
AuditLog.Configure(app.Services);
if(args.Contains("--migrate")||args.Contains("--bootstrap")||args.Contains("--recover-owner")||args.Contains("--disable-captcha")){
 // أوامر الصيانة السحابية تشارك نفس قفل النسخ، ولا تنشئ مالكاً خارج تهيئة السحابة المحكومة.
 var commandGate=app.Services.GetRequiredService<OperationGate>();
 if(CloudDeployment.Enabled(app.Configuration))Rules.Require(commandGate.Maintenance&&!args.Contains("--bootstrap"),"Cloud CLI mutations require maintenance; bootstrap is first-start only.");
 using var commandLease=CloudDeployment.Enabled(app.Configuration)?await commandGate.Exclusive():null;
 using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<AppDb>();
 if(args.Contains("--migrate"))await db.Database.MigrateAsync();
 if(args.Contains("--disable-captcha")){Rules.Require(b.Configuration["Recovery:Confirm"]=="DISABLE_CAPTCHA_LOCALLY","Local explicit recovery confirmation required.");var setting=await db.CaptchaSettings.SingleAsync(s=>s.Id==1);setting.Enabled=false;setting.Version++;db.Log(null,"CaptchaDisabledLocally",1);await db.SaveChangesAsync();Console.WriteLine("Captcha disabled locally. Review and repair the image bank before re-enabling.");}
 if(args.Contains("--bootstrap")){
 if(await db.Users.AnyAsync(u=>u.Role=="SuperAdmin"))Console.WriteLine("Owner already exists; unchanged.");
 else {var password=b.Configuration["Bootstrap:Password"]??"";Rules.Password(password);var username=b.Configuration["Bootstrap:Username"]??"own";Security.Username(username);var u=new User{Username=username.ToLowerInvariant(),FullName="مالك المنصة",Role="SuperAdmin",Approval="Approved"};u.PasswordHash=Security.Hasher.HashPassword(u,password);db.Users.Add(u);await db.SaveChangesAsync();Console.WriteLine("Owner created.");}
 }
 if(args.Contains("--recover-owner")){
 var name=b.Configuration["Recovery:Username"]??"";Rules.Require(b.Configuration["Recovery:Confirm"]=="RESET_"+name,"Recovery confirmation is required.");var password=b.Configuration["Recovery:Password"]??"";Rules.Password(password);var u=await db.Users.SingleOrDefaultAsync(u=>u.Role=="SuperAdmin"&&u.Username==name.ToLowerInvariant())??throw new DomainError("OWNER_NOT_FOUND","Owner username not found.");u.PasswordHash=Security.Hasher.HashPassword(u,password);u.AuthVersion++;u.MustChangePassword=true;u.Active=true;await db.Sessions.Where(s=>s.UserId==u.Id).ExecuteUpdateAsync(p=>p.SetProperty(s=>s.Revoked,true));db.Log(null,"OwnerRecoveredLocally",u.Id);await db.SaveChangesAsync();Console.WriteLine("Owner recovered; all sessions revoked. Change the temporary password after login.");
 }return;
}
await CloudDeployment.Initialize(app);
CloudDeployment.Use(app);
// Outermost middleware: it observes the final status even when inner layers write error responses.
app.UseCyberLabsAudit();
app.Use(async(c,next)=>{
 if(c.Request.Method=="POST"&&c.Request.Path=="/api/simulations/external/portable"){var feature=c.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>();if(feature is {IsReadOnly:false})feature.MaxRequestBodySize=ExternalSimulationPortableBundle.MaxArchiveBytes;}
 if(c.Request.Method=="POST"&&c.Request.Path=="/api/assets/upload"){var feature=c.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>();if(feature is {IsReadOnly:false})feature.MaxRequestBodySize=256L*1024*1024;}
 if(c.Request.Method=="PUT"&&(c.Request.Path.StartsWithSegments("/api/library/uploads")||c.Request.Path.StartsWithSegments("/api/lab-transfer/uploads"))&&c.Request.Path.Value!.EndsWith("/chunk")){var feature=c.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>();if(feature is {IsReadOnly:false})feature.MaxRequestBodySize=LibraryEndpoints.ChunkBytes;}
 if(c.Request.Method=="PUT"&&c.Request.Path.StartsWithSegments("/api/assignments/uploads")&&c.Request.Path.Value!.EndsWith("/chunk")){var feature=c.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>();if(feature is {IsReadOnly:false})feature.MaxRequestBodySize=CourseworkRules.ChunkBytes;}
 c.Response.Headers["Permissions-Policy"]="camera=(), microphone=(), geolocation=(), payment=()";
 c.Response.Headers["X-Content-Type-Options"]="nosniff";c.Response.Headers["Referrer-Policy"]="same-origin";
 c.Response.Headers["Content-Security-Policy"]="default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; media-src 'self' blob:; frame-src 'self' blob: https:; font-src 'self'; connect-src 'self'; base-uri 'self'; object-src 'none'; form-action 'self'";
 if(!app.Environment.IsDevelopment())c.Response.Headers["Content-Security-Policy"]+="; frame-ancestors 'self'";
 if(c.Request.Path.StartsWithSegments("/api"))c.Response.Headers.CacheControl="no-store";
 try {if(c.Request.Path.StartsWithSegments("/api")&&c.Request.Method is not ("GET" or "HEAD" or "OPTIONS"))Security.SameOrigin(c);await next();}
 catch(OperationCanceledException)when(c.RequestAborted.IsCancellationRequested){c.Items["auditCode"]="REQUEST_CANCELLED";}
 catch(Exception ex){if(c.Response.HasStarted){app.Logger.LogError(ex,"Response already started for request {TraceId}; preserving the original failure instead of writing a second response.",c.TraceIdentifier);throw;}var status=500;var code="INTERNAL_ERROR";var message="حدث خطأ داخلي. احتفظ بمعرّف الطلب للتشخيص.";
 if(ex is DomainError de){status=de.Status;code=de.Code;message=de.Message;}
 else if(ex is BadHttpRequestException bad){status=bad.StatusCode;code=status==413?"REQUEST_TOO_LARGE":"INVALID_REQUEST";message=status==413?"حجم الطلب يتجاوز الحد المسموح.":"بيانات الطلب ناقصة أو غير صالحة.";}
 else if(ex is UnauthorizedAccessException){status=503;code="STORAGE_ACCESS_DENIED";message="لا يملك حساب تشغيل السيرفر صلاحية قراءة أو كتابة مخزن الملفات. راجع دليل صلاحيات التخزين.";}
 else if(ex is DirectoryNotFoundException){status=503;code="STORAGE_PATH_MISSING";message="مسار التخزين غير موجود؛ تحقق من مسار المجلد وترميز إعداد UTF-8.";}
 else if(ex is IOException){status=503;code="STORAGE_IO_ERROR";message="تعذر الوصول إلى ملف التخزين. افحص مساحة القرص والصلاحيات وسجل الخادم؛ قد يكون الملف محجوزًا من برنامج آخر.";}
 else if(ex is DllNotFoundException or TypeInitializationException){status=503;code="MEDIA_ENGINE_UNAVAILABLE";message="مكتبة معالجة الوسائط لم تُحمّل. حدّث مجلد runtime كاملًا من الحزمة، وليس ملف DLL واحدًا.";}
 else if(ex is System.Text.Json.JsonException or ArgumentException or NullReferenceException){status=400;code="INVALID_REQUEST";message="بيانات الطلب ناقصة أو غير صالحة.";}
 else if(ex is DbUpdateConcurrencyException){status=409;code="CONCURRENT_UPDATE";message="تغيرت البيانات؛ أعد تحميلها قبل الحفظ.";}
 else if(ex is DbUpdateException{InnerException:PostgresException pe}&&pe.SqlState=="23505"){status=409;code="DUPLICATE";message="السجل موجود مسبقًا؛ اسم المستخدم أو الرقم الجامعي مكرر.";}
 if(status>=500)app.Logger.LogError(ex,"Request {TraceId}",c.TraceIdentifier);
 c.Items["auditCode"]=code;
 var retryAt=(ex as DomainError)?.RetryAt;var retryAfterSeconds=retryAt.HasValue?Math.Max(0,(int)Math.Ceiling((retryAt.Value-DateTime.UtcNow).TotalSeconds)):(int?)null;if(retryAfterSeconds.HasValue)c.Response.Headers.RetryAfter=retryAfterSeconds.Value.ToString();
 c.Response.StatusCode=status;await c.Response.WriteAsJsonAsync(new{code,message,retryAt,retryAfterSeconds,serverTime=DateTime.UtcNow,traceId=c.TraceIdentifier});
 }
});
if(!app.Environment.IsDevelopment())app.UseHsts();
app.UseAuthentication();app.UseAuthorization();app.UseRateLimiter();
BrowserSecurity.Use(app);ResourceGovernor.Use(app);
app.Use(async(c,next)=>{
 if(c.User.Identity?.IsAuthenticated==true&&c.Request.Path.StartsWithSegments("/api")&&!c.Request.Path.StartsWithSegments("/api/auth")){
 var db=c.RequestServices.GetRequiredService<AppDb>();var u=await c.Actor(db);Rules.Require(!u.MustChangePassword,"غيّر كلمة المرور المؤقتة أولًا.","PASSWORD_CHANGE_REQUIRED",403);
 }await next();
});
app.UseWhen(c=>!c.Request.Path.StartsWithSegments("/api"),branch=>branch.UseResponseCompression());
var staticTypes=new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider();
staticTypes.Mappings[".rayatsimpkg"]="application/json";
staticTypes.Mappings[".rayatterm"]="application/json";
staticTypes.Mappings[".rayatcode"]="application/json";
var staticOptions=new StaticFileOptions{ContentTypeProvider=staticTypes,OnPrepareResponse=ctx=>{
 var name=ctx.File.Name;var hashed=ctx.Context.Request.Path.StartsWithSegments("/assets")&&System.Text.RegularExpressions.Regex.IsMatch(name,@"-[A-Za-z0-9_-]{8,}\.");
 // فيلم الترحيب وبوستراته ثابتة الاسم: تُخزَّن طويلًا حتى لا يعيد التنزيل كل دخول.
 var stableMedia=ctx.Context.Request.Path.StartsWithSegments("/brand")&&(name.EndsWith(".mp4",StringComparison.OrdinalIgnoreCase)||name.EndsWith(".jpg",StringComparison.OrdinalIgnoreCase)||name.EndsWith(".webp",StringComparison.OrdinalIgnoreCase));
 ctx.Context.Response.Headers.CacheControl=hashed?"public,max-age=31536000,immutable":stableMedia?"public,max-age=31536000":"no-cache";
}};
app.UseDefaultFiles();app.UseStaticFiles(staticOptions);
app.MapGet("/api/health",async(AppDb db)=>{try{return await db.Database.CanConnectAsync()&&!(await db.Database.GetPendingMigrationsAsync()).Any()?Results.Ok(new{status="ok",database="ok"}):Results.Json(new{status="unavailable"},statusCode:503);}catch{return Results.Json(new{status="unavailable"},statusCode:503);}});
EnvironmentCatalog.Map(app);ManagedLabs.Map(app);LocalLearningEndpoints.Map(app);SimulationEndpoints.Map(app);LabTransferEndpoints.Map(app);AssessmentMonitor.Map(app);BrowserSecurity.Map(app);BackupEndpoints.Map(app);SessionEndpoints.Map(app);CaptchaEndpoints.Map(app);AccessibleAuthentication.Map(app);CourseworkEndpoints.Map(app);LibraryEndpoints.Map(app);AuthEndpoints.Map(app);CatalogEndpoints.Map(app);PlayEndpoints.Map(app); LearningJourneyEndpoints.Map(app);
GroupPermissionEndpoints.Map(app);TargetingService.Map(app);ManualNotificationEndpoints.Map(app);StudentGroupEndpoints.Map(app);StudentGuideEndpoints.Map(app);ExperienceEndpoints.Map(app);PolicyEndpoints.Map(app);ManagementEndpoints.Map(app);AssetEndpoints.Map(app);RichPlayEndpoints.Map(app);PreviewEndpoints.Map(app);ReportEndpoints.Map(app);ReportingEndpointsR14.Map(app);
AuditEndpoints.Map(app);
StudioEndpoints.Map(app);
app.MapFallback("/api/{**path}",()=>Results.Json(new{code="NOT_FOUND",message="المسار غير موجود."},statusCode:404));
app.MapFallbackToFile("index.html",staticOptions);
app.Run();

public partial class Program {}
