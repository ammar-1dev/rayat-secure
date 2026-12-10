import { chromium } from 'playwright';
const LAB='59a36c58-bb8e-44bd-be12-29f32a765d1b';
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage','--disable-gpu']});
const c=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':'Student'}});
await c.addInitScript(()=>{try{localStorage.setItem('rayat_tours_seen_v1','all');localStorage.setItem('rayat_theme','light')}catch{}});
const p=await c.newPage();
// 1) تسجيل الدخول
await p.goto('http://127.0.0.1:5082/login',{waitUntil:'domcontentloaded'});
await p.waitForTimeout(4000);
const inputs=await p.locator('input').count();
console.log('1) صفحة الدخول: حقول =',inputs);
const fields=await p.evaluate(()=>[...document.querySelectorAll('input')].map(i=>({t:i.type,n:i.name||i.placeholder||i.id})));
console.log('   ',JSON.stringify(fields.slice(0,3)));
// املأ وسجّل
const u=p.locator('input[type=text],input[name=username],input[autocomplete=username]').first();
const pw=p.locator('input[type=password]').first();
if(await u.count()&&await pw.count()){ await u.fill('student'); await pw.fill('Passw0rd!2026'); }
const sub=p.locator('button[type=submit],button:has-text("دخول")').first();
if(await sub.count()){ await sub.click().catch(()=>{}); await p.waitForTimeout(5000); }
console.log('2) بعد الدخول:',p.url().replace('http://127.0.0.1:5082',''));
// 3) افتح اللاب
await p.waitForTimeout(3000);
await p.goto('http://127.0.0.1:5082/play/'+LAB,{waitUntil:'domcontentloaded',timeout:30000}).catch(e=>console.log('GOTO:',e.message.slice(0,60)));
await p.waitForTimeout(6000);
const hasTerm=await p.locator('.terminal,input[class*=term],textarea').count();
const secs=await p.locator('button.tree-item').allInnerTexts().catch(()=>[]);
console.log('3) اللاب: أقسام =',secs.length,'| عناصر طرفية =',hasTerm);
// 4) افتح قسم التطبيق العملي
const prac=p.locator('button.tree-item').filter({hasText:'تطبيق عملي'}).first();
if(await prac.count()){ await prac.click(); await p.waitForTimeout(4000);
  const t=await p.locator('input,textarea,.sim-terminal,.terminal').count();
  console.log('4) قسم التطبيق: عناصر إدخال =',t);
  const goal=await p.locator('.sim-goal,.practice-goal,[class*=goal]').count();
  console.log('   عنصر الهدف =',goal);
}
await p.screenshot({path:'/home/user/work/flow-lab.png'});
await c.close(); await b.close();
