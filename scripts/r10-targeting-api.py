#!/usr/bin/env python3
"""Full one-time expanded API acceptance. Read docs/qa-r10/REPLAY-AR.md first.
Requires private before-migration fixtures on a disposable installation. Never reset
consumed fixtures or run this against university data. No secrets are distributed.
"""
from pathlib import Path
from types import SimpleNamespace
import concurrent.futures,datetime,json,os,urllib.request,urllib.error,uuid
from r10_api_common import Api as HttpApi
assert os.environ.get('RayatSecure_DESIGN_TEST_CONSENT')=='ISOLATED','Explicit disposable-installation consent is required'
P=Path(os.environ['RayatSecure_R10_FIXTURE']);BP=Path(os.environ['RayatSecure_R10_BASELINE_FIXTURE'])
W=Path(os.environ['RayatSecure_TEST_OUTPUT']);W.mkdir(parents=True,exist_ok=True)
M=SimpleNamespace(BASE=os.environ.get('CYBERLABS_TEST_URL','http://localhost:5080').rstrip('/'))
state=json.loads(P.read_text(encoding='utf-8-sig'));B=json.loads(BP.read_text(encoding='utf-8-sig'))
assert state.get('prepared') and not state.get('consumed'),'Fixture consumed: inspect evidence and resume deliberately; never reset initialization'
def Api():return HttpApi(M.BASE,state['operator'])
checks=[];clients=[];phase='preflight';failure=None;settings_before=None
state['consumed']=True

def save():P.write_text(json.dumps(state,ensure_ascii=False,indent=2)+'\n')
def evidence(passed=False):
 out={'passed':passed,'count':len(checks),'checks':checks,'phase':phase,'server':M.BASE,'migration':'20261125064034_FlexibleTargetingAndNotificationsR10','networkMocks':False,'baselineReset':False,'fixtureSecretsIncluded':False}
 if failure:out['failure']=failure
 (W/'api-expanded.json').write_text(json.dumps(out,ensure_ascii=False,indent=2)+'\n')
def ok(name,value=True):
 if not value:raise AssertionError(name)
 checks.append({'name':name,'passed':True});evidence();print('PASS',name,flush=True)
def client(rec=None):
 x=Api();x.who=x.login(rec['username'],rec['password']) if rec else x.login();clients.append(x);return x
def req(x,path,method='GET',data=None,expect=200,name=None,code=None):
 r=x.req(path,method,data,status=expect)
 if code:assert r.get('code')==code,(path,r.get('code'),code)
 if name:ok(name)
 return r
def row(x,u):return next(r for r in x.req('/student-group-permissions?search='+u['username'])['items'] if r['id']==u['id'])
def grant(x,u,on):
 r=row(x,u);return x.req('/student-group-permissions/'+u['id'],'PUT',{'canCreate':on,'revision':r['revision']})
def getgroup(x,g):return x.req('/student-groups/'+g['id'])
def change(x,g,students):
 current=getgroup(x,g);r=x.req('/student-groups/'+g['id'],'PUT',{'name':current['name'],'revision':current['revision'],'studentIds':[u['id'] for u in students]});g.update(r);save();return r
def target():return {'groupIds':[ga['id'],gb['id']],'studentIds':[a['id'],d['id'],d['id']],'groupRevisions':{ga['id']:ga['revision'],gb['id']:gb['revision']}}
def payload(kind='None',options=None,request_id=None,audience=None):return {'requestId':request_id or str(uuid.uuid4()),'categoryId':cat['id'],'title':'رسالة اختبار '+kind,'body':'رسالة مؤلفة يدوية لا تتضمن درجة.\nمحتوى حرفي <script>not executable</script>','replyKind':kind,'options':options or [],'targeting':audience or target()}
def send(p):
 result=da.req('/manual-notifications','POST',p);state.setdefault('testMessageIds',[]).append(result['id']);save();return da.req('/manual-notifications/'+result['id'])['message']
