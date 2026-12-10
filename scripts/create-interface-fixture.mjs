// Creates ONE fresh synthetic published learning fixture for interface-r3.spec.ts.
// Destructive/mutating QA only: requires an authorized, disposable database and explicit consent.
import assert from 'node:assert/strict';import{randomBytes,randomUUID}from'node:crypto';import{readFile,writeFile}from'node:fs/promises';
if(process.env.RayatSecure_DESIGN_TEST_CONSENT!=='ISOLATED')throw Error('Isolated test consent required');
const base=process.env.CYBERLABS_TEST_URL||'http://127.0.0.1:5080',password=process.env.RayatSecure_TEST_PASSWORD;
assert.ok(password&&process.env.RayatSecure_TEST_OWNER&&process.env.RayatSecure_R3_FIXTURE_OUT);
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
const owner=new Client(),tag=randomBytes(5).toString('hex'),madeLabs=[];
try{await owner.login(process.env.RayatSecure_TEST_OWNER);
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
await writeFile(process.env.RayatSecure_R3_FIXTURE_OUT,JSON.stringify({labId:main.id,sectionIds,questionIds,correctOptions,assetId:preview.id},null,2)+'\n',{mode:0o600});
console.log('One new disposable browser-learning fixture was created; no credentials were written.');
}finally{await owner.logout().catch(()=>{})}
