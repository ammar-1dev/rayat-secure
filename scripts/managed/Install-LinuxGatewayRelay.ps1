param([Parameter(Mandatory=$true)][string]$LinuxAddress,[Parameter(Mandatory=$true)][string]$ListenAddress,[Parameter(Mandatory=$true)][int[]]$Ports,[Parameter(Mandatory=$true)][string]$StudentSubnet,[switch]$ConfirmDedicatedHostOnlyWorker)
$ErrorActionPreference='Stop'
if(!([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){throw 'Run elevated PowerShell.'}
$remote=$null;$listen=$null
if(!$ConfirmDedicatedHostOnlyWorker -or ![Net.IPAddress]::TryParse($LinuxAddress,[ref]$remote) -or ![Net.IPAddress]::TryParse($ListenAddress,[ref]$listen) -or $remote.AddressFamily -ne 'InterNetwork' -or $listen.AddressFamily -ne 'InterNetwork' -or $ListenAddress -match '^(0\.|127\.)' -or $Ports.Count -lt 1 -or $Ports.Count -gt 12 -or @($Ports|Select-Object -Unique).Count -ne $Ports.Count -or @($Ports|Where-Object {$_ -lt 1024 -or $_ -gt 65535}).Count){throw 'Use the dedicated HOST-ONLY Linux worker IPv4, the fixed Windows LAN IPv4, and 1-12 distinct gateway ports. This is NOT a target-IP relay or VPN.'}
if(!(Get-NetIPAddress -AddressFamily IPv4 -IPAddress $ListenAddress -ErrorAction SilentlyContinue)){throw 'ListenAddress must be a local Windows LAN address.'}
$rule='RayatSecure-Linux-Gateway-Relay'
if(Get-NetFirewallRule -DisplayName $rule -ErrorAction SilentlyContinue){throw 'Relay firewall policy already exists. Not replacing it.'}
$key='HKLM:\SYSTEM\CurrentControlSet\Services\PortProxy\v4tov4\tcp'
foreach($port in $Ports){if((Test-Path $key) -and (Get-Item $key).GetValue(($ListenAddress+'/'+$port))){throw 'A portproxy mapping already owns a requested listener. Not replacing it.'};if(Get-NetTCPConnection -State Listen -LocalPort $port -ErrorAction SilentlyContinue){throw 'A requested port is already in use.'}}
$created=@()
try{
 Start-Service iphlpsvc
 foreach($port in $Ports){& netsh.exe interface portproxy add v4tov4 ('listenaddress='+$ListenAddress) ('listenport='+$port) ('connectaddress='+$LinuxAddress) ('connectport='+$port) protocol=tcp | Out-Null;if($LASTEXITCODE -ne 0){throw 'Portproxy registration failed.'};$created+=$port}
 New-NetFirewallRule -DisplayName $rule -Direction Inbound -Action Allow -Protocol TCP -LocalAddress $ListenAddress -LocalPort $Ports -RemoteAddress $StudentSubnet -Profile Private | Out-Null
 Write-Host 'TLS passthrough only: student requests still terminate at the authenticated Linux gateway. No guest/container port is published by this relay.' -ForegroundColor Green
 Write-Host 'Resolve the dedicated Docker gateway hostname to the Windows LAN IP. Verify source scope, IPv6/alternate paths and a denied expired stream before admitting students.' -ForegroundColor Yellow
}catch{
 foreach($port in $created){& netsh.exe interface portproxy delete v4tov4 ('listenaddress='+$ListenAddress) ('listenport='+$port) protocol=tcp | Out-Null}
 Get-NetFirewallRule -DisplayName $rule -ErrorAction SilentlyContinue | Remove-NetFirewallRule
 throw
}
