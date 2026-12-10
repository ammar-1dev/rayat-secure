param([switch]$ConfirmStopped)
. "$PSScriptRoot\common.ps1"
try {
    if (!$ConfirmStopped) { throw 'Stop CyberLabs before local owner recovery, then pass -ConfirmStopped.' }
    $null = Get-LocalConfig
    $username = Read-Host 'Existing SuperAdmin username'
    if ($username -notmatch '^[a-zA-Z0-9_]{3,32}$') { throw 'Invalid username.' }
    if ((Read-Host "Type RESET_$username to confirm local recovery") -cne "RESET_$username") { throw 'Cancelled.' }
    $password = Read-SecretText 'New temporary password (12-128, uppercase, lowercase, digit)'
    if ($password -cne (Read-SecretText 'Confirm temporary password')) { throw 'Passwords do not match.' }
    Push-Location (Join-Path $Root 'runtime')
    try {
        $env:Recovery__Username = $username
        $env:Recovery__Password = $password
        $env:Recovery__Confirm = "RESET_$username"
        & dotnet '.\CyberLabs.Api.dll' --recover-owner
        Assert-Exit 'Owner recovery'
    } finally {
        Remove-Item Env:\Recovery__Username,Env:\Recovery__Password,Env:\Recovery__Confirm -ErrorAction SilentlyContinue
        $password=$null
        Pop-Location
    }
    Write-Host 'Recovered. All owner sessions revoked. Start CyberLabs, sign in and replace the temporary password.' -ForegroundColor Green
} catch { Write-Host $_.Exception.Message -ForegroundColor Red; exit 1 }
