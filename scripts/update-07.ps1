param([Parameter(Mandatory=$true)][string]$ExistingRoot,[switch]$ConfirmStopped)
. "$PSScriptRoot\common.ps1"
$PackageRoot=[IO.Path]::GetFullPath($Root)
$storageLease=$null;$rollback=$null
try {
    if ([Reflection.AssemblyName]::GetAssemblyName((Join-Path $PackageRoot "runtime\CyberLabs.Api.dll")).Version.ToString(3) -ne "0.7.0") {throw "The complete 0.7 package is required."}
    if (!$ConfirmStopped -and (Read-Host 'Stop the existing server. Type STOPPED to confirm') -cne 'STOPPED') {throw 'Cancelled.'}
    $target=[IO.Path]::GetFullPath((Resolve-Path -LiteralPath $ExistingRoot).Path)
    $sep=[IO.Path]::DirectorySeparatorChar
    if ($target.TrimEnd($sep).Equals($PackageRoot.TrimEnd($sep),[StringComparison]::OrdinalIgnoreCase) -or ($target+$sep).StartsWith($PackageRoot+$sep,[StringComparison]::OrdinalIgnoreCase) -or ($PackageRoot+$sep).StartsWith($target+$sep,[StringComparison]::OrdinalIgnoreCase)) {throw 'Extract the update into a SEPARATE folder; source and target cannot contain each other.'}
    function Assert-NoLinks([string]$Path) { $cursor=[IO.Path]::GetFullPath($Path);while($cursor){if((Test-Path -LiteralPath $cursor) -and ((Get-Item -LiteralPath $cursor -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Reparse-point paths are refused.'};$parent=Split-Path $cursor -Parent;if($parent -eq $cursor){break};$cursor=$parent} }
    Assert-NoLinks $target;Assert-NoLinks $PackageRoot
    $config=Join-Path $target 'runtime\appsettings.Local.json'
    if (!(Test-Path -LiteralPath $config)) {throw 'Configured 0.6 installation not found. For a new installation use SETUP instead.'}
    $version=[Reflection.AssemblyName]::GetAssemblyName((Join-Path $target 'runtime\CyberLabs.Api.dll')).Version.ToString(3)
    if ($version -notin @('0.6.0','0.6.1','0.7.0')) {throw 'This updater accepts 0.6.0/0.6.1/0.7.0 only.'}
    Assert-NoLinks $config
    $cfg=Get-Content -LiteralPath $config -Raw -Encoding UTF8 | ConvertFrom-Json
    $configHash=(Get-FileHash -LiteralPath $config -Algorithm SHA256).Hash
    $storage=[IO.Path]::GetFullPath($cfg.Storage.Root)
    Assert-NoLinks $storage
    if (!(Test-Path -LiteralPath $storage -PathType Container)) {throw 'Original storage missing; no replacement folder will be created.'}
    foreach($check in @($target,$storage,(Join-Path $target 'runtime'))) {if ((Get-Item -LiteralPath $check -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {throw 'Linked directories are refused.'}}
    $storageLease=New-Object IO.FileStream((Join-Path $storage '.rayat-instance.lock'),[IO.FileMode]::OpenOrCreate,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None)
    $settings=Join-Path $target '.local\backup-control\settings.json';$settingsHash=$null
    if (Test-Path -LiteralPath $settings) {$settingsHash=(Get-FileHash -LiteralPath $settings -Algorithm SHA256).Hash}
    $manifest=Join-Path $PackageRoot 'MANIFEST.sha256';if (!(Test-Path -LiteralPath $manifest)) {throw 'Release manifest missing.'}
    $entries=@();$seen=@{}
    foreach($line in Get-Content -LiteralPath $manifest -Encoding UTF8) {
        if (!$line.Trim()) {continue}
        if ($line -notmatch '^([0-9a-fA-F]{64})  (.+)$') {throw 'Invalid manifest.'}
        $hash=$Matches[1];$rel=$Matches[2].Replace('\','/')
        if ([IO.Path]::IsPathRooted($rel) -or $rel -match '(^|/)\.\.(/|$)' -or $seen.ContainsKey($rel.ToLowerInvariant()) -or $rel -match '^(\.local|\.vault|backups|storage|data|certificates|\.git)/' -or $rel -match '(^|/)appsettings\.Local\.json$|(^|/)\.env$|\.(rayat|rar|dump|pfx)$') {throw 'Unsafe/private manifest path.'}
        $source=[IO.Path]::GetFullPath((Join-Path $PackageRoot $rel.Replace('/',$sep)));$destination=[IO.Path]::GetFullPath((Join-Path $target $rel.Replace('/',$sep)))
        if (!$source.StartsWith($PackageRoot+$sep,[StringComparison]::OrdinalIgnoreCase) -or !$destination.StartsWith($target+$sep,[StringComparison]::OrdinalIgnoreCase)) {throw 'Path escapes the project.'}
        if (!(Test-Path -LiteralPath $source -PathType Leaf) -or (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash -ine $hash) {throw "Package hash mismatch: $rel"}
        $cursor=$destination
        while ($cursor -and !$cursor.Equals($target,[StringComparison]::OrdinalIgnoreCase)) {if ((Test-Path -LiteralPath $cursor) -and ((Get-Item -LiteralPath $cursor -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) {throw 'Linked target path refused.'};$cursor=Split-Path $cursor -Parent}
        $seen[$rel.ToLowerInvariant()]=$true;$entries+=@{Relative=$rel;Source=$source;Destination=$destination}
    }
    if (!$seen.ContainsKey('runtime/cyberlabs.api.dll') -or !$seen.ContainsKey('runtime/cyberlabs.recovery.dll')) {throw 'Incomplete update package.'}
    Write-Host 'Verify a recent complete encrypted backup of THIS installation before changing code. This updater creates no plaintext database backup then performs additive 0.7 migrations. Existing sessions are revoked; accounts and results remain.' -ForegroundColor Yellow
    $archive=(Read-Host 'Full path to your trusted complete .rar or .rayat backup').Trim('"')
    $rar=Join-Path $env:ProgramFiles 'WinRAR\Rar.exe';if (!(Test-Path -LiteralPath $rar)) {$rar=(Read-Host 'Installed licensed Rar.exe path').Trim('"')}
    $inner=Read-SecretText 'INNER backup passphrase';$prefix=''
    if ([IO.Path]::GetExtension($archive).ToLowerInvariant() -eq '.rar') {$prefix=Read-SecretText 'RAR secret prefix only'}
    $oldEncoding=$OutputEncoding
    try {$OutputEncoding=New-Object Text.UTF8Encoding($false);@($inner,$prefix,'','[]') | & dotnet (Join-Path $PackageRoot 'runtime\CyberLabs.Recovery.dll') verify --root $PackageRoot --archive $archive --rar $rar --require-complete YES;Assert-Exit 'Complete encrypted backup verification'}
    finally {$OutputEncoding=$oldEncoding;$inner=$null;$prefix=$null}
    if ((Read-Host 'Database receives additive tables/columns and session invalidation; config/storage/archives retained. Type UPDATE_CODE to replace program files') -cne 'UPDATE_CODE') {throw 'Cancelled.'}
    $rollback=Join-Path $target ('.local\update-rollback\'+(Get-Date -Format 'yyyyMMdd-HHmmss')+'-'+[Guid]::NewGuid().ToString('N').Substring(0,8))
    New-Item -ItemType Directory -Path $rollback -Force | Out-Null;Protect-Directory $rollback
    foreach($entry in $entries) {if (Test-Path -LiteralPath $entry.Destination -PathType Leaf) {$old=Join-Path $rollback $entry.Relative.Replace('/',$sep);New-Item -ItemType Directory -Path (Split-Path $old -Parent) -Force | Out-Null;Copy-Item -LiteralPath $entry.Destination -Destination $old}}
    foreach($entry in $entries) {New-Item -ItemType Directory -Path (Split-Path $entry.Destination -Parent) -Force | Out-Null;Copy-Item -LiteralPath $entry.Source -Destination $entry.Destination -Force}
    Copy-Item -LiteralPath $manifest -Destination (Join-Path $target 'MANIFEST.sha256') -Force
    if ((Get-FileHash -LiteralPath $config -Algorithm SHA256).Hash -cne $configHash) {throw 'Configuration changed unexpectedly; keep the server stopped.'}
    if ($settingsHash -and (Get-FileHash -LiteralPath $settings -Algorithm SHA256).Hash -cne $settingsHash) {throw 'Backup settings changed unexpectedly; keep the server stopped.'}
    Push-Location (Join-Path $target 'runtime')
    try { & dotnet '.\CyberLabs.Api.dll' --migrate; Assert-Exit 'Additive 0.7 database migration' } finally {Pop-Location}
    Write-Host '0.7 update complete; log in again. Existing labs remain unchanged and retain their legacy verifier. New labs use independent portable verification keys.' -ForegroundColor Green
    Write-Host 'After migrations or new 0.7 activity, do not roll back only DLLs; use a verified isolated recovery plan.' -ForegroundColor Yellow
    Write-Host '0.7 program update complete. Start the EXISTING installation, refresh the browser, and choose hourly file groups. Old settings remain full until you explicitly change them.' -ForegroundColor Green
    Write-Host "Code-only rollback files retained privately: $rollback"
} catch {Write-Host $_.Exception.Message -ForegroundColor Red;if ($rollback) {Write-Host "If copying had started, keep the app stopped and retain rollback files: $rollback"};exit 1}
finally {if ($storageLease) {$storageLease.Dispose()}}
