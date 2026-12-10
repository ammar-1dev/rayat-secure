param([Parameter(Mandatory=$true)][ValidatePattern('^VMnet([2-7]|9|1[0-9])$')][string]$Name,[Parameter(Mandatory=$true)][string]$Interface,[Parameter(Mandatory=$true)][string]$Subnet,[Parameter(Mandatory=$true)][string]$HostAddress,[int]$BootstrapPort=9443,[switch]$SharedNoBootstrap,[switch]$ConfirmHostOnly)
$ErrorActionPreference='Stop'
if(!([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){throw 'Run elevated PowerShell.'}
if(!$ConfirmHostOnly -or $Subnet -notmatch '/24$'){throw 'In Workstation Virtual Network Editor, create a dedicated HOST-ONLY /24 slot, DHCP enabled, NAT/bridging/routing disabled. Then pass -ConfirmHostOnly. This script does not reconfigure VMware networking.'}
$tcp=@();if($BootstrapPort -gt 1){$tcp+=('1-'+($BootstrapPort-1))};if($BootstrapPort -lt 65535){$tcp+=(($BootstrapPort+1)+'-65535')}
$names=@('BlockHostTcp','BlockHostUdp','Bootstrap','Dhcp')
foreach($suffix in $names){if(Get-NetFirewallRule -DisplayName ('RayatSecure-Labs-'+$Name+'-'+$suffix) -ErrorAction SilentlyContinue){throw 'Existing RayatSecure rule found. Review it; this installer never silently replaces a firewall policy.'}}
if($SharedNoBootstrap){$tcp=@('1-65535')}
$created=@()
try{
 foreach($r in @(
  @{Suffix='BlockHostTcp';Action='Block';Protocol='TCP';LocalPort=$tcp;RemoteAddress='Any'},
  @{Suffix='BlockHostUdp';Action='Block';Protocol='UDP';LocalPort=@('1-66','68-65535');RemoteAddress='Any'},
  @{Suffix='Bootstrap';Action='Allow';Protocol='TCP';LocalPort=@([string]$BootstrapPort);RemoteAddress=$Subnet},
  @{Suffix='Dhcp';Action='Allow';Protocol='UDP';LocalPort=@('67');RemoteAddress='Any'}
 )){
  if($SharedNoBootstrap -and $r.Suffix -eq 'Bootstrap'){continue}
  $display='RayatSecure-Labs-'+$Name+'-'+$r.Suffix
  New-NetFirewallRule -DisplayName $display -Direction Inbound -Profile Any -Enabled True -Action $r.Action -InterfaceAlias $Interface -Protocol $r.Protocol -LocalPort $r.LocalPort -RemoteAddress $r.RemoteAddress | Out-Null
  $created+=$display
 }
 $verifier=Join-Path (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent) 'runtime\lab-agent\policy\Verify-VMnet.ps1'
 & $verifier -Name $Name -Interface $Interface -Subnet $Subnet -HostAddress $HostAddress -BootstrapPort $BootstrapPort -SharedNoBootstrap:$SharedNoBootstrap
 if(!$?){throw 'Policy verification failed.'}
 Write-Host 'Policy installed and statically verified. Native packet/IPv6/bypass tests in the R15 acceptance checklist remain mandatory before admitting students.' -ForegroundColor Yellow
}catch{foreach($name in $created){Get-NetFirewallRule -DisplayName $name -ErrorAction SilentlyContinue | Remove-NetFirewallRule};throw}
