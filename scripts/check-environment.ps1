. "$PSScriptRoot\common.ps1"
try {
 Write-Host 'CyberLabs R15 prerequisite check — core platform needs no Docker/Node/SDK' -ForegroundColor Cyan
 Write-Host ([Environment]::OSVersion.VersionString)
 if(![Environment]::Is64BitOperatingSystem){throw 'Windows x64 is required.'}
 $dotnet=Get-Command dotnet -ErrorAction Stop
 $runtimes=(& $dotnet.Source --list-runtimes|Out-String);Assert-Exit '.NET runtime listing';Write-Host $runtimes
 if($runtimes -notmatch 'Microsoft.NETCore.App 10\.' -or $runtimes -notmatch 'Microsoft.AspNetCore.App 10\.'){throw 'Install both .NET10 and ASP.NET Core Runtime10 for the prebuilt platform. An SDK is not required for normal operation.'}
 $sdks=(& $dotnet.Source --list-sdks|Out-String);Assert-Exit 'Optional SDK listing'
 if($sdks.Trim()){Write-Host ('Optional rebuild SDKs: '+$sdks.Trim())}else{Write-Host 'No SDK installed — normal for prebuilt runtime operation.'}
 if(Get-Command node -ErrorAction SilentlyContinue){& node --version}else{Write-Host 'Node missing — needed only to rebuild the frontend, not to run it.'}
 $psql=Find-PgTool 'psql';& $psql --version;Assert-Exit 'psql'
 Get-Service -Name '*postgres*' -ErrorAction SilentlyContinue|Format-Table Name,Status
 $test=Test-NetConnection -ComputerName 127.0.0.1 -Port 5432 -WarningAction SilentlyContinue
 Write-Host ("Default PostgreSQL TCP5432 reachable: "+$test.TcpTestSucceeded+' — use your configured port if different.')
 $rar=Join-Path $env:ProgramFiles 'WinRAR\Rar.exe'
 if(Test-Path -LiteralPath $rar){Write-Host ('Optional backup archive tool: '+$rar)}else{Write-Warning 'Configure an installed, licensed rar.exe in Owner > Backups before using that backup mode.'}
 Write-Host 'Managed targets are optional: Workstation17/private VMnet for VMs; dedicated Linux worker VM for Docker. See README-AR.md section on managed labs.'
 Write-Host 'This is a prerequisite check, NOT native network isolation, 8GB capacity or 30-target acceptance.' -ForegroundColor Yellow
}catch{Write-Host $_.Exception.Message -ForegroundColor Red;exit 1}
