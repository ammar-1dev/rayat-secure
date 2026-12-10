#!/usr/bin/env python3
"""Real small-file submissions to two existing disposable R10 assignments.
Writes final, irreplaceable receipts once; never resets or deletes them. A later
--verify-only run reads/downloads the same saved receipts without a new submission.
Requires a PRIVATE, completed expanded fixture, never a university installation.
"""
from pathlib import Path
import argparse,hashlib,io,json,os,zipfile
from r10_api_common import Api
parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--verify-only',action='store_true');args=parser.parse_args()
assert os.environ.get('RayatSecure_DESIGN_TEST_CONSENT')=='ISOLATED','Disposable installation consent required'
p=Path(os.environ['RayatSecure_R10_FIXTURE']);s=json.loads(p.read_text(encoding='utf-8-sig'));assert s.get('expandedUiDone'),'Completed private expanded fixture required'
base=os.environ.get('CYBERLABS_TEST_URL','http://localhost:5080').rstrip('/');out=Path(os.environ['RayatSecure_TEST_OUTPUT']);out.mkdir(parents=True,exist_ok=True)
if args.verify_only:assert s.get('courseworkSubmissionSmoke',{}).get('done'),'No completed receipts to verify'
else:
 assert not s.get('courseworkSubmissionSmoke'),'Submission smoke already started. Do not reset; inspect private checkpoint and resume deliberately.'
 s['courseworkSubmissionSmoke']={'started':True,'done':False,'cases':{}}
def save():p.write_text(json.dumps(s,ensure_ascii=False,indent=2)+'\n')
save();checks=[];clients=[]
def ok(value,name):
 assert value,name
 checks.append({'name':name,'passed':True});print('PASS',name,flush=True)
def login(user):
 c=Api(base,s['operator']);c.login(user['username'],user['password']);clients.append(c);return c
try:
 student=login(s['students']['a']);doctor=login(s['staff']['doctorA']);outsider=login(s['students']['e']);peer=login(s['staff']['doctorB'])
 for label,record in [('legacy',s['legacyAssignment']['assignment']),('targeted',s['targetedAssignment'])]:
  aid=record['id'];path='/assignments/'+aid;detail=student.req(path);ok(detail['assignment']['targeted']==(label=='targeted'),label+' access preserves legacy/targeted classification')
  if not args.verify_only:
   ok(detail['receipt']is None and detail['upload']is None,label+' has no existing receipt or in-progress upload; nothing is reset')
   # Ordinary, valid archive with deterministic metadata, not a signature-only mock.
   buf=io.BytesIO()
   with zipfile.ZipFile(buf,'w',zipfile.ZIP_DEFLATED)as z:
    info=zipfile.ZipInfo('README.txt',(2026,11,19,0,0,0));info.compress_type=zipfile.ZIP_DEFLATED
    z.writestr(info,('Disposable R10 '+label+' coursework submission. No personal records or executable content.\n')*20)
   data=buf.getvalue();digest=hashlib.sha256(data).hexdigest();name=s['students']['a']['fullName']+'.zip'
   upload=student.req(path+'/uploads','POST',{'name':name,'bytes':len(data)});uid=upload['id'];case={'uploadId':uid,'bytes':len(data),'sha256':digest};s['courseworkSubmissionSmoke']['cases'][label]=case;save();split=len(data)//2
   first=student.req('/assignments/uploads/'+uid+'/chunk?offset=0','PUT',data[:split]);ok(first['received']==split,label+' first real chunk accepted')
   resumed=student.req('/assignments/uploads/'+uid);ok(resumed['received']==split and resumed['state']=='Uploading',label+' resumable offset comes from persisted upload')
   second=student.req('/assignments/uploads/'+uid+'/chunk?offset='+str(split),'PUT',data[split:]);ok(second['received']==len(data),label+' second real chunk completes actual file')
   receipt=student.req('/assignments/uploads/'+uid+'/submit','POST',{'confirmFinal':True,'confirmName':True});case['receiptId']=receipt['id'];save();ok(receipt['sha256'].lower()==digest and receipt['bytes']==len(data),label+' final receipt confirms actual archive bytes and SHA256')
   second_receipt=student.req('/assignments/uploads/'+uid+'/submit','POST',{'confirmFinal':True,'confirmName':True});persisted=student.req(path)['receipt'];ok(second_receipt==persisted and persisted['id']==receipt['id'],label+' identical retry returns same persisted final receipt')
   student.req(path+'/uploads','POST',{'name':name,'bytes':len(data)},status=409);ok(True,label+' replacement upload is rejected after final submission')
   student.req('/assignments/uploads/'+uid,'DELETE',status=409);ok(True,label+' deleting final submission upload is rejected')
  else:case=s['courseworkSubmissionSmoke']['cases'][label]
  receipt=student.req(path)['receipt'];ok(receipt['id']==case['receiptId']and receipt['sha256'].lower()==case['sha256'],label+' saved receipt remains available by existing code access')
  listing=doctor.req(path+'/submissions');ok(any(v['id']==receipt['id']for v in listing['items'])and listing['total']>=1,label+' owning doctor can inspect final submission')
  for client,who in [(student,'student'),(doctor,'owning doctor')]:
   downloaded=client.req('/assignments/files/'+receipt['id']+'/content',raw=True);ok(len(downloaded)==case['bytes']and hashlib.sha256(downloaded).hexdigest()==case['sha256'],label+' '+who+' downloads byte-identical original archive')
  outsider.req('/assignments/files/'+receipt['id']+'/content',status=404);ok(True,label+' another student cannot download submission')
  peer.req('/assignments/files/'+receipt['id']+'/content',status=404);ok(True,label+' peer doctor cannot download submission')
 ok(not any(code>=500 for c in clients for _,code in c.responses),'submission smoke has no API5xx')
 if not args.verify_only:s['courseworkSubmissionSmoke']['done']=True;save()
 result={'passed':True,'count':len(checks),'checks':checks,'mode':'read-only existing receipts'if args.verify_only else'two actual small ZIP uploads, two chunks each, final confirmation and protected original downloads','scope':'Real HTTP on published managed API and private filesystem; legacy assignment existed before expansion migration; not 250MB/browser/native-Windows/full-export testing','baselineReset':False,'fixtureSecretsIncluded':False,'nativeWindowsExecuted':False}
 (out/('coursework-submission-readback.json'if args.verify_only else'coursework-submission.json')).write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n');print('TOTAL',len(checks))
finally:
 for c in clients:
  try:c.close()
  except Exception:pass
