param([string]$Destination,[switch]$ConfirmStopped,[switch]$AcknowledgeUnencrypted)
. "$PSScriptRoot\common.ps1"
try {
    if (!$AcknowledgeUnencrypted) { throw "LEGACY UNENCRYPTED BACKUP: 0.6 automatic encrypted backups are in Owner > Backups. This old maintenance script requires explicit -AcknowledgeUnencrypted; its output contains secrets." }
    if (!$ConfirmStopped) { throw 'Stop ALL CyberLabs processes first, then run with -ConfirmStopped. Consistent DB+file backup requires a maintenance window.' }
    $cfg = Get-LocalConfig
    if (!$Destination) { $Destination = Join-Path $Root ('backups\' + (Get-Date -Format 'yyyyMMdd-HHmmss')) }
    $Destination = [IO.Path]::GetFullPath($Destination)
    $storage = Join-Path $Root '.local\storage'
    if ($cfg.PSObject.Properties.Name -contains 'Storage') { if ($cfg.Storage.Root) { $storage = $cfg.Storage.Root } }
    if (![IO.Path]::IsPathRooted($storage)) { $storage = Join-Path (Join-Path $Root 'runtime') $storage }
    $storage = [IO.Path]::GetFullPath($storage)
    if ($Destination.StartsWith($storage.TrimEnd('\')+'\',[StringComparison]::OrdinalIgnoreCase)) { throw 'Destination must not be inside storage.' }
    $local = [IO.Path]::GetFullPath((Join-Path $Root '.local'))
    if ($Destination.StartsWith($local.TrimEnd('\')+'\',[StringComparison]::OrdinalIgnoreCase)) { throw 'Backup destination must not be inside .local.' }
    if (Test-Path $Destination) { throw 'Backup destination must not already exist.' }
    New-Item -Path $Destination -ItemType Directory -Force | Out-Null
    Protect-Directory $Destination
    $dump = Find-PgTool 'pg_dump'
    $old = $env:PGPASSWORD
    try {
        $env:PGPASSWORD = [regex]::Match($cfg.ConnectionStrings.Database, '(?i)(?:^|;)Password=([^;]+)').Groups[1].Value
        & $dump -h 127.0.0.1 -p $cfg.Setup.PgPort -U $cfg.Setup.Username -d $cfg.Setup.Database -F c -f (Join-Path $Destination 'database.dump')
        Assert-Exit 'Database backup'
    } finally { $env:PGPASSWORD = $old }
    Copy-Item (Join-Path $Root 'runtime\appsettings.Local.json') $Destination
    if (Test-Path $storage) { Copy-Item -LiteralPath $storage -Destination (Join-Path $Destination 'storage') -Recurse }
    $local = Join-Path $Root '.local'
    # Isolated installations keep storage nested below .local/<installation>/.
    # Copy settings recursively but never duplicate the same media tree.
    function Copy-LocalSettings([string]$From,[string]$To) {
        New-Item -Path $To -ItemType Directory -Force | Out-Null
        foreach ($item in Get-ChildItem -LiteralPath $From -Force) {
            if ([IO.Path]::GetFullPath($item.FullName) -ieq $storage) { continue }
            if ($item.PSIsContainer) { Copy-LocalSettings $item.FullName (Join-Path $To $item.Name) }
            else { Copy-Item -LiteralPath $item.FullName -Destination $To }
        }
    }
    if (Test-Path $local) { Copy-LocalSettings $local (Join-Path $Destination 'local-settings') }
    $entries = @(Get-ChildItem -LiteralPath $Destination -File -Recurse | ForEach-Object { @{ Path=$_.FullName.Substring($Destination.Length+1); Bytes=$_.Length; SHA256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash } })
    Save-Json @{ Format=2; CreatedAtUtc=[DateTime]::UtcNow.ToString('o'); OriginalRoot=$Root; OriginalStorage=$storage; Files=$entries } (Join-Path $Destination 'manifest.json')
    Write-Host "Backup saved: $Destination" -ForegroundColor Green
    Write-Host 'SENSITIVE: database, media, keys and TLS secrets. Encrypt before off-site storage. Test an isolated restore; see docs/BACKUP-AR.md.' -ForegroundColor Yellow
} catch { Write-Host $_.Exception.Message -ForegroundColor Red; exit 1 }
