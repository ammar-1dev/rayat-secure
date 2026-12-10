// Dedicated disposable test server only; changes policy version and student consent.
import assert from 'node:assert/strict';
import {readFile} from 'node:fs/promises';
const base=process.env.CYBERLABS_TEST_URL||'http://127.0.0.1:5085';
assert.ok(process.env.CYBERLABS_FIXTURE_FILE,'Private journey fixture is required');
const f=JSON.parse(await readFile(process.env.CYBERLABS_FIXTURE_FILE,'utf8'));let checks=0;
async function req(path,method='GET',body,token,expected=200){const r=await fetch(base+'/api'+path,{method,headers:{'Content-Type':'application/json','X-CyberLabs':'1',...(token?{Authorization:'Bearer '+token}:{})},body:body===undefined?undefined:JSON.stringify(body)});const text=await r.text();assert.equal(r.status,expected,path+' '+text);checks++;return text?JSON.parse(text):null;}
const owner=await req('/auth/login','POST',{username:process.env.CYBERLABS_OWNER_USERNAME||f.ownerUsername,password:process.env.CYBERLABS_OWNER_PASSWORD||f.ownerPassword});
const student=await req('/auth/login','POST',{username:f.username,password:f.password});
const old=await req('/policy');assert.ok(old.published);checks++;
await req('/policy','PUT',old,undefined,401);await req('/policy','PUT',old,student.accessToken,403);
const next=await req('/policy','PUT',{...old,privacy:old.privacy+' تحديث تجريبي لسياسة الخصوصية في قاعدة الاختبار.'},owner.accessToken);assert.notEqual(next.version,old.version);checks++;
const status=await req('/policy/status','GET',undefined,student.accessToken);assert.equal(status.accepted,false);checks++;
await req('/play/my-progress','GET',undefined,student.accessToken,409);
await req('/policy/accept','POST',{version:old.version,accept:true},student.accessToken,409);
await req('/policy/accept','POST',{version:next.version,accept:false},student.accessToken,409);
await req('/policy/accept','POST',{version:next.version,accept:true},student.accessToken);
await req('/play/my-progress','GET',undefined,student.accessToken);
assert.equal((await req('/policy/status','GET',undefined,student.accessToken)).accepted,true);checks++;
console.log('SUCCESS: '+checks+' policy authorization/version/consent checks. Existing students other than this disposable fixture must consent to the new TEST version.');
