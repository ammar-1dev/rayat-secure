. "$PSScriptRoot\common.ps1"
try {
 Push-Location $Root
 try {
  $nodeVersion=(& node --version).Trim();if($nodeVersion -notmatch '^v24\.') {throw 'Use Node.js 24.11.1 or a newer Node 24 patch.'}
  Push-Location 'frontend'
  try {& npm.cmd ci;Assert-Exit 'npm ci';& npm.cmd run test:design:unit;Assert-Exit 'UI regression suite';& npm.cmd run build;Assert-Exit 'Frontend build'}finally{Pop-Location}
  $web=Join-Path $Root 'backend\src\CyberLabs.Api\wwwroot'
  if(Test-Path $web){Remove-Item $web -Recurse -Force};New-Item $web -ItemType Directory|Out-Null;Copy-Item 'frontend\dist\*' $web -Recurse
  # Never mutate wwwroot while dotnet is compiling its asset graph.
  $obj=Join-Path $Root 'backend\src\CyberLabs.Api\obj\Release\net10.0\win-x64'
  if(Test-Path $obj){Get-ChildItem $obj -Filter '*staticwebassets*'|Remove-Item -Recurse -Force;Get-ChildItem $obj -Directory -Filter 'compressed'|Remove-Item -Recurse -Force}
  & dotnet test backend/tests/CyberLabs.Tests -c Release -r win-x64 -m:1 -p:UseSharedCompilation=false;Assert-Exit 'Unit tests'
  # Existing runtime/appsettings.Local.json is NEVER removed or included in the release manifest.
  foreach($project in @('CyberLabs.Api','CyberLabs.Transfer','CyberLabs.Recovery')){& dotnet publish ('backend/src/'+$project) -c Release -r win-x64 --self-contained false -p:UseSharedCompilation=false -o runtime;Assert-Exit ('Publish '+$project)}
  & dotnet publish backend/src/CyberLabs.LabAgent -c Release -r win-x64 --self-contained false -p:UseSharedCompilation=false -o runtime/lab-agent;Assert-Exit 'Publish Windows worker'
  & dotnet publish backend/src/CyberLabs.LabAgent -c Release -r linux-x64 --self-contained false -p:UseSharedCompilation=false -o runtime/lab-agent-linux;Assert-Exit 'Publish Linux worker'
  # The build machine also needs .NET core runtime 10.0.13 to execute this linker. Student PCs need no .NET installation for this EXE.
  & dotnet publish backend/src/CyberLabs.Connector -c Release -r win-x64 --self-contained true -p:RuntimeFrameworkVersion=10.0.13 -p:UseSharedCompilation=false -o runtime/connectors;Assert-Exit 'Publish self-contained trimmed Windows connector'
  Get-ChildItem -LiteralPath (Join-Path $Root 'runtime') -Filter '*.staticwebassets*.json' -File -Recurse|Remove-Item -Force
  Write-Host 'R15 build complete. Full runtime includes API/Transfer/Recovery, Windows/Linux worker, policy and portable connector. Packaging: python scripts/generate-docs.py then python scripts/build-package.py --solid-xz.' -ForegroundColor Green
  Write-Host 'Existing installation: UPDATE-EXISTING.cmd, NOT SETUP. Native Windows/Docker/VMware acceptance is separate from a cross-build.' -ForegroundColor Yellow
 }finally{Pop-Location}
}catch{Write-Host $_.Exception.Message -ForegroundColor Red;exit 1}
