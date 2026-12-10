#!/usr/bin/env python3
"""Run INSIDE an adapted Linux guest, as root. Never run this on the Windows/platform host.
The source VM contains only the public CA and this local flag placement map, never a control key.
"""
import json,os,re,ssl,subprocess,time,urllib.request,urllib.parse
from pathlib import Path
os.umask(0o077)
ca='/etc/rayat/lab-ca.crt';mapping=json.loads(Path('/etc/rayat/flag-map.json').read_text())
url=subprocess.check_output(['vmtoolsd','--cmd','info-get guestinfo.rayat.seed'],text=True,timeout=5).strip()
parts=urllib.parse.urlparse(url)
if parts.scheme!='https' or parts.username or not re.fullmatch(r'/bootstrap/[a-fA-F0-9-]{36}',parts.path) or len(url)>500:raise SystemExit('Invalid guest seed URL')
ctx=ssl.create_default_context(cafile=ca);opener=urllib.request.build_opener(urllib.request.ProxyHandler({}),urllib.request.HTTPSHandler(context=ctx))
with opener.open(url,timeout=10) as response:flags=json.load(response)
if not isinstance(flags,dict) or not 1<=len(flags)<=20:raise SystemExit('Invalid seed')
for key,value in flags.items():
    if not re.fullmatch(r'[A-Z][A-Z0-9_]{0,31}',key) or not isinstance(value,str) or not value.startswith('RayatSecure{') or len(value)>500:raise SystemExit('Invalid objective')
    spec=mapping[key];dest=Path(spec['path']);mode=int(spec.get('mode','0400'),8)
    if not dest.is_absolute() or '..' in dest.parts or str(dest).startswith(('/proc/','/sys/','/dev/')) or mode not in [0o400,0o440,0o444,0o600,0o640,0o644]:raise SystemExit('Unsafe guest placement')
    if any(p.is_symlink() for p in [dest,*dest.parents]):raise SystemExit('Linked guest destination refused')
    dest.parent.mkdir(parents=True,exist_ok=True)
    fd=os.open(dest,os.O_WRONLY|os.O_CREAT|os.O_TRUNC|os.O_NOFOLLOW,0o600)
    with os.fdopen(fd,'w') as file:file.write(value+'\n');file.flush();os.fsync(file.fileno())
    os.chown(dest,int(spec.get('uid',0)),int(spec.get('gid',0)));dest.chmod(mode)
# Readiness still requires an actual target service probe by the worker.
request=urllib.request.Request(url,data=b'{}',headers={'Content-Type':'application/json'},method='POST')
with opener.open(request,timeout=10) as response:
    if response.status!=200:raise SystemExit('Seed acknowledgement rejected')
print('RayatSecure guest flags seeded and acknowledged; no entitlement timer is maintained in the guest.')
