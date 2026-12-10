param([Parameter(Mandatory=$true,ParameterSetName='Local')][string]$AgentConfig,[Parameter(Mandatory=$true,ParameterSetName='Export')][string]$RegistrationFile,[Parameter(Mandatory=$true)][string]$PlatformRoot,[Parameter(Mandatory=$true)][ValidatePattern('^[A-Za-z0-9_-]{1,64}$')][string]$Name,[Parameter(Mandatory=$true)][string]$PlatformHost,[ValidateRange(1,200)][int]$MaxActive=1,[switch]$ConfirmPlatformStopped)
$ErrorActionPreference='Stop'
if(!$ConfirmPlatformStopped){throw 'Stop the platform for this private configuration change, leave PostgreSQL running, then pass -ConfirmPlatformStopped. Do NOT run SETUP.'}
if($PSCmdlet.ParameterSetName -eq 'Local'){
 $agent=Get-Content -LiteralPath $AgentConfig -Raw | ConvertFrom-Json
 if($agent.TestMode){throw 'Test-mode workers cannot be registered by this installer.'}
 $cert=[Security.Cryptography.X509Certificates.X509Certificate2]::new([string]$agent.Certificate,[string]$agent.CertificatePassword)
 $sha=[Security.Cryptography.SHA256]::Create();try{$pin=[BitConverter]::ToString($sha.ComputeHash($cert.RawData)).Replace('-','')}finally{$sha.Dispose();$cert.Dispose()}
 $worker=[pscustomobject]@{Url=('https://127.0.0.1:'+$agent.Port+'/');PublicHost=$agent.PublicHost;Key=$agent.Key;CertificateSha256=$pin;TestLoopbackHttp=$false}
}else{
 # Export includes a private control key, NOT a student connector grant. Never display it.
 $worker=Get-Content -LiteralPath $RegistrationFile -Raw | ConvertFrom-Json
}
$uri=$null
if($worker.TestLoopbackHttp -or ![Uri]::TryCreate([string]$worker.Url,[UriKind]::Absolute,[ref]$uri) -or $uri.Scheme -ne 'https' -or $uri.UserInfo -or $uri.AbsolutePath -ne '/' -or $uri.Query -or $uri.Fragment -or ([string]$worker.Key).Length -lt 48 -or ([string]$worker.CertificateSha256) -cnotmatch '^[A-Fa-f0-9]{64}$' -or [Uri]::CheckHostName([string]$worker.PublicHost) -eq 'Unknown' -or $worker.PublicHost -eq $PlatformHost){throw 'Production requires pinned HTTPS, a strong control key, and a dedicated target hostname different from the platform hostname.'}
$file=Join-Path ([IO.Path]::GetFullPath($PlatformRoot)) 'runtime\appsettings.Local.json'
if(!(Test-Path -LiteralPath $file)){throw 'Existing platform configuration not found. Never run SETUP on an existing installation.'}
$cfg=Get-Content -LiteralPath $file -Raw | ConvertFrom-Json
if($cfg.PSObject.Properties.Name -notcontains 'ManagedLabs'){$cfg|Add-Member NoteProperty ManagedLabs ([pscustomobject]@{Enabled=$false;MaxActive=1;Workers=@()})}
if(@($cfg.ManagedLabs.Workers|Where-Object Name -eq $Name).Count){throw 'Worker name already registered; review the existing pin instead of replacing it silently.'}
$cfg.ManagedLabs.Workers=@($cfg.ManagedLabs.Workers)+@([pscustomobject]@{Name=$Name;Url=[string]$worker.Url;PublicHost=[string]$worker.PublicHost;Key=[string]$worker.Key;CertificateSha256=[string]$worker.CertificateSha256;TestLoopbackHttp=$false})
$cfg.ManagedLabs.Enabled=$true;$cfg.ManagedLabs.MaxActive=$MaxActive
$backup=$file+'.before-lab-agent-'+(Get-Date -Format 'yyyyMMddHHmmss')+'.bak'
. (Join-Path (Split-Path $PSScriptRoot -Parent) 'common.ps1')
Copy-Item -LiteralPath $file -Destination $backup;Protect-File $backup
$temporary=$file+'.'+[Guid]::NewGuid().ToString('N')+'.tmp'
try{[IO.File]::WriteAllText($temporary,($cfg|ConvertTo-Json -Depth 40),(New-Object Text.UTF8Encoding($false)));Protect-File $temporary;Move-Item -LiteralPath $temporary -Destination $file -Force;Protect-File $file}finally{if(Test-Path -LiteralPath $temporary){Remove-Item -LiteralPath $temporary -Force}}
Write-Host ('Registered worker '+$Name+' using pinned HTTPS and global capacity '+$MaxActive+'. No key was displayed. Restart the platform, then synchronize templates as Owner.') -ForegroundColor Green
Write-Host 'Keep the private registration export and backup protected. Distribute ONLY the public CA and student connector, never a worker key/config/PFX.' -ForegroundColor Yellow
