#!/usr/bin/env python3
"""QA ONLY: original R14 physical webroot + a disposable current loopback API.
Does not read production data. HTTP loopback is acceptable ONLY for this local comparison.
"""
from pathlib import Path
from http.server import ThreadingHTTPServer,SimpleHTTPRequestHandler
import argparse,urllib.request,urllib.error,urllib.parse
p=argparse.ArgumentParser();p.add_argument('--webroot',required=True);p.add_argument('--api',required=True);p.add_argument('--port',type=int,default=5118);p.add_argument('--allow-isolated-qa',action='store_true');a=p.parse_args();u=urllib.parse.urlparse(a.api)
assert a.allow_isolated_qa and u.hostname in ['127.0.0.1','localhost'] and u.scheme=='http';root=Path(a.webroot).resolve(strict=True);assert(root/'index.html').is_file();opener=urllib.request.build_opener(urllib.request.ProxyHandler({}))
class Handler(SimpleHTTPRequestHandler):
 def __init__(self,*args,**kwargs):super().__init__(*args,directory=str(root),**kwargs)
 def log_message(self,*_):pass
 def proxy(self):
  n=int(self.headers.get('Content-Length','0'));assert n<2*1024*1024;body=self.rfile.read(n)if self.command not in ['GET','HEAD']else None;headers={k:v for k,v in self.headers.items()if k.lower()not in ['connection','accept-encoding','content-length']};req=urllib.request.Request(a.api.rstrip('/')+self.path,data=body,headers=headers,method=self.command)
  try:response=opener.open(req,timeout=30)
  except urllib.error.HTTPError as e:response=e
  data=response.read();self.send_response(response.status)
  for k,v in response.headers.items():
   if k.lower()not in ['transfer-encoding','connection','content-length','content-encoding']:self.send_header(k,v)
  self.send_header('Content-Length',str(len(data)));self.end_headers()
  if self.command!='HEAD':self.wfile.write(data)
 def do_GET(self):
  if self.path.startswith('/api/'):return self.proxy()
  if not Path(self.translate_path(self.path)).is_file():self.path='/index.html'
  super().do_GET()
 def do_POST(self):self.proxy()
 def do_PUT(self):self.proxy()
 def do_PATCH(self):self.proxy()
 def do_DELETE(self):self.proxy()
ThreadingHTTPServer(('127.0.0.1',a.port),Handler).serve_forever()
