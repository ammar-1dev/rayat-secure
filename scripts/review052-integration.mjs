// DISPOSABLE TEST SERVER ONLY. Creates records; never deletes existing databases or installed data.
import assert from 'node:assert/strict';
import {randomUUID as uuid,createHash} from 'node:crypto';
import {readFile,writeFile} from 'node:fs/promises';
import {ensureTestPolicy} from './test-policy.mjs';
const base=process.env.CYBERLABS_TEST_URL||'http://127.0.0.1:5080',suffix=Date.now().toString(),password='Test-'+uuid()+'-934!';let checks=0;
const ok=(x,label)=>{assert.ok(x,label);checks++;console.log('PASS '+label)};
let policy;
async function req(path,method='GET',body,token,status=200){const r=await fetch(base+'/api'+path,{method,headers:{'X-CyberLabs':'1','Content-Type':'application/json',...(token?{Authorization:'Bearer '+token}:{})},body:body===undefined?undefined:JSON.stringify(body)});if(r.status===429){await new Promise(resolve=>setTimeout(resolve,61000));return req(path,method,body,token,status)}const text=await r.text();assert.equal(r.status,status,path+' '+text);checks++;return text?JSON.parse(text):null;}
const owner=await req('/auth/login','POST',{username:'owner',password:process.env.CYBERLABS_OWNER_PASSWORD}),ot=owner.accessToken;policy=await ensureTestPolicy(base,ot);
async function student(prefix){const username=prefix+suffix;await req('/auth/register','POST',{username,fullName:'طالب اختبار ZIP',universityId:'Z'+username,academicYear:2,password,confirmPassword:password,acceptPolicy:true,policyVersion:policy.version});const u=(await req('/users?search='+username,'GET',undefined,ot)).items[0];await req('/users/'+u.id,'PATCH',{approval:'Approved'},ot);return {...await req('/auth/login','POST',{username,password}),username};}
const one=await student('zipone'),two=await student('ziptwo'),browser=await student('zipbrowser');
const model={name:'مهمة ZIP ومراجعة 052 '+suffix,description:'اختبار معزول لملفات ZIP ومراجعة إجابة الطالب فقط.',kind:'Mixed',minutes:20,totalPoints:100,revision:0,definition:{modules:[],finalTest:null}};
const lab=await req('/manage/labs','POST',model,ot);
const blobs=[await readFile(process.env.CYBERLABS_ZIP1),await readFile(process.env.CYBERLABS_ZIP2)];
async function upload(name,data,status=200,token=ot){const r=await fetch(base+`/api/assets/upload?purpose=TaskZip&labId=${lab.id}&name=${name}`,{method:'POST',headers:{'X-CyberLabs':'1',Authorization:'Bearer '+token,'Content-Type':'application/octet-stream'},body:data});if(r.status===429){await new Promise(resolve=>setTimeout(resolve,61000));return req(path,method,body,token,status)}const text=await r.text();assert.equal(r.status,status,text);checks++;return JSON.parse(text);}
await upload('not-zip.txt',blobs[0],415);await upload('fake.zip',Buffer.from('not an archive but named zip'),400);await upload('student.zip',blobs[0],403,one.accessToken);
const files=[await upload('case1.zip',blobs[0]),await upload('case2.zip',blobs[1])];
files.forEach((a,i)=>ok(a.sha256.toLowerCase()===createHash('sha256').update(blobs[i]).digest('hex'),'server computes SHA-256 of ZIP bytes'));
const task={id:uuid(),type:'Task',taskMode:'ZipPool',title:'حلل ملفك المخصص',content:'حمّل ZIP وفك الضغط خارج المنصة وأرسل الفلاغ.',points:40,taskVariants:files.map((a,i)=>({id:uuid(),assetId:a.id,newFlag:`RayatSecure{case-${i+1}}`,expectedSha256:a.sha256}))};
const question=(type,text)=>({id:uuid(),text,type,weight:1,guidance:'إرشاد بدون كشف الحل '+text,options:[{id:uuid(),text:'سر صحيح '+text,correct:true},{id:uuid(),text:'اختياري الخاطئ '+text,correct:false},...(type==='MultipleChoice'?[{id:uuid(),text:'صحيح إضافي '+text,correct:true}]:[])]});
const qs=[question('SingleChoice','أ'),question('MultipleChoice','ب'),question('TrueFalse','ج')];qs[2].options[0].text='صح';qs[2].options[1].text='خطأ';
const exam={id:uuid(),type:'SectionTest',title:'اختبار المراجعة',points:60,questions:qs,test:{minutes:10,count:3,attempts:3,cooldownMinutes:0,passPercentage:70,penalties:[0,10,20]}};
model.definition.modules=[{id:uuid(),name:'وحدة ملفات ومراجعة',points:100,sections:[task,exam]}];
let wrong=structuredClone(model);wrong.definition.modules[0].sections[0].taskVariants[0].expectedSha256='a'.repeat(64);await req('/manage/labs/'+lab.id,'PUT',wrong,ot,400);
let saved=await req('/manage/labs/'+lab.id,'PUT',model,ot);model.revision=saved.revision;model.definition=saved.definition;
ok(!JSON.stringify(saved).includes('RayatSecure{case-'),'author response does not retain raw flags');
const hashes=saved.definition.modules[0].sections[0].taskVariants.map(v=>v.flagHash);model.definition.modules[0].sections[0].taskVariants.forEach(v=>v.flagHash='forged');
saved=await req('/manage/labs/'+lab.id,'PUT',model,ot);ok(saved.definition.modules[0].sections[0].taskVariants.every((v,i)=>v.flagHash===hashes[i]),'saved variant flags are preserved server-side, not trusted from client');
model.revision=saved.revision;model.definition=saved.definition;
await req('/assets/'+files[0].id,'DELETE',undefined,ot,409);
await req('/manage/labs/'+lab.id+'/publish','POST',{published:true},ot);
async function start(user){await req('/play/labs/'+lab.id+'/enroll','POST',{},user.accessToken);return await req('/play/labs/'+lab.id+'/start','POST',{},user.accessToken);}
const a=await start(one),b=await start(two);const root='/play/runs/'+a.id+'/sections/'+task.id;
await req(root+'/flag','POST',{flag:'RayatSecure{case-1}'},one.accessToken,409);
const assigned=await Promise.all(Array.from({length:10},()=>req(root+'/task-file','POST',{},one.accessToken)));
ok(assigned.every(x=>x.id===assigned[0].id&&x.sha256===assigned[0].sha256),'10 simultaneous assignments yield one stable file');
const chosen=assigned[0],index=files.findIndex(x=>x.sha256===chosen.sha256);ok(index>=0,'assigned file belongs to authored ZIP pool');
const download=await fetch(base+chosen.url,{headers:{Authorization:'Bearer '+one.accessToken}});assert.equal(download.status,200);const bytes=Buffer.from(await download.arrayBuffer());ok(bytes.equals(blobs[index]),'downloaded archive bytes are unchanged');ok(download.headers.get('content-type').startsWith('application/zip'),'download is ZIP attachment');
await req('/assets/'+files[index].id+'/content','GET',undefined,one.accessToken,403);await req('/assets/'+files[1-index].id+'/content','GET',undefined,one.accessToken,403);
await req(root+'/task-file/content','GET',undefined,two.accessToken,404);
const publicRun=await req('/play/runs/'+a.id,'GET',undefined,one.accessToken);ok(!JSON.stringify(publicRun).includes('taskVariants')&&!JSON.stringify(publicRun).includes('flagHash')&&!JSON.stringify(publicRun).includes(files[0].id),'student payload hides pool and flag hashes');
ok(!(await req(root+'/flag','POST',{flag:`RayatSecure{case-${2-index}}`},one.accessToken)).correct,'flag for the other ZIP is rejected');
ok((await req(root+'/task-file','POST',{},one.accessToken)).id===chosen.id,'wrong flag does not reroll assigned file');
await Promise.all(Array.from({length:8},()=>req(root+'/flag','POST',{flag:`RayatSecure{case-${index+1}}`},one.accessToken)));
ok((await req('/play/runs/'+a.id,'GET',undefined,one.accessToken)).run.points===40,'concurrent correct flags award task points once');
const ep='/play/runs/'+a.id+'/sections/'+exam.id+'/attempts',attempt=await req(ep,'POST',{},one.accessToken);
const answers={[qs[0].id]:[qs[0].options[1].id],[qs[1].id]:[qs[1].options[0].id],[qs[2].id]:[qs[2].options[0].id]};
const results=await Promise.all(Array.from({length:5},()=>req('/play/attempts/'+attempt.id+'/submit','POST',{answers},one.accessToken)));ok(results.every(x=>x.percentage===33.33),'duplicate submissions grade the same stored set');
const review=await req('/play/attempts/'+attempt.id+'/review','POST',{},one.accessToken);
for(const q of review.questions){const original=qs.find(x=>x.id===q.id);ok(!('options' in q)&&q.selectedAnswers.every(o=>!('correct' in o)),'review has no option-level keys');ok(JSON.stringify(q.selectedAnswers.map(o=>o.id))===JSON.stringify(original.options.filter(o=>answers[q.id].includes(o.id)).map(o=>o.id)),'review contains exactly the selected answer');ok(q.correct?q.guidance===null:!!q.guidance,'guidance appears only for incorrect whole answer');}
ok(!JSON.stringify(review).includes(qs[0].options[0].text)&&!JSON.stringify(review).includes(qs[1].options[2].text),'unselected correct answers never leave server');
await req('/play/attempts/'+attempt.id+'/review','POST',{},one.accessToken,410);
const browserRun=await start(browser);
if(process.env.CYBERLABS_ZIP_FIXTURE_FILE)await writeFile(process.env.CYBERLABS_ZIP_FIXTURE_FILE,JSON.stringify({username:browser.username,password,runId:browserRun.id,labId:lab.id,labName:model.name,taskId:task.id,examId:exam.id,questions:qs,ownerUsername:'owner',ownerPassword:process.env.CYBERLABS_OWNER_PASSWORD}));
console.log('SUCCESS: '+checks+' ZIP/review HTTP/assertion checks.');
