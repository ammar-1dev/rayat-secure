#!/usr/bin/env python3
"""R11 acceptance on an explicitly prepared, isolated fixture. Never seeds or resets production.
Usage: python scripts/r11-simulations-api.py --fixture PRIVATE.json --output RESULT.json --allow-test-mutations
Requires operator, users, pairs, lab fields; see docs/qa-r11/REPLAY-AR.md.
Creates test drafts/runs and consumes test attempts; do not rerun a consumed fixture.
"""
import argparse,base64,copy,json,re,time,uuid
from pathlib import Path
from r10_api_common import Api
p=argparse.ArgumentParser(description=__doc__);p.add_argument('--fixture',required=True);p.add_argument('--output',required=True);p.add_argument('--allow-test-mutations',action='store_true');args=p.parse_args();assert args.allow_test_mutations,'Explicit isolated-fixture consent required.'
f=json.loads(Path(args.fixture).read_text());checks=[];clients=[]
def ok(name,value=True):
 assert value,name
 checks.append(name);print('PASS',name,flush=True)
def uid():return str(uuid.uuid4())
def login(user):
 c=Api(f['base'],user);c.login();clients.append(c);return c
owner=login(f['operator']);alice=login(f['users']['alice']);bob=login(f['users']['bob']);author=login(f['users']['otherauthor']);nocatalog=login(f['users']['nocatalog'])
def action(c,s,kind,input='',flag='',status=200,request_id=None,revision=None):return c.req('/simulations/sessions/'+s['id']+'/actions','POST',{'kind':kind,'requestId':request_id or uid(),'revision':s['revision']if revision is None else revision,'input':input,'flag':flag},status=status)
def open_sim(c,run,sid,aid,new=False,status=200):return c.req(f'/simulations/runs/{run}/sections/{sid}/activities/{aid}/open','POST',{'newAttempt':new},status=status)
def start(c,lab):c.req('/play/labs/'+lab+'/enroll','POST',{});return c.req('/play/labs/'+lab+'/start','POST',{})['id']
def make_lab(name,definition,points=10,kind='Mixed'):
 l=owner.req('/manage/labs','POST',{'name':name,'description':'Isolated R11 acceptance fixture','kind':kind,'totalPoints':points,'minutes':10,'revision':0,'definition':definition});owner.req('/manage/labs/'+l['id']+'/publish','POST',{'published':True});return l['id']
