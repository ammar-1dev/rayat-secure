import { chromium } from 'playwright';
const LAB='59a36c58-bb8e-44bd-be12-29f32a765d1b';
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage','--disable-gpu']});
const c=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':'Student'}});
await c.addInitScript(()=>{try{localStorage.setItem('rayat_tours_seen_v1','all');localStorage.setItem('rayat_theme','light')}catch{}});
const p=await c.newPage(); const errs=[];
p.on('pageerror',e=>errs.push(e.message.slice(0,100)));
await p.goto('http://127.0.0.1:5082/play/'+LAB,{waitUntil:'domcontentloaded',timeout:30000});
await p.waitForTimeout(6000);
const secs=await p.locator('button.tree-item').allInnerTexts().catch(()=>[]);
console.log('1) الأقسام:',secs.join(' | '));
// القسم العملي
const toc=p.locator('button:has-text("الفهرس")').first();
if(await toc.count()){ await toc.click(); await p.waitForTimeout(1200); }
const prac=p.locator('button.tree-item').filter({hasText:'تطبيق عملي'}).first();
if(await prac.count()){
  await prac.click({timeout:8000}).catch(e=>console.log('CLICK:',e.message.slice(0,50))); await p.waitForTimeout(5000);
  const sim=await p.evaluate(()=>({
    inputs:[...document.querySelectorAll('input,textarea')].filter(i=>i.offsetParent!==null).map(i=>i.className||i.type).slice(0,5),
    term:document.querySelectorAll('[class*=terminal],[class*=sim-]').length,
    goal:(document.querySelector('[class*=goal]')||{}).innerText||'',
    txt:document.body.innerText.replace(/\s+/g,' ').slice(200,420)
  }));
  console.log('2) قسم عملي: عناصر إدخال =',sim.inputs.length,'| مكونات محاكاة =',sim.term,'| هدف:',sim.goal.slice(0,40));
  console.log('   المحتوى:',sim.txt.slice(0,150));
}
console.log('ERR:',errs.slice(0,2));
await p.screenshot({path:'/home/user/work/flow-practical.png'});
await b.close();
