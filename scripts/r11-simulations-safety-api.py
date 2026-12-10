#!/usr/bin/env python3
"""Additional R11 acceptance: real clocks/lifecycle, rooms, private libraries, malformed requests,
concurrency, full encrypted lab transfer and format-1 compatibility. Uses only an authorized isolated fixture.
Never run against production. Creates new disposable labs/rooms and consumes their attempts.
"""
import argparse,base64,copy,json,re,secrets,time,uuid
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
from r10_api_common import Api
p=argparse.ArgumentParser(description=__doc__);p.add_argument('--fixture',required=True);p.add_argument('--output',required=True);p.add_argument('--allow-test-mutations',action='store_true');args=p.parse_args();assert args.allow_test_mutations
fp=Path(args.fixture);f=json.loads(fp.read_text());checks=[];clients=[]
def uid():return str(uuid.uuid4())
def ok(name,value=True):assert value,name;checks.append(name);print('PASS '+name,flush=True)
def login(user):c=Api(f['base'],user);c.login();clients.append(c);return c
def action(c,s,kind,input='',flag='',status=200,revision=None):return c.req('/simulations/sessions/'+s['id']+'/actions','POST',{'kind':kind,'requestId':uid(),'revision':s['revision'] if revision is None else revision,'input':input,'flag':flag},status=status)
def lab(name,spec=None,practical=False,testminutes=1,policy='Wall',activityminutes=1,legacy=False):
 sid=uid();bid=sid if practical else uid();a=copy.deepcopy(spec or pairs['Linux']);a.update(minutes=activityminutes,clockPolicy=policy,maxAttempts=2)
 section={'id':sid,'title':name,'type':'Practical' if practical else 'Explanation','points':10,'blocks':[]}
 if practical:
  section.update(simulation=a,test={'minutes':testminutes,'attempts':2,'cooldownMinutes':1,'passPercentage':100,'count':1,'penalties':[0,10],'restricted':False,'blockClipboard':False,'splitView':False});d={'modules':[],'finalTest':section};kind='Exam'
 else:
  section['blocks']=[{'id':bid,'kind':'Text','text':'نص قديم دون محاكاة','points':10}] if legacy else [{'id':bid,'kind':'Simulation','simulation':a,'points':10}];d={'modules':[{'id':uid(),'name':'اختبار معزول','points':10,'sections':[section]}]};kind='Mixed'
 row=owner.req('/manage/labs','POST',{'name':name,'description':'Disposable R11 safety acceptance fixture. No production data.','kind':kind,'totalPoints':10,'minutes':20,'revision':0,'definition':d});owner.req('/manage/labs/'+row['id']+'/publish','POST',{'published':True});return {'id':row['id'],'sid':sid,'aid':bid,'definition':d}
def start(c,l,room=None):
 if not room:c.req('/play/labs/'+l['id']+'/enroll','POST',{})
 return c.req('/play/labs/'+l['id']+'/start','POST',{'roomId':room} if room else {})['id']
def opened(c,l,r,new=False,status=200):return c.req(f'/simulations/runs/{r}/sections/{l["sid"]}/activities/{l["aid"]}/open','POST',{'newAttempt':new},status=status)
def wait_job(job):
 end=time.monotonic()+35
 while time.monotonic()<end:
  row=next(x for x in owner.req('/lab-transfer/jobs') if x['id']==job['id'])
  if row['status']in ['Ready','Failed']:assert row['status']=='Ready',(job['kind'],row.get('error'));return row
  time.sleep(1)
 raise AssertionError('Lab transfer worker did not finish within the acceptance window.')
def transfer(l):
 password='Disposable R11 full-lab transfer passphrase!';job=wait_job(owner.req('/lab-transfer/exports','POST',{'labId':l['id'],'password':password}));raw=owner.req('/lab-transfer/jobs/'+job['id']+'/download',raw=True);assert raw[:8]==b'RayatSecureBK01'
 upload=owner.req('/lab-transfer/uploads','POST',{'name':'acceptance.rayatlab','bytes':len(raw)});owner.req('/lab-transfer/uploads/'+upload['id']+'/chunk?offset=0','PUT',raw);job=wait_job(owner.req('/lab-transfer/imports','POST',{'uploadId':upload['id'],'password':password}));return owner.req('/manage/labs/'+job['labId'])
