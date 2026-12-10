. "$PSScriptRoot\common.ps1"
try {
    Write-Host 'RayatSecure 0.6 - Native Windows backup prerequisite checks' -ForegroundColor Cyan
    $rar=Join-Path $env:ProgramFiles 'WinRAR\Rar.exe'
    if (!(Test-Path -LiteralPath $rar)) {$rar=(Read-Host 'Full path to installed licensed Rar.exe').Trim('"')}
    Write-Host 'Only generated synthetic test files are used. No real passwords or database connection needed.'
    & dotnet (Join-Path $Root 'runtime\CyberLabs.Recovery.dll') self-test --root $Root --rar $rar
    Assert-Exit 'Native backup tools'
    Write-Host 'Next: Recovery Center option 2 tests a REAL backup in a NEW isolated database.' -ForegroundColor Green
} catch {Write-Host $_.Exception.Message -ForegroundColor Red;exit 1}
