"""Verify the public physical webroot of a running isolated runtime byte-for-byte.

No credentials are read. This does not execute Windows native libraries or certify Windows.
Usage: python scripts/verify-web-runtime.py --root runtime/wwwroot --url http://localhost:5080 --out web-check.json
Optional Brotli verification requires Python's brotli module; gzip is checked with the standard library.
"""
from pathlib import Path
import argparse, hashlib, json, gzip, re, urllib.request, urllib.parse
p=argparse.ArgumentParser();p.add_argument('--root',default=str(Path(__file__).resolve().parents[1]/'runtime/wwwroot'));p.add_argument('--url',default='http://localhost:5080');p.add_argument('--out');p.add_argument('--brotli',action='store_true',help='Require Brotli HTTP negotiation and verify every .br neighbour; needs Python brotli.');a=p.parse_args();root=Path(a.root);base=a.url.rstrip('/')
if a.brotli:
 import brotli
assert(root/'index.html').is_file(),'Physical wwwroot is missing'
def get(path,encoding='identity'):
 with urllib.request.urlopen(urllib.request.Request(base+path,headers={'Accept-Encoding':encoding}),timeout=25)as response:
  data=response.read();enc=response.headers.get('Content-Encoding','identity')
  if enc=='gzip':data=gzip.decompress(data)
  if enc=='br':
   import brotli
   data=brotli.decompress(data)
  return response.status,data,dict(response.headers),enc
rows=[]
for file in sorted(root.rglob('*')):
 if not file.is_file()or file.suffix in ['.gz','.br']:continue
 path='/'+file.relative_to(root).as_posix();status,body,headers,_=get(urllib.parse.quote(path,safe='/'))
 assert status==200 and hashlib.sha256(body).digest()==hashlib.sha256(file.read_bytes()).digest(),'Content mismatch: '+path
 rows.append({'path':path,'bytes':len(body),'sha256':hashlib.sha256(body).hexdigest(),'status':status})
status,body,_,_=get('/api/health');assert status==200 and json.loads(body)['status']=='ok'
checks=[]
for file in sorted((root/'assets').glob('*')):
 if file.suffix not in ['.js','.css']:continue
 path='/assets/'+file.name;status,body,headers,enc=get(path,'gzip');assert body==file.read_bytes()and enc=='gzip','HTTP gzip mismatch'
 assert any('immutable'in v for k,v in headers.items()if k.lower()=='cache-control'),'Missing hashed-asset cache policy'
 checks.append({'path':path,'encoding':enc,'contentMatches':True,'immutable':True})
brchecks=[];neighbours={'gzip':0,'brotli':0}
for compressed in sorted(root.rglob('*.gz')):
 plain=compressed.with_suffix('');assert plain.is_file() and gzip.decompress(compressed.read_bytes())==plain.read_bytes(),'Invalid gzip neighbour';neighbours['gzip']+=1
if a.brotli:
 for compressed in sorted(root.rglob('*.br')):
  plain=compressed.with_suffix('');assert plain.is_file() and brotli.decompress(compressed.read_bytes())==plain.read_bytes(),'Invalid Brotli neighbour';neighbours['brotli']+=1
 for row in checks:
  status,body,headers,enc=get(row['path'],'br');assert status==200 and enc=='br' and body==(root/row['path'].lstrip('/')).read_bytes(),'HTTP Brotli mismatch'
  assert any('immutable'in v for k,v in headers.items()if k.lower()=='cache-control'),'Missing Brotli cache policy'
  brchecks.append({'path':row['path'],'encoding':enc,'contentMatches':True,'immutable':True})
result={'status':'passed','staticFiles':len(rows),'health':'ok','gzipAssets':len(checks),'brotliRequested':a.brotli,'brotliAssets':len(brchecks),'compressedNeighboursVerified':neighbours,'staticFilesVerified':rows,'compression':checks,'brotliCompression':brchecks,'nativeWindowsExecuted':False,'credentialsRead':False}
if a.out:Path(a.out).write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print('PASS: '+str(len(rows))+' physical web files match SHA-256, health is OK, '+str(len(checks))+' hashed assets negotiate gzip'+(' and Brotli'if a.brotli else'')+' with immutable caching; compressed neighbours verified: '+str(neighbours)+'.')
