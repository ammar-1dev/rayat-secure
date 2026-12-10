// Mutating API regression. Use ONLY an authorized, disposable PostgreSQL test database.
// Env: RayatSecure_DESIGN_TEST_CONSENT=ISOLATED; RayatSecure_TEST_{OWNER,STUDENT,ADMIN,DOCTOR,PASSWORD}.
// Optional CYBERLABS_TEST_URL, RayatSecure_R3_REPORT. Never writes credentials, tokens, cookies or one-time codes.
import assert from 'node:assert/strict';
import {randomBytes,randomUUID} from 'node:crypto';
import {readFile,writeFile} from 'node:fs/promises';
if(process.env.RayatSecure_DESIGN_TEST_CONSENT!=='ISOLATED')throw Error('Explicit isolated-test consent is required.');
const base=process.env.CYBERLABS_TEST_URL||'http://127.0.0.1:5080',password=process.env.RayatSecure_TEST_PASSWORD;
assert.ok(password&&process.env.RayatSecure_TEST_OWNER&&process.env.RayatSecure_TEST_STUDENT);
const cases=[],pass=name=>{cases.push({name,status:'passed'});console.log('PASS '+name)};
class Client{
 cookies=new Map();token='';tab=randomBytes(32).toString('hex');
 async req(path,method='GET',body,status=200,raw){
  const response=await fetch(base+'/api'+path,{method,headers:{'Content-Type':raw?'application/octet-stream':'application/json','X-CyberLabs':'1','X-RayatSecure-Tab':this.tab,...(this.token?{Authorization:'Bearer '+this.token}:{}),...(this.cookies.size?{Cookie:[...this.cookies].map(([k,v])=>k+'='+v).join('; ')}:{})},body:raw??(body===undefined?undefined:JSON.stringify(body))});
  for(const c of response.headers.getSetCookie()){const pair=c.split(';')[0],i=pair.indexOf('=');this.cookies.set(pair.slice(0,i),pair.slice(i+1));}
  const bytes=Buffer.from(await response.arrayBuffer());
  assert.ok((Array.isArray(status)?status:[status]).includes(response.status),method+' '+path.split('?')[0]+': unexpected HTTP '+response.status+'; '+bytes.toString().slice(0,180));
  let value;try{value=JSON.parse(bytes.toString())}catch{value=null}
  return {value,bytes,status:response.status,headers:response.headers};
 }
 async login(username,pw=password,captcha){const r=await this.req('/auth/login','POST',{username,password:pw,captcha});this.token=r.value.accessToken;await this.req('/auth/page/claim','POST',{token:this.tab});return r.value.user;}
 async logout(){await this.req('/auth/logout','POST',{});this.token='';}
}
const owner=new Client(),student=new Client(),anon=new Client(),created=[],assets=[],backgrounds=[],madeLabs=[];
const tag=randomBytes(5).toString('hex');let originalProfile;
const proof=code=>({id:'00000000-0000-0000-0000-000000000000',answer:'',assistanceCode:code});
const issue=async target=>(await owner.req('/owner/security/assistance','POST',{username:target.username,password})).value;
try{
 await owner.login(process.env.RayatSecure_TEST_OWNER);originalProfile=await student.login(process.env.RayatSecure_TEST_STUDENT);
 const policy=(await anon.req('/policy')).value;assert.ok(policy.published);
 const levels=[['Bachelor',1],['Bachelor',2],['Bachelor',3],['Bachelor',4],['Diploma',1],['Diploma',2]];
 for(let i=0;i<levels.length;i++){
  const [studyProgram,academicYear]=levels[i],dto={username:'r3_'+tag+'_'+i,fullName:'طالب اصطناعي لاختبار المستوى',universityId:'R3_'+tag+'_'+i,studyProgram,academicYear,password,confirmPassword:password,acceptPolicy:true,policyVersion:policy.version};
  await anon.req('/auth/register','POST',dto);const c=new Client(),u=await c.login(dto.username);assert.equal(u.studyProgram,studyProgram);assert.equal(u.academicYear,academicYear);assert.equal(u.academicIdentityNeedsReview,false);assert.equal(u.approval,'Pending');await c.logout();created.push({...dto,id:u.id});pass('Registration, persistence and profile: '+studyProgram+' year '+academicYear);
 }
 for(const [program,year] of [['Bachelor',5],['Bachelor',6],['Bachelor',8],['Diploma',0],['Diploma',3],['Other',1]]){
  const r=await anon.req('/auth/register','POST',{...created[0],username:'invalid_'+randomBytes(5).toString('hex'),universityId:'INVALID_'+randomBytes(5).toString('hex'),studyProgram:program,academicYear:year},400);assert.equal(r.value.code,'ACADEMIC_LEVEL_INVALID');pass('Server rejects unsupported study level: '+program+' '+year);
 }
 for(const [name,extra] of [['Unchecked policy consent',{acceptPolicy:false}],['Stale policy version',{policyVersion:'stale-r3'}]]){
  const r=await anon.req('/auth/register','POST',{...created[0],username:'invalid_'+randomBytes(5).toString('hex'),universityId:'INVALID_'+randomBytes(5).toString('hex'),...extra},409);assert.equal(r.value.code,'POLICY_ACCEPTANCE_REQUIRED');pass(name+' remains rejected');
 }
 const adminCreated=(await owner.req('/users/accounts','POST',{username:'r3_admin_'+tag,fullName:'إنشاء إداري لدبلوم السنة الثانية',role:'Student',universityId:'R3_ADMIN_'+tag,academicYear:2,studyProgram:'Diploma',password,confirmPassword:password})).value;
 assert.equal(adminCreated.studyProgram,'Diploma');assert.equal(adminCreated.academicYear,2);assert.equal(adminCreated.mustChangePassword,true);pass('Administrative account creation stores Diploma separately and keeps the forced-password gate');
 const identity=await student.req('/users/identity-requests','POST',{universityId:originalProfile.universityId,academicYear:2,studyProgram:'Diploma'});
 const pending=(await owner.req('/users/identity-requests')).value;const row=pending.find(x=>x.id===identity.value?.id)||pending.find(x=>x.studentId===originalProfile.id&&x.studyProgram==='Diploma');assert.ok(row);assert.equal(row.studyProgram,'Diploma');assert.equal(row.academicYear,2);pass('Identity requests persist and expose the independent Diploma program');
 // Reject this synthetic request instead of changing a baseline learner's identity.
 await owner.req('/users/identity-requests/'+row.id,'POST',{approve:false});pass('Identity review retains explicit administrator decision');
 await student.req('/users/identity-requests','POST',{universityId:originalProfile.universityId,academicYear:5,studyProgram:'Bachelor'},400);pass('Identity update cannot reintroduce a fifth Bachelor year');
 // More than one catalog page, created by this test rather than assuming fixture volume.
 const sectionIds=[randomUUID(),randomUUID(),randomUUID()],questionIds=[randomUUID(),randomUUID()],correctOptions=[randomUUID(),randomUUID()];
 const definition={difficulty:'Beginner',skills:['التعلّم المسؤول'],modules:[{id:randomUUID(),name:'وحدة اختبار R3',points:100,sections:[
  {id:sectionIds[0],title:'شرح مسؤول ومورد خارجي',type:'Explanation',points:30,content:'هذا محتوى اصطناعي لفحص التعلّم فقط. مصدر خارجي: https://example.org/'},
  {id:sectionIds[1],title:'تحدي R3',type:'Task',points:30,content:'استخدم العلم الاصطناعي المخصص لهذا الفحص.',taskMode:'Static'},
  {id:sectionIds[2],title:'اختبار R3',type:'SectionTest',points:40,content:'تحقق من الفهم.',test:{minutes:5,count:2,attempts:3,cooldownMinutes:0,passPercentage:70,penalties:[0,10,20]},questions:[
   {id:questionIds[0],text:'كيف تحمي حساباتك؟',type:'SingleChoice',weight:1,options:[{id:correctOptions[0],text:'كلمات مرور فريدة لكل حساب',correct:true},{id:randomUUID(),text:'كلمة مشتركة للجميع',correct:false}]},
   {id:questionIds[1],text:'متى تختبر نظامًا؟',type:'SingleChoice',weight:1,options:[{id:correctOptions[1],text:'بعد تصريح واضح من المالك',correct:true},{id:randomUUID(),text:'دون أي تصريح',correct:false}]}
  ]}
 ]}]};
 const main=(await owner.req('/manage/labs','POST',{name:'رحلة R3 الاصطناعية '+tag,description:'اختبار معزول لا يستخدم بيانات الجامعة',kind:'Mixed',totalPoints:100,minutes:17,revision:0,definition})).value;madeLabs.push(main);
 const image=await readFile(new URL('../frontend/public/brand/rayat-core-light.webp',import.meta.url));const preview=(await owner.req('/assets/upload?purpose=Image&name=r3-resource.webp&labId='+main.id,'POST',undefined,200,image)).value;
 definition.coverAssetId=preview.id;await owner.req('/manage/labs/'+main.id,'PUT',{...main,definition,revision:0});await owner.req('/manage/labs/'+main.id+'/sections/'+sectionIds[1]+'/flag','POST',{flag:'R3{responsible_learning}'});await owner.req('/manage/labs/'+main.id+'/publish','POST',{published:true});
 pass('A new real lab with explanation, CTF, timed assessment and a protected image is created and published');
 for(const [i,points,minutes] of [[0,43,2],[1,67,144],[2,201,8]]){
  const d={modules:[{id:randomUUID(),name:'وحدة اصطناعية',points,sections:[{id:randomUUID(),title:'شرح اختباري',type:'Explanation',points,content:'نص اصطناعي لاختبار الفرز العام فقط.'}]}]};
  const lab=(await owner.req('/manage/labs','POST',{name:'R3 فرز '+tag+' '+i,description:'بيانات فحص معزولة',kind:'Mixed',totalPoints:points,minutes,definition:d,revision:0})).value;madeLabs.push(lab);await owner.req('/manage/labs/'+lab.id+'/publish','POST',{published:true});
 }
 pass('Synthetic published records span multiple catalog pages with distinct duration and point values');
 if(process.env.RayatSecure_R3_FIXTURE_OUT)await writeFile(process.env.RayatSecure_R3_FIXTURE_OUT,JSON.stringify({labId:main.id,sectionIds,questionIds,correctOptions,assetId:preview.id},null,2)+'\n',{mode:0o600});
 const one=(await owner.req('/labs?sort=minutes&page=1')).value,two=(await owner.req('/labs?sort=minutes&page=2')).value;assert.ok(one.total>12&&two.items.length);const minutes=[...one.items,...two.items].map(x=>x.minutes);assert.deepEqual(minutes,[...minutes].sort((a,b)=>a-b));pass('Catalog duration sort happens before pagination, across two pages');
 const p1=(await owner.req('/labs?sort=points&page=1')).value,p2=(await owner.req('/labs?sort=points&page=2')).value;const points=[...p1.items,...p2.items].map(x=>x.totalPoints);assert.deepEqual(points,[...points].sort((a,b)=>b-a));pass('Catalog point sort is global and descending');
 const repeat=(await owner.req('/labs?sort=minutes&page=1')).value;assert.deepEqual(one.items.map(x=>x.id),repeat.items.map(x=>x.id));pass('Stable tie-breakers preserve repeated catalog ordering');
 const art=await readFile(new URL('../frontend/public/brand/rayat-core-light.webp',import.meta.url));const asset=(await owner.req('/assets/upload?purpose=Background&name=r3-background.webp','POST',undefined,200,art)).value;assets.push(asset.id);
 for(const n of [1,2]){const bg=(await owner.req('/manage/backgrounds','POST',{name:'خلفية اختبار R3 '+tag+' '+n,assetId:asset.id,active:true,order:n})).value;backgrounds.push(bg.id);}
 const oid=(await owner.req('/auth/me')).value;await owner.req('/profile','PATCH',{fullName:oid.fullName,avatarAssetId:oid.avatarAssetId,backgroundId:backgrounds[0]});await student.req('/profile','PATCH',{fullName:originalProfile.fullName,avatarAssetId:originalProfile.avatarAssetId,backgroundId:backgrounds[0]});pass('The same added background can be selected by multiple accounts');
 await student.req('/manage/backgrounds/'+backgrounds[0],'DELETE',undefined,403);await anon.req('/manage/backgrounds/'+backgrounds[0],'DELETE',undefined,401);pass('Background deletion remains administrator-only');
 const deletion=(await owner.req('/manage/backgrounds/'+backgrounds[0],'DELETE')).value;assert.ok(deletion.detachedUsers>=2&&deletion.assetPreserved);assert.equal((await owner.req('/auth/me')).value.backgroundId,null);assert.equal((await student.req('/auth/me')).value.backgroundId,null);pass('Deleting an added background atomically returns affected accounts to default');
 const list=(await owner.req('/backgrounds')).value;assert.ok(!list.some(b=>b.id===backgrounds[0])&&list.some(b=>b.id===backgrounds[1]));assert.ok((await owner.req('/assets/'+asset.id+'/content')).bytes.length);pass('Deletion preserves the original reusable asset and another background sharing it');
 await owner.req('/manage/backgrounds/'+backgrounds[0],'DELETE',undefined,404);pass('Repeated background deletion returns a controlled not-found response');
 const race=await Promise.all([student.req('/profile','PATCH',{fullName:originalProfile.fullName,avatarAssetId:originalProfile.avatarAssetId,backgroundId:backgrounds[1]},[200,400]),owner.req('/manage/backgrounds/'+backgrounds[1],'DELETE')]);assert.equal((await student.req('/auth/me')).value.backgroundId,null);pass('Concurrent background selection/deletion cannot leave a dangling profile choice');
 await anon.req('/owner/security/assistance','POST',{username:created[0].username,password},401);pass('Anonymous callers cannot issue assisted-login codes');
 for(const role of ['ADMIN','DOCTOR']){const c=new Client();await c.login(process.env['RayatSecure_TEST_'+role]);await c.req('/owner/security/assistance','POST',{username:created[0].username,password},403);await c.logout();pass(role+' cannot issue owner-only assisted-login codes');}
 await student.req('/owner/security/assistance','POST',{username:created[0].username,password},403);pass('A student cannot issue an assisted-login credential');
 await owner.req('/owner/security/assistance','POST',{username:created[0].username,password:'Wrong-Owner-Password-55!'},403);pass('Owner reauthentication is required before issuance');
 const a=await issue(created[0]);assert.match(a.code,/^[A-F0-9]{64}$/);assert.ok(new Date(a.expiresAt).getTime()>Date.now()+9*60000&&new Date(a.expiresAt).getTime()<=Date.now()+10*60000+1000);pass('Issued codes have 256 random bits and an explicit ten-minute lifetime');
 await anon.req('/auth/login','POST',{username:created[5].username,password,captcha:proof(a.code)},400);pass('A code is bound to the intended account identity');
 const contenders=[new Client(),new Client()];const attempts=await Promise.all(contenders.map(c=>c.req('/auth/login','POST',{username:created[0].username,password,captcha:proof(a.code)},[200,400])));assert.equal(attempts.filter(r=>r.status===200).length,1);for(let i=0;i<2;i++)if(attempts[i].status===200)await contenders[i].logout();pass('Concurrent redemption permits exactly one successful assisted login');
 await anon.req('/auth/login','POST',{username:created[0].username,password,captcha:proof(a.code)},400);pass('A successfully consumed code cannot be replayed');
 const b=await issue(created[1]);const failed=await anon.req('/auth/login','POST',{username:created[1].username,password:'Wrong-Account-Password-55!',captcha:proof(b.code)},401);assert.equal(failed.value.code,'INVALID_CREDENTIALS');await anon.req('/auth/login','POST',{username:created[1].username,password,captcha:proof(b.code)},400);pass('The real account password remains mandatory and a wrong-password attempt consumes the code');
 const c=await issue(created[2]),d=await issue(created[2]);assert.notEqual(c.code,d.code);await anon.req('/auth/login','POST',{username:created[2].username,password,captcha:proof(c.code)},400);pass('Issuing a replacement invalidates the preceding unconsumed code');
 await owner.req('/owner/security/assistance/'+d.id,'DELETE');await anon.req('/auth/login','POST',{username:created[2].username,password,captcha:proof(d.code)},400);pass('Owner revocation immediately makes a code unusable');
 // Use a separate identity so the negative test cannot consume a real learner's budget.
 const abuse=new Client();for(let i=0;i<5;i++)await abuse.req('/auth/login','POST',{username:created[4].username,password,captcha:proof('BAD')},400);const limited=await abuse.req('/auth/login','POST',{username:created[4].username,password,captcha:proof('BAD')},429);assert.equal(limited.value.code,'AUTH_THROTTLED');pass('Assisted-login failures are account-rate-limited');
}catch(error){console.error('FAILED: '+error.message);throw error;}
finally{
 // Remove only this run's synthetic media. Baseline records and approved artwork are untouched.
 for(const [i,lab] of madeLabs.entries())if(i!==0||!process.env.RayatSecure_R3_FIXTURE_OUT)await owner.req('/manage/labs/'+lab.id+'?name='+encodeURIComponent(lab.name),'DELETE',undefined,[200,404]).catch(()=>{});
 for(const id of backgrounds)await owner.req('/manage/backgrounds/'+id,'DELETE',undefined,[200,404]).catch(()=>{});
 for(const id of assets)await owner.req('/assets/'+id,'DELETE',undefined,[200,404]).catch(()=>{});
 if(originalProfile)await student.req('/profile','PATCH',{fullName:originalProfile.fullName,avatarAssetId:originalProfile.avatarAssetId,backgroundId:originalProfile.backgroundId}).catch(()=>{});
 await student.logout().catch(()=>{});await owner.logout().catch(()=>{});
}
const report={environment:'Authorized isolated PostgreSQL/API; synthetic identities only',passed:cases.length,failed:0,cases,productionSecretsIncluded:false};
if(process.env.RayatSecure_R3_REPORT)await writeFile(process.env.RayatSecure_R3_REPORT,JSON.stringify(report,null,2)+'\n');
console.log('SUCCESS: '+cases.length+' R3 integration cases.');
