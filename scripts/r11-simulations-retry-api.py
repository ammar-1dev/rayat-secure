#!/usr/bin/env python3
"""R11 retry/cooldown acceptance using real elapsed time and disposable labs.
An authorized private fixture and explicit mutation consent are mandatory.
Never run against live student accounts; this consumes attempts and creates labs.
"""
import argparse,copy,json,time,uuid
from pathlib import Path
from datetime import datetime
from r10_api_common import Api
p=argparse.ArgumentParser(description=__doc__);p.add_argument('--fixture',required=True);p.add_argument('--output',required=True);p.add_argument('--allow-test-mutations',action='store_true');args=p.parse_args();assert args.allow_test_mutations,'Isolated mutation consent required.'
f=json.loads(Path(args.fixture).read_text());checks=[];clients=[];report={'networkMocks':False,'clockPatched':False,'credentialsIncluded':False}
def ok(name,test=True):
 assert test,name
 checks.append(name);print('PASS '+name,flush=True)
def login(user):
 c=Api(f['base'],user);c.login();clients.append(c);return c
def uid():return str(uuid.uuid4())
def same_time(a,b):return abs((datetime.fromisoformat(a.replace("Z","+00:00"))-datetime.fromisoformat(b.replace("Z","+00:00"))).total_seconds())<0.000002
def action(c,s,kind,command='',flag=''):
 return c.req('/simulations/sessions/'+s['id']+'/actions','POST',{'kind':kind,'requestId':uid(),'revision':s['revision'],'input':command,'flag':flag})
def create(name,practical,attempts,cooldown=0):
 sid=uid();aid=sid if practical else uid();spec=copy.deepcopy(template);spec.update(clockPolicy='Active',minutes=3,maxAttempts=attempts);spec['app']['goals']=spec['app']['goals'][:1]
 section={'id':sid,'title':'تطبيق دورة المحاولات','type':'Practical' if practical else 'Explanation','points':10}
 if practical:section.update(simulation=spec,test={'minutes':4,'attempts':attempts,'cooldownMinutes':cooldown,'passPercentage':100,'count':1,'penalties':[0,20,40][:attempts],'restricted':False,'splitView':False,'blockClipboard':False});definition={'modules':[],'finalTest':section}
 else:section['blocks']=[{'id':aid,'kind':'Simulation','points':10,'simulation':spec}];definition={'modules':[{'id':uid(),'name':'دورة المحاولات','points':10,'sections':[section]}]}
 lab=owner.req('/manage/labs','POST',{'name':name,'description':'Disposable real-clock R11 retry fixture.','kind':'Exam' if practical else 'Mixed','totalPoints':10,'minutes':30,'revision':0,'definition':definition});owner.req('/manage/labs/'+lab['id']+'/publish','POST',{'published':True});learner.req('/play/labs/'+lab['id']+'/enroll','POST',{});run=learner.req('/play/labs/'+lab['id']+'/start','POST',{})['id'];return (run,sid,aid)
def opened(l,new=False,status=200):
 rid,sid,aid=l;return learner.req(f'/simulations/runs/{rid}/sections/{sid}/activities/{aid}/open','POST',{'newAttempt':new},status=status)
