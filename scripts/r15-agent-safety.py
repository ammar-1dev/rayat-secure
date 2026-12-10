#!/usr/bin/env python3
"""Disposable loopback-only worker QA. Standard library only. No Docker/VMware claims.
Run phases with a worker stop/start between 1 and 2; enable TestKeepTargetOnStop ONLY for phase3.
"""
from http.client import IncompleteRead
import argparse,base64,hashlib,http.cookiejar,http.client,json,os,socket,struct,threading,time,urllib.request,urllib.error,urllib.parse,uuid
from pathlib import Path
from datetime import datetime,timedelta,timezone
p=argparse.ArgumentParser();p.add_argument('--config',required=True);p.add_argument('--output',required=True);p.add_argument('--phase',type=int,choices=[1,2,3,4],required=True);p.add_argument('--allow-test-mutations',action='store_true');a=p.parse_args()
assert a.allow_test_mutations,'Disposable QA permission required'
cfg=json.loads(Path(a.config).read_text());assert cfg['TestMode'] and cfg['PublicHost'].startswith('127.')
base=f"http://{cfg['PublicHost']}:{cfg['Port']}";out=Path(a.output);out.mkdir(parents=True,exist_ok=True);journal=out/'safety-result.json'
report=json.loads(journal.read_text()) if journal.exists() else {'status':'RUNNING','checks':[],'provider':'Loopback Fixture only','nativeWindowsExecuted':False,'realVmShutdownFailureTested':False}
opener=urllib.request.build_opener(urllib.request.ProxyHandler({}));jar=http.cookiejar.CookieJar();browser=urllib.request.build_opener(urllib.request.ProxyHandler({}),urllib.request.HTTPCookieProcessor(jar))
now=lambda:datetime.now(timezone.utc)
def iso(dt):return dt.isoformat().replace('+00:00','Z')
def save():journal.write_text(json.dumps(report,indent=2))
def ok(label,yes=True):assert yes,label;report['checks'].append(label);save();print('PASS',label,flush=True)
def req(path,body=None,status=200,key=True,method=None):
    headers={'Content-Type':'application/json'}
    if key:headers['Authorization']='Bearer '+cfg['Key']
    request=urllib.request.Request(base+path,data=json.dumps(body).encode() if body is not None else None,headers=headers,method=method or ('POST' if body is not None else 'GET'))
    try:
        with opener.open(request,timeout=10) as r:code=r.status;data=r.read()
    except urllib.error.HTTPError as e:code=e.code;data=e.read()
    assert code==status,(path,code,status,data[:100]);return json.loads(data) if data else None
T=req('/control/templates')[0]
def status(id):return req('/control/sessions/'+id)
def wait(id,states,limit=10):
    end=time.monotonic()+limit;last=None
    while time.monotonic()<end:
        last=status(id)
        if last['state'] in states:return last
        time.sleep(.12)
    raise AssertionError(('State timeout',last))
def start(seconds=60):
    id=str(uuid.uuid4());hard=now()+timedelta(seconds=seconds)
    body={'id':id,'template':T['id'],'fingerprint':T['fingerprint'],'flags':{'USER':'RayatSecure{qa_user_for_session_'+id+'}','ROOT':'RayatSecure{qa_root_for_session_'+id+'}'},'minutes':120,'hardDeadline':iso(hard),'revision':5}
    req('/control/sessions/'+id+'/start',body);wait(id,['Prepared']);ready=now();lease={'readyAt':iso(ready),'expiresAt':iso(hard),'revision':5};req('/control/sessions/'+id+'/activate',lease)
    return id,lease
family=str(uuid.uuid4())
def grant(id):return req('/control/sessions/'+id+'/grant',{'family':family})
class WS:
    def __init__(self,id,token,port=80,expected=101):
        self.sock=socket.create_connection((cfg['PublicHost'],cfg['Port']),5);self.sock.settimeout(30);self.buf=b'';key=base64.b64encode(os.urandom(16)).decode();line=(f'GET /tcp/{id}/{port} HTTP/1.1\r\nHost: {cfg["PublicHost"]}:{cfg["Port"]}\r\nAuthorization: Bearer {token}\r\nConnection: Upgrade\r\nUpgrade: websocket\r\nSec-WebSocket-Version: 13\r\nSec-WebSocket-Key: {key}\r\n\r\n').encode();self.sock.sendall(line)
        while b'\r\n\r\n' not in self.buf:self.buf+=self.sock.recv(4096)
        headers,self.buf=self.buf.split(b'\r\n\r\n',1);code=int(headers.split(b' ')[1]);assert code==expected,('Websocket status',code,expected)
        if expected!=101:self.sock.close();return
        accept=base64.b64encode(hashlib.sha1((key+'258EAFA5-E914-47DA-95CA-C5AB0DC85B11').encode()).digest());assert accept in headers
    def send(self,data,opcode=2):
        mask=os.urandom(4);n=len(data);head=bytes([0x80|opcode,0x80|n]) if n<126 else bytes([0x80|opcode,0x80|126])+struct.pack('!H',n);self.sock.sendall(head+mask+bytes(x^mask[i%4] for i,x in enumerate(data)))
    def read(self,n):
        while len(self.buf)<n:
            block=self.sock.recv(max(4096,n-len(self.buf)))
            if not block:raise EOFError()
            self.buf+=block
        out=self.buf[:n];self.buf=self.buf[n:];return out
    def until_closed(self,event,counter):
        try:
            while True:
                h=self.read(2);op=h[0]&15;n=h[1]&127
                if n==126:n=struct.unpack('!H',self.read(2))[0]
                elif n==127:n=struct.unpack('!Q',self.read(8))[0]
                assert n<1000000
                data=self.read(n)
                if op==8:break
                if op==9:self.send(data,10)
                elif op==2:counter[0]+=len(data)
        except (EOFError,ConnectionError,OSError):pass
        finally:event.set();self.sock.close()
