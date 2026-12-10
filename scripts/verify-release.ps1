param([string]$PackageRoot = (Split-Path $PSScriptRoot -Parent))
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
try {
    $root = [IO.Path]::GetFullPath($PackageRoot)
    $sep = [IO.Path]::DirectorySeparatorChar
    function Assert-Unlinked([string]$Path) {
        $cursor = [IO.Path]::GetFullPath($Path)
        while ($cursor) {
            $item = Get-Item -LiteralPath $cursor -Force -ErrorAction Stop
            if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Links/reparse points are refused.' }
            $parent = Split-Path $cursor -Parent
            if ($parent -eq $cursor) { break }
            $cursor = $parent
        }
    }
    Assert-Unlinked $root
    $manifest = Join-Path $root 'MANIFEST.sha256'
    Assert-Unlinked $manifest
    if ((Get-Item -LiteralPath $manifest).Length -gt 2097152) { throw 'Manifest size limit exceeded.' }
    $seen = @{}
    $count = 0
    [long]$bytes = 0
    foreach ($line in Get-Content -LiteralPath $manifest -Encoding UTF8) {
        if (!$line.Trim()) { continue }
        if ($line -notmatch '^([a-fA-F0-9]{64})  (.+)$') { throw 'Invalid release manifest.' }
        $expected = $Matches[1]
        $rel = $Matches[2].Replace('\','/')
        if ([IO.Path]::IsPathRooted($rel) -or $rel -match '(^|/)\.{1,2}(/|$)|[:\x00-\x1f\x7f<>"|?*]' -or $rel.StartsWith('/') -or $rel.EndsWith('/') -or $rel.Contains('//') -or $seen.ContainsKey($rel.ToLowerInvariant())) { throw 'Unsafe or duplicate manifest path.' }
        if ($rel -match '(^|/)(appsettings\.Local\.json|agent\.json|\.env)$' -or $rel -match '\.(pfx|dump|vmdk|vmem|rayat|rayatlab)$') { throw 'Private data is forbidden in this distribution.' }
        $full = [IO.Path]::GetFullPath((Join-Path $root $rel.Replace('/',$sep)))
        if (!$full.StartsWith($root.TrimEnd($sep)+$sep,[StringComparison]::OrdinalIgnoreCase)) { throw 'Path escapes package.' }
        Assert-Unlinked $full
        $file = Get-Item -LiteralPath $full -Force
        if ($file.PSIsContainer -or $file.Length -gt 268435456) { throw 'Unexpected file type/size.' }
        $bytes += $file.Length
        if ($bytes -gt 2147483648) { throw 'Package exceeds verification size bound.' }
        if ((Get-FileHash -LiteralPath $full -Algorithm SHA256).Hash -ine $expected) { throw ('Hash mismatch: '+$rel) }
        $seen[$rel.ToLowerInvariant()] = $true
        $count++
        if ($count -gt 6000) { throw 'Package file count bound exceeded.' }
    }
    foreach ($required in @('runtime/cyberlabs.api.dll','runtime/cyberlabs.api.exe','runtime/cyberlabs.recovery.dll','runtime/cyberlabs.transfer.dll','runtime/wwwroot/index.html','runtime/lab-agent/cyberlabs.labagent.dll','runtime/lab-agent/policy/verify-vmnet.ps1','runtime/connectors/rayat-connect.exe','full-platform.json','start-here-ar.md')) {
        if (!$seen.ContainsKey($required)) { throw ('Incomplete package: '+$required) }
    }
    Write-Host ('PASS: '+$count+' files / '+$bytes+' bytes match SHA256. Read-only check; nothing installed, enabled, migrated or started.') -ForegroundColor Green
    Write-Host 'This verifies file integrity, not publisher identity or native Windows/VMware acceptance.'
} catch {
    Write-Error ('REFUSED: '+$_.Exception.Message)
    exit 1
}
