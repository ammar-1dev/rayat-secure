param([switch]$ConfirmStopped)
. "$PSScriptRoot\common.ps1"
try {
    if (!$ConfirmStopped) { if ((Read-Host 'Stop CyberLabs first. Type STOPPED') -cne 'STOPPED') { throw 'Cancelled.' } }
    $null = Get-LocalConfig
    $overrides = @(Get-ChildItem Env: | Where-Object { $_.Name -match '(^|_)(ConnectionStrings__|Jwt__|Security__FlagKey|Storage__)' })
    if ($overrides.Count -gt 0) { throw 'Open a clean PowerShell window without configuration overrides.' }
    if ((Read-Host 'Type DISABLE_CAPTCHA_LOCALLY to disable image verification; this action is audited') -cne 'DISABLE_CAPTCHA_LOCALLY') { throw 'Cancelled.' }
    Push-Location (Join-Path $Root 'runtime')
    try {
        $env:Recovery__Confirm='DISABLE_CAPTCHA_LOCALLY'
        & dotnet '.\CyberLabs.Api.dll' --disable-captcha
        Assert-Exit 'Local captcha recovery'
    } finally { Remove-Item Env:\Recovery__Confirm -ErrorAction SilentlyContinue; Pop-Location }
    Write-Host 'Captcha disabled. Start the app, repair/test the image bank, then re-enable it. Passwords and results were not reset.' -ForegroundColor Green
} catch { Write-Host $_.Exception.Message -ForegroundColor Red; exit 1 }
