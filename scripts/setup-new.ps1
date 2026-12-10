param([ValidateRange(1,65535)][int]$PgPort=5432,[string]$PgAdmin='postgres',[switch]$ResumeOnly)
# Integrated isolated installer (0.2-compatible recovery format). Does not drop databases, alter existing roles,
# reset old passwords or overwrite an unrelated local configuration.
. "$PSScriptRoot\common.ps1"
try {
    $stage = 'Preflight'
    Write-Host 'CyberLabs - 0.7 - NEW ISOLATED INSTALLATION' -ForegroundColor Cyan
    Write-Host 'Existing databases and roles are left unchanged. This does NOT restore previous data.' -ForegroundColor Yellow
    $runtime = Join-Path $Root 'runtime'
    $configFile = Join-Path $runtime 'appsettings.Local.json'
    if (!(Test-Path "$runtime\CyberLabs.Api.dll")) { throw 'Extract the complete release, including runtime, beside START-LOCAL.cmd.' }
    $dotnet = Get-Command dotnet -ErrorAction Stop
    $runtimes = & $dotnet.Source --list-runtimes
    Assert-Exit 'Runtime check'
    if (!($runtimes -match 'Microsoft.AspNetCore.App 10\.')) { throw 'ASP.NET Core Runtime 10 is required.' }

    # A previous failure at Protect-File can leave the credentials in the
    # private staging directory AFTER PostgreSQL successfully created the DB.
    # Recover that configuration; do not reset its role or generate new keys.
    if (!(Test-Path $configFile)) {
        $stage = 'Looking for saved configuration from interrupted setup'
        $localDir = Join-Path $Root '.local'
        $pendingFiles = @()
        if (Test-Path $localDir) {
            $pendingFiles = @(Get-ChildItem -LiteralPath $localDir -Directory -Force |
                Where-Object { $_.Name -match '^cyberlabs_new_[0-9]{14}_[a-f0-9]{8}$' } |
                ForEach-Object {
                    $candidate = Join-Path $_.FullName 'connection.pending.json'
                    if (Test-Path -LiteralPath $candidate -PathType Leaf) { Get-Item -LiteralPath $candidate -Force }
                } | Sort-Object FullName)
        }
        if ($pendingFiles.Count -gt 0) {
            for ($i=0; $i -lt $pendingFiles.Count; $i++) {
                Write-Host ("{0}. Saved new installation: {1}" -f ($i+1), $pendingFiles[$i].Directory.Name)
            }
            $choice = 1
            if ($pendingFiles.Count -gt 1) {
                $selection = Read-Host 'Enter the number of the installation to resume'
                if (![int]::TryParse($selection, [ref]$choice) -or $choice -lt 1 -or $choice -gt $pendingFiles.Count) { throw 'Invalid selection. Nothing was changed.' }
            }
            $pending = $pendingFiles[$choice-1]
            $savedConfig = Get-Content -LiteralPath $pending.FullName -Raw -Encoding UTF8 | ConvertFrom-Json
            $savedDb = $savedConfig.Setup.Database
            if ($savedConfig.Setup.InstallationMode -ne 'IsolatedNew-0.2' -or
                $savedDb -cne $pending.Directory.Name -or
                $savedConfig.Setup.Username -cne $savedDb.Replace('cyberlabs_new_', 'cyberlabs_app_')) {
                throw 'Saved installation identity does not match its staging directory. No file was moved.'
            }
            $expectedStorage = [IO.Path]::GetFullPath((Join-Path $pending.Directory.FullName 'storage'))
            if ([IO.Path]::GetFullPath($savedConfig.Storage.Root) -ine $expectedStorage) { throw 'Saved storage path does not match this project folder. No file was moved. Use the original installation folder.' }
            Write-Host "Restore connection to saved NEW database: $savedDb"
            if ((Read-Host 'Type YES to resume this saved installation without creating another database') -cne 'YES') { throw 'Cancelled. Saved files were not changed.' }
            $stage = 'Protecting the saved configuration DACL'
            Protect-Directory $pending.Directory.FullName
            Protect-File $pending.FullName
            # Keep a backup inside the private directory, then move the protected
            # original on the same project volume. Move refuses an existing target.
            $stage = 'Restoring the runtime connection file'
            $recoveryBackup = Join-Path $pending.Directory.FullName ('connection.recovery.' + [Guid]::NewGuid().ToString('N') + '.json')
            [IO.File]::Copy($pending.FullName, $recoveryBackup, $false)
            Protect-File $recoveryBackup
            [IO.File]::Move($pending.FullName, $configFile)
            Protect-File $configFile
        } elseif ($ResumeOnly) {
            throw 'No runtime configuration or connection.pending.json was found in this project folder. STOP: no database was created. Use the same folder where the last setup failed, and send only this message for help.'
        }
    }

    $resume = $false
    if (Test-Path $configFile) {
        $cfg = Get-LocalConfig
        $isOurs = $false
        if ($cfg.PSObject.Properties.Name -contains 'Setup') {
            if ($cfg.Setup.PSObject.Properties.Name -contains 'InstallationMode') {
                $isOurs = $cfg.Setup.InstallationMode -eq 'IsolatedNew-0.2'
            }
        }
        if (!$isOurs) { throw 'A local configuration already exists. It was NOT changed. Use START-LOCAL.cmd, or ask for recovery assistance.' }
        if ($cfg.Setup.Complete) { Write-Host 'Already configured. For a version upgrade use UPGRADE.cmd; otherwise use START-LOCAL.cmd.' -ForegroundColor Green; return }
        $resume = $true
        $username = $cfg.Setup.OwnerUsername
        Write-Host "Resuming this new installation for owner: $username"
        Write-Host 'Database, role and keys will be reused; no password reset will be attempted.'
        Write-Host 'If the website owner already exists, its ORIGINAL website password remains unchanged.'
    } else {
        $username = Read-Host 'New WEBSITE owner username (3-32 letters, numbers, underscore)'
        if ($username -notmatch '^[a-zA-Z0-9_]{3,32}$') { throw 'Invalid owner username.' }
    }
    $ownerPassword = Read-SecretText 'New WEBSITE owner password (12-128, uppercase, lowercase, number)'
    $confirm = Read-SecretText 'Confirm WEBSITE owner password'
    if ($ownerPassword -cne $confirm) { throw 'Passwords do not match.' }
    if ($ownerPassword.Length -lt 12 -or $ownerPassword.Length -gt 128 -or $ownerPassword -cnotmatch '[A-Z]' -or $ownerPassword -cnotmatch '[a-z]' -or $ownerPassword -notmatch '[0-9]') { throw 'Website password must be 12-128 characters and include uppercase, lowercase and a digit.' }

    if (!$resume) {
        $psql = Find-PgTool 'psql'
        $suffix = (Get-Date -Format 'yyyyMMddHHmmss') + '_' + ([Guid]::NewGuid().ToString('N').Substring(0,8))
        $dbName = 'cyberlabs_new_' + $suffix
        $dbRole = 'cyberlabs_app_' + $suffix
        $dbPassword = New-Secret
        $privateDir = Join-Path $Root ('.local\' + $dbName)
        $storage = Join-Path $privateDir 'storage'
        New-Item -ItemType Directory -Path $privateDir -Force | Out-Null
        Protect-Directory $privateDir
        New-Item -ItemType Directory -Path $storage -Force | Out-Null
        Write-Host "New database: $dbName"
        Write-Host "New application role: $dbRole"
        $oldPgPassword = $env:PGPASSWORD
        try {
            $env:PGPASSWORD = Read-SecretText "CURRENT PostgreSQL password for $PgAdmin (local use only)"
            $dbExists = & $psql -h 127.0.0.1 -p $PgPort -U $PgAdmin -d postgres -X -A -t -v ON_ERROR_STOP=1 -c "SELECT count(*) FROM pg_database WHERE datname='$dbName';"
            Assert-Exit 'PostgreSQL connection'
            if ([int]($dbExists | Select-Object -Last 1) -ne 0) { throw 'Generated database name already exists. Nothing was changed. Run this add-on again for a new name.' }
            $roleExists = & $psql -h 127.0.0.1 -p $PgPort -U $PgAdmin -d postgres -X -A -t -v ON_ERROR_STOP=1 -c "SELECT count(*) FROM pg_roles WHERE rolname='$dbRole';"
            Assert-Exit 'Role preflight'
            if ([int]($roleExists | Select-Object -Last 1) -ne 0) { throw 'Generated role name already exists. Nothing was changed. Run this add-on again for a new name.' }
            # Names are internally generated from a fixed prefix, timestamp and hex only.
            "CREATE ROLE $dbRole LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE PASSWORD '$dbPassword';" | & $psql -h 127.0.0.1 -p $PgPort -U $PgAdmin -d postgres -X -v ON_ERROR_STOP=1
            Assert-Exit 'Create NEW application role'
            & $psql -h 127.0.0.1 -p $PgPort -U $PgAdmin -d postgres -X -v ON_ERROR_STOP=1 -c "CREATE DATABASE $dbName OWNER $dbRole ENCODING 'UTF8' TEMPLATE template0;"
            Assert-Exit 'Create NEW database'
        } finally { $env:PGPASSWORD = $oldPgPassword }
        $cfg = @{
            ConnectionStrings = @{ Database = "Host=127.0.0.1;Port=$PgPort;Database=$dbName;Username=$dbRole;Password=$dbPassword;Maximum Pool Size=80;Timeout=15;Command Timeout=30" }
            Jwt = @{ Key = (New-Secret) }
            Security = @{ FlagKey = (New-Secret) }
            Setup = @{ PgPort=$PgPort; Database=$dbName; Username=$dbRole; InstallationMode='IsolatedNew-0.2'; OwnerUsername=$username; Complete=$false }
            Storage = @{ Root=$storage }
            Reports = @{ QuestPdfLicense='Community' }
            AllowedHosts = '*'
        }
        # Write inside a protected directory, protect the file, then move to runtime.
        $temporaryConfig = Join-Path $privateDir 'connection.pending.json'
        Save-Json $cfg $temporaryConfig
        Protect-File $temporaryConfig
        if (Test-Path $configFile) { throw 'Another process created the local configuration. No existing configuration was overwritten.' }
        [IO.File]::Move($temporaryConfig, $configFile)
    }
    $stage = 'Protecting runtime configuration DACL'
    Protect-File $configFile
    $oldBootstrapUser = $env:Bootstrap__Username
    $oldBootstrapPassword = $env:Bootstrap__Password
    Push-Location $runtime
    try {
        $env:Bootstrap__Username = $username
        $env:Bootstrap__Password = $ownerPassword
        $stage = 'Applying migrations and creating website owner'
        & $dotnet.Source '.\CyberLabs.Api.dll' --migrate --bootstrap
        Assert-Exit 'Migrations and website owner creation'
    } finally {
        $env:Bootstrap__Username = $oldBootstrapUser
        $env:Bootstrap__Password = $oldBootstrapPassword
        Pop-Location
    }
    $stage = 'Saving completed installation status'
    $cfg.Setup.Complete = $true
    $stateDir = Split-Path $cfg.Storage.Root -Parent
    $completeConfig = Join-Path $stateDir 'connection.complete.json'
    Save-Json $cfg $completeConfig
    Protect-File $completeConfig
    $previousConfig = Join-Path $stateDir ('connection.previous.' + [Guid]::NewGuid().ToString('N') + '.json')
    [IO.File]::Replace($completeConfig, $configFile, $previousConfig)
    Protect-File $configFile
    Write-Host 'Setup complete. Run START-LOCAL.cmd, then open http://localhost:5080' -ForegroundColor Green
    Write-Host "Website owner username: $username"
    Write-Host 'Use your WEBSITE owner password to sign in, not the PostgreSQL password.'
} catch {
    Write-Host $_.Exception.Message -ForegroundColor Red
    if (Test-Path Variable:stage) { Write-Host ("Stage: " + $stage) -ForegroundColor Yellow }
    Write-Host 'No old database or role was deleted, and no existing role password was reset.' -ForegroundColor Yellow
    Write-Host 'To resume safely without creating another database, run RESUME-SETUP.cmd.'
    Write-Host 'If failure occurred before saving the configuration, newly created resources may remain; no automatic cleanup is performed.'
    Write-Host 'Send only the error message for help. Never share appsettings.Local.json or passwords.'
    exit 1
} finally {
    $ownerPassword=$null; $confirm=$null; $dbPassword=$null
}
