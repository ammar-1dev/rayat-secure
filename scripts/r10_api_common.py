"""Private-fixture HTTP client for explicitly isolated R10 acceptance tests.
No credentials, URLs, cookies or fixture data are embedded or loaded at import.
"""
import http.cookiejar,json,secrets,time,urllib.error,urllib.request

class Api:
 def __init__(self,base,operator):
  self.base=base.rstrip('/');self.operator=operator;self.token='';self.tab=secrets.token_hex(32);self.last=0;self.responses=[]
  self.http=urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
 def req(self,path,method='GET',body=None,status=200,raw=False):
  if self.token and not path.startswith('/auth/') and time.monotonic()-self.last>30:
   self.req('/auth/page/claim','POST',{'token':self.tab});self.last=time.monotonic()
  headers={'X-CyberLabs':'1','X-RayatSecure-Tab':self.tab,'Content-Type':'application/octet-stream'if isinstance(body,bytes)else'application/json'}
  if self.token:headers['Authorization']='Bearer '+self.token
  data=body if isinstance(body,bytes)else json.dumps(body).encode()if body is not None else None
  try:
   with self.http.open(urllib.request.Request(self.base+'/api'+path,data=data,method=method,headers=headers),timeout=60)as response:code=response.status;content=response.read()
  except urllib.error.HTTPError as error:code=error.code;content=error.read()
  self.responses.append((path.split('?')[0],code))
  allowed=status if isinstance(status,list)else[status]
  if code not in allowed:
   try:diagnostic=json.loads(content).get('code','unstructured response')
   except(ValueError,AttributeError):diagnostic='unstructured response'
   raise AssertionError(f'{method} {path.split("?")[0]} returned {code} ({diagnostic}); expected {allowed}. Private response body omitted.')
  return content if raw else json.loads(content)if content else None
 def login(self,username=None,password=None):
  result=self.req('/auth/login','POST',{'username':username or self.operator['username'],'password':password or self.operator['password']});self.token=result['accessToken'];self.req('/auth/page/claim','POST',{'token':self.tab});self.last=time.monotonic();return result['user']
 def close(self):
  if self.token:
   try:self.req('/auth/logout','POST',{})
   finally:self.token=''
