param([switch]$VerifyOnly)
# هذه الاستعادة تنشئ قاعدة ودوراً ومخزناً جديداً؛ لا تتصل بقاعدة Render ولا تستبدل تثبيتاً قائماً.
. "$PSScriptRoot\common.ps1"
try {
    $overrides = @(Get-ChildItem Env: | Where-Object { $_.Name -match '^(ConnectionStrings__|Jwt__|Security__|Storage__|Cloud__|Database__|RAILWAY_VOLUME_MOUNT_PATH$|DATABASE_URL$|TRANSFER_)' })
    if ($overrides.Count -gt 0) { throw 'Open a clean PowerShell window without application/transfer environment overrides.' }
    if (!$VerifyOnly -and (Test-Path (Join-Path $Root 'runtime\appsettings.Local.json'))) { throw 'This folder is already configured. Extract a NEW execution copy elsewhere. Existing data will not be overwritten.' }
    $archive=(Read-Host 'Path to trusted .clbackup.age file').Trim('"')
    $identity=(Read-Host 'Path to PRIVATE transfer-key.txt (keep it secret)').Trim('"')
    if (!(Test-Path -LiteralPath $archive -PathType Leaf) -or !(Test-Path -LiteralPath $identity -PathType Leaf)) { throw 'Input file not found.' }
    $local=Join-Path $Root '.local'
    New-Item -ItemType Directory -Path $local -Force | Out-Null
    Protect-Directory $local
    $env:TRANSFER_AGE=Join-Path $Root 'tools\age\age.exe'
    $tool=Join-Path $Root 'runtime\CyberLabs.Transfer.dll'
    if ($VerifyOnly) {
        & dotnet $tool verify --archive $archive --identity $identity --root $Root
        Assert-Exit 'Encrypted package verification'
    } else {
        $pg=Find-PgTool 'pg_restore'
        $env:TRANSFER_PG_BIN=Split-Path $pg -Parent
        $port=Read-Host 'Local PostgreSQL port [5432]'; if (!$port) { $port='5432' }
        if ($port -notmatch '^\d{1,5}$' -or [int]$port -lt 1 -or [int]$port -gt 65535) { throw 'Invalid port.' }
        $admin=Read-Host 'Local PostgreSQL administrator [postgres]'; if (!$admin) { $admin='postgres' }
        if ((Read-Host 'Trusted backup only. Creates a NEW local database and revokes COPIED sessions. Type NEW_DATABASE') -cne 'NEW_DATABASE') { throw 'Cancelled.' }
        $password=Read-SecretText 'LOCAL PostgreSQL administrator password (not cloud or website password)'
        $oldEncoding=$OutputEncoding
        try {
            $OutputEncoding=New-Object Text.UTF8Encoding($false)
            $password | & dotnet $tool restore --archive $archive --identity $identity --root $Root --pg-user $admin --pg-port $port --confirm NEW_DATABASE
            Assert-Exit 'Restore to NEW database'
        } finally { $password=$null; $OutputEncoding=$oldEncoding }
        Protect-File (Join-Path $Root 'runtime\appsettings.Local.json')
        Write-Host 'Start with START-LOCAL.cmd; do NOT run SETUP. Your cloud website accounts/passwords are retained; login again.' -ForegroundColor Green
    }
} catch { Write-Host $_.Exception.Message -ForegroundColor Red; exit 1 }
finally { Remove-Item Env:\TRANSFER_AGE -ErrorAction SilentlyContinue; Remove-Item Env:\TRANSFER_PG_BIN -ErrorAction SilentlyContinue }