owner=login(f['operator']);author=login(f['users']['author']);peer=login(f['users']['otherauthor']);alice=login(f['users']['alice']);bob=login(f['users']['bob']);browser=login(f['users']['browser'])
try:
 pairs={e['key']:e['template'] for e in owner.req('/simulations/templates')['engines']}
 for c in [alice,bob,browser]:c.req('/student-guide/complete','POST',{'version':1})
 # Start two real one-minute deadlines together; do not alter any stored clock.
 single=copy.deepcopy(pairs['Linux']);single['app']['goals']=single['app']['goals'][:1]
 short=lab('R11 safety · activity-bound practical',single,True,testminutes=3);arun=start(alice,short);sa=opened(alice,short,arun);sa=action(alice,sa,'Command','echo ready > report.txt');start_time=time.monotonic();ok('practical has a shorter continuous activity deadline than its exam',sa['remainingSeconds']<=60 and sa['attempt']['expiresAt']>sa['serverTime'])
 hard=lab('R11 safety · paused active budget with hard exam clock',single,True,testminutes=1,policy='Active',activityminutes=5);brun=start(bob,hard);sb=opened(bob,hard,brun);sb=action(bob,sb,'Pause');ok('closing an active-budget practical does not erase its hard exam deadline',sb['status']=='Paused' and sb['deadline']==sb['attempt']['expiresAt'])
 # Libraries are private by default; cross-author sharing never grants edit authority.
 doc=copy.deepcopy(pairs['Linux']['environment']);doc['key']='safety-'+uuid.uuid4().hex[:10];item=author.req('/simulations/library','POST',{'kind':'Environment','document':doc})
 ok('new library documents are private by default',not item['shared'] and all(x['id']!=item['id'] for x in peer.req('/simulations/library')['items']))
 author.req('/simulations/library/'+item['id']+'/sharing','POST',{'published':True});seen=next(x for x in peer.req('/simulations/library')['items'] if x['id']==item['id']);ok('explicit sharing grants compatible-author read but not edit',not seen['canEdit'])
 denied=peer.req('/simulations/library/'+item['id']+'/sharing','POST',{'published':False},status=403);ok('another author cannot revoke or alter sharing',denied['code']=='FORBIDDEN');author.req('/simulations/library/'+item['id']+'/sharing','POST',{'published':False});ok('revocation removes private document data from the peer library',all(x['id']!=item['id'] for x in peer.req('/simulations/library')['items']))
 for body in [{'kind':'Environment'},{'kind':'Environment','document':None},{'kind':'Environment','document':[]},{'kind':None,'document':{}}]:author.req('/simulations/library','POST',body,status=400,raw=True)
 ok('missing or malformed library document containers fail as client errors')
 invalid=copy.deepcopy(doc);invalid['executable']='powershell.exe';author.req('/simulations/library','POST',{'kind':'Environment','document':invalid},status=400);ok('unknown executable fields cannot enter a library descriptor')
 author.req('/simulations/packages/import','POST',{'payload':None,'password':'Valid safety passphrase R11!'},status=400,raw=True);ok('null encrypted payload is rejected without a server error')
 # A bound lesson contains a snapshot, not a live pointer to an author's mutable library record.
 snapshot=copy.deepcopy(pairs['Linux']);snapshot['environment']=doc;training=lab('R11 safety · immutable activity snapshot',snapshot,policy='Active',activityminutes=5);run=start(browser,training);s=opened(browser,training,run)
 changed=copy.deepcopy(doc);changed.update(name='مكتبة محدّثة فقط',version='2.0.0');current=next(x for x in author.req('/simulations/library')['items'] if x['id']==item['id']);author.req('/simulations/library/'+item['id'],'PUT',{'kind':'Environment','document':changed,'revision':current['revision']});ok('library edits do not replace an attached student environment',browser.req('/simulations/sessions/'+s['id'])['activity']['environment']['version']=='1.0.0')
 # Commands from two requests use one actor lock plus a checked state revision.
 def race(name):return action(browser,s,'Command','touch '+name,status=[200,409])
 with ThreadPoolExecutor(max_workers=2)as pool:results=list(pool.map(race,['race-a.txt','race-b.txt']))
 ok('concurrent commands accept one revision and reject the stale contender',sum('id'in x for x in results)==1 and sum(x.get('code')=='SIMULATION_REVISION'for x in results)==1)
 s=browser.req('/simulations/sessions/'+s['id']);ok('concurrency did not execute both side effects',sum('touch race-'in x['input']for x in s['transcript'])==1)
 for body in [{'kind':'Command','requestId':uid(),'revision':s['revision'],'input':None,'flag':''},{'kind':'Command','requestId':uid(),'revision':s['revision'],'input':'pwd','flag':None},{'kind':None,'requestId':uid(),'revision':s['revision'],'input':'pwd','flag':''}]:browser.req('/simulations/sessions/'+s['id']+'/actions','POST',body,status=400,raw=True)
 ok('null action fields are rejected without executing or crashing')
 # Account-page handover is separate from the simulator's 25-second ownership lease.
 lease_id=s['id'];old_tab=browser.tab;browser.req('/auth/page/release','POST',{'token':old_tab});browser.tab=secrets.token_hex(32);browser.req('/auth/page/claim','POST',{'token':browser.tab});lease_time=time.monotonic();denied=opened(browser,training,run,status=409);ok('new platform tab cannot steal an unexpired simulation lease',denied['code']=='SIMULATION_IN_USE')
 # Room close is a real room operation, not a timestamp mutation.
 room=author.req('/rooms','POST',{'name':'R11 safety · room hard close','labIds':[training['id']],'studentIds':[f['users']['browser']['id']],'groupIds':[],'showTopThree':False});code=author.req('/rooms/'+room['id']+'/start','POST',{})['code'];browser.req('/rooms/join','POST',{'code':code});roomrun=start(browser,training,room['id']);rs=opened(browser,training,roomrun);author.req('/rooms/'+room['id']+'/close','POST',{});closed=browser.req('/simulations/sessions/'+rs['id']);ok('closing a room clamps an active simulation to zero time',closed['status']=='Expired' and closed['remainingSeconds']==0);after=action(browser,closed,'Command','touch late.txt');ok('commands after room close never change virtual state',after['revision']==closed['revision'])
 # GUID-looking grader content must remain literal when a complete lab is remapped.
 portable=copy.deepcopy(pairs['Linux']);literal=uid();portable['environment']['key']=literal;portable['environment']['files'][0]['content']=literal;portable['app']['goals'][0]['expected']=literal;full=lab('R11 safety · complete simulator lab package',portable,activityminutes=5);imported=transfer(full);newdef=imported['definition'];oldsim=full['definition']['modules'][0]['sections'][0]['blocks'][0]['simulation'];newsim=newdef['modules'][0]['sections'][0]['blocks'][0]['simulation'];ok('complete encrypted simulator lab imports as an unpublished draft',not imported['lab']['published'] and imported['lab']['firstPublishedAt']is None);ok('full lab transfer rebinds activity and goal identities',newdef['modules'][0]['sections'][0]['blocks'][0]['id']!=full['aid'] and newsim['app']['goals'][0]['id']!=oldsim['app']['goals'][0]['id']);ok('full lab transfer preserves GUID-shaped virtual files and private goal values',newsim['environment']['key']==literal and newsim['environment']['files'][0]['content']==literal and newsim['app']['goals'][0]['expected']==literal)
 legacy=lab('R11 safety · format-one compatibility',legacy=True);old=transfer(legacy);ok('format-one non-simulator lab transfer remains compatible',old['definition']['modules'][0]['sections'][0]['blocks'][0]['kind']=='Text' and not old['lab']['published'])
 # Explicit disconnection really expires a lease. Resuming never grants a new activity budget.
 remaining=26-(time.monotonic()-lease_time)
 if remaining>0:time.sleep(remaining)
 s=opened(browser,training,run);ok('a lost tab may resume only after the actual lease grace',s['id']==lease_id and s['remainingSeconds']<=276 and s['remainingSeconds']>260);s=action(browser,s,'Pause')
 # Environment-only and application-only packages are both first-class portable library items.
 password='R11 single component package passphrase!'
 for name,e,a in [('environment',pairs['Router']['environment'],None),('app',None,pairs['Windows']['app'])]:
  payload=author.req('/simulations/packages/export','POST',{'environment':e,'app':a,'password':password},raw=True);items=author.req('/simulations/packages/import','POST',{'payload':base64.b64encode(payload).decode(),'password':password})['items'];ok('single '+name+' package round-trips without requiring its counterpart',len(items)==1 and items[0]['kind']==('Environment'if e else'App'))
 # Wait for both REAL one-minute limits and background settlement. No database timestamps are patched.
 delay=67-(time.monotonic()-start_time)
 if delay:time.sleep(delay)
 end_a=alice.req('/simulations/sessions/'+sa['id']);end_b=bob.req('/simulations/sessions/'+sb['id']);ok('shorter activity time automatically grades and closes a practical attempt',end_a['status']=='Expired' and end_a['attempt']['submittedAt']and end_a['attempt']['awardedPoints']==10 and end_a['passed']);ok('hard exam time expires even while active-use budget is paused',end_b['status']=='Expired' and end_b['attempt']['submittedAt']and not end_b['passed']and end_b['remainingSeconds']==0);ok('automatic practical grade completes the existing run',alice.req('/play/runs/'+arun)['run']['finishedAt']is not None);ok('a failed practical retry still obeys its cooldown',opened(bob,hard,brun,True,status=409)['code']=='COOLDOWN');post=action(bob,end_b,'Command','echo ready > report.txt');ok('late writes cannot improve the automatically fixed grade',post['percentage']==end_b['percentage'] and post['revision']==end_b['revision'])
 # Leave a separate one-minute activity unopened for a dedicated real-browser expiry journey.
 expiry=lab('R11 · انتهاء الوقت أمامك',activityminutes=1);f['uiExpiry']={'labId':expiry['id'],'sectionId':expiry['sid'],'activityId':expiry['aid'],'runId':start(browser,expiry)};fp.write_text(json.dumps(f,ensure_ascii=False,indent=2));ok('separate browser-expiry fixture is prepared without starting its activity clock')
 Path(args.output).write_text(json.dumps({'status':'PASS','passed':len(checks),'checks':checks,'clockPatched':False,'realTimeExpiry':True,'nativeWindowsTested':False},ensure_ascii=False,indent=2));print('ALL PASS',len(checks))
finally:
 for c in clients:
  try:c.close()
  except Exception:pass
