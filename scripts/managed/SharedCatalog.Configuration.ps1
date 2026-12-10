# Pure configuration planning helpers. Loading this file performs no IO or activation.
Set-StrictMode -Version 2.0
function Get-SharedConfigValue {
 param($Object,[string]$Name,$Default=$null)
 $property=$Object.PSObject.Properties[$Name]
 if($null -eq $property){return $Default}
 return $property.Value
}
function Set-SharedConfigValue {
 param($Object,[string]$Name,$Value)
 $property=$Object.PSObject.Properties[$Name]
 if($null -eq $property){$Object | Add-Member -MemberType NoteProperty -Name $Name -Value $Value}
 else {$property.Value=$Value}
}
function New-SharedCatalogPlan {
 param([Parameter(Mandatory=$true)][ValidateSet('Worker','Platform')][string]$Role,[Parameter(Mandatory=$true)][string]$Json,[Nullable[int]]$SharedStudentLimit=$null,[Nullable[int]]$SharedMachineLimit=$null)
 # Return the parsed private configuration only to the caller. NEVER print this result.
 $cfg=ConvertFrom-Json -InputObject $Json -ErrorAction Stop
 if($null -eq $cfg -or $cfg -is [Array] -or $cfg -is [string]){throw 'Expected one existing configuration object.'}
 if($null -ne $SharedStudentLimit -and ($SharedStudentLimit -lt 1 -or $SharedStudentLimit -gt 1000)){throw 'Shared student admission limit must be 1..1000.'}
 if($null -ne $SharedMachineLimit -and ($SharedMachineLimit -lt 1 -or $SharedMachineLimit -gt 100)){throw 'Shared machine limit must be 1..100.'}
 $range='';$changes=@()
 if($Role -eq 'Worker'){
  if((Get-SharedConfigValue $cfg 'TestMode' $false) -or (Get-SharedConfigValue $cfg 'TestKeepTargetOnStop' $false)){throw 'A test-mode/failure-injected worker cannot be activated.'}
  if(([string](Get-SharedConfigValue $cfg 'Key' '')).Length -lt 48 -or ([string](Get-SharedConfigValue $cfg 'Root' '')).Length -eq 0 -or ([string](Get-SharedConfigValue $cfg 'Certificate' '')).Length -eq 0){throw 'Existing private worker configuration is required; never reinitialize it.'}
  $memory=[int](Get-SharedConfigValue $cfg 'MemoryBudgetMiB' 0);$legacy=[int](Get-SharedConfigValue $cfg 'MaxSessions' 0);$web=[int](Get-SharedConfigValue $cfg 'WebPortStart' 0)
  $management=[int](Get-SharedConfigValue $cfg 'Port' 0)
  if($memory -lt 64 -or $legacy -lt 1 -or $legacy -gt 100 -or $web -lt 1024 -or $management -lt 1024 -or $management -gt 65000){throw 'Review the existing worker capacities/ports before activation. Nothing is reset automatically.'}
  $students=[int](Get-SharedConfigValue $cfg 'MaxSharedSessions' 30);if($null -ne $SharedStudentLimit){$students=[int]$SharedStudentLimit}
  $machines=[int](Get-SharedConfigValue $cfg 'MaxSharedMachines' 1);if($null -ne $SharedMachineLimit){$machines=[int]$SharedMachineLimit}
  if($students -lt 1 -or $students -gt 1000 -or $machines -lt 1 -or $machines -gt 100 -or $web+$legacy+$students+5 -gt 65535){throw 'The reviewed shared limits do not fit the worker port range.'}
  $end=$web+$legacy+$students+4
  if($management -ge $web -and $management -le $end){throw 'Management port overlaps the gateway listener range.'}
  Set-SharedConfigValue $cfg 'SharedEnabled' $true
  Set-SharedConfigValue $cfg 'MaxSharedSessions' $students
  Set-SharedConfigValue $cfg 'MaxSharedMachines' $machines
  $changes=@('SharedEnabled','MaxSharedSessions','MaxSharedMachines');$range=([string]$web+'-'+[string]$end)
 }else{
  if($null -ne $SharedMachineLimit){throw 'SharedMachineLimit belongs to the worker, not the platform.'}
  $managed=Get-SharedConfigValue $cfg 'ManagedLabs'
  if($null -eq $managed -or !(Get-SharedConfigValue $managed 'Enabled' $false) -or @((Get-SharedConfigValue $managed 'Workers' @())).Count -eq 0){throw 'First register the trusted remote worker explicitly. This tool never replaces a registration, key or certificate pin.'}
  foreach($worker in (Get-SharedConfigValue $managed 'Workers' @())){
   $uri=$null
   if((Get-SharedConfigValue $worker 'TestLoopbackHttp' $false) -or ![Uri]::TryCreate([string](Get-SharedConfigValue $worker 'Url' ''),[UriKind]::Absolute,[ref]$uri) -or $uri.Scheme -ne 'https' -or $uri.UserInfo -or $uri.AbsolutePath -ne '/' -or $uri.Query -or $uri.Fragment -or ([string](Get-SharedConfigValue $worker 'Key' '')).Length -lt 48 -or ([string](Get-SharedConfigValue $worker 'CertificateSha256' '')) -cnotmatch '^[A-Fa-f0-9]{64}$'){throw 'Every existing worker must have approved pinned HTTPS; loopback test registrations are refused.'}
  }
  $students=[int](Get-SharedConfigValue $managed 'MaxSharedStudents' 30);if($null -ne $SharedStudentLimit){$students=[int]$SharedStudentLimit}
  if($students -lt 1 -or $students -gt 1000){throw 'Review the existing shared student admission limit.'}
  Set-SharedConfigValue $managed 'SharedEnabled' $true
  Set-SharedConfigValue $managed 'MaxSharedStudents' $students
  $changes=@('ManagedLabs.SharedEnabled','ManagedLabs.MaxSharedStudents')
 }
 return [pscustomobject]@{Configuration=$cfg;ChangedKeys=$changes;GatewayRange=$range;SharedStudents=$students}
}
