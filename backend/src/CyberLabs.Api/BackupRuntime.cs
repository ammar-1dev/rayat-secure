using CyberLabs.Backup;
namespace CyberLabs.Api;
// Dependency seams for isolated integration tests; there is no configuration or HTTP
// switch that replaces DPAPI or pauses a production backup.
public interface IBackupSecretsProvider { BackupSecrets Read(BackupState state); }
public sealed class WindowsBackupSecretsProvider:IBackupSecretsProvider {public BackupSecrets Read(BackupState state)=>state.Secrets();}
public interface IBackupSnapshotObserver {Task Captured(CancellationToken ct);}
public sealed class BackupSnapshotObserver:IBackupSnapshotObserver {public Task Captured(CancellationToken ct)=>Task.CompletedTask;}
