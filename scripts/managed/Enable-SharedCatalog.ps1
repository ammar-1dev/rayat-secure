# DEVELOPMENT DELIVERY: do not apply until a separate native Windows/VMware acceptance and rollout.
[CmdletBinding(SupportsShouldProcess=$true,ConfirmImpact='High')]
param(
 [Parameter(Mandatory=$true)][ValidateSet('Worker','Platform')][string]$Role,
 [Parameter(Mandatory=$true)][string]$ConfigPath,
 [Nullable[int]]$SharedStudentLimit=$null,
 [Nullable[int]]$SharedMachineLimit=$null,
 [switch]$Apply,[switch]$ConfirmProcessesStopped,[switch]$ConfirmOfflineBackup,[switch]$ConfirmNativeIsolationAccepted
)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'SharedCatalog.Configuration.ps1')
$fullConfig=[IO.Path]::GetFullPath($ConfigPath)
if(!(Test-Path -LiteralPath $fullConfig -PathType Leaf)){throw 'Existing configuration required. Do not initialize, run SETUP, or create a replacement configuration.'}
# Refuse linked/reparse-point parents, not just a linked final file.
$cursor=Get-Item -LiteralPath $fullConfig -Force
while($null -ne $cursor){if(($cursor.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0){throw 'Configuration and parent paths must not be links/reparse points.'};if($cursor -is [IO.DirectoryInfo]){$cursor=$cursor.Parent}else{$cursor=$cursor.Directory}}
$beforeHash=(Get-FileHash -LiteralPath $fullConfig -Algorithm SHA256).Hash
$raw=[IO.File]::ReadAllText($fullConfig,[Text.Encoding]::UTF8)
$plan=New-SharedCatalogPlan -Role $Role -Json $raw -SharedStudentLimit $SharedStudentLimit -SharedMachineLimit $SharedMachineLimit
Write-Host ('PLAN only: '+($plan.ChangedKeys -join ', '))
Write-Host ('Shared student admission limit: '+$plan.SharedStudents+'. This is not proven load capacity.')
if($plan.GatewayRange){Write-Host ('Required worker gateway TCP range: '+$plan.GatewayRange+'. Review firewall addresses and IPv4/IPv6 before activation.')}
Write-Host 'Preserved: existing keys, certificate/PFX, worker registrations, storage paths, VM sizing, legacy limits, templates, sessions and results.'
Write-Host 'This tool does not deploy binaries, migrate a database, change a firewall/network/service/task, initialize F:, or start a VM.'
if(!$Apply){Write-Host 'No files were written. Apply is intentionally a separate explicit operation.';return}
if([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT){throw 'Apply is native Windows only. Parser/software planning tests are not native acceptance.'}
if(!$ConfirmProcessesStopped -or !$ConfirmOfflineBackup -or !$ConfirmNativeIsolationAccepted){throw 'Apply requires explicit stopped-process, consistent private-backup, and completed native-isolation acknowledgements. No file was changed.'}
$principal=New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if(!$principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){throw 'Use elevated PowerShell as the same named Windows operator that owns this installation.'}
$running=@(Get-CimInstance Win32_Process | Where-Object { $_.Name -in @('CyberLabs.Api.exe','CyberLabs.LabAgent.exe') -or ($_.Name -eq 'dotnet.exe' -and $_.CommandLine -match 'CyberLabs\.(Api|LabAgent)') })
if($running.Count){throw 'CyberLabs API/worker is still running on this computer. Stop it cleanly; do not stop PostgreSQL or reset network services.'}
$allowedSids=@([Security.Principal.WindowsIdentity]::GetCurrent().User.Value,'S-1-5-18','S-1-5-32-544')
foreach($ace in (Get-Acl -LiteralPath $fullConfig).Access){
 if($ace.AccessControlType -eq 'Allow' -and ($ace.FileSystemRights -band [Security.AccessControl.FileSystemRights]::ReadData) -ne 0){
  $sid=$ace.IdentityReference.Translate([Security.Principal.SecurityIdentifier]).Value
  if($allowedSids -notcontains $sid){throw 'The current secret configuration is readable by an unapproved principal. Review its private DACL before activation.'}
 }
}
if(!$PSCmdlet.ShouldProcess($fullConfig,'Back up exact bytes and atomically enable only the reviewed shared-catalog settings')){return}
# A private staging directory is protected BEFORE any secret bytes are written into it.
. (Join-Path (Split-Path $PSScriptRoot -Parent) 'common.ps1')
$privateStage=Join-Path (Split-Path $fullConfig -Parent) ('.shared-activation-'+[DateTime]::UtcNow.ToString('yyyyMMddHHmmss')+'-'+[Guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($privateStage)|Out-Null
Protect-Directory $privateStage
$backup=Join-Path $privateStage 'before.exact.json'
$temporary=Join-Path $privateStage 'candidate.private.json'
try{
 [IO.File]::Copy($fullConfig,$backup,$false);Protect-File $backup
 if((Get-FileHash -LiteralPath $backup -Algorithm SHA256).Hash -ne $beforeHash){throw 'Configuration changed after planning. Original files and backup are preserved; re-plan.'}
 [IO.File]::WriteAllText($temporary,($plan.Configuration|ConvertTo-Json -Depth 100),(New-Object Text.UTF8Encoding($false)));Protect-File $temporary
 if((Get-FileHash -LiteralPath $fullConfig -Algorithm SHA256).Hash -ne $beforeHash){throw 'Concurrent configuration edit detected. Nothing was replaced.'}
 # File.Replace on the same volume retains the existing destination metadata/DACL.
 [IO.File]::Replace($temporary,$fullConfig,$null)
 $check=New-SharedCatalogPlan -Role $Role -Json ([IO.File]::ReadAllText($fullConfig,[Text.Encoding]::UTF8))
 if($check.SharedStudents -ne $plan.SharedStudents){throw 'Post-write verification failed. Keep processes stopped and restore the exact private backup.'}
 Write-Host ('Saved only the planned software switches. Private exact backup: '+$backup) -ForegroundColor Green
 Write-Host 'No process or VM was started. Complete the documented verification before admitting students. Never distribute the private backup.' -ForegroundColor Yellow
}finally{if(Test-Path -LiteralPath $temporary){Remove-Item -LiteralPath $temporary -Force}}
