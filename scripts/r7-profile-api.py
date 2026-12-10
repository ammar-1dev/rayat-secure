"""Destructive isolated R7 profile-policy integration journey. Never target a live deployment.
Required: RayatSecure_DESIGN_TEST_CONSENT=ISOLATED, RayatSecure_R7_FIXTURE (private fixture JSON).
See docs/qa-r7/REPLAY-AR.md. No actual credentials are included in source.
"""
from pathlib import Path
import json,urllib.request,urllib.error,http.cookiejar,secrets,time,os,uuid
assert os.environ.get('RayatSecure_DESIGN_TEST_CONSENT')=='ISOLATED','Use a disposable isolated test deployment.'
fixture=Path(os.environ['RayatSecure_R7_FIXTURE']);state=json.loads(fixture.read_text());PW=state['operator']['password']
Q=Path(os.environ.get('RayatSecure_TEST_OUTPUT',Path(__file__).resolve().parents[1]/'test-results/r7'));Q.mkdir(parents=True,exist_ok=True)
BASE=os.environ.get('CYBERLABS_TEST_URL','http://127.0.0.1:5080').rstrip('/')
class Api:
 def __init__(self):
  self.jar=http.cookiejar.CookieJar();self.http=urllib.request.build_opener(urllib.request.HTTPCookieProcessor(self.jar));self.token='';self.tab=secrets.token_hex(32);self.last=0;self.responses=[]
 def req(self,path,method='GET',body=None,status=200,raw=False):
  if self.token and not path.startswith('/auth/')and time.monotonic()-self.last>35:self.req('/auth/page/claim','POST',{'token':self.tab});self.last=time.monotonic()
  data=body if isinstance(body,bytes)else json.dumps(body).encode()if body is not None else None
  headers={'Content-Type':'application/octet-stream'if isinstance(body,bytes)else'application/json','X-CyberLabs':'1','X-RayatSecure-Tab':self.tab,**({'Authorization':'Bearer '+self.token}if self.token else{})}
  try:
   with self.http.open(urllib.request.Request(BASE+'/api'+path,data=data,method=method,headers=headers),timeout=60)as r:code=r.status;content=r.read();responseHeaders=dict(r.headers)
  except urllib.error.HTTPError as ex:code=ex.code;content=ex.read();responseHeaders=dict(ex.headers)
  self.responses.append((path,code,responseHeaders));assert code in(status if isinstance(status,list)else[status]),(path,code,content.decode(errors='replace')[:900]);return content if raw else json.loads(content)if content else None
 def login(self,name=None,password=None):
  name=name or state['operator']['username'];password=password or state['operator']['password']
  x=self.req('/auth/login','POST',{'username':name,'password':password});self.token=x['accessToken'];self.req('/auth/page/claim','POST',{'token':self.tab});self.last=time.monotonic();return x['user']
 def close(self):
  if self.token:self.req('/auth/logout','POST',{});self.token=''
 def account(self,name,role='Student'):
  data={'username':name,'fullName':'حساب تجربة اصطناعي','role':role,'password':PW,'confirmPassword':PW,'email':name+'@example.invalid'}
  if role=='Student':data.update(universityId='TEST_'+name,studyProgram='Bachelor',academicYear=1)
  return self.req('/users/accounts','POST',data)
s=state;legacy=s['legacy'];e={'checks':[],'networkMocks':False,'actualRequests':True};clients=[]
def ok(value,name):
 assert value,name;e['checks'].append({'name':name,'passed':True});print('PASS',name,flush=True)