try:
 owner=login(f['operator']);learner=login(f['users']['alice']);learner.req('/student-guide/complete','POST',{'version':1});template=next(x['template']for x in owner.req('/simulations/templates')['engines']if x['key']=='Linux')
 practical=create('R11 · اختبار انتظار وإعادة عملية',True,3,1);s=opened(practical);first_id=s['id'];s=action(learner,s,'Submit');cooldown_started=time.monotonic();ok('failed first practical is frozen at zero without a false pass',s['status']=='Submitted' and not s['passed'] and s['attempt']['awardedPoints']==0)
 closed=opened(practical);ok('ordinary reopen returns the closed practical, not a new attempt',closed['id']==first_id and closed['number']==1 and same_time(closed['submittedAt'],s['submittedAt']))
 denied=opened(practical,True,409);ok('explicit retry is rejected during the configured real cooldown',denied['code']=='COOLDOWN' and bool(denied.get('retryAt')))
 training=create('R11 · استنفاد محاولات التدريب',False,2);t=opened(training);t=action(learner,t,'Command','echo first-only > private.txt');t=action(learner,t,'Command','cat .vault/flag.txt');flag_one=t['transcript'][-1]['output'];t=action(learner,t,'Submit');first_training=t['id'];ok('failed training submits without awarding completion',not t['passed'] and learner.req('/play/runs/'+training[0])['items']==[])
 reopened=opened(training);ok('ordinary reopen of failed training preserves its frozen result',reopened['id']==first_training and same_time(reopened['submittedAt'],t['submittedAt']))
 second=opened(training,True);ok('author-permitted new training attempt gets a distinct numbered session',second['id']!=first_training and second['number']==2)
 second=action(learner,second,'Command','ls');ok('a new attempt starts an independent virtual world','private.txt' not in second['transcript'][-1]['output'])
 second=action(learner,second,'Command','cat .vault/flag.txt');ok('session flags are regenerated only for an explicit permitted new attempt',second['transcript'][-1]['output']!=flag_one)
 second=action(learner,second,'Submit');denied=opened(training,True,409);ok('exhausted training cannot create a third balance',denied['code']=='ATTEMPTS_EXHAUSTED');again=opened(training);ok('exhausted ordinary reopen still returns the existing closed session',again['id']==second['id'] and again['number']==2)
 exhausted=create('R11 · استنفاد محاولات التقييم العملي',True,2);e=action(learner,opened(exhausted),'Submit');e2=action(learner,opened(exhausted,True),'Submit');denied=opened(exhausted,True,409);ok('practical attempt limit also rejects a third server assessment',e2['number']==2 and denied['code']=='ATTEMPTS_EXHAUSTED');progress=learner.req('/play/runs/'+exhausted[0]);ok('failed practical attempts create no completion or awarded points',progress['run']['points']==0 and progress['items']==[] and len(progress['attempts'])==2)
 remaining=61-(time.monotonic()-cooldown_started)
 if remaining>0:time.sleep(remaining)
 second=opened(practical,True);ok('a second practical opens after actual cooldown elapsed',second['number']==2 and second['id']!=first_id and second['attempt']['number']==2)
 deadline=second['attempt']['expiresAt'];resumed=opened(practical);ok('refresh of the retry never replaces its attempt or exam deadline',resumed['id']==second['id'] and same_time(resumed['attempt']['expiresAt'],deadline) and resumed['remainingSeconds']<=second['remainingSeconds'])
 second=action(learner,resumed,'Command','echo ready > report.txt');second=action(learner,second,'Submit');ok('second practical is graded against its authored penalty',second['passed'] and second['attempt']['awardedPoints']==8 and same_time(second['attempt']['expiresAt'],deadline))
 current=learner.req('/play/runs/'+practical[0]);ok('successful penalized practical completes once at the net score',bool(current['run']['finishedAt']) and current['run']['points']==8 and len(current['items'])==1 and current['items'][0]['kind']=='PracticalAssessment')
 for i in range(3):second=action(learner,second,'Submit')
 after=learner.req('/play/runs/'+practical[0]);ok('repeated final submissions cannot duplicate practical credit',after['items']==current['items'] and after['run']==current['run'])
 denied=opened(practical,True,409);ok('a completed run rejects another attempt even with configured attempts left',denied['code']=='RUN_FINISHED')
 if f.get('r11Browser',{}).get('runId'):
  browser=login(f['users']['browser']);rid=f['r11Browser']['runId'];before=browser.req('/play/runs/'+rid);items=before['items'];ok('completed browser journey has exactly two training credits and one practical credit',len(items)==3 and len({x['itemId']for x in items})==3 and sum(x['kind']=='Simulation'for x in items)==2 and sum(x['kind']=='PracticalAssessment'for x in items)==1 and before['run']['points']==20)
  old=browser.req('/simulations/sessions/'+f['r11Browser']['linuxSessionId'])
  for i in range(3):old=action(browser,old,'Submit')
  after=browser.req('/play/runs/'+rid);ok('repeated submissions do not duplicate either training credit or finished-run score',after['items']==items and after['run']==before['run'])
 report.update(status='PASS',checks=checks,count=len(checks),realCooldownSeconds=time.monotonic()-cooldown_started);Path(args.output).write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n');print('ALL PASS '+str(len(checks)),flush=True)
finally:
 for client in reversed(clients):client.close()
