. "$PSScriptRoot\common.ps1"
try {
    Write-Host 'RayatSecure R11 - Recovery Center (NO DOCKER)' -ForegroundColor Cyan
    Write-Host '1 = Verify archive/passwords/hashes only (no database connection)'
    Write-Host '2 = Test restore into a NEW isolated database/storage (original stays untouched)'
    Write-Host '3 = Restore into this NEW, unconfigured project folder'
    Write-Host '0 = Exit'
    $choice=Read-Host 'Choose 0/1/2/3'
    if ($choice -eq '0') { exit 0 }
    $mode=switch ($choice) { '1' {'verify'} '2' {'test'} '3' {'restore'} default {throw 'Invalid selection.'} }
    if ($mode -eq 'restore' -and (Test-Path -LiteralPath (Join-Path $Root 'runtime\appsettings.Local.json'))) { throw 'This project is already configured. Extract a NEW complete current copy elsewhere, then open its Recovery Center. Do NOT run SETUP in the restore destination.' }
    $overrides=@(Get-ChildItem Env: | Where-Object {$_.Name -match '^(ConnectionStrings__|Jwt__|Security__|Storage__|Cloud__|Database__|Backup__|DATABASE_URL$)'})
    if ($overrides.Count -gt 0) { throw 'Open a clean PowerShell window without application environment overrides.' }
    $archive=(Read-Host 'Full path to YOUR trusted .rar or .rayat file').Trim('"')
    if (!(Test-Path -LiteralPath $archive -PathType Leaf)) {throw 'File not found.'}
    $extension=[IO.Path]::GetExtension($archive).ToLowerInvariant()
    if ($extension -ne '.rar' -and $extension -ne '.rayat') {throw 'Expected .rar or .rayat.'}
    $rar=Join-Path $env:ProgramFiles 'WinRAR\Rar.exe';$stamp=$null
    if ($extension -eq '.rar') {
        if (!(Test-Path -LiteralPath $rar)) {$rar=(Read-Host 'Full path to your licensed Rar.exe').Trim('"')}
        if (!(Test-Path -LiteralPath $rar -PathType Leaf)) {throw 'RAR tool not found.'}
        if ([IO.Path]::GetFileName($archive) -notmatch '^RayatSecure_\d{8}_\d{6}_[a-f0-9]{8}\.rar$') {
            $stamp=Read-Host 'Archive renamed: ORIGINAL snapshot timestamp yyyyMMdd_HHmmss (Sanaa UTC+03)'
            if ($stamp -notmatch '^\d{8}_\d{6}$') {throw 'Timestamp must match the original archive, not the file modification date.'}
        }
    }
    Write-Host 'Never restore an unknown archive. It can contain executable database instructions.' -ForegroundColor Yellow
    $inner=Read-SecretText 'INNER .rayat passphrase'
    $prefix='';if ($extension -eq '.rar') {$prefix=Read-SecretText 'RAR SECRET PREFIX ONLY (timestamp is added automatically)'}
    $supports=@()
    Write-Host 'For a LIGHT/PARTIAL backup, you may add up to 20 trusted supporting .rar/.rayat archives. Matching files only; their database snapshots are NEVER imported.' -ForegroundColor Yellow
    $countText=Read-Host 'Number of supporting archives [0]';$count=0
    if ($countText -and (![int]::TryParse($countText,[ref]$count) -or $count -lt 0 -or $count -gt 20)) {throw 'Choose 0 to 20.'}
    for ($i=0;$i -lt $count;$i++) {
        $path=(Read-Host ("Supporting archive {0}: full path" -f ($i+1))).Trim('"')
        if (!(Test-Path -LiteralPath $path -PathType Leaf)) {throw 'Supporting archive not found.'}
        $supportStamp=$null
        if ([IO.Path]::GetExtension($path).ToLowerInvariant() -eq '.rar') {
            if (!(Test-Path -LiteralPath $rar -PathType Leaf)) {$rar=(Read-Host 'Full path to installed licensed Rar.exe').Trim('"')}
            if ([IO.Path]::GetFileName($path) -notmatch '^RayatSecure_\d{8}_\d{6}_[a-f0-9]{8}\.rar$') {$supportStamp=Read-Host 'ORIGINAL snapshot stamp yyyyMMdd_HHmmss'}
        }
        $si=$inner;$sp=$prefix
        if ((Read-Host 'Same inner passphrase and RAR prefix as the base archive? [Y/n]') -match '^[nN]$') {
            $si=Read-SecretText 'Supporting INNER passphrase';$sp=''
            if ([IO.Path]::GetExtension($path).ToLowerInvariant() -eq '.rar') {$sp=Read-SecretText 'Supporting RAR PREFIX only'}
        } elseif ([IO.Path]::GetExtension($path).ToLowerInvariant() -eq '.rar' -and !$sp) {$sp=Read-SecretText 'Supporting RAR PREFIX only'}
        $supports+=@{Archive=$path;InnerPassword=$si;RarPrefix=$sp;Stamp=$supportStamp}
    }
    $supportJson=ConvertTo-Json -InputObject @($supports) -Compress -Depth 5
    $pgPassword='';$port='5432';$admin='postgres';$pgBin=''
    if ($mode -ne 'verify') {
        $pg=Find-PgTool 'pg_restore';$pgBin=Split-Path $pg -Parent
        $entered=Read-Host 'Local PostgreSQL port [5432]';if ($entered) {$port=$entered}
        if ($port -notmatch '^\d{1,5}$' -or [int]$port -lt 1 -or [int]$port -gt 65535) {throw 'Invalid port.'}
        $entered=Read-Host 'Local PostgreSQL administrator [postgres]';if ($entered) {$admin=$entered}
        Write-Host 'Creates a NEW database and login role. No DROP, no merge, no overwriting old results.' -ForegroundColor Yellow
        Write-Host 'NEW test/partial restore resources remain for inspection; this tool never deletes databases.'
        if ((Read-Host 'Type NEW_DATABASE to consent') -cne 'NEW_DATABASE') {throw 'Cancelled.'}
        $pgPassword=Read-SecretText 'LOCAL PostgreSQL administrator password (not website password)'
    }
    $tool=Join-Path $Root 'runtime\CyberLabs.Recovery.dll';if (!(Test-Path -LiteralPath $tool)) {throw 'Complete current runtime is missing. Do not copy a single DLL.'}
    $arguments=@($tool,$mode,'--root',$Root,'--archive',$archive,'--rar',$rar)
    if ($stamp) {$arguments+=@('--stamp',$stamp)}
    if ($mode -ne 'verify') {$arguments+=@('--confirm','NEW_DATABASE','--pg-bin',$pgBin,'--pg-user',$admin,'--pg-port',$port)}
    $oldEncoding=$OutputEncoding
    try {
        $OutputEncoding=New-Object Text.UTF8Encoding($false)
        @($inner,$prefix,$pgPassword,$supportJson) | & dotnet @arguments
        Assert-Exit 'Recovery operation'
    } finally {$OutputEncoding=$oldEncoding;$inner=$null;$prefix=$null;$pgPassword=$null;$supportJson=$null;$supports=$null;$si=$null;$sp=$null}
    if ($mode -eq 'restore') {Protect-File (Join-Path $Root 'runtime\appsettings.Local.json');Write-Host 'Start START-LOCAL.cmd here. Do NOT run SETUP. Reconfigure backup secrets under your Windows account; old archives retain their original secrets.' -ForegroundColor Green}
    if ($mode -eq 'test') {Write-Host 'Test database is isolated and retained. Review recovery-status.json. A successful test does not change the active platform connection.' -ForegroundColor Green}
} catch {Write-Host $_.Exception.Message -ForegroundColor Red;exit 1}
