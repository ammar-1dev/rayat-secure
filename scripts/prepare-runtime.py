"""Prepare the distributable runtime/ folder from a Release build.

Problem this fixes
------------------
`dotnet build`/`publish` writes `<App>.staticwebassets.runtime.json` with
ABSOLUTE paths of the machine that built it. When the Linux-built runtime is
started on Windows, ASP.NET Core tries to create a PhysicalFileProvider at
`C:\\home\\user\\...\\wwwroot` and throws DirectoryNotFoundException before
Program.cs runs. The distributed runtime already contains a real `wwwroot/`
folder, so the build-time static-web-assets manifest is unnecessary.

This script copies only portable binaries/metadata, excludes all
`*.staticwebassets*.json`, and deletes any stale copies from runtime/.
It never touches runtime/wwwroot, appsettings*.json, .local secrets, or .exe
apphosts shipped for Windows.
"""
from __future__ import annotations
import shutil
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
RUNTIME = ROOT / "runtime"
PROJECTS = ["CyberLabs.Api", "CyberLabs.Recovery", "CyberLabs.Transfer"]
INCLUDE_SUFFIXES = (".dll", ".pdb", ".deps.json", ".runtimeconfig.json")
EXCLUDE_GLOB = "*.staticwebassets*.json"


def main() -> None:
    copied = 0
    for project in PROJECTS:
        src_dir = ROOT / "backend" / "src" / project / "bin" / "Release" / "net10.0"
        if not src_dir.is_dir():
            raise SystemExit(f"Build first: {src_dir} is missing")
        for src in sorted(src_dir.iterdir()):
            if not src.is_file() or not src.name.endswith(INCLUDE_SUFFIXES):
                continue
            if ".staticwebassets" in src.name and src.name.endswith(".json"):
                continue
            shutil.copy2(src, RUNTIME / src.name)
            copied += 1
    # Build/publish manifests are machine-specific; the physical wwwroot is enough.
    removed = []
    for stale in sorted(RUNTIME.glob(EXCLUDE_GLOB)):
        stale.unlink()
        removed.append(stale.name)
    # Fail loudly if any absolute build-machine path survives in runtime metadata.
    offenders = []
    for p in RUNTIME.glob("*.json"):
        try:
            text = p.read_text(encoding="utf-8-sig")
        except UnicodeDecodeError:
            continue
        if "/home/user/" in text or "C:\\home\\user" in text:
            offenders.append(p.name)
    print(f"runtime/: copied {copied} portable files, removed {len(removed)} static-web-assets manifests")
    if removed:
        print("removed:", ", ".join(removed))
    if offenders:
        raise SystemExit("Absolute build path still present: " + ", ".join(offenders))
    print("runtime/: no absolute Linux/Windows build paths in JSON metadata")


if __name__ == "__main__":
    main()
