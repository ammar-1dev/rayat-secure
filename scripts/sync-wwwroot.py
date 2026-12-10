"""Sync a finished Vite build into both wwwroot trees for the Windows runtime.

Copies frontend/dist verbatim to backend/src/CyberLabs.Api/wwwroot and
runtime/wwwroot, then writes .gz/.br neighbours in runtime/wwwroot only.
No secrets, preview database credentials or local audit data are touched.
"""
from __future__ import annotations
import gzip
import shutil
from pathlib import Path

try:
    import brotli  # type: ignore
except ImportError:  # pragma: no cover - optional local acceleration
    brotli = None

ROOT = Path(__file__).resolve().parents[1]
DIST = ROOT / "frontend" / "dist"
TARGETS = [ROOT / "backend" / "src" / "CyberLabs.Api" / "wwwroot", ROOT / "runtime" / "wwwroot"]
COMPRESSIBLE = {".html", ".css", ".js", ".svg", ".json", ".txt", ".ttf", ".webp", ".map"}


def clear(target: Path) -> None:
    if not target.exists():
        target.mkdir(parents=True)
        return
    for child in target.iterdir():
        if child.is_dir():
            shutil.rmtree(child)
        else:
            child.unlink()


def main() -> None:
    if not DIST.is_dir():
        raise SystemExit(f"Build first: {DIST} is missing")
    files = [p for p in DIST.rglob("*") if p.is_file()]
    for target in TARGETS:
        clear(target)
        for src in files:
            dst = target / src.relative_to(DIST)
            dst.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(src, dst)
        print(f"{target.relative_to(ROOT)}: {len(files)} plain files")
    runtime = TARGETS[1]
    compressed = 0
    for p in sorted(runtime.rglob("*")):
        if not p.is_file() or p.suffix not in COMPRESSIBLE or p.suffix in {".br", ".gz"}:
            continue
        raw = p.read_bytes()
        with gzip.open(p.with_name(p.name + ".gz"), "wb", compresslevel=9) as f:
            f.write(raw)
        if brotli is not None:
            p.with_name(p.name + ".br").write_bytes(brotli.compress(raw, quality=11))
            compressed += 1
    print(f"runtime/wwwroot: {compressed} brotli + gzip neighbours written")
    # The dotnet build manifests name the *build machine's* absolute wwwroot and obj
    # folders. A published runtime has its real files in runtime/wwwroot, so leaving
    # those manifests makes Windows try C:\\home\\user\\... before Program.cs runs.
    manifest_dir = runtime.parent
    stale = sorted(manifest_dir.glob("*.staticwebassets*.json"))
    for p in stale:
        p.unlink()
    print(f"runtime/: removed {len(stale)} machine-specific static-web-assets manifests")
    print(f"total runtime files: {sum(1 for p in runtime.rglob('*') if p.is_file())}")


if __name__ == "__main__":
    main()