def message(x,n):return x.req('/manual-notifications/'+n['id'])['message']
def reply(x,n,ids=None,text=None,confirm=True,expect=200):return x.req('/manual-notifications/'+n['id']+'/reply','POST',{'selectedOptionIds':ids or [],'text':text,'confirmFinal':confirm},status=expect)
def raw_reply(x,n,option):
 body=json.dumps({'selectedOptionIds':[option],'text':None,'confirmFinal':True}).encode();headers={'Content-Type':'application/json','X-CyberLabs':'1','X-RayatSecure-Tab':x.tab,'Authorization':'Bearer '+x.token}
 try:
  with x.http.open(urllib.request.Request(M.BASE+'/api/manual-notifications/'+n['id']+'/reply',data=body,method='POST',headers=headers),timeout=45)as r:return r.status,json.loads(r.read())
 except urllib.error.HTTPError as e:return e.code,json.loads(e.read())
def new_assignment(title,audience,revision=0):
 now=datetime.datetime.now(datetime.timezone.utc)
 return {'subject':'مقرر استهداف','title':title,'level':'المستوى الرابع','kind':'Report','instructions':'رفع الملف بالاسم المسجل.','opensAt':(now-datetime.timedelta(minutes=5)).isoformat(),'closesAt':(now+datetime.timedelta(days=5)).isoformat(),'revision':revision,'code':None,'targeting':audience}
