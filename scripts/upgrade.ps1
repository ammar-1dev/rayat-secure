param([switch]$ConfirmStopped)
. "$PSScriptRoot\common.ps1"
try {
    if (!$ConfirmStopped) { if ((Read-Host 'Stop ALL CyberLabs processes first. Type STOPPED to confirm') -cne 'STOPPED') { throw 'Upgrade cancelled.' } }
    if ((Read-Host "Legacy upgrade creates an UNENCRYPTED private maintenance copy. For routine encrypted backups use Owner > Backups. Type LEGACY_UNENCRYPTED to accept") -cne "LEGACY_UNENCRYPTED") { throw "Cancelled without changing data." }
    $cfg = Get-LocalConfig
    $destination = Join-Path $Root ('backups\before-0.6-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
    & "$PSScriptRoot\backup.ps1" -Destination $destination -ConfirmStopped -AcknowledgeUnencrypted
    if ($LASTEXITCODE -and $LASTEXITCODE -ne 0) { throw 'Backup failed. Migration not started.' }
    if (!(Test-Path (Join-Path $destination 'manifest.json'))) { throw 'Backup manifest missing. Migration not started.' }
    if ($cfg.PSObject.Properties.Name -notcontains 'Storage') { $cfg | Add-Member NoteProperty Storage ([pscustomobject]@{Root=(Join-Path $Root '.local\storage')}) }
    $storage = $cfg.Storage.Root
    if (!$storage) { throw 'Storage.Root is empty. Restore the original configuration; do not substitute an empty store.' }
    if (![IO.Path]::IsPathRooted($storage)) { $storage=Join-Path (Join-Path $Root 'runtime') $storage }
    if (!(Test-Path -LiteralPath $storage -PathType Container)) { throw 'Configured storage folder is missing. Verify the original storage path before upgrading.' }
    Protect-Directory $storage
    Save-Json $cfg (Join-Path $Root 'runtime\appsettings.Local.json')
    Protect-File (Join-Path $Root 'runtime\appsettings.Local.json')
    Push-Location (Join-Path $Root 'runtime')
    try { & dotnet '.\CyberLabs.Api.dll' --migrate; Assert-Exit 'Additive database migration' } finally { Pop-Location }
    Write-Host "Upgrade complete. Backup retained: $destination" -ForegroundColor Green
    Write-Host 'Run START-LOCAL.cmd, verify old users/results, uploads and reports, then test LAN. Never delete old backups to save space before recovery is verified.'
} catch { Write-Host $_.Exception.Message -ForegroundColor Red; exit 1 }
