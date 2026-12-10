param([ValidateSet("PostgreSQL","Supabase")][string]$Provider="PostgreSQL")
# ينشئ مرة واحدة مفاتيح استضافة وملف استعادة خاصاً على جهازك؛ ليس مصادقة ثنائية.
. "$PSScriptRoot\common.ps1"
try {
    $dir = Join-Path $Root '.local\cloud-setup'
    if (Test-Path -LiteralPath $dir) { throw 'Cloud setup already exists. Reuse its keys; never regenerate them for an existing cloud database.' }
    if ((Read-Host 'For a NEW EMPTY Railway / Render installation only, type NEW_CLOUD') -cne 'NEW_CLOUD') { throw 'Cancelled.' }
    $local = Join-Path $Root '.local'
    New-Item -ItemType Directory -Path $local -Force | Out-Null
    Protect-Directory $local
    New-Item -ItemType Directory -Path $dir | Out-Null
    Protect-Directory $dir
    $key = Join-Path $dir 'transfer-key.txt'
    & (Join-Path $Root 'tools\age\age-keygen.exe') -o $key
    Assert-Exit 'Recovery key generation'
    Protect-File $key
    $public = (& (Join-Path $Root 'tools\age\age-keygen.exe') -y $key).Trim()
    Assert-Exit 'Public recipient'
    [IO.File]::WriteAllText((Join-Path $dir 'public-recipient.txt'),$public,(New-Object Text.UTF8Encoding($false)))
    $text = "Cloud__Enabled=true`r`nCloud__Initialize=EMPTY_ONLY`r`nDatabase__Provider=$Provider`r`nJwt__Key=$(New-Secret)`r`nSecurity__FlagKey=$(New-Secret)`r`nBackup__Recipient=$public`r`nBootstrap__Username=owner`r`n"
    $secretFile = Join-Path $dir 'cloud-secrets.txt'
    [IO.File]::WriteAllText($secretFile,$text,(New-Object Text.UTF8Encoding($false)))
    Protect-File $secretFile
    Write-Host "Prepared: $dir" -ForegroundColor Green
    Write-Host 'PRIVATE: transfer-key.txt stays OFF Railway / Render and GitHub. Back it up separately; losing it makes encrypted exports unreadable.' -ForegroundColor Yellow
    Write-Host 'Copy only values from cloud-secrets.txt into Railway / Render Environment. Set Bootstrap__Password there yourself. Never send secrets to support.'
    Write-Host 'See docs/RAILWAY-SUPABASE-AR.md before deployment. No server or paid service was created by this command.'
} catch { Write-Host $_.Exception.Message -ForegroundColor Red; exit 1 }
