#!/usr/bin/env python3
"""Build a complete Windows ZIP with a SHA-256 manifest.

Default: conventional DEFLATE ZIP. Optional --solid-xz wraps ONE complete,
standard STORED-member ZIP in XZ; solid compression deduplicates related content. Extract XZ, then extract the ZIP.
This is not a patch and never needs an older release to run.

Usage: python scripts/build-package.py 0.14-RayatSecure-2026-R15 --solid-xz
"""
from pathlib import Path
import argparse
import hashlib
import lzma
import os
import re
import shutil
import zipfile

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT.parent / "dist"
EXCLUDE = {"bin", "obj", "node_modules", "dist", ".local", ".vault", ".git",
           "test-results", "TestResults", "backups", ".cache", "coverage", ".vite", "__pycache__",
           "storage", "playwright-report", "playwright-artifacts", ".aspnet", ".dotnet", ".nuget"}
GENERATED = ["docs/FILE-INVENTORY.csv", "docs/FILE-GUIDE-AR.md",
             "docs/CyberLabs-Guide-AR.html", "docs/CyberLabs-Operations-AR.docx",
             "MANIFEST.sha256"]
SKIP_SUFFIX = (".pfx", ".dump", ".rayat", ".rar", ".tsbuildinfo", ".log", ".age", ".clbackup")


def digest(path):
    h = hashlib.sha256()
    with Path(path).open("rb") as f:
        for block in iter(lambda: f.read(1024 * 1024), b""):
            h.update(block)
    return h.hexdigest()


