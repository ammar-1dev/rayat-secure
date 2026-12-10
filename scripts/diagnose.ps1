param([string]$BaseUrl='http://localhost:5080')
. "$PSScriptRoot\common.ps1"
Write-Host 'CyberLabs 0.7 - local diagnostics (no passwords printed)' -ForegroundColor Cyan
try {
    Write-Host "Project folder: $Root"
    & dotnet --list-runtimes
    Assert-Exit 'Runtime check'
    $cfg = Get-LocalConfig
    Write-Host 'Local JSON: readable as UTF-8'
    $storage = Join-Path $Root '.local\storage'
    if ($cfg.PSObject.Properties.Name -contains 'Storage') { $storage=$cfg.Storage.Root }
    if (![IO.Path]::IsPathRooted($storage)) { $storage=Join-Path (Join-Path $Root 'runtime') $storage }
    Write-Host "Storage folder: $storage"
    if (!(Test-Path -LiteralPath $storage -PathType Container)) { throw 'Storage directory is missing. Do not create a replacement over another installation; check the configured original path.' }
    $probe=Join-Path $storage ([Guid]::NewGuid().ToString('N')+'.diagnostic-temp')
    try { [IO.File]::WriteAllText($probe,'CyberLabs storage probe',(New-Object Text.UTF8Encoding($false))); if ([IO.File]::ReadAllText($probe) -ne 'CyberLabs storage probe') { throw 'Storage read-back failed.' }; Write-Host 'Storage read/write: OK' -ForegroundColor Green }
    finally { if (Test-Path -LiteralPath $probe) { Remove-Item -LiteralPath $probe } }
    $policy=Join-Path $Root 'runtime\MediaPolicy\policy.xml'
    if (!(Test-Path -LiteralPath $policy)) { throw 'MediaPolicy/policy.xml missing. Copy the complete runtime from 0.6.' }
    Write-Host 'Media policy: found'
    Write-Host 'Upload mode: LOCAL FORMAT VALIDATION. No Defender/Bitdefender/ClamAV invocation.'
    Write-Host 'Image types: JPG/JPEG/JFIF/PNG/WebP/GIF/BMP/TIFF/ICO/HEIC/HEIF/AVIF/basic SVG.'
    Write-Host 'Video containers: MP4/M4V/MOV/WebM. H.264/AAC in MP4 is recommended for browser compatibility.'
    try { $health=Invoke-RestMethod -Uri ($BaseUrl.TrimEnd('/')+'/api/health') -TimeoutSec 5; Write-Host ('Server health: '+$health.status) -ForegroundColor Green }
    catch { Write-Host 'Server health not reachable/ready. Start the server or check pending migrations with UPGRADE.cmd.' -ForegroundColor Yellow }
    Write-Host 'No database changes made. The only write was a disposable storage probe.'
} catch { Write-Host $_.Exception.Message -ForegroundColor Red; exit 1 }
