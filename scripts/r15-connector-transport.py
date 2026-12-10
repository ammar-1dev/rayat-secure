#!/usr/bin/env python3
"""Linux component acceptance for the real trimmed connector: pinned TLS + actual credentialed SOCKS.
Standard library + openssl + the supplied .NET runtime. No Windows/native target isolation claims.
Private generated certificates/grants stay in the fresh test output and MUST NOT be distributed.
"""
import queue
import argparse,base64,hashlib,http.server,json,os,re,select,socket,ssl,struct,subprocess,threading,time,uuid
from pathlib import Path
from datetime import datetime,timedelta,timezone
p=argparse.ArgumentParser();p.add_argument('--connector',required=True);p.add_argument('--dotnet',required=True);p.add_argument('--agent-dll',required=True);p.add_argument('--output',required=True);p.add_argument('--allow-test-mutations',action='store_true');a=p.parse_args();assert a.allow_test_mutations
out=Path(a.output);out.mkdir();out.chmod(0o700);report={'status':'RUNNING','checks':[],'nativeWindowsExecuted':False,'componentTest':'Real trimmed Linux connector + loopback TLS/WebSocket test peer, NOT a Docker/VMware target'}
def save():(out/'transport-result.json').write_text(json.dumps(report,indent=2))
def ok(name,value=True):assert value,name;report['checks'].append(name);save();print('PASS',name,flush=True)
def run(cmd,env=None):return subprocess.run(cmd,capture_output=True,text=True,timeout=30,env=env)
def private(name,value):f=out/name;f.write_text(json.dumps(value));f.chmod(0o600);return f
server=None;proc=None
try:
 env=os.environ.copy();env.pop('DOTNET_ROOT',None);r=run([a.connector,'--help'],env);ok('actual self-contained trimmed Linux executable starts without DOTNET_ROOT',r.returncode==0 and 'TCP connector'in r.stdout)
 root=out/'private-worker';r=run([a.dotnet,a.agent_dll,'--init',str(root),'lab-transport.rayat.test']);assert r.returncode==0,r.stderr
 cfg=json.loads((root/'agent.json').read_text());assert (root/'agent.json').stat().st_mode&0o077==0
 export=root/'registration.private.json';r=run([a.dotnet,a.agent_dll,'--export-worker',str(root/'agent.json'),'https://127.0.0.1:9543/',str(export)]);assert r.returncode==0,r.stderr
 registration=json.loads(export.read_text());assert registration['key']==cfg['key'] and len(registration['certificateSha256'])==64 and not registration['testLoopbackHttp'];ok('real worker CLI creates private 0600 state and exports a pinned private registration without copying the PFX')
 r=run([a.dotnet,a.agent_dll,'--export-worker',str(root/'agent.json'),'https://127.0.0.1:9543/',str(export)]);ok('worker registration export refuses to overwrite an existing private file',r.returncode!=0)
 key=out/'private-server.pem';secret_env={**os.environ,'RayatSecure_QA_PFX_PASSWORD':cfg['certificatePassword']};r=run(['openssl','pkcs12','-in',cfg['certificate'],'-out',str(key),'-nodes','-passin','env:RayatSecure_QA_PFX_PASSWORD'],secret_env);assert r.returncode==0;key.chmod(0o600)
 token='F'*64;session=str(uuid.uuid4())
 class Peer(http.server.BaseHTTPRequestHandler):
  protocol_version='HTTP/1.1'
  def log_message(self,*_):pass
  def do_GET(self):
   if self.path!=f'/tcp/{session}/80' or self.headers.get('Authorization')!='Bearer '+token:self.send_response(403);self.send_header('Content-Length','0');self.end_headers();return
   accept=base64.b64encode(hashlib.sha1((self.headers['Sec-WebSocket-Key']+'258EAFA5-E914-47DA-95CA-C5AB0DC85B11').encode()).digest()).decode();self.send_response(101);self.send_header('Connection','Upgrade');self.send_header('Upgrade','websocket');self.send_header('Sec-WebSocket-Accept',accept);self.end_headers()
   try:
    h=self.rfile.read(2)
    if len(h)!=2 or h[0]&15!=2:return
    n=h[1]&127
    if n==126:n=struct.unpack('!H',self.rfile.read(2))[0]
    elif n==127:n=struct.unpack('!Q',self.rfile.read(8))[0]
    assert 0<n<65536 and h[1]&128
    mask=self.rfile.read(4);data=self.rfile.read(n);payload=bytes(v^mask[i%4]for i,v in enumerate(data));assert payload.startswith(b'GET /')
    response=b'HTTP/1.1 200 OK\r\nContent-Length: 14\r\nConnection: close\r\n\r\nRayatSecure_TLS_TEST\n';head=bytes([0x82,len(response)])if len(response)<126 else bytes([0x82,126])+struct.pack('!H',len(response));self.wfile.write(head+response);self.wfile.flush()
   except (BrokenPipeError,ConnectionError,ssl.SSLError):pass
   finally:self.close_connection=True
 server=http.server.ThreadingHTTPServer(('127.0.0.1',0),Peer);context=ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER);context.load_cert_chain(key);server.socket=context.wrap_socket(server.socket,server_side=True);threading.Thread(target=server.serve_forever,daemon=True).start()
 grant={'version':1,'sessionId':session,'gateway':f'https://127.0.0.1:{server.server_port}','certificateSha256':registration['certificateSha256'],'token':token,'target':'target.rayat','ports':[80],'expiresAt':(datetime.now(timezone.utc)+timedelta(minutes=5)).isoformat(),'socksPort':1080};file=private('private-grant.json',grant)
 def probe(g,port='80',extra=[]):return run([a.connector,str(private('private-current-grant.json',g)),'--probe',port,*extra],env)
 r=probe(grant);ok('real trimmed connector completes a WebSocket TCP handshake over actual pinned HTTPS',r.returncode==0 and '80/tcp connect-open'in r.stdout)
 r=probe({**grant,'certificateSha256':'0'*64});ok('wrong TLS certificate pin never reports an open target port','connect-open'not in r.stdout and 'unavailable'in r.stdout)
 r=probe({**grant,'token':'A'*64});ok('gateway authorization rejection never reports an open target port','connect-open'not in r.stdout and 'unavailable'in r.stdout)
 r=probe(grant,'22');ok('a probe entirely outside approved ports is rejected rather than silently succeeding',r.returncode!=0)
 r=probe({**grant,'gateway':'http://192.0.2.1:9543'},extra=['--test-http']);ok('loopback HTTP test switch cannot bypass production TLS for a remote address',r.returncode!=0 and 'Pinned HTTPS'in r.stderr)
 with socket.socket()as listener:listener.bind(('127.0.0.1',0));socks=listener.getsockname()[1]
 proc=subprocess.Popen([a.connector,str(file),'--socks-port',str(socks)],stdout=subprocess.PIPE,stderr=subprocess.PIPE,text=True,env=env);lines=[];deadline=time.monotonic()+15;password=None;stdout=queue.Queue()
 def reader():
  for line in proc.stdout:stdout.put(line)
 threading.Thread(target=reader,daemon=True).start()
 while time.monotonic()<deadline:
  try:line=stdout.get(timeout=.25)
  except queue.Empty:continue
  lines.append(line);m=re.search(r'SOCKS5: .* password ([a-f0-9]+)',line)
  if m:password=m.group(1);break
 assert password,'Connector did not start SOCKS listener'
 def exact(s,n):
  data=b''
  while len(data)<n:
   chunk=s.recv(n-len(data));assert chunk,'Early tunnel close';data+=chunk
  return data
 def socks_connect(target='target.rayat',port=80,credential=None,expected=0):
  deadline=time.monotonic()+5
  while True:
   try:s=socket.create_connection(('127.0.0.1',socks),3);break
   except ConnectionRefusedError:
    if time.monotonic()>=deadline:raise
    time.sleep(.03)
  s.settimeout(5);s.sendall(b'\x05\x01\x02');assert exact(s,2)==b'\x05\x02';user=b'rayat';pw=(credential or password).encode();s.sendall(b'\x01'+bytes([len(user)])+user+bytes([len(pw)])+pw);auth=exact(s,2)
  if credential=='wrong':assert auth==b'\x01\x01';s.close();return
  assert auth==b'\x01\x00';name=target.encode();s.sendall(b'\x05\x01\x00\x03'+bytes([len(name)])+name+struct.pack('!H',port));reply=exact(s,10);assert reply[1]==expected,reply
  return s
 with socks_connect()as s:
  s.sendall(b'GET / HTTP/1.1\r\nHost: target.rayat\r\n\r\n');data=b''
  while b'RayatSecure_TLS_TEST\n'not in data:data+=s.recv(4096)
 ok('actual credentialed SOCKS5 carries an HTTP tool request end-to-end through the TLS TCP tunnel')
 socks_connect(credential='wrong');ok('SOCKS5 rejects a wrong per-launch local password')
 with socks_connect(target='foreign.rayat',expected=2):pass
 with socks_connect(port=22,expected=2):pass
 ok('SOCKS5 rejects another destination name and a nonapproved target port before tunnelling')
 report['status']='PASS';report['count']=len(report['checks']);save()
except BaseException as e:report['status']='FAIL';report['failure']=str(e);save();raise
finally:
 if proc:
  proc.terminate()
  try:proc.wait(5)
  except subprocess.TimeoutExpired:proc.kill();proc.wait()
 if server:server.shutdown();server.server_close()
