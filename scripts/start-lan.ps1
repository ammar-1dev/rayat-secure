. "$PSScriptRoot\common.ps1"
try {
    $null = Get-LocalConfig
    # Keep the published runtime portable: old build manifests may contain the
    # builder machine's absolute paths, which Windows cannot resolve.
    $staleManifests = Get-ChildItem -LiteralPath (Join-Path $Root 'runtime') -Filter '*.staticwebassets*.json' -File -ErrorAction SilentlyContinue
    if ($staleManifests) { $staleManifests | Remove-Item -Force }
    $path = Join-Path $Root '.local\lan.settings.json'
    if (!(Test-Path $path)) { throw 'Run scripts/setup-lan.ps1 -ServerName YOUR_SERVER_IP first.' }
    $lan = Get-Content -LiteralPath $path -Raw -Encoding UTF8 | ConvertFrom-Json
    $env:ASPNETCORE_ENVIRONMENT = 'Production'
    $env:ASPNETCORE_URLS = "https://0.0.0.0:$($lan.Port)"
    $env:Kestrel__Certificates__Default__Path = Join-Path $Root '.local\server.pfx'
    $env:Kestrel__Certificates__Default__Password = $lan.CertificatePassword
    $env:AllowedHosts = "$($lan.ServerName);localhost;127.0.0.1"
    Write-Host "HTTPS server: https://$($lan.ServerName):$($lan.Port)" -ForegroundColor Cyan
    Write-Host 'Database port 5432 must NOT be exposed to student devices.'
    Write-Host 'Keep this window open. Ctrl+C stops the application.'
    Push-Location (Join-Path $Root 'runtime')
    try { & dotnet '.\CyberLabs.Api.dll'; Assert-Exit 'Server' }
    finally {
        Pop-Location
        Remove-Item Env:\Kestrel__Certificates__Default__Password -ErrorAction SilentlyContinue
    }
} catch { Write-Host $_.Exception.Message -ForegroundColor Red; exit 1 }
