// Additional security/concurrency checks. Requires optional demo content in a TEST database.
import assert from 'node:assert/strict';
const base=process.env.CYBERLABS_TEST_URL||'http://127.0.0.1:5080';let checks=0;
async function req(path,method='GET',body,token,expected=200,cookie){const r=await fetch(base+'/api'+path,{method,headers:{'Content-Type':'application/json','X-CyberLabs':'1',...(token?{Authorization:'Bearer '+token}:{}),...(cookie?{Cookie:cookie}:{})},body:body===undefined?undefined:JSON.stringify(body)});const text=await r.text();assert.equal(r.status,expected,path+' '+text);checks++;return{data:text?JSON.parse(text):null,cookie:r.headers.get('set-cookie')?.split(';')[0]};}
const owner=(await req('/auth/login','POST',{username:process.env.CYBERLABS_OWNER_USERNAME||'owner',password:process.env.CYBERLABS_OWNER_PASSWORD})).data.accessToken;
const username='race_'+Date.now().toString().slice(-9),password='ConcurrencyStrong934!';const registration={username,fullName:'اختبار التزامن',universityId:username,academicYear:1,password,confirmPassword:password};await req('/auth/register','POST',registration);await req('/auth/register','POST',{...registration,username:username.toUpperCase(),universityId:username+'2'},undefined,409);
const u=(await req('/users?search='+username,'GET',undefined,owner)).data.items[0];await req('/users/'+u.id,'PATCH',{approval:'Approved'},owner);const student=await req('/auth/login','POST',{username,password}),token=student.data.accessToken;
const lab=(await req('/manage/labs','GET',undefined,owner)).data.find(x=>x.name==='أساسيات الحماية الرقمية');assert.ok(lab,'Run seed-demo.ps1 first');const full=(await req('/manage/labs/'+lab.id,'GET',undefined,owner)).data.definition;
await req('/manage/labs/'+lab.id,'GET',undefined,token,403);await req('/manage/labs','POST',null,owner,400);
const starts=await Promise.all(Array.from({length:8},()=>req('/play/labs/'+lab.id+'/start','POST',{points:999999},token)));assert.equal(new Set(starts.map(r=>r.data.id)).size,1);checks++;
const run=starts[0].data.id,explain=full.modules[0].sections.find(s=>s.type==='Explanation'),task=full.modules[0].sections.find(s=>s.type==='Task'),exam=full.modules[0].sections.find(s=>s.type==='SectionTest');
await Promise.all(Array.from({length:8},()=>req('/play/runs/'+run+'/sections/'+explain.id+'/complete','POST',{},token)));
let progress=(await req('/play/runs/'+run,'GET',undefined,token)).data;assert.equal(progress.run.points,30);checks++;assert.ok(!JSON.stringify(progress.definition).includes('flagHash'));checks++;
let result=(await req('/play/runs/'+run+'/sections/'+task.id+'/flag','POST',{flag:'wrongFlag'},token)).data;assert.equal(result.correct,false);checks++;
await Promise.all(Array.from({length:5},()=>req('/play/runs/'+run+'/sections/'+task.id+'/flag','POST',{flag:'CYBER{learn}'},token)));
progress=(await req('/play/runs/'+run,'GET',undefined,token)).data;assert.equal(progress.run.points,60);checks++;
const attempts=await Promise.all(Array.from({length:5},()=>req('/play/runs/'+run+'/sections/'+exam.id+'/attempts','POST',{},token)));assert.equal(new Set(attempts.map(a=>a.data.id)).size,1);checks++;
const aid=attempts[0].data.id;await req('/play/attempts/'+aid+'/submit','POST',{answers:{'00000000-0000-0000-0000-000000000001':[]}},token,400);
const answers=Object.fromEntries(exam.questions.map(q=>[q.id,q.options.filter(o=>o.correct).map(o=>o.id)]));await Promise.all(Array.from({length:5},()=>req('/play/attempts/'+aid+'/submit','POST',{answers},token)));
progress=(await req('/play/runs/'+run,'GET',undefined,token)).data;assert.equal(progress.run.points,100);checks++;assert.ok(progress.run.finishedAt);checks++;
await req('/auth/logout','POST',undefined,undefined,200,student.cookie);await req('/auth/me','GET',undefined,token,401);
console.log(`SUCCESS: ${checks} checks. Concurrent starts, completions, attempts and submissions are idempotent; invalid questions rejected; logout revokes access immediately.`);
