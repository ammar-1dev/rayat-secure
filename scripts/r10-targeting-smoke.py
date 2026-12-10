#!/usr/bin/env python3
"""Post-publication read-only contract smoke. Uses PRIVATE completed R10 fixtures.
Identical final-reply retries are permitted, but no new replies, grades or audiences
are created. This executes the published managed API, not native Windows apphosts.
"""
from pathlib import Path
import json,os,urllib.request
from r10_api_common import Api
assert os.environ.get('RayatSecure_DESIGN_TEST_CONSENT')=='ISOLATED','Disposable test installation consent required'
s=json.loads(Path(os.environ['RayatSecure_R10_FIXTURE']).read_text(encoding='utf-8-sig'));assert s.get('expandedUiDone'),'Completed private expanded fixture required'
base=os.environ.get('CYBERLABS_TEST_URL','http://localhost:5080').rstrip('/');out=Path(os.environ['RayatSecure_TEST_OUTPUT']);out.mkdir(parents=True,exist_ok=True)
checks=[];clients=[]
def ok(v,n):assert v,n;checks.append({'name':n,'passed':True});print('PASS',n)
def login(u):
 c=Api(base,s['operator']);c.login(u['username'],u['password']);clients.append(c);return c
try:
 anon=Api(base,s['operator']);anon.req('/student-groups',status=401);ok(True,'anonymous group data rejected');anon.req('/manual-notifications/sent',status=401);ok(True,'anonymous manual records rejected');anon.req('/targeting/preview','POST',{'groupIds':[],'studentIds':[]},status=401);ok(True,'anonymous target resolution rejected');ok(anon.req('/health')['status']=='ok','published API and database health OK')
 with urllib.request.urlopen(base+'/',timeout=25)as r:ok(r.status==200 and b'<html' in r.read().lower(),'published physical SPA is served')
 root=login(s['operator']);ok(root.req('/student-groups/permissions')['canCreate'],'root creation authority retained');ok(root.req('/student-groups')['total']>0,'migrated persistent groups readable');ok(len(root.req('/manual-notifications/types')['items'])>=4,'extensible manual categories loaded')
 admin=login(s['staff']['adminB']);ok(not admin.req('/student-groups/permissions')['canCreate'],'explicitly ungranted Admin creation remains disabled')
 doctor=login(s['staff']['doctorA']);detail=doctor.req('/manual-notifications/'+s['expandedUiMessageId']);ok(detail['audience']['total']==3 and detail['audience']['frozenAt']is not None,'published message uses fixed three-student audience');ok(detail['message']['source']=='manual'and detail['message']['icon']=='important','published manual source and authored icon retained');results=doctor.req('/manual-notifications/'+s['expandedUiMessageId']+'/responses?status=responded');ok(results['total']==1 and results['items'][0]['id']==s['students']['e']['id'],'published sender results show actual final respondent');ok(doctor.req('/manual-notifications/'+s['expandedUiMessageId']+'/responses?status=pending')['total']==2,'published pending filter remains correct')
 student=login(s['students']['c']);student.req('/student-groups',status=403);ok(True,'student cannot obtain group data from published API');student.req('/manual-notifications/'+s['expandedUiMessageId'],status=404);ok(True,'nonrecipient cannot obtain another targeted notice')
 for kind,n in s['replyMessages'].items():
  prior=student.req('/manual-notifications/'+n['id']);m=prior['message'];r=m['reply'];ok(r is not None and r['final']and 'audience'not in prior,kind+' own final reply retained without peer data');again=student.req('/manual-notifications/'+n['id']+'/reply','POST',{'selectedOptionIds':r['selectedOptionIds'],'text':r['text'],'confirmFinal':True});ok(again==r,kind+' identical persisted receipt remains idempotent')
 legacy=student.req('/assignments/'+s['legacyAssignment']['assignment']['id']);ok(not legacy['assignment']['targeted']and legacy['audience']is None,'legacy code access remains legacy after publication');student.req('/assignments/'+s['expandedUiCoursework']['id'],status=404);ok(True,'code possession cannot bypass new coursework membership')
 member=login(s['students']['e']);coursework=member.req('/assignments/'+s['expandedUiCoursework']['id']);ok(coursework['assignment']['targeted']and coursework['audience']is None and 'code'not in coursework['assignment'],'authorized coursework member receives no audience or code');ok(all(x.get('source')=='system'for x in member.req('/notifications')['items']),'automatic events stay separate from manual notices')
 ok(not any(code>=500 for c in clients for _,code in c.responses),'published smoke produced no API5xx');result={'passed':True,'count':len(checks),'checks':checks,'scope':'Fresh Release win-x64 publication; managed DLL and physical webroot on Linux, not native Windows execution','nativeWindowsExecuted':False,'fixtureSecretsIncluded':False};(out/'published-expanded-runtime.json').write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n');print('TOTAL',len(checks))
finally:
 for c in clients:
  try:c.close()
  except Exception:pass