try:
 save();root=client();admin=client(state['staff']['adminA']);peeradmin=client(state['staff']['adminB']);da=client(state['staff']['doctorA']);db=client(state['staff']['doctorB'])
 st={k:client(v)for k,v in state['students'].items()};sa,sb,sc,sd,se=[st[k]for k in 'abcde'];a,b,c,d,e=[state['students'][k]for k in 'abcde'];ga,gb,gr=state['groupA'],state['groupB'],state['rootGroup']
 phase='group grants and privacy'
 for name,x in [('Admin',admin),('peer Admin',peeradmin),('Doctor',da),('peer Doctor',db)]:
  ok(name+' creation defaults off',not x.req('/student-groups/permissions')['canCreate']);req(x,'/student-groups','POST',{'name':'forbidden '+name,'studentIds':[a['id']]},403,name+' cannot create without grant','GROUP_CREATE_FORBIDDEN')
 ok('root retains creation authority',root.req('/student-groups/permissions')['canCreate'])
 req(root,'/student-group-permissions/'+a['id'],'PUT',{'canCreate':True,'revision':0},403,'student cannot receive creation grant','FORBIDDEN')
 req(admin,'/student-group-permissions/'+state['staff']['adminB']['id'],'PUT',{'canCreate':True,'revision':0},403,'Admin cannot grant peer Admin','FORBIDDEN')
 req(da,'/student-group-permissions',expect=403,name='Doctor cannot delegate',code='FORBIDDEN');req(admin,'/student-group-permissions/'+root.who['id'],'PUT',{'canCreate':True,'revision':0},403,'Admin cannot grant root','FORBIDDEN')
 grant(admin,state['staff']['doctorB'],True);ok('delegation is independent of the Admin own creation grant',db.req('/student-groups/permissions')['canCreate'] and not admin.req('/student-groups/permissions')['canCreate'])
 peer=db.req('/student-groups','POST',{'name':'مجموعة الدكتور الآخر '+state['tag'],'studentIds':[b['id'],c['id']]});state['peerGroup']=peer;save()
 grant(root,state['staff']['adminA'],True);ok('root can grant Admin',admin.req('/student-groups/permissions')['canCreate'])
 grant(admin,state['staff']['doctorA'],True);ok('Admin can grant Doctor',da.req('/student-groups/permissions')['canCreate'])
 stale=row(admin,state['staff']['doctorA']);grant(admin,state['staff']['doctorA'],False);req(admin,'/student-group-permissions/'+state['staff']['doctorA']['id'],'PUT',{'canCreate':True,'revision':stale['revision']},409,'stale permission update conflicts','REVISION_CONFLICT')
 req(da,'/student-groups','POST',{'name':'revoked create','studentIds':[a['id']]},403,'revoked Doctor cannot create','GROUP_CREATE_FORBIDDEN');change(da,ga,[a,b]);ok('revocation retains ownership and existing group editing',getgroup(da,ga)['canManage']);grant(admin,state['staff']['doctorA'],True)
 ok('Doctor can inspect higher-owner members but cannot manage',len(getgroup(da,gr)['students'])==1 and not getgroup(da,gr)['canManage']);peerrow=getgroup(da,peer);ok('Doctor can inspect peer members without edit rights',len(peerrow['students'])==2 and not peerrow['canManage']);req(da,'/student-groups/'+peer['id'],'PUT',{'name':peerrow['name'],'revision':peerrow['revision'],'studentIds':[b['id']]},403,'Doctor cannot edit peer','FORBIDDEN')
 ok('Admin manages Doctor groups',getgroup(admin,ga)['canManage']);ok('Admin cannot manage root group',not getgroup(admin,gr)['canManage']);ok('root can manage peer-owned group',getgroup(root,peer)['canManage'])
 for path in ['/student-groups','/student-groups/'+ga['id'],'/student-groups/students','/student-groups/permissions','/student-group-permissions','/targeting/students']:req(sa,path,expect=403,name='student denied '+path.split('?')[0],code='FORBIDDEN')
 phase='shared target resolver'
 preview=da.req('/targeting/preview','POST',target());ok('overlapping groups plus direct duplicates resolve to four unique students',preview['total']==4 and len({x['id']for x in preview['students']})==4);ok('explicit direct flags survive union',next(x for x in preview['students']if x['id']==a['id'])['selectedDirectly']and not next(x for x in preview['students']if x['id']==b['id'])['selectedDirectly']);ok('preview is read-only and has no emails',preview['previewOnly']and not preview['snapshotSaved']and all('email'not in x for x in preview['students']))
 req(sa,'/targeting/preview','POST',target(),403,'student cannot preview recipients','FORBIDDEN');ok('empty preview is safe and selects nobody',da.req('/targeting/preview','POST',{'groupIds':[],'studentIds':[]})['total']==0)
 req(da,'/targeting/preview','POST',{'groupIds':[],'studentIds':[state['staff']['doctorB']['id']]},409,'staff identity cannot be targeted as a student','GROUP_STUDENTS_CHANGED')
 req(da,'/targeting/preview','POST',{**target(),'groupRevisions':{ga['id']:ga['revision']-1,gb['id']:gb['revision']}},409,'stale selection requires explicit refresh','GROUP_CHANGED');req(da,'/targeting/preview','POST',{'groupIds':[str(uuid.uuid4())],'studentIds':[]},409,'unknown group rejected','GROUP_NOT_FOUND');req(da,'/targeting/preview','POST',{'groupIds':[],'studentIds':[str(uuid.uuid4())for _ in range(1001)]},400,'recipient count bound enforced','INVALID_GROUP')
 ok('higher-owner group is reusable without edit authority',da.req('/targeting/preview','POST',{'groupIds':[gr['id']],'studentIds':[]})['total']==1)
 # Inactive status cannot be laundered through a saved group; restore the isolated actor afterward.
 root.req('/users/'+c['id'],'PATCH',{'active':False})
 try:req(da,'/targeting/preview','POST',target(),409,'inactive group member blocks sending a new snapshot','GROUP_STUDENTS_CHANGED')
 finally:root.req('/users/'+c['id'],'PATCH',{'active':True})
 sc=client(c)
 phase='manual category and message authorization'
 categories=da.req('/manual-notifications/types')['items'];ok('built-in manual categories have distinct icons',{'task','note','important'}<={x['icon']for x in categories})
 cat=da.req('/manual-notifications/types','POST',{'name':'متابعة تجريبية '+state['tag'],'icon':'message','active':True,'revision':0});state['category']=cat;save();ok('sender can extend manual types',next(x for x in da.req('/manual-notifications/types')['items']if x['id']==cat['id'])['canManage'])
 req(db,'/manual-notifications/types/'+cat['id'],'PUT',{'name':cat['name'],'icon':'calendar','active':True,'revision':cat['revision']},403,'peer cannot edit sender type','FORBIDDEN');req(sa,'/manual-notifications/types',expect=403,name='student cannot enumerate type administration',code='FORBIDDEN')
 for edit in [{'icon':'system'},{'name':' '},{'icon':'not-a-real-icon'}]:req(da,'/manual-notifications/types','POST',{'name':'bad type','icon':'note','active':True,**edit},400,'invalid manual type configuration rejected','INVALID_NOTIFICATION')
 no=send(payload());state['noReply']=no;save();detail=da.req('/manual-notifications/'+no['id']);ok('manual source icon and recipient snapshot fixed at send',no['source']=='manual'and no['icon']=='message'and detail['audience']['total']==4 and detail['audience']['frozenAt']is not None)
 req(da,'/manual-notifications/'+no['id']+'/reply','POST',{'confirmFinal':True},403,'staff cannot submit student reply','STUDENT_NOT_APPROVED')
 for name,x in [('a',sa),('b',sb),('c',sc),('d',sd)]:ok('targeted student '+name+' receives message',any(v['id']==no['id']and v['source']=='manual'for v in x.req('/manual-notifications/inbox')['items']))
 ok('outside student does not receive message',all(v['id']!=no['id']for v in se.req('/manual-notifications/inbox')['items']))
 for suffix,verb,body in [('', 'GET',None),('/read','POST',{}),('/reply','POST',{'confirmFinal':True})]:req(se,'/manual-notifications/'+no['id']+suffix,verb,body,404,'outside student cannot '+verb+' notice '+suffix,'NOT_FOUND')
 req(sa,'/manual-notifications/'+no['id']+'/responses',expect=403,name='student cannot inspect peer replies',code='FORBIDDEN')
 for suffix in ['', '/responses']:req(db,'/manual-notifications/'+no['id']+suffix,expect=404,name='peer staff cannot inspect sender record '+suffix,code='NOT_FOUND')
 req(admin,'/manual-notifications/'+no['id']+'/responses',name='Admin can inspect Doctor sent replies');req(sa,'/manual-notifications/sent',expect=403,name='student cannot inspect staff sent collection',code='FORBIDDEN')
 inbox=sa.req('/manual-notifications/inbox');ok('student manual DTO has no audience or peer identities',all('audience'not in x and 'studentId'not in x and 'senderId'not in x for x in inbox['items']))
 reply(sa,no,expect=409);ok('notice without response request rejects replies');sa.req('/manual-notifications/'+no['id']+'/read','POST',{});one=message(sa,no);ok('read receipt does not invent a reply',one['readAt']is not None and one['reply']is None)
 idem=payload('SingleChoice',['أول','ثان']);created=da.req('/manual-notifications','POST',idem);again=da.req('/manual-notifications','POST',idem);ok('identical send retry is idempotent',created['id']==again['id']and not created['replay']and again['replay']);n=da.req('/manual-notifications/'+created['id'])['message'];state['idempotentPayload']=idem;state['idempotentNotice']=n;save()
 req(da,'/manual-notifications','POST',{**idem,'body':'different'},409,'request id cannot be reused for changed content','IDEMPOTENCY_CONFLICT')
 for bad in [{'replyKind':'SingleChoice','options':['a','Ａ']},{'replyKind':'FreeText','options':['bad']},{'requestId':str(uuid.UUID(int=0))},{'targeting':{'groupIds':[],'studentIds':[]}}]:req(da,'/manual-notifications','POST',{**payload(),**bad},400,'invalid send payload rejected')
 phase='all response types finality and concurrency'
 messages={}
 for kind,options in [('TrueFalse',[]),('SingleChoice',['أول','ثان','ثالث']),('MultipleChoice',['أول','ثان','ثالث']),('FreeText',[])]:
  msg=send(payload(kind,options));messages[kind]=msg;state['replyMessages']=messages;save();ids=[]if kind=='FreeText'else[msg['options'][0]['id']];text='جواب حر محفوظ <b>كنص</b>'if kind=='FreeText'else None
  if kind=='MultipleChoice':ids.append(msg['options'][2]['id'])
  reply(sa,msg,ids,text,False,400);ok(kind+' requires explicit final confirmation');first=reply(sa,msg,ids,text);ok(kind+' accepts valid final response',first['final']);repeat=reply(sa,msg,list(reversed(ids)),text);ok(kind+' identical retry retains original submission time',repeat==first);reply(sa,msg,[]if kind=='FreeText'else[msg['options'][1]['id']],'new'if kind=='FreeText'else None,True,409);ok(kind+' replacement is rejected');ok(kind+' own final response is readable without audience leak',message(sa,msg)['reply']==first and 'audience'not in sa.req('/manual-notifications/'+msg['id']))
 mult=messages['MultipleChoice'];reply(sb,mult,[],None,True,400);reply(sb,mult,[str(uuid.uuid4())],None,True,400);reply(sb,mult,[mult['options'][0]['id']]*2,None,True,400);reply(sb,mult,[mult['options'][0]['id']],'smuggle',True,400);ok('invalid multiple-choice payloads never record a response',message(sb,mult)['reply']is None)
 free=messages['FreeText'];reply(sb,free,[],' '*5,True,400);reply(sb,free,[],'x'*5001,True,400);reply(sb,free,[str(uuid.uuid4())],'text',True,400);ok('invalid free-text payloads never record a response',message(sb,free)['reply']is None)
 single=messages['SingleChoice'];reply(sb,single,[x['id']for x in single['options'][:2]],None,True,400);ok('single-choice rejects multiple selections');ok('true false choices are server-authored',set(x['text']for x in messages['TrueFalse']['options'])=={'صح','خطأ'})
 race=send(payload('SingleChoice',['واحد','اثنان']))
 with concurrent.futures.ThreadPoolExecutor(2)as pool:raced=list(pool.map(lambda option:raw_reply(sb,race,option),[x['id']for x in race['options']]))
 ok('concurrent different final responses commit one and reject one',sorted(x[0]for x in raced)==[200,409]);ok('only one response persists after race',da.req('/manual-notifications/'+race['id']+'/responses?status=responded')['total']==1)
 old=cat.copy();cat=admin.req('/manual-notifications/types/'+cat['id'],'PUT',{'name':'نوع أعيدت تسميته '+state['tag'],'icon':'calendar','active':True,'revision':cat['revision']});state['category']=cat;save();oldnotice=message(sa,no);ok('category edits cannot change a sent label or icon',oldnotice['type']==old['name']and oldnotice['icon']==old['icon'])
 frozen={x['id']for x in da.req('/manual-notifications/'+no['id'])['audience']['students']};oldtarget=target();change(da,ga,[b,e]);ok('future resolution sees new membership',e['id']in{x['id']for x in da.req('/targeting/preview','POST',target())['students']});ok('sent recipients remain fixed after group changes',frozen=={x['id']for x in da.req('/manual-notifications/'+no['id'])['audience']['students']});req(se,'/manual-notifications/'+no['id'],expect=404,name='new member cannot read older notice',code='NOT_FOUND');ok('removed member retains original notice',message(sa,no)['id']==no['id']);ok('same-id send retry still resolves original sent record',da.req('/manual-notifications','POST',idem)['id']==n['id']);req(da,'/targeting/preview','POST',oldtarget,409,'old revision cannot silently target changed group','GROUP_CHANGED')
 results=da.req('/manual-notifications/'+free['id']+'/responses?status=responded');ok('organized responded filter returns final respondent only',results['total']==1 and results['items'][0]['id']==a['id']and results['responseCount']==1);ok('pending filter excludes submitted response',da.req('/manual-notifications/'+free['id']+'/responses?status=pending')['total']==3);ok('result search by identity works',da.req('/manual-notifications/'+free['id']+'/responses?search='+a['username'])['total']==1);req(da,'/manual-notifications/'+free['id']+'/responses?status=bad',expect=400,name='invalid results filter rejected')
 phase='owner notification switch'
 settings_before=root.req('/manage/studio/settings');disabled={**settings_before,'notificationsEnabled':False};root.req('/manage/studio/settings','PUT',disabled)
 try:
  req(da,'/manual-notifications','POST',payload(),403,'owner switch blocks new sends','NOTIFICATIONS_DISABLED');reply(sb,n,[n['options'][0]['id']],None,True,403);ok('owner switch blocks new replies');feed=sa.req('/manual-notifications/inbox');ok('disabled switch preserves readable history and reports disabled',not feed['enabled']and feed['total']>0 and message(sa,no)['id']==no['id'])
 finally:root.req('/manage/studio/settings','PUT',settings_before);settings_before=None
 ok('manual feed enabled state restores',sa.req('/manual-notifications/inbox')['enabled'])
 phase='room targeting adapter'
 room=da.req('/rooms','POST',{'name':'غرفة الاستهداف '+state['tag'],'showTopThree':True,'labIds':[B['readingId']],**target()});rid=room['id'];state['expandedRoomId']=rid;save();detail=da.req('/rooms/'+rid);ok('room uses union deduplication',len(detail['members'])==5);oldtarget=target();change(da,ga,[b]);ok('draft room roster does not propagate later group edits',len(da.req('/rooms/'+rid)['members'])==5);req(da,'/rooms/'+rid,'PUT',{'name':'غرفة الاستهداف '+state['tag'],'showTopThree':True,'labIds':[B['readingId']],**oldtarget},409,'explicit room refresh detects stale selection','GROUP_CHANGED');da.req('/rooms/'+rid,'PUT',{'name':'غرفة الاستهداف '+state['tag'],'showTopThree':True,'labIds':[B['readingId']],**target()});ok('explicit draft room refresh replaces roster',len(da.req('/rooms/'+rid)['members'])==4);started=da.req('/rooms/'+rid+'/start','POST',{});req(da,'/rooms/'+rid,'PUT',{'name':'غرفة الاستهداف '+state['tag'],'showTopThree':True,'labIds':[B['readingId']],**target()},409,'started room stays locked','ROOM_LOCKED');sa.req('/rooms/join','POST',{'code':started['code']});student_room=sa.req('/rooms/'+rid);ok('student room hides peer roster and group metadata',student_room.get('members')is None and student_room.get('selectedGroups')is None)
 phase='targeted coursework and legacy preservation'
 legacy=state['legacyAssignment'];lid=legacy['assignment']['id'];prior=sa.req('/assignments/'+lid);ok('pre-expansion code access and legacy content survive migration',not prior['assignment']['targeted']and prior['assignment']['instructions']==legacy['assignment']['instructions']);req(se,'/assignments/join','POST',{'code':legacy['code']},name='legacy code-only assignment accepts a new outside student')
 req(da,'/assignments','POST',new_assignment('missing audience',None),400,'new coursework cannot omit audience','TARGETING_REQUIRED');course=da.req('/assignments','POST',new_assignment('مهمة موجّهة '+state['tag'],target()));cid=course['assignment']['id'];code=course['code'];saved=da.req('/assignments/'+cid);ok('new coursework creates explicit target snapshot',saved['assignment']['targeted']and saved['audience']['total']==4);da.req('/assignments/'+cid+'/publish','POST',{});state['targetedAssignment']={'id':cid,'code':code};save();ok('published audience frozen',da.req('/assignments/'+cid)['audience']['frozenAt']is not None)
 req(sa,'/assignments/'+cid,expect=404,name='membership alone cannot unlock coursework',code='NOT_FOUND');ok('membership alone does not add code-gated assignment to list',all(x['id']!=cid for x in sa.req('/assignments')['items']));req(sa,'/assignments/join','POST',{'code':'0000000000'},404,'wrong code rejected','NOT_FOUND');req(se,'/assignments/join','POST',{'code':code},404,'correct code cannot bypass membership','NOT_FOUND');req(sa,'/assignments/join','POST',{'code':code},name='member with correct code joins');student_course=sa.req('/assignments/'+cid);ok('student coursework has no audience or access code',student_course['audience']is None and 'code'not in student_course['assignment']);req(se,'/assignments/'+cid,expect=404,name='outsider cannot read coursework by id',code='NOT_FOUND');req(se,'/assignments/'+cid+'/submissions',expect=403,name='student cannot enumerate coursework submissions',code='FORBIDDEN');req(da,'/assignments/'+cid,'PUT',new_assignment('edit published',target(),1),409,'published coursework stays locked','REVISION_CONFLICT')
 # Upload path also requires both gates, not merely a hidden UI control.
 req(se,'/assignments/'+cid+'/uploads','POST',{'name':e['fullName']+'.zip','bytes':22},404,'outsider cannot begin coursework upload','NOT_FOUND');req(sb,'/assignments/'+cid+'/uploads','POST',{'name':b['fullName']+'.zip','bytes':22},404,'member without code cannot begin coursework upload','NOT_FOUND')
 change(da,gb,[e]);change(da,ga,[e]);req(sb,'/assignments/join','POST',{'code':code},name='removed member retains frozen published eligibility');req(se,'/assignments/join','POST',{'code':code},404,'new group member not added to published coursework','NOT_FOUND');ok('published coursework recipient count stays four',da.req('/assignments/'+cid)['audience']['total']==4)
 draft=da.req('/assignments','POST',new_assignment('مسودة قابلة للتحديث '+state['tag'],{'groupIds':[ga['id']],'studentIds':[]}));draftid=draft['assignment']['id'];state['expandedDraftId']=draftid;save();ok('draft audience begins with current group membership',da.req('/assignments/'+draftid)['audience']['total']==1);change(da,ga,[b,e]);ok('draft targeting does not silently propagate group changes',da.req('/assignments/'+draftid)['audience']['total']==1);da.req('/assignments/'+draftid,'PUT',new_assignment('مسودة محدّثة '+state['tag'],{'groupIds':[ga['id']],'studentIds':[]},draft['assignment']['revision']));updated=da.req('/assignments/'+draftid);ok('explicit draft refresh replaces audience',updated['audience']['total']==2);da.req('/assignments/'+draftid,'PUT',new_assignment('تعديل نص لا يزيل الاستهداف',None,updated['assignment']['revision']));ok('omitted target on update never downgrades targeted draft',da.req('/assignments/'+draftid)['audience']['total']==2 and da.req('/assignments/'+draftid)['assignment']['targeted'])
 phase='prior learning and automatic feed regression'
 learner=client(B['apiSyntheticUsers'][0]);progress=learner.req('/play/my-progress');five=next(x for x in progress if x['labId']==B['fiveId']);ok('prior grading result remains finished with 100 points',five['finishedAt']is not None and five['points']==100);run=learner.req('/play/runs/'+five['id']);ok('finished student run keeps assessment questions and attempts hidden',run['attempts']==[] and run['definition']['finalTest']is None);summary=learner.req('/play/runs/'+five['id']+'/summary');grades=[x for exam in summary['exams']for x in exam['attempts']if x['submittedAt']];ok('prior failed 60 percent and passed 100 percent attempts remain',any(x['percentage']==60 and not x['passed']and x['awardedPoints']==0 for x in grades)and any(x['percentage']==100 and x['passed']and x['awardedPoints']==100 for x in grades))
 auto=sa.req('/notifications');ok('automatic feed source and icon remain distinct from manual messages',all(x.get('source')=='system'and x.get('icon')=='system'and x['id']!=no['id']for x in auto['items']))
 phase='complete';state['expandedApiDone']=True;save();evidence(True);print('TOTAL PASS',len(checks))
except Exception as ex:
 failure={'type':type(ex).__name__,'message':str(ex)[:1200]};evidence();raise
finally:
 if settings_before is not None:
  try:root.req('/manage/studio/settings','PUT',settings_before)
  except Exception:pass
 for x in clients:
  try:x.close()
  except Exception:pass
 save()
