param([Parameter(Mandatory=$true)][string]$Config,[Parameter(Mandatory=$true)][ValidatePattern('^VMnet([2-7]|9|1[0-9])$')][string]$Name,[Parameter(Mandatory=$true)][string]$Interface,[Parameter(Mandatory=$true)][string]$Subnet,[Parameter(Mandatory=$true)][string]$HostAddress,[string]$Vmrun='C:\Program Files (x86)\VMware\VMware Workstation\vmrun.exe',[switch]$ConfirmWorkerStoppedAndDrained)
$ErrorActionPreference='Stop'
if(!$ConfirmWorkerStoppedAndDrained){throw 'Drain all sessions, stop the worker, configure a dedicated HOST-ONLY VMnet and install/verify its policy first. Then explicitly confirm. No live network is changed by this script.'}
$root=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$cfg=Get-Content -LiteralPath $Config -Raw | ConvertFrom-Json
if(!(Test-Path -LiteralPath $Vmrun -PathType Leaf)){throw 'Workstation 17 vmrun executable not found. Supply its actual installed path.'}
if(@($cfg.Networks|Where-Object {$_.Name -eq $Name -or $_.Subnet -eq $Subnet -or $_.Interface -eq $Interface}).Count){throw 'Network name/interface/subnet already registered. Not replacing it.'}
& (Join-Path $root 'runtime\lab-agent\policy\Verify-VMnet.ps1') -Name $Name -Interface $Interface -Subnet $Subnet -HostAddress $HostAddress -BootstrapPort $cfg.Port
if(!$?){throw 'VMnet policy refused this slot.'}
$cfg.Networks=@($cfg.Networks)+@([pscustomobject]@{Name=$Name;Interface=$Interface;Subnet=$Subnet;HostAddress=$HostAddress;IsolationApproved=$true})
$cfg.Vmrun=$Vmrun
$backup=$Config+'.before-network-'+(Get-Date -Format 'yyyyMMddHHmmss')+'.bak';Copy-Item -LiteralPath $Config -Destination $backup
[IO.File]::WriteAllText($Config,($cfg|ConvertTo-Json -Depth 40),(New-Object Text.UTF8Encoding($false)))
Write-Host 'Private HOST-ONLY slot registered. The policy is checked again before every clone boots. Native bypass tests are still mandatory.' -ForegroundColor Yellow
