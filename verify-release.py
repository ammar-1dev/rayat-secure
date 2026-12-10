#!/usr/bin/env python3
"""Read-only SHA256 check for the complete distribution; Python 3 standard library."""
from pathlib import Path,PurePosixPath
import hashlib,re,stat,sys
root=Path(__file__).absolute().parent

def require(test,message):
    if not test:raise ValueError(message)
def unlinked(path):
    for p in (path,)+tuple(path.parents):
        mode=p.lstat();require(not stat.S_ISLNK(mode.st_mode) and not getattr(mode,'st_file_attributes',0)&0x400,'Links/reparse points are refused.')
def digest(path):
    h=hashlib.sha256()
    with path.open('rb') as f:
        for b in iter(lambda:f.read(1024*1024),b''):h.update(b)
    return h.hexdigest()
def main():
    unlinked(root);m=root/'MANIFEST.sha256';unlinked(m);require(m.stat().st_size<=2*1024*1024,'Manifest exceeds bound.');seen=set();total=0
    for line in m.read_text(encoding='utf-8-sig').splitlines():
        if not line.strip():continue
        match=re.fullmatch(r'([a-fA-F0-9]{64})  (.+)',line);require(match,'Invalid manifest.');sha,name=match.groups();rel=PurePosixPath(name)
        require(not rel.is_absolute() and rel.as_posix()==name and '..' not in rel.parts and not re.search(r'[\\:\x00-\x1f\x7f<>"|?*]',name),'Unsafe path.')
        require(name.lower() not in seen,'Duplicate path.');seen.add(name.lower());require(len(seen)<=6000,'Too many files.')
        require(not any(p.lower() in ('agent.json','appsettings.local.json','.env') for p in rel.parts) and rel.suffix.lower() not in ('.pfx','.dump','.vmdk','.vmem','.rayat','.rayatlab'),'Private runtime data in distribution.')
        p=root.joinpath(*rel.parts);unlinked(p);require(p.is_file() and p.stat().st_size<=256*1024*1024,'Missing/oversized file: '+name);total+=p.stat().st_size;require(total<=2*1024**3,'Package exceeds size bound.');require(digest(p)==sha.lower(),'Hash mismatch: '+name)
    for required in ['runtime/cyberlabs.api.dll','runtime/cyberlabs.api.exe','runtime/cyberlabs.recovery.dll','runtime/cyberlabs.transfer.dll','runtime/wwwroot/index.html','runtime/lab-agent/cyberlabs.labagent.dll','runtime/lab-agent/policy/verify-vmnet.ps1','runtime/connectors/rayat-connect.exe','full-platform.json','start-here-ar.md']:require(required in seen,'Incomplete distribution: '+required)
    print(f'PASS: {len(seen)} files / {total} bytes match SHA256. Read-only; no installation, activation, migration or process start.')
    print('Integrity check only, not publisher identity or native Windows/VMware acceptance.')
if __name__=='__main__':
    try:main()
    except (ValueError,OSError) as e:print('REFUSED: '+str(e),file=sys.stderr);sys.exit(1)
