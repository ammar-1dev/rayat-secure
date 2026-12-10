param([Parameter(Mandatory=$true)][string]$ServerName,[int]$Port=5443,[switch]$OpenFirewall)
. "$PSScriptRoot\common.ps1"
try {
    $null = Get-LocalConfig
    if ($ServerName -notmatch '^[a-zA-Z0-9.-]+$' -or $ServerName.Length -gt 253) { throw 'Use a hostname or IPv4 address only, without https:// or a port.' }
    if ($Port -lt 1024 -or $Port -gt 65535) { throw 'Port must be 1024-65535.' }
    $dir = Join-Path $Root '.local'
    New-Item -ItemType Directory -Force -Path $dir | Out-Null
    if (Test-Path "$dir\lan.settings.json") { throw 'LAN configuration already exists. Back it up before rotating the certificate.' }
    $ip = $null
    if ([Net.IPAddress]::TryParse($ServerName, [ref]$ip)) { $san = "IPAddress=$ServerName&DNS=localhost" }
    else { $san = "DNS=$ServerName&DNS=localhost" }
    $cert = New-SelfSignedCertificate -Type Custom -Subject "CN=$ServerName" -TextExtension @("2.5.29.17={text}$san", '2.5.29.37={text}1.3.6.1.5.5.7.3.1') -KeyUsage DigitalSignature,KeyEncipherment -KeyAlgorithm RSA -KeyLength 3072 -HashAlgorithm SHA256 -CertStoreLocation 'Cert:\CurrentUser\My' -NotAfter (Get-Date).AddYears(1)
    $password = New-Secret
    $pfx = Join-Path $dir 'server.pfx'
    Export-PfxCertificate -Cert $cert -FilePath $pfx -Password (ConvertTo-SecureString $password -AsPlainText -Force) | Out-Null
    Protect-File $pfx
    Export-Certificate -Cert $cert -FilePath (Join-Path $Root 'CyberLabs-LAN-Public.cer') | Out-Null
    $settings = @{ ServerName=$ServerName; Port=$Port; CertificatePassword=$password; Thumbprint=$cert.Thumbprint }
    Save-Json $settings "$dir\lan.settings.json"
    Protect-File "$dir\lan.settings.json"
    if ($OpenFirewall) {
        $admin = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
        if (!$admin.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) { Write-Warning 'Firewall was NOT changed. Run the New-NetFirewallRule command in docs/LAN-AR.md as Administrator.' }
        elseif (!(Get-NetFirewallRule -DisplayName 'CyberLabs HTTPS LAN' -ErrorAction SilentlyContinue)) {
            New-NetFirewallRule -DisplayName 'CyberLabs HTTPS LAN' -Direction Inbound -Protocol TCP -LocalPort $Port -Action Allow -Profile Private,Domain -RemoteAddress LocalSubnet | Out-Null
        }
    }
    Write-Host "LAN URL: https://${ServerName}:$Port" -ForegroundColor Green
    Write-Host "Certificate thumbprint: $($cert.Thumbprint)"
    Write-Host 'Read docs/LAN-AR.md. Distribute ONLY CyberLabs-LAN-Public.cer to trusted client devices.'
    Write-Host 'Never distribute .local/server.pfx or runtime/appsettings.Local.json.' -ForegroundColor Yellow
    Write-Host 'No certificate trust was added automatically.'
} catch { Write-Host $_.Exception.Message -ForegroundColor Red; exit 1 }
