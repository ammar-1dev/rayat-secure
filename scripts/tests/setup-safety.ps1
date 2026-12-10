param([string]$WorkDirectory)
# Non-production test harness. Copies scripts into a temporary Arabic path.
# Windows DACL, PostgreSQL and dotnet execution are mocked; no real install is modified.
$ErrorActionPreference='Stop'
$source=Split-Path $PSScriptRoot -Parent
$parsed=0
Get-ChildItem $source -Filter *.ps1 -Recurse | ForEach-Object {
    $tokens=$null; $errors=$null
    $null=[Management.Automation.Language.Parser]::ParseFile($_.FullName,[ref]$tokens,[ref]$errors)
    if ($errors.Count) { throw ($errors | Out-String) }; $parsed++
}
Write-Host "PASS $parsed PowerShell files parse. This is not a Windows PowerShell 5.1 execution test."
if (!$WorkDirectory) { $WorkDirectory=Join-Path ([IO.Path]::GetTempPath()) ('cyberlabs-test-'+[Guid]::NewGuid().ToString('N')) }
$testRoot=Join-Path $WorkDirectory 'مشروع اختبار عربي'
New-Item $testRoot -ItemType Directory -Force | Out-Null
Copy-Item -LiteralPath $source -Destination (Join-Path $testRoot 'scripts') -Recurse
New-Item (Join-Path $testRoot 'runtime/MediaPolicy') -ItemType Directory -Force | Out-Null
Set-Content (Join-Path $testRoot 'runtime/CyberLabs.Api.dll') 'MOCK ONLY'
Set-Content (Join-Path $testRoot 'runtime/MediaPolicy/policy.xml') '<policymap/>'
$mock=@'
function Protect-File([string]$Path) { if (!(Test-Path -LiteralPath $Path)) { throw 'Mock file missing' } }
function Protect-Directory([string]$Path) { if (!(Test-Path -LiteralPath $Path -PathType Container)) { throw 'Mock directory missing' } }
function Read-SecretText([string]$Prompt) { return 'TestHarnessOnly934!' }
function Read-Host { throw 'Unexpected interactive prompt in test' }
function Invoke-MockDotnet {
    if ($args -contains '--list-runtimes') { 'Microsoft.AspNetCore.App 10.0.0 [mock]' }
    else { $global:mockDotnetCalls++; if ($args -notcontains '--migrate') { throw 'Unexpected dotnet call' } }
    $global:LASTEXITCODE=0
}
function dotnet { Invoke-MockDotnet @args }
function Get-Command([string]$Name) {
    if ($Name -eq 'dotnet') { return [pscustomobject]@{Source='Invoke-MockDotnet'} }
    Microsoft.PowerShell.Core\Get-Command $Name
}
function Invoke-MockDump {
    $i=[array]::IndexOf($args,'-f'); if ($i -lt 0) { throw 'Missing dump destination' }
    [IO.File]::WriteAllText($args[$i+1],'MOCK DUMP - NOT A DATABASE')
    $global:LASTEXITCODE=0
}
function Find-PgTool([string]$Name) { if ($Name -ne 'pg_dump') { throw 'Real database creation must not be invoked in resume tests' }; return 'Invoke-MockDump' }
function Invoke-RestMethod { return [pscustomobject]@{status='ok'} }
'@
Add-Content -LiteralPath (Join-Path $testRoot 'scripts/common.ps1') -Value $mock -Encoding UTF8
. (Join-Path $testRoot 'scripts/common.ps1')
$store=Join-Path $testRoot '.local/cyberlabs_new_20261007000000_abcd1234/storage'
New-Item $store -ItemType Directory -Force | Out-Null
Set-Content (Join-Path $store 'sample.bin') 'TEST MEDIA'
$config=[pscustomobject]@{ConnectionStrings=@{Database='Host=127.0.0.1;Password=TEST_ONLY'};Jwt=@{Key='TEST_JWT_NOT_A_REAL_KEY'};Security=@{FlagKey='TEST_FLAG_NOT_A_REAL_KEY'};Setup=[pscustomobject]@{PgPort=5432;Database='cyberlabs_new_20261007000000_abcd1234';Username='cyberlabs_app_20261007000000_abcd1234';OwnerUsername='test_owner';InstallationMode='IsolatedNew-0.2';Complete=$true};Storage=@{Root=$store}}
$configPath=Join-Path $testRoot 'runtime/appsettings.Local.json'
Save-Json $config $configPath
if ((Get-LocalConfig).Storage.Root -cne $store) { throw 'UTF8 round trip failed' }
Write-Host 'PASS Arabic path JSON round trip with explicit UTF8.'
$before=(Get-FileHash $configPath).Hash
$global:mockDotnetCalls=0
& (Join-Path $testRoot 'scripts/setup-new.ps1') -ResumeOnly
if ((Get-FileHash $configPath).Hash -ne $before -or $global:mockDotnetCalls -ne 0) { throw 'Completed setup was modified' }
Write-Host 'PASS complete installation is left unchanged, with no database/bootstrap call.'
$config.Setup.Complete=$false
Save-Json $config $configPath
& (Join-Path $testRoot 'scripts/setup-new.ps1') -ResumeOnly
$after=Get-LocalConfig
if (!$after.Setup.Complete -or $after.Jwt.Key -ne $config.Jwt.Key -or $after.Security.FlagKey -ne $config.Security.FlagKey -or $after.Setup.Username -ne $config.Setup.Username) { throw 'Resume changed installation identity or secrets' }
Write-Host 'PASS interrupted setup resumes preserving original keys and identity (native operations mocked).'
& (Join-Path $testRoot 'scripts/upgrade.ps1') -ConfirmStopped
$after=Get-LocalConfig
if ($after.Jwt.Key -ne $config.Jwt.Key -or $after.Security.FlagKey -ne $config.Security.FlagKey -or $after.Storage.Root -cne $store) { throw 'Upgrade changed original configuration' }
$backup=Get-ChildItem (Join-Path $testRoot 'backups') -Directory | Select-Object -First 1
if (!(Test-Path (Join-Path $backup.FullName 'storage/sample.bin'))) { throw 'Media missing from backup' }
$copies=@(Get-ChildItem $backup.FullName -Recurse -File -Filter sample.bin)
if ($copies.Count -ne 1) { throw 'Nested storage duplicated or omitted in backup' }
$manifest=Get-Content (Join-Path $backup.FullName 'manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
foreach ($entry in $manifest.Files) { if ((Get-FileHash (Join-Path $backup.FullName $entry.Path)).Hash -ne $entry.SHA256) { throw 'Manifest mismatch' } }
Write-Host 'PASS upgrade backup/config preservation; nested media copied once; manifest verifies (database/dotnet mocked).'
& (Join-Path $testRoot 'scripts/diagnose.ps1')
if (@(Get-ChildItem $store -Filter '*.diagnostic-temp').Count -ne 0) { throw 'Diagnostic probe not cleaned' }
Write-Host 'PASS diagnostic probe cleaned; no real database or antivirus calls made.'
Write-Host 'Windows ACL/certificate/firewall/native execution still require acceptance on Windows 11.'
