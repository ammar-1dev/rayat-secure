# Cross-platform parser and pure-plan tests ONLY. Never runs native Apply or changes real config.
$ErrorActionPreference='Stop'
$managed=Split-Path $PSScriptRoot -Parent
. (Join-Path $managed 'SharedCatalog.Configuration.ps1')
$script:passed=0
function Check([string]$Name,[bool]$Condition){if(!$Condition){throw ('FAIL: '+$Name)};$script:passed++;Write-Host ('PASS '+$Name)}
function Refuses([scriptblock]$Action){$rejected=$false;try{& $Action|Out-Null}catch{$rejected=$true};return $rejected}
function Enc($Object){return ($Object|ConvertTo-Json -Depth 100 -Compress)}
function SameExcept($Before,$After,[string[]]$Names){$a=(Enc $Before)|ConvertFrom-Json;$b=(Enc $After)|ConvertFrom-Json;foreach($name in $Names){$a.PSObject.Properties.Remove($name);$b.PSObject.Properties.Remove($name)};return (Enc $a) -ceq (Enc $b)}
$worker=[pscustomobject]@{Key=('K'*64);PublicHost='targets.example.test';Port=9443;WebPortStart=9450;Root='F:\RayatSecure-Labs';TemplateRoot='F:\RayatSecure-Labs\templates';Certificate='F:\RayatSecure-Labs\agent.pfx';CertificatePassword='PRIVATE_SENTINEL_DO_NOT_PRINT';MemoryBudgetMiB=16384;MaxSessions=1;TestMode=$false;Templates=@([pscustomobject]@{Id='old';MemoryMiB=8192;Cpu=8});Networks=@([pscustomobject]@{Name='VMnet3';Subnet='172.29.3.0/24'});Extension=[pscustomobject]@{Name='مجلد عربي';Keep=@(1,2,3)}}
$before=Enc $worker;$p=New-SharedCatalogPlan -Role Worker -Json $before
Check 'worker default plan adds only three shared fields, never resource sizing or old state' (SameExcept $worker $p.Configuration @('SharedEnabled','MaxSharedSessions','MaxSharedMachines'))
Check 'pure plan cannot mutate its input configuration' ((Enc $worker) -ceq $before)
Check 'admission 30 is separate from unchanged legacy capacity 1 and memory 16384' ($p.Configuration.MaxSharedSessions -eq 30 -and $p.Configuration.MaxSessions -eq 1 -and $p.Configuration.MemoryBudgetMiB -eq 16384)
Check 'gateway listener range includes shared leases and is distinct from management' ($p.GatewayRange -eq '9450-9485')
Set-SharedConfigValue $worker 'MaxSharedSessions' 66;Set-SharedConfigValue $worker 'MaxSharedMachines' 2
$p=New-SharedCatalogPlan -Role Worker -Json (Enc $worker)
Check 'existing operator shared capacities are not reset to defaults' ($p.Configuration.MaxSharedSessions -eq 66 -and $p.Configuration.MaxSharedMachines -eq 2)
$p=New-SharedCatalogPlan -Role Worker -Json (Enc $worker) -SharedStudentLimit 78 -SharedMachineLimit 3
Check 'only explicit shared-capacity overrides are applied' ($p.Configuration.MaxSharedSessions -eq 78 -and $p.Configuration.MaxSharedMachines -eq 3 -and $p.Configuration.Templates[0].Cpu -eq 8 -and $p.Configuration.Templates[0].MemoryMiB -eq 8192)
$platform=[pscustomobject]@{ConnectionStrings=[pscustomobject]@{Database='PRIVATE_SENTINEL_DATABASE'};Jwt=[pscustomobject]@{Key='PRIVATE_SENTINEL_JWT'};ManagedLabs=[pscustomobject]@{Enabled=$true;MaxActive=1;Workers=@([pscustomobject]@{Name='remote-windows';Url='https://192.0.2.10:9443/';PublicHost='targets.example.test';Key=('W'*64);CertificateSha256=('A'*64);TestLoopbackHttp=$false})};Storage=[pscustomobject]@{Root='F:\existing-assets'}}
$p=New-SharedCatalogPlan -Role Platform -Json (Enc $platform)
Check 'platform changes only shared settings and preserves all masters/storage' (SameExcept $platform $p.Configuration @('ManagedLabs'))
Check 'platform preserves exact worker entries and legacy MaxActive' ((Enc $p.Configuration.ManagedLabs.Workers) -ceq (Enc $platform.ManagedLabs.Workers) -and $p.Configuration.ManagedLabs.MaxActive -eq 1)
Check 'platform bank flag does not silently register any worker' (Refuses {New-SharedCatalogPlan -Role Platform -Json '{"ManagedLabs":{"Enabled":true,"Workers":[]}}'})
Check 'HTTP/test worker registration is refused' (Refuses {$x=(Enc $platform)|ConvertFrom-Json;$x.ManagedLabs.Workers[0].Url='http://127.0.0.1:5138/';New-SharedCatalogPlan -Role Platform -Json (Enc $x)})
Check 'wrong pin format is refused without replacement' (Refuses {$x=(Enc $platform)|ConvertFrom-Json;$x.ManagedLabs.Workers[0].CertificateSha256='bad';New-SharedCatalogPlan -Role Platform -Json (Enc $x)})
Check 'test-mode worker activation is refused' (Refuses {$x=(Enc $worker)|ConvertFrom-Json;$x.TestMode=$true;New-SharedCatalogPlan -Role Worker -Json (Enc $x)})
Check 'shared limits are rejected rather than silently clamped' ((Refuses {New-SharedCatalogPlan -Role Worker -Json (Enc $worker) -SharedStudentLimit 0}) -and (Refuses {New-SharedCatalogPlan -Role Worker -Json (Enc $worker) -SharedMachineLimit 101}))
Check 'a machine-limit option cannot alter platform configuration' (Refuses {New-SharedCatalogPlan -Role Platform -Json (Enc $platform) -SharedMachineLimit 2})
Check 'overlapping management/gateway port is rejected' (Refuses {$x=(Enc $worker)|ConvertFrom-Json;$x.Port=9451;New-SharedCatalogPlan -Role Worker -Json (Enc $x)})
foreach($file in @('SharedCatalog.Configuration.ps1','Enable-SharedCatalog.ps1','Install-VMnetPolicy.ps1')){
 $tokens=$null;$errors=$null;[Management.Automation.Language.Parser]::ParseFile((Join-Path $managed $file),[ref]$tokens,[ref]$errors)|Out-Null
 Check ('PowerShell parser: '+$file) ($errors.Count -eq 0)
}
$temp=Join-Path ([IO.Path]::GetTempPath()) ('rayat-shared-plan-'+[Guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($temp)|Out-Null
try{
 $config=Join-Path $temp 'agent.json';[IO.File]::WriteAllText($config,(Enc $worker),(New-Object Text.UTF8Encoding($false)))
 $hash=(Get-FileHash -LiteralPath $config -Algorithm SHA256).Hash
 $result=& (Join-Path $managed 'Enable-SharedCatalog.ps1') -Role Worker -ConfigPath $config 6>&1 | Out-String
 Check 'full command defaults to a read-only plan with no file created or modified' ((Get-FileHash -LiteralPath $config -Algorithm SHA256).Hash -ceq $hash -and @(Get-ChildItem -LiteralPath $temp -Force).Count -eq 1)
 Check 'default output never displays key, PFX password or complete private config' ($result -notmatch 'PRIVATE_SENTINEL|KKKKKKKK' -and $result -match 'No files were written')
}finally{Remove-Item -LiteralPath $temp -Force -Recurse}
Write-Host ('TOTAL '+$script:passed+'; software/parser/plan only; no native apply/ACL/firewall/VMware acceptance.')
