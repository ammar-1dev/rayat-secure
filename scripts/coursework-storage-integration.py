"""Destructive fault injection into SYNTHETIC TEST records only; never use with production.
Requires CYBERLABS_ALLOW_DB_FIXTURES=1, private coursework fixture, test database prefixed cw054_.
No credentials are printed. Original synthetic archive bytes are restored in finally blocks.
"""
import os,json,urllib.request,urllib.error,subprocess,time,uuid,hashlib
from pathlib import Path
assert os.environ.get('CYBERLABS_ALLOW_DB_FIXTURES')=='1','Explicit fixture permission required'
cfg=dict(p.split('=',1) for p in os.environ['ConnectionStrings__Database'].split(';') if p)
assert cfg['Database'].startswith('cw054_'),'Only isolated cw054_ databases are allowed'
f=json.loads(Path(os.environ['CYBERLABS_COURSEWORK_FIXTURE']).read_text());base=os.environ.get('CYBERLABS_TEST_URL','http://127.0.0.1:5080');checks=0

def req(path,method='GET',body=None,token=None,status=200,raw=False):
 global checks
 headers={'X-CyberLabs':'1','Content-Type':'application/octet-stream' if raw else 'application/json'}
 if token:headers['Authorization']='Bearer '+token
 request=urllib.request.Request(base+'/api'+path,data=None if body is None else body if raw else json.dumps(body).encode(),headers=headers,method=method)
 try:r=urllib.request.urlopen(request)
 except urllib.error.HTTPError as e:r=e
 data=r.read();assert r.status==status,(path,r.status,data.decode(errors='replace'));checks+=1
 return json.loads(data) if data and r.headers.get_content_type()=='application/json' else data

def login(x):return req('/auth/login','POST',{'username':x['username'],'password':x['password']})
dt=login(f['doctor'])['accessToken'];student=login(f['otherStudent']);st=student['accessToken'];name=student['user']['fullName'];id=f['id']
import base64
original=base64.b64decode(f['bytes']);v=req('/assignments/'+id+'/uploads','POST',{'name':name+'.zip','bytes':len(original)},st)
req('/assignments/uploads/'+v['id']+'/chunk?offset=0','PUT',original,st,raw=True)
try:
 req('/profile','PATCH',{'fullName':name+' إضافي','avatarAssetId':None,'backgroundId':None},st)
 req('/assignments/uploads/'+v['id']+'/submit','POST',{'confirmName':True,'confirmFinal':True},st,409)
finally:
 req('/profile','PATCH',{'fullName':name,'avatarAssetId':None,'backgroundId':None},st)
 req('/assignments/uploads/'+v['id'],'DELETE',token=st)
print('PASS identity changed after staging cannot finalize under old filename')

aid=f['archiveId'];receipt=f['archiveReceipt'];source=Path(os.environ['Storage__Root'])/'assignments'/'uploads'/(str(uuid.UUID(receipt['uploadId']))+'.bin');saved=source.read_bytes();assert hashlib.sha256(saved).hexdigest()==receipt['sha256'].lower()
def wait(status):
 for _ in range(60):
  j=req('/assignments/'+aid+'/export',token=dt)
  if j['status']==status:return j
  time.sleep(.25)
 raise AssertionError('export did not reach '+status)
wait('Ready');req('/assignments/'+aid+'/export','DELETE',token=dt)
try:
 source.write_bytes(saved[:-1]+bytes([saved[-1]^1]))
 req('/assignments/'+aid+'/export','POST',token=dt);job=wait('Failed');assert job['error'] and job['storageKey']==''
finally:source.write_bytes(saved)
req('/assignments/'+aid+'/export','POST',token=dt);job=wait('Ready');assert job['completedFiles']==1 and job['copiedBytes']==len(saved)
print('PASS changed source hash fails safely; restored original permits explicit retry')

env=os.environ.copy();env.update({'PGHOST':cfg['Host'],'PGPORT':cfg.get('Port','5432'),'PGDATABASE':cfg['Database'],'PGUSER':cfg['Username'],'PGPASSWORD':cfg['Password']})
def sql(command):
 p=subprocess.run(['psql','-XAt','-v','ON_ERROR_STOP=1','-c',command],env=env,text=True,capture_output=True)
 assert p.returncode==0,'Test SQL fault-injection operation failed';return p.stdout.strip()
old=str(uuid.uuid4());jid=str(uuid.UUID(job['id']));marker=source.parent.parent/'exports'/(jid+'-'+old+'.zip.part');marker.write_bytes(b'SYNTHETIC STALE DERIVED CACHE')
sql(f'''UPDATE "CourseworkExports" SET "Status"='Building',"LeaseToken"='{old}',"UpdatedAt"=NOW()-INTERVAL '100 seconds',"StorageKey"='' WHERE "Id"='{jid}';''')
recovered=wait('Ready');assert recovered['leaseToken']!=old and not marker.exists()
fenced=sql(f'''UPDATE "CourseworkExports" SET "Status"='Failed' WHERE "Id"='{jid}' AND "Status"='Building' AND "LeaseToken"='{old}' RETURNING "Id";''');assert 'UPDATE 0' in fenced
assert source.read_bytes()==saved and req('/assignments/'+aid+'/submissions',token=dt)['total']==1
print('PASS expired lease recovers derived ZIP; stale writer fenced; original record and bytes unchanged')
print('SUCCESS:',checks,'storage/identity HTTP checks plus source-hash, lease and SQL fencing assertions.')
