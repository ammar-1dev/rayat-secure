param([Parameter(Mandatory=$true)][string]$PublicHost,[string]$DataRoot='D:\\RayatSecure-Labs',[Parameter(Mandatory=$true)][string]$StudentSubnet,[ValidateRange(256,262144)][int]$MemoryBudgetMiB=4096,[ValidateRange(1,8)][int]$MaxSessions=1,[switch]$InstallLogonTask)
$ErrorActionPreference='Stop'
$project=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$exe=Join-Path $project 'runtime\lab-agent\CyberLabs.LabAgent.exe'
if(!([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){throw 'Run elevated PowerShell as the same named Windows account that operates VMware Workstation.'}
if(!(Test-Path -LiteralPath $exe)){throw 'Full published LabAgent executable is missing.'}
if([Uri]::CheckHostName($PublicHost) -eq 'Unknown' -or $PublicHost -match '^(localhost|127\.)'){throw 'Use a dedicated resolvable LAN hostname, different from the platform host, not localhost.'}
$DataRoot=[IO.Path]::GetFullPath($DataRoot)
if($DataRoot.TrimEnd('\') -eq [IO.Path]::GetPathRoot($DataRoot).TrimEnd('\') -or ((Test-Path -LiteralPath $DataRoot) -and @(Get-ChildItem -LiteralPath $DataRoot -Force).Count -gt 0)){throw 'Use a new empty dedicated folder, never a drive root or an existing data directory.'}
if(Test-Path -LiteralPath (Join-Path $DataRoot 'agent.json')){throw 'Agent configuration already exists. It is never overwritten or rotated by this initializer.'}
if((Get-PSDrive -PSProvider FileSystem | Where-Object { $DataRoot.StartsWith($_.Root,[StringComparison]::OrdinalIgnoreCase) } | Sort-Object { $_.Root.Length } -Descending | Select-Object -First 1).Free -lt 2GB){throw 'Insufficient free space even for the initial reserve; allow additional full-clone/template space.'}
& $exe --init $DataRoot $PublicHost
if($LASTEXITCODE -ne 0){throw 'Private configuration/certificate initialization failed.'}
# Explicit budget/capacity: the tool defaults (1024MiB / 1 session) are too small for a
# 2048MiB Kali or Ubuntu template. Raise them BEFORE any template is registered.
$agentJson = Join-Path $DataRoot 'agent.json'
$cfg0 = Get-Content -LiteralPath $agentJson -Raw | ConvertFrom-Json
$utf8 = New-Object Text.UTF8Encoding($false)
$cfg0 | Add-Member -NotePropertyName memoryBudgetMiB -NotePropertyValue $MemoryBudgetMiB -Force
$cfg0 | Add-Member -NotePropertyName maxSessions -NotePropertyValue $MaxSessions -Force
[IO.File]::WriteAllText($agentJson, ($cfg0 | ConvertTo-Json -Depth 40), $utf8)
# Admin-only filesystem plus the selected operator. No credentials are embedded in a task command.
$identity=[Security.Principal.WindowsIdentity]::GetCurrent().Name
& icacls.exe $DataRoot /inheritance:r /grant:r ($identity+':(OI)(CI)F') /grant:r '*S-1-5-18:(OI)(CI)F' /grant:r '*S-1-5-32-544:(OI)(CI)F' | Out-Null
if($LASTEXITCODE -ne 0){throw 'Private DACL setup failed.'}
$cfg=Get-Content -LiteralPath (Join-Path $DataRoot 'agent.json') -Raw | ConvertFrom-Json
# Only gateway/listener ports are published, never a guest IP/port or Docker port.
$display='RayatSecure-LabGateway-'+$cfg.Port
if(Get-NetFirewallRule -DisplayName $display -ErrorAction SilentlyContinue){throw 'Gateway firewall rule already exists; review it manually.'}
$ports=@([string]$cfg.Port,([string]$cfg.WebPortStart+'-'+[string]($cfg.WebPortStart+$cfg.MaxSessions+4)))
New-NetFirewallRule -DisplayName $display -Direction Inbound -Profile Private -Enabled True -Action Allow -Protocol TCP -LocalPort $ports -RemoteAddress $StudentSubnet -Program $exe | Out-Null
$launcher=Join-Path $DataRoot 'Start-Agent.cmd'
$line='@echo off'+"`r`n"+'"'+$exe+'" --config "'+(Join-Path $DataRoot 'agent.json')+'"'+"`r`n"+'if errorlevel 1 pause'+"`r`n"
[IO.File]::WriteAllText($launcher,$line,[Text.Encoding]::ASCII)
if($InstallLogonTask){
 $action=New-ScheduledTaskAction -Execute $exe -Argument ('--config "'+(Join-Path $DataRoot 'agent.json')+'"') -WorkingDirectory $DataRoot
 $principal=New-ScheduledTaskPrincipal -UserId $identity -LogonType Interactive -RunLevel Highest
 $settings=New-ScheduledTaskSettingsSet -StartWhenAvailable -RestartCount 3 -RestartInterval (New-TimeSpan -Minutes 1) -ExecutionTimeLimit ([TimeSpan]::Zero) -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries
 if(Get-ScheduledTask -TaskName 'RayatSecure Lab Agent' -ErrorAction SilentlyContinue){throw 'A logon task already exists; not replacing it.'}
 Register-ScheduledTask -TaskName 'RayatSecure Lab Agent' -Action $action -Trigger (New-ScheduledTaskTrigger -AtLogOn -User $identity) -Principal $principal -Settings $settings -Description 'Dedicated RayatSecure gateway/worker. Same logged-in Workstation user; no stored password.' | Out-Null
}
Write-Host ('Initialized with capacity '+$MaxSessions+' and '+$MemoryBudgetMiB+'MiB budget. No target has been approved or started.') -ForegroundColor Green
Write-Host 'Configure HOST-ONLY VMnet, install its policy, prepare offline templates, approve their hashes and register this worker with the platform. Keep the Windows operator logged in. Distribute ONLY RayatSecure-Lab-CA.crt after confirming its fingerprint.' -ForegroundColor Yellow
Write-Host ('Launcher: '+$launcher)
