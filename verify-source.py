#!/usr/bin/env python3
"""Read-only length/SHA256 verification. Never executes source or changes files."""
from pathlib import Path, PurePosixPath
import hashlib
import json
import os
import stat
import sys

ROOT = Path(__file__).absolute().parent

def require(value, message):
    if not value:
        raise ValueError(message)

def no_link(path):
    for item in (path,) + tuple(path.parents):
        mode = item.lstat()
        require(not stat.S_ISLNK(mode.st_mode) and not (getattr(mode, 'st_file_attributes', 0) & 0x400), 'Links/reparse-point paths are refused.')

def sha256(path):
    result = hashlib.sha256()
    with path.open('rb') as stream:
        for data in iter(lambda: stream.read(1024 * 1024), b''):
            result.update(data)
    return result.hexdigest()

def main():
    no_link(ROOT)
    manifest_path = ROOT / 'SOURCE-MANIFEST.json'
    no_link(manifest_path)
    require(manifest_path.stat().st_size <= 2 * 1024 * 1024, 'Manifest size limit exceeded.')
    manifest = json.loads(manifest_path.read_text(encoding='utf-8'))
    require(manifest['format'] == 1 and manifest['kind'] == 'standalone-development-source-not-installer', 'Wrong manifest kind.')
    require(1 <= len(manifest['files']) <= 3000, 'Source count limit exceeded.')
    seen = set()
    total = 0
    for row in manifest['files']:
        rel = PurePosixPath(row['path'])
        require(not rel.is_absolute() and '..' not in rel.parts and '\\' not in row['path'] and rel.as_posix() == row['path'] and not any(':' in x for x in rel.parts), 'Unsafe manifest path.')
        require(str(rel).lower() not in seen and row['path'] != 'SOURCE-MANIFEST.json', 'Duplicate/recursive manifest entry.')
        seen.add(str(rel).lower())
        require(type(row['bytes']) is int and 0 <= row['bytes'] <= 16 * 1024 * 1024, 'File size limit exceeded.')
        total += row['bytes']
        require(total <= 64 * 1024 * 1024, 'Total size limit exceeded.')
        path = ROOT.joinpath(*rel.parts)
        no_link(path)
        require(path.is_file() and path.stat().st_size == row['bytes'] and sha256(path) == row['sha256'], 'Missing or modified source: ' + row['path'])
    print(json.dumps(dict(status='PASS', files=len(seen), bytes=total, everyListedFileLengthAndSha256Verified=True, oldReleaseRequired=False, writes=False, processesStarted=False, migrationsExecuted=False, nativeWindowsAcceptance=False), indent=2))
    print('Verified development source only. This is not a production installer or deployment approval.')

if __name__ == '__main__':
    try:
        main()
    except (OSError, ValueError, TypeError, KeyError) as error:
        print('REFUSED: ' + str(error), file=sys.stderr)
        sys.exit(1)
