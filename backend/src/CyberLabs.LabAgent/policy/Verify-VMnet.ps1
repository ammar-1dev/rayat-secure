param([Parameter(Mandatory=$true)][ValidatePattern('^VMnet([2-7]|9|1[0-9])$')][string]$Name,[Parameter(Mandatory=$true)][string]$Interface,[Parameter(Mandatory=$true)][string]$Subnet,[Parameter(Mandatory=$true)][string]$HostAddress,[int]$BootstrapPort=9443,[switch]$SharedNoBootstrap)
$ErrorActionPreference='Stop'
# This is a refusal gate, not a firewall installer. It is run before EACH cloned VM boots.
$nic=Get-NetAdapter -Name $Interface -ErrorAction Stop
if ($nic.Status -ne 'Up' -or $nic.InterfaceDescription -notmatch 'VMware') {throw 'Approved VMware host-only adapter is unavailable.'}
$ip=Get-NetIPAddress -InterfaceIndex $nic.ifIndex -AddressFamily IPv4 | Where-Object IPAddress -eq $HostAddress
if (!$ip) {throw 'Host-only adapter does not have the approved host IP.'}
if (@(Get-NetIPInterface | Where-Object { $_.Forwarding -eq 'Enabled' }).Count) {throw 'IP forwarding is enabled; refuse guest access until a dedicated-host policy is reviewed.'}
$router=(Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters' -Name IPEnableRouter -ErrorAction SilentlyContinue).IPEnableRouter
if ($router -eq 1) {throw 'Windows IP routing is enabled.'}
if ((Get-Service SharedAccess -ErrorAction SilentlyContinue).Status -eq 'Running') {throw 'Internet Connection Sharing is running; isolation not established.'}
if (@(Get-NetAdapterBinding -Name $Interface -ErrorAction Stop | Where-Object { $_.ComponentID -eq 'ms_bridge' -and $_.Enabled }).Count) {throw 'Network bridge binding is enabled on the private slot.'}
if (Get-Command Get-NetNat -ErrorAction SilentlyContinue) {if (@(Get-NetNat -ErrorAction Stop).Count) {throw 'A Windows NAT exists. This conservative profile requires a separately reviewed dedicated host without NetNat.'}}
if (@(Get-NetFirewallProfile | Where-Object { !$_.Enabled }).Count) {throw 'Windows Firewall is disabled on a profile.'}
# Workstation's NAT must not own this slot. The Virtual Network Editor must also explicitly show HOST-ONLY.
$nat=Join-Path $env:ProgramData 'VMware\vmnetnat.conf'
if (Test-Path -LiteralPath $nat) {
 $text=Get-Content -LiteralPath $nat -Raw
 $octets=$HostAddress.Split('.');$prefix=($octets[0..2] -join '.')+'.'
 foreach($m in [regex]::Matches($text,'(?m)^\s*ip\s*=\s*([0-9.]+)')) {if ($m.Groups[1].Value.StartsWith($prefix)) {throw 'VMware NAT configuration overlaps the approved /24 private slot.'}}
}
if ($Subnet -notmatch '/24$') {throw 'The low-memory reviewed Windows profile requires a dedicated /24 per slot.'}
$tcpPorts=@();if($BootstrapPort -gt 1){$tcpPorts+=('1-'+($BootstrapPort-1))};if($BootstrapPort -lt 65535){$tcpPorts+=(($BootstrapPort+1)+'-65535')}
$expected=@(
 @{Suffix='BlockHostTcp';Action='Block';Protocol='TCP';Ports=$tcpPorts},
 @{Suffix='BlockHostUdp';Action='Block';Protocol='UDP';Ports=@('1-66','68-65535')},
 @{Suffix='Bootstrap';Action='Allow';Protocol='TCP';Ports=@([string]$BootstrapPort)},
 @{Suffix='Dhcp';Action='Allow';Protocol='UDP';Ports=@('67')}
)
if($SharedNoBootstrap){
 $expected=@($expected | Where-Object Suffix -ne 'Bootstrap')
 ($expected | Where-Object Suffix -eq 'BlockHostTcp').Ports=@('1-65535')
 if(@(Get-NetFirewallRule -DisplayName ('RayatSecure-Labs-'+$Name+'-Bootstrap') -PolicyStore ActiveStore -ErrorAction SilentlyContinue).Count){throw 'Shared-only slot must not contain a bootstrap exception.'}
}
foreach($want in $expected){
 $rule=@(Get-NetFirewallRule -DisplayName ('RayatSecure-Labs-'+$Name+'-'+$want.Suffix) -PolicyStore ActiveStore -ErrorAction Stop)
 if($rule.Count -ne 1 -or $rule[0].Enabled -ne 'True' -or $rule[0].Direction -ne 'Inbound' -or [string]$rule[0].Action -ne $want.Action -or [string]$rule[0].Profile -ne 'Any') {throw 'Required firewall rule is missing or changed.'}
 $port=$rule|Get-NetFirewallPortFilter;$alias=$rule|Get-NetFirewallInterfaceFilter;$addr=$rule|Get-NetFirewallAddressFilter
 if([string]$port.Protocol -ne $want.Protocol -or @($port.LocalPort).Count -ne $want.Ports.Count -or (Compare-Object @($port.LocalPort) @($want.Ports)) -or @($alias.InterfaceAlias).Count -ne 1 -or $alias.InterfaceAlias -ne $Interface) {throw 'Firewall rule protocol/ports/interface differs from the reviewed policy.'}
 if($want.Action -eq 'Block' -and (@($addr.RemoteAddress).Count -ne 1 -or $addr.RemoteAddress -ne 'Any')){throw 'Block rule must cover ALL source addresses, including spoofed IPv4/IPv6.'}
 if($want.Suffix -eq 'Bootstrap' -and (@($addr.RemoteAddress).Count -ne 1 -or $addr.RemoteAddress -ne $Subnet)) {throw 'Bootstrap access is not scoped to the approved subnet.'}
}
Write-Output 'RayatSecure_VMNET_POLICY_OK'
