param([Parameter(Mandatory=$true)][string]$ExistingRoot,[switch]$ConfirmStopped)
# Code/UI update to RayatSecure R15; applies only missing migrations, including ManagedEnvironmentsR15 (additive templates/sessions and empty legacy assignment flags), AcademicReportingR14 and the earlier migrations. No SETUP/bootstrap, database deletion, key rotation or antivirus integration.
. "$PSScriptRoot\common.ps1"
$PackageRoot = [IO.Path]::GetFullPath((Split-Path $PSScriptRoot -Parent))
$backup = $null
try {
    if (!$ConfirmStopped) { if ((Read-Host 'Stop ALL CyberLabs platform and lab-agent processes, keep PostgreSQL running, then type STOPPED') -cne 'STOPPED') { throw 'Update cancelled: maintenance window was not confirmed.' } }
    $target = [IO.Path]::GetFullPath((Resolve-Path -LiteralPath $ExistingRoot -ErrorAction Stop).Path)
    $sep = [IO.Path]::DirectorySeparatorChar
    if ((Get-Item -LiteralPath $target -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Existing root cannot be a junction or symbolic link.' }
    $targetPrefix = $target.TrimEnd($sep) + $sep
    $packagePrefix = $PackageRoot.TrimEnd($sep) + $sep
    if ($target.Equals($PackageRoot,[StringComparison]::OrdinalIgnoreCase) -or $targetPrefix.StartsWith($packagePrefix,[StringComparison]::OrdinalIgnoreCase) -or $packagePrefix.StartsWith($targetPrefix,[StringComparison]::OrdinalIgnoreCase)) { throw 'Extract the update separately, outside the existing installation. Source and target cannot contain one another.' }
    $config = Join-Path $target 'runtime\appsettings.Local.json'
    $oldBackup = Join-Path $target 'scripts\backup.ps1'
    if (!(Test-Path -LiteralPath $config -PathType Leaf) -or !(Test-Path -LiteralPath $oldBackup -PathType Leaf)) { throw 'Existing installation/configuration not found. This is not a new installation tool.' }
    $overrides = @(Get-ChildItem Env: | Where-Object { $_.Name -match '(^|_)(ConnectionStrings__|Jwt__|Security__FlagKey|Storage__)' })
    if ($overrides.Count -gt 0) { throw 'Configuration environment overrides are present. Open a clean PowerShell session so migration uses the existing local configuration; no secret values are displayed.' }
    $dotnet = Get-Command dotnet -ErrorAction Stop
    $configHash = (Get-FileHash -LiteralPath $config -Algorithm SHA256).Hash
    $manifest = Join-Path $PackageRoot 'MANIFEST.sha256'
    if (!(Test-Path -LiteralPath $manifest -PathType Leaf)) { throw 'Release manifest missing.' }
    $entries = @(); $names = @{}
    foreach ($line in Get-Content -LiteralPath $manifest -Encoding UTF8) {
        if (!$line.Trim()) { continue }
        if ($line -notmatch '^([0-9a-fA-F]{64})  (.+)$') { throw 'Invalid release manifest entry.' }
        $hash=$Matches[1]; $relative=$Matches[2].Replace('\','/')
        if ([IO.Path]::IsPathRooted($relative) -or $relative -match '(^|/)\.\.(/|$)' -or $names.ContainsKey($relative.ToLowerInvariant())) { throw 'Unsafe or duplicate manifest path.' }
        if ($relative -match '^(\.local|\.vault|backups|storage|data|certificates|\.git)/' -or $relative -match '(^|/)appsettings\.Local\.json$' -or $relative -match '(^|/)\.env$') { throw 'Release unexpectedly contains private installation data. Update cancelled.' }
        $source = [IO.Path]::GetFullPath((Join-Path $PackageRoot $relative.Replace('/', $sep)))
        $destination = [IO.Path]::GetFullPath((Join-Path $target $relative.Replace('/', $sep)))
        if (!$source.StartsWith($packagePrefix,[StringComparison]::OrdinalIgnoreCase) -or !$destination.StartsWith($targetPrefix,[StringComparison]::OrdinalIgnoreCase)) { throw 'Manifest path escapes the installation.' }
        if (!(Test-Path -LiteralPath $source -PathType Leaf) -or (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash -ine $hash) { throw "Release hash check failed: $relative" }
        # Never follow a junction/symbolic-link parent into another directory during an update.
        $cursor = Split-Path $destination -Parent
        while ($cursor -and !$cursor.Equals($target,[StringComparison]::OrdinalIgnoreCase)) {
            if ((Test-Path -LiteralPath $cursor) -and ((Get-Item -LiteralPath $cursor -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw "Reparse-point target directory is not supported: $cursor" }
            $cursor = Split-Path $cursor -Parent
        }
        if ((Test-Path -LiteralPath $destination) -and ((Get-Item -LiteralPath $destination -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Reparse-point target file is not supported.' }
        $names[$relative.ToLowerInvariant()]=$true
        $entries += [pscustomobject]@{Relative=$relative;Source=$source;Destination=$destination}
    }
    if (!$names.ContainsKey('runtime/cyberlabs.api.dll') -or !$names.ContainsKey('scripts/upgrade.ps1')) { throw 'Incomplete release manifest.' }
    $backup = Join-Path $target ('backups\before-RayatSecure-R15-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0,8))
    if ((Read-Host "Legacy updater creates a private UNENCRYPTED maintenance copy. Type LEGACY_UNENCRYPTED to accept") -cne "LEGACY_UNENCRYPTED") {throw 'Cancelled without replacing application files.'}
    if ((Get-Command $oldBackup).Parameters.ContainsKey('AcknowledgeUnencrypted')) { & $oldBackup -Destination $backup -ConfirmStopped -AcknowledgeUnencrypted }
    else { & $oldBackup -Destination $backup -ConfirmStopped }
    if (!$? -or !(Test-Path -LiteralPath (Join-Path $backup 'manifest.json'))) { throw 'Backup failed or manifest missing. No application files have been replaced.' }
    # Verify every backup file before overwriting code. Backup creation already restricts access.
    $backupManifest = Get-Content -LiteralPath (Join-Path $backup 'manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    if (@($backupManifest.Files).Count -lt 2 -or !(@($backupManifest.Files | Where-Object { $_.Path -eq 'database.dump' }).Count) -or !(@($backupManifest.Files | Where-Object { $_.Path -eq 'appsettings.Local.json' }).Count)) { throw 'Backup does not list the database and local configuration.' }
    foreach ($item in $backupManifest.files) {
        $file = Join-Path $backup $item.path
        if (!(Test-Path -LiteralPath $file -PathType Leaf) -or (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ine $item.sha256) { throw 'Backup verification failed. Application remains unchanged.' }
    }
    $rollback = Join-Path $backup 'application-files-before-update'
    New-Item -ItemType Directory -Path $rollback -Force | Out-Null
    Protect-Directory $rollback
    foreach ($entry in $entries) {
        if (Test-Path -LiteralPath $entry.Destination -PathType Leaf) {
            $old = Join-Path $rollback $entry.Relative.Replace('/', $sep)
            New-Item -ItemType Directory -Path (Split-Path $old -Parent) -Force | Out-Null
            Copy-Item -LiteralPath $entry.Destination -Destination $old -Force
        }
    }
    foreach ($entry in $entries) {
        New-Item -ItemType Directory -Path (Split-Path $entry.Destination -Parent) -Force | Out-Null
        Copy-Item -LiteralPath $entry.Source -Destination $entry.Destination -Force
    }
    Copy-Item -LiteralPath $manifest -Destination (Join-Path $target 'MANIFEST.sha256') -Force
    if ((Get-FileHash -LiteralPath $config -Algorithm SHA256).Hash -cne $configHash) { throw 'Local configuration hash changed unexpectedly. Do not start the application.' }
    Push-Location (Join-Path $target 'runtime')
    try { & $dotnet.Source '.\CyberLabs.Api.dll' --migrate; Assert-Exit 'Apply missing additive migrations through ManagedEnvironmentsR15; preserve history, grades, original deadlines and keys' } finally { Pop-Location }
    if ((Get-FileHash -LiteralPath $config -Algorithm SHA256).Hash -cne $configHash) { throw 'Configuration integrity check failed after migration.' }
    Write-Host 'Update to RayatSecure R15 complete. Existing local configuration preserved byte-for-byte.' -ForegroundColor Green
    Write-Host "Backup retained: $backup"
    Write-Host 'Start the EXISTING installation, refresh the browser with Ctrl+F5, and verify prior users/results/media. Do not run SETUP.'
} catch {
    Write-Host $_.Exception.Message -ForegroundColor Red
    if ($backup) { Write-Host "Keep the application stopped if file copy or migration failed. Preserve this backup and retry only after fixing the cause: $backup" }
    exit 1
}