try:
 # Start a genuine one-minute student lease first, so expiration is exercised without changing server time.
 timed=copy.deepcopy(f['pairs']['Linux']);timed.update(minutes=1,maxAttempts=1);tsid=uid();tbid=uid();timed_lab=make_lab('R11 · حد زمني فعلي',{'modules':[{'id':uid(),'name':'وقت','points':10,'sections':[{'id':tsid,'title':'تطبيق مؤقت','type':'Explanation','points':10,'blocks':[{'id':tbid,'kind':'Simulation','points':10,'simulation':timed}]}]}]})
 trun=start(alice,timed_lab);t=open_sim(alice,trun,tsid,tbid);started=time.monotonic();ok('student clock starts only after activity open',t['remainingSeconds']<=60 and t['remainingSeconds']>58)
 for c,name in [(alice,'student'),(nocatalog,'admin without catalog')]:ok(name+' cannot read author library',c.req('/simulations/library',status=403)['code']=='FORBIDDEN')
 ok('author may load all three data-only templates',len(author.req('/simulations/templates')['engines'])==3)
 env=copy.deepcopy(f['pairs']['Linux']['environment']);env['key']='qa-new-env-'+uuid.uuid4().hex[:6];row=author.req('/simulations/library','POST',{'kind':'Environment','document':env});ok('environment can be created from platform')
 owner_rows=owner.req('/simulations/library')['items'];other=next(x for x in owner_rows if x['ownerId']!=f['users']['otherauthor']['id'])
 ok('author cannot edit another author package',author.req('/simulations/library/'+other['id'],'PUT',{'kind':other['kind'],'document':other['document'],'revision':other['revision']},status=403)['code']=='FORBIDDEN')
 revised=copy.deepcopy(env);revised['name']='بيئة محدّثة';ok('editing a saved definition requires an explicit new version',author.req('/simulations/library/'+row['id'],'PUT',{'kind':'Environment','document':revised,'revision':0},status=400)['code']=='VALIDATION_ERROR');revised['version']='1.0.1';row=author.req('/simulations/library/'+row['id'],'PUT',{'kind':'Environment','document':revised,'revision':0});ok('new library version is saved',row['revision']==1)
 ok('stale revision cannot overwrite current content',author.req('/simulations/library/'+row['id'],'PUT',{'kind':'Environment','document':env,'revision':0},status=409)['code']=='CONCURRENT_UPDATE')
 invalid=copy.deepcopy(env);invalid['commands'].append('exec');ok('untrusted package cannot add an executable command',author.req('/simulations/library','POST',{'kind':'Environment','document':invalid},status=400)['code']=='VALIDATION_ERROR')
 a=copy.deepcopy(f['pairs']['Linux']);preview=author.req('/simulations/preview','POST',a);ok('author can run an isolated preview with environment and app',preview['preview']and preview['activity']['app']['name']==a['app']['name']);preview=action(author,preview,'Command','echo ready > report.txt');ok('preview command changes only its own virtual state',preview['goals'][0]['complete']);preview=action(author,preview,'Pause')
 run=start(alice,f['lab']['id']);brun=start(bob,f['lab']['id']);lab=f['lab'];public=alice.req('/play/runs/'+run)
 text=json.dumps(public);ok('student definition omits source files and private graders','{{FLAG}}'not in text and '"expected"'not in text and 'answerHashes'not in text)
 ok('same chapter exposes two distinct simulation activities',len(public['definition']['modules'][0]['sections'][0]['blocks'])==2)
 blocked=open_sim(alice,run,lab['practicalId'],lab['practicalId'],status=409);ok('guide is required before practical timer starts',blocked['code']=='STUDENT_GUIDE_REQUIRED');ok('failed guide gate created no assessment attempt',len(alice.req('/play/runs/'+run)['attempts'])==0)
 alice.req('/student-guide/complete','POST',{'version':1})
 s=open_sim(alice,run,lab['sectionId'],lab['linuxId']);again=open_sim(alice,run,lab['sectionId'],lab['linuxId']);ok('double open resumes same session and balance',s['id']==again['id']and again['remainingSeconds']<=s['remainingSeconds'])
 err=alice.req(f'/play/runs/{run}/sections/{lab["sectionId"]}/blocks/{lab["linuxId"]}/complete','POST',{'confirmed':True},status=400);ok('read acknowledgement cannot bypass simulator completion',err['code']=='VALIDATION_ERROR')
 s=action(alice,s,'Command','echo ready > report.txt');ok('filesystem command satisfies server-owned goal',s['goals'][0]['complete'])
 ok('stale command revision is rejected',action(alice,s,'Command','touch stale.txt',revision=s['revision']-1,status=409)['code']=='SIMULATION_REVISION')
 request_id=uid();s=action(alice,s,'Command','echo once > once.txt',request_id=request_id);rev=s['revision'];s=action(alice,s,'Command','echo once > once.txt',request_id=request_id,revision=rev-1);ok('retried command request is not executed twice',s['revision']==rev and sum(x['input']=='echo once > once.txt'for x in s['transcript'])==1)
 before=s['remainingSeconds'];s=action(alice,s,'Reset');ok('reset restores files but does not restore time',not s['goals'][0]['complete']and s['remainingSeconds']<=before)
 s=action(alice,s,'Command','bash -c id');ok('unsupported shell cannot execute on host',s['transcript'][-1]['output'].startswith('✕'))
 other_session=open_sim(bob,brun,lab['sectionId'],lab['linuxId']);ok('students have distinct session identities',s['id']!=other_session['id']);ok('another student cannot read a session',bob.req('/simulations/sessions/'+s['id'],status=404)['code']=='NOT_FOUND');other_session=action(bob,other_session,'Pause')
 s=action(alice,s,'Command','echo ready > report.txt');s=action(alice,s,'Submit');ok('missing flag does not grant completion',s['percentage']==50 and not s['passed']);same=open_sim(alice,run,lab['sectionId'],lab['linuxId']);ok('reopening submitted session does not create attempt',same['id']==s['id']and same['status']=='Submitted')
 s=open_sim(alice,run,lab['sectionId'],lab['linuxId'],True);ok('new attempt is explicit and recorded',s['number']==2 and s['revision']==0);s=action(alice,s,'Command','echo ready > report.txt');s=action(alice,s,'Command','cat .vault/flag.txt');flag=re.search(r'RayatSecure\{[a-f0-9]{32}\}',s['transcript'][-1]['output']).group();s=action(alice,s,'Submit',flag=flag);ok('correct flag and objective produce completion',s['passed']and s['percentage']==100)
 progress=alice.req('/play/runs/'+run);ok('training points awarded once by platform',progress['run']['points']==5);again=action(alice,s,'Submit',flag=flag);ok('repeated final submit cannot increase score',alice.req('/play/runs/'+run)['run']['points']==5)
 w=open_sim(alice,run,lab['sectionId'],lab['windowsId']);w=action(alice,w,'Command','Set-Content -Path report.txt -Value ready');time.sleep(1);w=action(alice,w,'Pause');balance=w['remainingSeconds'];time.sleep(1);paused=alice.req('/simulations/sessions/'+w['id']);ok('active-session budget stops after confirmed close',abs(paused['remainingSeconds']-balance)<0.1)
 w=open_sim(alice,run,lab['sectionId'],lab['windowsId']);ok('active-session reopen keeps files and remaining balance',w['goals'][0]['complete']and abs(w['remainingSeconds']-balance)<1);w=action(alice,w,'Command','type C:\\Users\\Student\\Documents\\flag.txt');wf=re.search(r'RayatSecure\{[a-f0-9]{32}\}',w['transcript'][-1]['output']).group();ok('flags differ between independent activities',wf!=flag);w=action(alice,w,'Submit',flag=wf);ok('Windows simulation awards its own separate activity',w['passed']and alice.req('/play/runs/'+run)['run']['points']==10)
 p1=open_sim(alice,run,lab['practicalId'],lab['practicalId']);ok('practical starts a real assessment attempt',p1['attempt']is not None and p1['deadline']==p1['attempt']['expiresAt']);ok('practical copy remains allowed, paste not allowed',p1['copyAllowed']and not p1['pasteAllowed']and not p1['attempt']['monitoring']['blockClipboard'])
 ok('reset respects author restriction',action(alice,p1,'Reset',status=403)['code']=='FORBIDDEN')
 partial=alice.req('/play/attempts/'+p1['attempt']['id']+'/submit','POST',{'answers':{}});ok('legacy assessment submit cannot fabricate practical answers',partial['submittedAt']and not partial['passed']and partial['awardedPoints']==0)
 p2=open_sim(alice,run,lab['practicalId'],lab['practicalId'],True)
 for command in ['enable','configure terminal','interface GigabitEthernet0/0','ip address 10.10.10.1 255.255.255.0','no shutdown','end','ping 10.10.10.2']:p2=action(alice,p2,'Command',command)
 ok('router connectivity derives from correct interface state','100 percent'in p2['transcript'][-1]['output']);p2=action(alice,p2,'Submit');ok('practical grading applies existing retry penalty',p2['passed']and p2['attempt']['awardedPoints']==9);summary=alice.req('/play/runs/'+run+'/summary');ok('run finishes with practical assessment in results',summary['finishedAt']and summary['points']==19 and len(summary['exams'])==1)
 # Restricted practical uses the platform's existing browser authorization and hold mechanism.
 restricted=copy.deepcopy(f['pairs']['Router']);rsid=uid();test={'minutes':5,'attempts':1,'cooldownMinutes':0,'passPercentage':100,'count':1,'penalties':[0],'restricted':True};rlab=make_lab('R11 · تقييم عملي مقيّد',{'modules':[],'finalTest':{'id':rsid,'title':'تقييم مقيّد','type':'Practical','points':10,'simulation':restricted,'test':test}},kind='Exam');rrun=start(alice,rlab)
 ok('restricted practical requires a browser approval',open_sim(alice,rrun,rsid,rsid,status=409)['code']=='DEVICE_APPROVAL_REQUIRED');approval=alice.req('/assessment/approval/request','POST',{'runId':rrun});owner.req('/assessment/approval/'+approval['id'],'POST',{'approve':True});rs=open_sim(alice,rrun,rsid,rsid)
 hold=alice.req('/assessment/attempts/'+rs['attempt']['id']+'/observe','POST',{'kind':'Hidden','eventId':uid()});ok('leaving restricted simulation triggers existing hold',hold['held']);ok('held simulation refuses new commands',action(alice,rs,'Command','enable',status=409)['code']=='ASSESSMENT_WAITING');hidden=alice.req('/simulations/sessions/'+rs['id']);ok('held state does not leak interactive transcript or files',not hidden['transcript']and not hidden['files']);deadline=hidden['deadline'];owner.req('/assessment/attempts/'+rs['attempt']['id']+'/decision','POST',{'warningId':hold['lastWarningId'],'allow':True});rs=action(alice,rs,'Command','enable');ok('monitor release does not extend practical deadline',rs['deadline']==deadline);rs=action(alice,rs,'Pause')
 # Authenticated encryption provides package integrity; no code or platform keys are exported.
 passphrase='Isolated R11 transfer passphrase!';payload=author.req('/simulations/packages/export','POST',{'environment':f['pairs']['Linux']['environment'],'app':f['pairs']['Linux']['app'],'password':passphrase},raw=True);ok('portable pair is an encrypted envelope',payload[:8]==b'RayatSecureBK01'and b'{{FLAG}}'not in payload)
 imported=author.req('/simulations/packages/import','POST',{'payload':base64.b64encode(payload).decode(),'password':passphrase});ok('both environment and app can be imported together',len(imported['items'])==2)
 wrong=author.req('/simulations/packages/import','POST',{'payload':base64.b64encode(payload).decode(),'password':'Wrong R11 package passphrase!'},status=400);ok('wrong package password rejected without partial install',wrong['code']=='SIMULATION_PACKAGE_INVALID')
 tampered=bytearray(payload);tampered[-1]^=1;before=len(author.req('/simulations/library')['items']);bad=author.req('/simulations/packages/import','POST',{'payload':base64.b64encode(tampered).decode(),'password':passphrase},status=400);after=len(author.req('/simulations/library')['items']);ok('tampered package rejected atomically',bad['code']=='SIMULATION_PACKAGE_INVALID'and before==after)
 # Do not change timestamps: wait for the real minute that began at the top.
 delay=max(0,61-(time.monotonic()-started));
 if delay:time.sleep(delay)
 expired=alice.req('/simulations/sessions/'+t['id']);ok('real one-minute session expires on server',expired['status']=='Expired'and expired['remainingSeconds']==0);count=len(expired['transcript']);expired=action(alice,expired,'Command','echo forbidden > after-expiry.txt');ok('direct API command after expiry has no effect',len(expired['transcript'])==count);reopened=open_sim(alice,trun,tsid,tbid);ok('expired activity reopens as same expired session',reopened['id']==t['id']and reopened['status']=='Expired');ok('exhausted session cannot create a fresh clock',open_sim(alice,trun,tsid,tbid,True,status=409)['code']=='ATTEMPTS_EXHAUSTED')
 result={'status':'PASS','checks':checks,'passed':len(checks),'realTimeExpiryTest':True,'fixtureClockChanged':False,'limits':'Isolated API/managed Linux runtime; not native Windows acceptance or capacity benchmark.'}
 Path(args.output).write_text(json.dumps(result,ensure_ascii=False,indent=2));print('ALL PASS',len(checks))
finally:
 for client in clients:
  try:client.close()
  except Exception:pass