o=Api();o.login();clients.append(o);a=Api();clients.append(a);u=a.login(legacy['user']['username']);original=a.req('/auth/me')
try:
 ok(a.req('/play/runs/'+legacy['runId']+'/summary')==legacy['before'],'real completed100-point result is identical after R6-to-R7 binary update without a new migration')
 current={'fullName':u['fullName'],'avatarAssetId':u['avatarAssetId'],'backgroundId':u['backgroundId']}
 for field,value in [('fullName','اسم مغير من طالب'),('avatarAssetId',str(uuid.uuid4())),('username','newstudent'),('email','different@example.invalid'),('universityId','CHANGED_007'),('academicYear',4),('studyProgram','Diploma')]:
  x=a.req('/profile','PATCH',{**current,field:value},403);ok(x['code']=='STUDENT_PROFILE_LOCKED','approved student cannot self-change '+field+' through the legacy profile route')
 for index,value in enumerate([None,'','   ']):
  x=a.req('/profile','PATCH',{**current,'fullName':value},[400,403]);ok(x['code']in['STUDENT_PROFILE_LOCKED','INVALID_REQUEST']and a.req('/auth/me')['fullName']==original['fullName'],'malformed approved name is rejected safely without an API500: case '+str(index+1))
 before=len(o.req('/users/identity-requests'));x=a.req('/users/identity-requests','POST',{'universityId':'CHANGED_007','academicYear':3,'studyProgram':'Bachelor'},403);ok(x['code']=='STUDENT_PROFILE_LOCKED'and len(o.req('/users/identity-requests'))==before,'approved student cannot bypass the lock by opening a new academic-identity request')
 a.req('/users/'+u['id'],'PATCH',{'fullName':'طالب يحاول إدارة نفسه','email':'other@example.invalid'},403);ok(a.req('/auth/me')==original,'management-route attack is rejected and all approved profile data remains unchanged')
 raw=b'not-an-image-not-written'
 for purpose in ['Avatar','Background']:
  before=o.req('/users?search='+u['username'])['items'][0];x=a.req('/assets/upload?purpose='+purpose+'&name=blocked.webp','POST',raw,403);ok(x['code']=='STUDENT_MEDIA_UPLOAD_FORBIDDEN','direct '+purpose+' upload is denied before decoding or storing any student media')
 a.req('/manage/backgrounds','POST',{'name':'خلفية طالب غير مسموحة','assetId':s['backgroundAssetId'],'active':True,'order':4},403);ok(True,'student cannot turn an uploaded or arbitrary asset into a platform-approved background')
 backgrounds=a.req('/backgrounds');ok(any(b['id']==s['backgroundId']for b in backgrounds)and not any(b['id']==s['inactiveBackgroundId']for b in backgrounds),'student background choices contain active platform entries only')
 for background in [str(uuid.uuid4()),s['inactiveBackgroundId']]:
  x=a.req('/profile/background','PATCH',{'backgroundId':background},409);ok(x['code']=='BACKGROUND_UNAVAILABLE','arbitrary or inactive background is rejected by the server')
 chosen=a.req('/profile/background','PATCH',{'backgroundId':s['backgroundId']});ok(chosen['backgroundId']==s['backgroundId']and all(chosen[k]==original[k]for k in ['id','fullName','username','email','universityId','academicYear','studyProgram','avatarAssetId','role']),'background-only selection succeeds without changing a single identity field')
 a.req('/profile/background','PATCH',{'backgroundId':s['backgroundId'],'fullName':'hidden identity edit'},400);ok(a.req('/auth/me')['fullName']==original['fullName'],'new background-only route rejects extra identity fields rather than accepting a disguised profile edit')
 cleared=a.req('/profile/background','PATCH',{'backgroundId':None});ok(cleared['backgroundId']is None,'returning to the platform default background remains available')
 # Old compatible clients sending the unchanged identity are safe; changing any identity value is not.
 p=a.req('/profile','PATCH',{**current,'backgroundId':s['backgroundId']});ok(p['fullName']==original['fullName']and p['backgroundId']==s['backgroundId'],'unchanged legacy profile payload may select an active background but cannot rewrite identity')
 # Independent administration still owns approved identity corrections and requires an email as before.
 name='student_r7_updated_'+str(time.time_ns())[-7:];target=s['users']['api'];updated=o.req('/users/'+target['id'],'PATCH',{'fullName':'طالب صححت الإدارة بياناته','username':name,'email':name+'@example.invalid','universityId':'ADMIN_UPDATED_'+name,'studyProgram':'Diploma','academicYear':2});ok(updated['id']==target['id']and updated['role']=='Student'and updated['username']==name,'authorized administrator can still correct approved name/username/email/academic identity on the same GUID')
 s['users']['api'].update(username=name,fullName=updated['fullName'],email=updated['email']);fixture.write_text(json.dumps(s,ensure_ascii=False,indent=2))
 ok(a.req('/auth/me')['fullName']==original['fullName']and a.req('/play/runs/'+legacy['runId']+'/summary')==legacy['before'],'failed edits and allowed background changes do not alter the approved identity, old score or old result')
 # Security controls remain permitted for approved students, independent of the profile lock.
 target=s['users']['password'];security=Api();clients.append(security);security.login(target['username'],target['password']);security.req('/auth/password','POST',{'currentPassword':target['password'],'newPassword':target['password']+'R7'});security.token='';security.login(target['username'],target['password']+'R7');ok(True,'approved student can still change their password and sign in after old sessions are revoked');s['users']['password']['password']=target['password']+'R7';fixture.write_text(json.dumps(s,ensure_ascii=False,indent=2))
 ok(security.req('/auth/sessions')is not None,'approved student retains access to session security controls')
 # A staff profile remains allowed; use a new account to avoid changing owner fixture assumptions.
 staff=o.account('r7_doctor_'+str(time.time_ns())[-7:],'Doctor');doctor=Api();clients.append(doctor);doctor.login(staff['username']);doctor.req('/auth/password','POST',{'currentPassword':PW,'newPassword':PW+'Doctor'});doctor.token='';du=doctor.login(staff['username'],PW+'Doctor');changed=doctor.req('/profile','PATCH',{'fullName':'اسم دكتور عدله بنفسه','avatarAssetId':None,'backgroundId':None});ok(changed['fullName']=='اسم دكتور عدله بنفسه','staff self-profile behavior is preserved rather than applying the approved-student restriction globally')
 e['allPassed']=True
finally:
 for client in clients:
  try:client.close()
  except Exception:pass
 (Q/'profile-api-r7-evidence.json').write_text(json.dumps(e,ensure_ascii=False,indent=2))
print('R7 approved-profile API journey completed:',len(e['checks']),'checks.')
