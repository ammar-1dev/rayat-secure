Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$Root = Split-Path $PSScriptRoot -Parent
function Find-PgTool([string]$Name) {
    $cmd = Get-Command $Name -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    $path = Join-Path $env:ProgramFiles "PostgreSQL\18\bin\$Name.exe"
    if (Test-Path $path) { return $path }
    throw "$Name not found. Add PostgreSQL 18 bin to PATH, then reopen PowerShell."
}
function Assert-Exit([string]$Step) { if ($LASTEXITCODE -ne 0) { throw "$Step failed (exit $LASTEXITCODE)." } }
function Read-SecretText([string]$Prompt) {
    $secure = Read-Host $Prompt -AsSecureString
    $ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
    try { return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr) }
}
function New-Secret {
    $bytes = New-Object byte[] 48
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    return ([BitConverter]::ToString($bytes)).Replace('-', '').ToLowerInvariant()
}
# Apply only the discretionary ACL (DACL). Do not read/write SACL audit rules,
# ownership or group: those operations can require SeSecurityPrivilege.
# Windows PowerShell 5.1 uses the FileInfo/DirectoryInfo instance methods;
# PowerShell 7 uses the FileSystemAclExtensions equivalents when necessary.
function Set-PrivateDacl([string]$Path,[bool]$IsDirectory) {
    $item = Get-Item -LiteralPath $Path -Force -ErrorAction Stop
    if ([bool]$item.PSIsContainer -ne $IsDirectory) { throw "Unexpected filesystem item type: $Path" }
    $accessOnly = [System.Security.AccessControl.AccessControlSections]::Access
    if ($null -ne $item.PSObject.Methods['GetAccessControl']) {
        $acl = $item.GetAccessControl($accessOnly)
    } else {
        $acl = [System.IO.FileSystemAclExtensions]::GetAccessControl($item, $accessOnly)
    }
    $sid = [System.Security.Principal.WindowsIdentity]::GetCurrent().User.Value
    $inheritance = if ($IsDirectory) { 'OICI' } else { '' }
    $sddl = 'D:P(A;' + $inheritance + ';FA;;;' + $sid + ')'
    $acl.SetSecurityDescriptorSddlForm($sddl, $accessOnly)
    if ($null -ne $item.PSObject.Methods['SetAccessControl']) {
        $item.SetAccessControl($acl)
    } else {
        [System.IO.FileSystemAclExtensions]::SetAccessControl($item, $acl)
    }
}
function Protect-File([string]$Path) { Set-PrivateDacl -Path $Path -IsDirectory $false }
function Save-Json($Value,[string]$Path) {
    $json = $Value | ConvertTo-Json -Depth 15
    [IO.File]::WriteAllText($Path, $json, (New-Object Text.UTF8Encoding($false)))
}
# Save-Json writes UTF-8 without BOM. Windows PowerShell 5.1 must read
# that encoding explicitly, especially for Arabic absolute storage paths.
function Get-LocalConfig {
    $path = Join-Path $Root 'runtime\appsettings.Local.json'
    if (!(Test-Path $path)) { throw 'Run SETUP.cmd first.' }
    return Get-Content -LiteralPath $path -Raw -Encoding UTF8 | ConvertFrom-Json
}
function Protect-Directory([string]$Path) { Set-PrivateDacl -Path $Path -IsDirectory $true }