def stream(id,g):
    ws=WS(id,g['token']);ws.send(b'GET /stream HTTP/1.1\r\nHost: target.rayat\r\n\r\n');end=threading.Event();count=[0];threading.Thread(target=ws.until_closed,args=(end,count),daemon=True).start();return ws,end,count
private=out/'private-state.json'
try:
 if a.phase==1:
    req('/control/templates',status=401,key=False);ok('control API refuses anonymous requests')
    id,lease=start(16);g=grant(id);WS(id,'0'*64,expected=403);WS(id,g['token'],22,400);WS(str(uuid.uuid4()),g['token'],expected=403);ok('wrong bearer, unauthorized TCP port and cross-session token reuse are rejected before tunneling')
    req('/control/sessions/'+id+'/activate',lease);modified={**lease,'readyAt':iso(now()+timedelta(seconds=1)),'expiresAt':iso(now()+timedelta(hours=2))};req('/control/sessions/'+id+'/activate',modified,409);req('/control/sessions/'+id+'/stop',{'revision':4},409);ok('identical lease delivery is idempotent; changed lease and stale lifecycle revision are refused')
    ws,end,count=stream(id,g);time.sleep(.5);assert count[0]>0;req('/control/sessions/'+id+'/authorization',{'families':[]});assert end.wait(3);ok('revoking a login family cuts an already-established TCP stream, not only future connects')
    g=grant(id);ws,end,count=stream(id,g);time.sleep(.4);assert count[0]>0;assert end.wait(20);wait(id,['Expired']);WS(id,g['token'],expected=403);ok('real short wall-clock deadline cuts established streaming TCP and denies a reused grant')
    encrypted=Path(cfg['Root'])/'state'/(id.replace('-','')+'.bin');assert b'RayatSecure{qa_' not in encrypted.read_bytes();ok('durable worker state is encrypted rather than storing flags/grants in plaintext')
    id,lease=start(600);g=grant(id);resources=req('/control/sessions/'+id+'/resources');private.write_text(json.dumps({'id':id,'lease':lease,'grant':g,'resources':resources}));private.chmod(0o600);ok('live original readiness/deadline saved for an actual worker-process restart test')
 elif a.phase==2:
    s=json.loads(private.read_text());id=s['id'];current=wait(id,['Ready']);assert datetime.fromisoformat(current['readyAt'])==datetime.fromisoformat(s['lease']['readyAt']) and datetime.fromisoformat(current['expiresAt'])==datetime.fromisoformat(s['lease']['expiresAt']);WS(id,s['grant']['token'],expected=403);ok('worker restart preserves exact original times and fails closed until a fresh authorization heartbeat/grant')
    g=grant(id);ws,end,count=stream(id,g);time.sleep(.4);assert count[0]>0;req('/control/sessions/'+id+'/stop',{'revision':6});assert end.wait(3);wait(id,['Stopped']);ok('recovered target serves real TCP again and an individual stop immediately closes its established stream')
 elif a.phase==3:
    assert cfg['TestKeepTargetOnStop'],'Enable isolated failure injection only for phase 3'
    id,lease=start(12);g=grant(id);resources=req('/control/sessions/'+id+'/resources');ws,end,count=stream(id,g)
    browser.open(g['url'],timeout=5).read();u=urllib.parse.urlparse(g['url']);cookie='; '.join(c.name+'='+c.value for c in jar);conn=http.client.HTTPConnection(u.hostname,u.port,timeout=20);conn.request('GET','/stream',headers={'Cookie':cookie});http=conn.getresponse();assert http.status==200;httpEnd=threading.Event();httpCount=[0]
    def read_http():
        try:
            while True:
                block=http.read1(128)
                if not block:break
                httpCount[0]+=len(block)
        except (OSError,IncompleteRead):pass
        finally:httpEnd.set();conn.close()
    threading.Thread(target=read_http,daemon=True).start();time.sleep(.7);assert count[0]>0 and httpCount[0]>0
    assert end.wait(18) and httpEnd.wait(4);wait(id,['Stopping']);backend=f"http://{resources['target']}:{resources['ports']['80']}/echo";assert opener.open(backend,timeout=3).read()==b'fixture-ok';WS(id,g['token'],expected=403)
    ok('injected cleanup failure leaves target serving internally, while BOTH established HTTP and TCP streams are cut and old grants denied')
    ok('unconfirmed cleanup keeps capacity occupied instead of falsely claiming the copy was removed',status(id)['state']=='Stopping')
    private.write_text(json.dumps({'id':id,'lease':lease,'grant':g,'resources':resources}));private.chmod(0o600)
 else:
    s=json.loads(private.read_text());current=wait(s['id'],['Expired'],15);assert datetime.fromisoformat(current['expiresAt'])==datetime.fromisoformat(s['lease']['expiresAt']);ok('after removal of QA failure injection, restart confirms cleanup without renewing the expired lease')
 report['completedPhases']=sorted(set(report.get('completedPhases',[])+[a.phase]));report['status']='PASS' if report['completedPhases']==[1,2,3,4] else 'PHASE_PASS';report['count']=len(report['checks']);save()
except BaseException as e:report['status']='FAIL';report['failure']=str(e);save();raise