def shipped():
    items = set(GENERATED)
    for base, dirs, names in os.walk(ROOT):
        dirs[:] = [d for d in dirs if d not in EXCLUDE and not (Path(base) / d).is_symlink()]
        for name in names:
            p = Path(base) / name
            if p.is_symlink() or name in {"appsettings.Local.json", ".env", "transfer-key.txt", "cloud-secrets.txt"} or name.endswith(SKIP_SUFFIX):
                continue
            rel = p.relative_to(ROOT).as_posix()
            # Generated duplicate; full source/public assets and the ready runtime remain.
            if rel.startswith("backend/src/CyberLabs.Api/wwwroot/"):
                continue
            items.add(rel)
    return sorted(items)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("version", nargs="?", default="0.14-RayatSecure-2026-R15")
    parser.add_argument("--solid-xz", action="store_true", help="Deliver a complete ZIP wrapped in XZ, not a patch")
    args = parser.parse_args()
    if not re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9._-]{0,80}", args.version):
        raise SystemExit("Unsafe release name.")
    name = f"CyberLabs-{args.version}-Windows.zip"
    files = shipped()
    folded = set()
    for rel in files:
        if rel.lower() in folded:
            raise SystemExit("Case-insensitive duplicate release path: " + rel)
        folded.add(rel.lower())
        if not (ROOT / rel).is_file():
            raise SystemExit("Missing generated release file; run generate-docs.py first: " + rel)
        if any(part in {"..", "."} for part in Path(rel).parts) or Path(rel).is_absolute():
            raise SystemExit("Unsafe release path: " + rel)
    forbidden = [rel for rel in files if rel.startswith("runtime/") and ".staticwebassets" in Path(rel).name]
    if forbidden:
        raise SystemExit("Remove build-machine static-web-assets manifests: " + ", ".join(forbidden))
    for rel in files:
        if rel.startswith("runtime/") and rel.endswith(".json"):
            text = (ROOT / rel).read_text(encoding="utf-8-sig", errors="ignore")
            if "/home/user/" in text or "C:\\home\\user" in text:
                raise SystemExit("Absolute build-machine path in runtime JSON: " + rel)
    hashes = {rel: digest(ROOT / rel) for rel in files if rel != "MANIFEST.sha256"}
    rows = [f"{hashes[rel]}  {rel}" for rel in files if rel != "MANIFEST.sha256"]
    (ROOT / "MANIFEST.sha256").write_text("\n".join(rows) + "\n", encoding="utf-8")
    hashes["MANIFEST.sha256"] = digest(ROOT / "MANIFEST.sha256")
    print("manifest rows:", len(rows), flush=True)

    # Place identical content next to its duplicate for solid compression.
    # Every path is still a normal independent ZIP member, never a symlink.
    groups = {}
    for rel in files:
        groups.setdefault(hashes[rel], []).append(rel)
    # Keep a public asset, all byte-identical copies, and its gzip/Brotli
    # neighbours together. The compressed font/image stream often repeats the
    # ordinary ZIP member's bytes; separating them by large native DLLs wastes
    # the outer XZ dictionary. Every path remains a normal independent file.
    families = {}
    for content_hash, group in groups.items():
        candidates = []
        for rel in group:
            for prefix in ("frontend/public/", "runtime/wwwroot/"):
                if rel.startswith(prefix):
                    key = rel[len(prefix):]
                    if key.endswith((".gz", ".br")):
                        key = key.rsplit(".", 1)[0]
                    candidates.append("web:" + key)
        family = min(candidates) if candidates else "hash:" + content_hash
        families.setdefault(family, []).append(group)
    order = [rel for family in families.values() for group in family for rel in group] if args.solid_xz else files
    assert len(order) == len(files) and len(set(order)) == len(files)
    OUT.mkdir(parents=True, exist_ok=True)
    zip_path = OUT / name
    compression = zipfile.ZIP_STORED if args.solid_xz else zipfile.ZIP_DEFLATED
    with zipfile.ZipFile(zip_path, "w", compression, compresslevel=None if args.solid_xz else 9) as z:
        for rel in order:
            # Both methods are standard ZIP and fully standalone. With the XZ
            # wrapper, STORED members permit cross-file solid compression;
            # no file is a link or an external reference to an older release.
            z.write(ROOT / rel, "CyberLabs/" + rel,
                    compress_type=compression, compresslevel=None if args.solid_xz else 9)
    zip_sha = digest(zip_path)
    zip_sha_path = OUT / (name + ".sha256")
    zip_sha_path.write_text(f"{zip_sha.upper()}  {name}\n", encoding="utf-8")
    with zipfile.ZipFile(zip_path) as z:
        assert z.testzip() is None
        names = z.namelist()
        assert len(names) == len(files) and len(set(names)) == len(files)
        assert all(n.startswith("CyberLabs/") for n in names)
        for rel, expected in hashes.items():
            assert hashlib.sha256(z.read("CyberLabs/" + rel)).hexdigest() == expected, rel
    print("entries:", len(files), "ZIP bytes:", zip_path.stat().st_size, "SHA256:", zip_sha, flush=True)
    artifact = zip_path
    if args.solid_xz:
        artifact = OUT / (name + ".xz")
        with zip_path.open("rb") as src, lzma.open(artifact, "wb", preset=8, check=lzma.CHECK_CRC64) as dst:
            shutil.copyfileobj(src, dst, length=1024 * 1024)
        # Verify the entire outer stream against the inner ZIP, not just its header.
        h = hashlib.sha256()
        with lzma.open(artifact, "rb") as f:
            for block in iter(lambda: f.read(1024 * 1024), b""):
                h.update(block)
        assert h.hexdigest() == zip_sha, "XZ round-trip differs from complete ZIP"
        print("XZ bytes:", artifact.stat().st_size, "SHA256:", digest(artifact), flush=True)
    artifact_sha = artifact.with_name(artifact.name + ".sha256")
    artifact_sha.write_text(f"{digest(artifact).upper()}  {artifact.name}\n", encoding="utf-8")
    dest_dir = Path(os.environ.get("CYBERLABS_DELIVERY_DIR", ROOT.parents[2]))
    dest_dir.mkdir(parents=True, exist_ok=True)
    for src in dict.fromkeys([artifact, artifact_sha, zip_sha_path]):
        dst = dest_dir / src.name
        if dst.resolve() != src.resolve():
            shutil.copy2(src, dst)
    print("delivery artifact:", dest_dir / artifact.name, flush=True)


if __name__ == "__main__":
    main()
