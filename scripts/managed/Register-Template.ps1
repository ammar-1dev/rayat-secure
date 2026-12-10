param([Parameter(Mandatory=$true)][string]$Config,[Parameter(Mandatory=$true)][ValidatePattern('^[A-Za-z0-9_-]{1,80}$')][string]$Id,[Parameter(Mandatory=$true)][string]$Name,[ValidateSet('Vmware','Docker')][string]$Runtime='Vmware',[Parameter(Mandatory=$true)][string]$Template,[Parameter(Mandatory=$true)][string[]]$FlagKeys,[int]$MemoryMiB=512,[int[]]$TcpPorts=@(80),[int]$WebPort=80,[int]$ReadyTcpPort=0,[string]$WebService='web',[string]$HealthPath='/health',[string]$HealthContains='RayatSecure_READY',[int]$StartupSeconds=600,[int]$MemoryBudgetMiB=0,[switch]$ConfirmOfflineAdaptedIsolated)
$ErrorActionPreference='Stop'
if(!$ConfirmOfflineAdaptedIsolated){throw 'First adapt dynamic flags, real readiness and isolation; keep the source VM powered off and its full folder read-only to untrusted users. Then explicitly confirm. This does not execute or accept a student ZIP.'}
$root=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$exe=Join-Path $root 'runtime\lab-agent\CyberLabs.LabAgent.exe'
$Config=[IO.Path]::GetFullPath((Resolve-Path -LiteralPath $Config).Path)
$cfg=Get-Content -LiteralPath $Config -Raw | ConvertFrom-Json
if($MemoryBudgetMiB -gt 0){$cfg | Add-Member -NotePropertyName memoryBudgetMiB -NotePropertyValue $MemoryBudgetMiB -Force}
if(@($cfg.Templates|Where-Object Id -eq $Id).Count){throw 'Template ID already registered. Use a new ID/version; do not mutate an approved active template.'}
$templatePath=[IO.Path]::GetFullPath((Resolve-Path -LiteralPath $Template).Path)
$approved=[IO.Path]::GetFullPath($cfg.TemplateRoot).TrimEnd('\')+'\'
if(!$templatePath.StartsWith($approved,[StringComparison]::OrdinalIgnoreCase)){throw 'Template must be under the private TemplateRoot.'}
if($FlagKeys.Count -lt 1 -or $FlagKeys.Count -gt 20 -or @($FlagKeys|Select-Object -Unique).Count -ne $FlagKeys.Count -or @($FlagKeys|Where-Object {$_ -cnotmatch '^[A-Z][A-Z0-9_]{0,31}$'}).Count){throw 'Define unique uppercase flag keys.'}
if($TcpPorts.Count -lt 1 -or $TcpPorts.Count -gt 32 -or @($TcpPorts|Select-Object -Unique).Count -ne $TcpPorts.Count -or @($TcpPorts|Where-Object {$_ -lt 0 -or $_ -gt 65535}).Count -or ($Runtime -eq 'Docker' -and $TcpPorts -contains 0) -or $WebPort -lt 0 -or $WebPort -gt 65535 -or ($WebPort -gt 0 -and $TcpPorts -notcontains 0 -and $TcpPorts -notcontains $WebPort) -or $ReadyTcpPort -lt 0 -or $ReadyTcpPort -gt 65535 -or !$HealthPath.StartsWith('/') -or $HealthPath.StartsWith('//')){throw 'Invalid explicit TCP ports, health path or web/readiness service. Docker never accepts an all-ports wildcard.'}
if($MemoryMiB -lt 64 -or $MemoryMiB -gt $cfg.MemoryBudgetMiB -or $StartupSeconds -gt 1800 -or $StartupSeconds -lt 10){throw 'Template exceeds the low-memory budget/startup limit.'}
if($WebPort -eq 0 -and ($ReadyTcpPort -lt 1 -or $ReadyTcpPort -gt 65535 -or ($TcpPorts -notcontains 0 -and $TcpPorts -notcontains $ReadyTcpPort))){throw 'A TCP-only target requires -ReadyTcpPort matching an explicitly approved service (e.g. 22). Booting alone is not readiness.'}
$hash=(& $exe --hash-template $templatePath | Select-Object -Last 1).Trim()
if($LASTEXITCODE -ne 0 -or $hash -cnotmatch '^[A-F0-9]{64}$'){throw 'Could not bind the entire template folder to an immutable digest.'}
$relative=$templatePath.Substring($approved.Length)
$record=[pscustomobject]@{Id=$Id;Name=$Name;Runtime=$Runtime;Path=$relative;ArtifactSha256=$hash;FlagKeys=$FlagKeys;MemoryMiB=$MemoryMiB;Cpu=1;TcpPorts=$TcpPorts;WebPort=$WebPort;ReadyTcpPort=$ReadyTcpPort;WebService=$WebService;HealthPath=$HealthPath;HealthContains=$HealthContains;StartupSeconds=$StartupSeconds;IsolationApproved=$true;BootstrapRequired=$true}
$cfg.Templates=@($cfg.Templates)+@($record)
# This file contains the private control key. Never pipe it to a console or send it to students.
$backup=$Config+'.before-template-'+(Get-Date -Format 'yyyyMMddHHmmss')+'.bak'
Copy-Item -LiteralPath $Config -Destination $backup
[IO.File]::WriteAllText($Config,($cfg|ConvertTo-Json -Depth 20),(New-Object Text.UTF8Encoding($false)))
Write-Host ('Template registered: '+$Id+'; artifact SHA256 '+$hash) -ForegroundColor Green
Write-Host 'Restart the drained worker without rotating its key, then Owner > Managed environments > Sync templates. Existing student assignments are never rerolled.'
