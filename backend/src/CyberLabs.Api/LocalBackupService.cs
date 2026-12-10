using System.Threading.Channels;
using CyberLabs.Backup;
using CyberLabs.Infrastructure;
using Npgsql;
using CyberLabs.Api.Auditing;
namespace CyberLabs.Api;
public record LocalBackupRequest(FileSelection? Files=null);
public sealed class LocalBackupService:BackgroundService {
 readonly IBackupSecretsProvider secretsProvider;readonly IBackupSnapshotObserver observer;readonly BackupState state;readonly IConfiguration cfg;readonly FileVault vault;readonly IHostApplicationLifetime lifetime;readonly ILogger<LocalBackupService> log;
 readonly Channel<LocalBackupRequest> requests=Channel.CreateBounded<LocalBackupRequest>(1);readonly SemaphoreSlim settingsGate=new(1,1);volatile bool busy;NpgsqlConnection? instance;FileStream? storageLease;
 public override void Dispose(){storageLease?.Dispose();instance?.Dispose();base.Dispose();}
 public bool Busy=>busy;public string? LastError{get;private set;}public DateTime? NextAt{get;private set;}
 public LocalBackupService(BackupState state,IConfiguration cfg,FileVault vault,IHostApplicationLifetime lifetime,ILogger<LocalBackupService> log,IBackupSecretsProvider secretsProvider,IBackupSnapshotObserver observer,ResourceGovernor resources){this.secretsProvider=secretsProvider;this.observer=observer;this.state=state;this.cfg=cfg;this.vault=vault;this.lifetime=lifetime;this.log=log;}
 public bool Queue(FileSelection? files=null)=>!busy&&requests.Writer.TryWrite(new(files));
 public async Task Save(BackupSettings s,BackupSecrets? secrets){await settingsGate.WaitAsync();try{if(busy||requests.Reader.TryPeek(out _))throw new InvalidOperationException("Wait for the current backup before changing secrets.");state.Save(s,secrets);NextAt=DateTime.UtcNow.AddMinutes(s.IntervalMinutes);}finally{settingsGate.Release();}}
 public override async Task StartAsync(CancellationToken ct){
  if(CloudDeployment.Enabled(cfg))return; // This release's new scheduler is local only.
  BackupFileFence.Configure(vault.Root);try{state.Interrupted();}catch(Exception e){LastError="تعذر قراءة سجل النسخ؛ النسخ التلقائي يحتاج مراجعة، دون حذف الأرشيفات.";log.LogWarning("Backup history unavailable at startup ({ErrorType})",e.GetType().Name);}
  // Refuse a second local app attached to the same database: file leases are per process.
  Directory.CreateDirectory(vault.Root);storageLease=new FileStream(Path.Combine(vault.Root,".rayat-instance.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
  instance=new NpgsqlConnection(new NpgsqlConnectionStringBuilder(cfg.GetConnectionString("Database")){Pooling=false,KeepAlive=15}.ConnectionString);await instance.OpenAsync(ct);await using var cmd=new NpgsqlCommand("SELECT pg_try_advisory_lock(1447506522,6)",instance);if(!Convert.ToBoolean(await cmd.ExecuteScalarAsync(ct)))throw new InvalidOperationException("A local CyberLabs server already owns this database. Stop it before starting another instance.");
  await base.StartAsync(ct);
 }
 protected override async Task ExecuteAsync(CancellationToken stop){
  try{while(!stop.IsCancellationRequested){
   if(instance==null)return;
   try{await using var heartbeat=new NpgsqlCommand("SELECT 1",instance);await heartbeat.ExecuteScalarAsync(stop);}catch when(!stop.IsCancellationRequested){LastError="فُقد قفل نسخة السيرفر؛ أوقفنا التشغيل لمنع نسخ غير منسق.";lifetime.StopApplication();return;}
   try {var settings=state.Settings();var last=state.History().Where(x=>x.Status=="Succeeded").OrderByDescending(x=>x.Sequence).ThenByDescending(x=>x.StartedAt).FirstOrDefault();NextAt??=last?.StartedAt.AddMinutes(settings.IntervalMinutes)??DateTime.UtcNow.AddMinutes(settings.IntervalMinutes);
   var requested=requests.Reader.TryRead(out var request);if(requested||settings.Enabled&&DateTime.UtcNow>=NextAt){
    var attemptStarted=DateTime.UtcNow;await settingsGate.WaitAsync(stop);try{settings=state.Settings();busy=true;}finally{settingsGate.Release();}
    try{var secrets=secretsProvider.Read(state);var portable=new PortableBackup(cfg["Jwt:Key"]??"",cfg["Security:FlagKey"]??"",cfg["Reports:QuestPdfLicense"]??"Community","local","",cfg["Database:Schema"]=="cyberlabs"?"cyberlabs":"public",DateTime.UtcNow,[]);using var limit=CancellationTokenSource.CreateLinkedTokenSource(stop);limit.CancelAfter(TimeSpan.FromHours(6));
     AuditLog.Emit(AuditActions.BackupSnapshotTaken,new{trigger=requested?"OnDemand":"Scheduled",schema=portable.Schema,snapshotUtc=portable.SnapshotUtc,consistent=true,tool="pg_dump --snapshot"},target:"local",outcome:AuditOutcomes.Success,severity:AuditSeverities.Info);await new BackupEngine(state).Create(cfg.GetConnectionString("Database")!,portable.Schema,vault.Root,portable,settings with{HourlyFiles=request?.Files??settings.EffectiveFiles},secrets,limit.Token,()=>observer.Captured(limit.Token));AuditLog.Emit(AuditActions.BackupEncrypted,new{algorithm="AES-GCM",archiveTested=true,secretsNeverLogged=true,completedUtc=DateTime.UtcNow},target:"local",outcome:AuditOutcomes.Success,severity:AuditSeverities.Info);LastError=null;
    }catch(Exception e)when(!stop.IsCancellationRequested){LastError="تعذر إكمال النسخة: "+e.GetType().Name+". راجع سجل النسخ والمساحة وإعداد الأدوات.";log.LogWarning("Local backup did not complete ({ErrorType}); secrets were not logged",e.GetType().Name);AuditLog.Emit(AuditActions.BackupArchiveTested,new{result="Failed",errorType=e.GetType().Name,secretsNeverLogged=true,archivesPreserved=true},target:"local",outcome:AuditOutcomes.Failure,severity:AuditSeverities.Critical);}
    finally{busy=false;var next=attemptStarted.AddMinutes(settings.IntervalMinutes);if(next<=DateTime.UtcNow)next=attemptStarted.AddMinutes((Math.Floor((DateTime.UtcNow-attemptStarted).TotalMinutes/settings.IntervalMinutes)+1)*settings.IntervalMinutes);NextAt=next;}
   }
   }catch(OperationCanceledException)when(stop.IsCancellationRequested){throw;}catch(Exception e){LastError="تعذر قراءة حالة النسخ؛ لم نحذف أرشيفات. راجع ملفات التحكم الخاصة. ("+e.GetType().Name+")";log.LogWarning("Backup control state unavailable ({ErrorType}); teaching service remains running",e.GetType().Name);await Task.Delay(TimeSpan.FromSeconds(30),stop);}
   await Task.Delay(TimeSpan.FromSeconds(3),stop);
  }}catch(OperationCanceledException)when(stop.IsCancellationRequested){}finally{if(instance!=null)await instance.DisposeAsync();storageLease?.Dispose();}
 }
}
