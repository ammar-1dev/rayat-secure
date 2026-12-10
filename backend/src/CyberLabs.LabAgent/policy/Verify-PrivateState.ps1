param([Parameter(Mandatory=$true)][string]$Root,[Parameter(Mandatory=$true)][string]$Config,[Parameter(Mandatory=$true)][string]$Certificate)
$ErrorActionPreference='Stop'
$rootPath=[IO.Path]::GetFullPath($Root).TrimEnd('\')+'\'
$identity=[Security.Principal.WindowsIdentity]::GetCurrent().User.Value
$allowed=@($identity,'S-1-5-18','S-1-5-32-544')
foreach($path in @($Config,$Certificate)) {if(![IO.Path]::GetFullPath($path).StartsWith($rootPath,[StringComparison]::OrdinalIgnoreCase)){throw 'Private config and certificate must be inside the dedicated private data root.'}}
$items=@(Get-Item -LiteralPath $Root -Force)+@(Get-ChildItem -LiteralPath $Root -Force -Recurse | Where-Object { $_.FullName -notlike ($rootPath+'templates\*') })
if($items.Count -gt 20000){throw 'Too many private state files for this conservative startup profile; archive terminal state offline after a verified backup.'}
foreach($item in $items){
 if($item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Private state contains a junction or symbolic link.'}
 $acl=Get-Acl -LiteralPath $item.FullName
 foreach($rule in $acl.Access){
  if($rule.AccessControlType -ne 'Allow'){continue}
  try{$sid=$rule.IdentityReference.Translate([Security.Principal.SecurityIdentifier]).Value}catch{throw 'Unknown private-state ACL identity.'}
  if($allowed -notcontains $sid){throw 'Private state grants access beyond the chosen operator, SYSTEM and Administrators. Repair its DACL before startup.'}
 }
}
Write-Output 'RayatSecure_PRIVATE_STATE_ACL_OK'
