"""Regression check for the Windows startup portability fix (0.10).

Verifies that the distributed runtime does not depend on the Linux build
machine's absolute paths and that the launch scripts can heal an older
installation's stale static-web-assets manifests.
"""
from __future__ import annotations
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
RUNTIME = ROOT / "runtime"
BAD_PATHS = ("/home/user/", "C:\\home\\user")


def main() -> None:
    manifests = sorted(p.name for p in RUNTIME.glob("*.staticwebassets*.json"))
    offenders = []
    for p in sorted(RUNTIME.glob("*.json")):
        text = p.read_text(encoding="utf-8-sig", errors="ignore")
        if any(bad in text for bad in BAD_PATHS):
            offenders.append(p.name)
    startup_guards = {}
    for name in ("start-local.ps1", "start-lan.ps1"):
        text = (ROOT / "scripts" / name).read_text(encoding="utf-8-sig")
        startup_guards[name] = "*.staticwebassets*.json" in text and "Remove-Item" in text
    build_guard = "*.staticwebassets*.json" in (ROOT / "scripts" / "build.ps1").read_text(encoding="utf-8-sig")
    result = {
        "runtimeStaticWebAssetsManifests": manifests,
        "absoluteBuildPathsInRuntimeJson": offenders,
        "startupGuards": startup_guards,
        "buildGuard": build_guard,
        "physicalWwwroot": (RUNTIME / "wwwroot" / "index.html").is_file(),
        "pass": not manifests and not offenders and all(startup_guards.values())
                and build_guard and (RUNTIME / "wwwroot" / "index.html").is_file(),
    }
    out = None
    if "--out" in sys.argv:
        out = Path(sys.argv[sys.argv.index("--out") + 1])
        out.parent.mkdir(parents=True, exist_ok=True)
        out.write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(result, ensure_ascii=False, indent=2))
    if not result["pass"]:
        raise SystemExit(1)


if __name__ == "__main__":
    main()
