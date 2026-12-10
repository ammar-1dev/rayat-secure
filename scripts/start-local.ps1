. "$PSScriptRoot\common.ps1"
try {
    $null = Get-LocalConfig
    # Remove stale machine-specific manifests produced by older releases/build.ps1.
    # They contain absolute Linux paths and crash CreateBuilder on Windows in Development.
    $staleManifests = Get-ChildItem -LiteralPath (Join-Path $Root 'runtime') -Filter '*.staticwebassets*.json' -File -ErrorAction SilentlyContinue
    if ($staleManifests) { $staleManifests | Remove-Item -Force }
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:ASPNETCORE_URLS = 'http://127.0.0.1:5080'
    Write-Host 'LOCAL REVIEW ONLY: http://localhost:5080' -ForegroundColor Cyan
    Write-Host 'For the university network, use setup-lan.ps1 and START-LAN.cmd (HTTPS).'
    Write-Host 'Keep this window open. Ctrl+C stops the application.'
    Push-Location (Join-Path $Root 'runtime')
    try { & dotnet '.\CyberLabs.Api.dll'; Assert-Exit 'Server' } finally { Pop-Location }
} catch { Write-Host $_.Exception.Message -ForegroundColor Red; exit 1 }
