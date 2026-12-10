import { chromium } from 'playwright';
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage']});
const c=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':'Student'}});
await c.addInitScript(()=>{try{localStorage.setItem('rayat_tours_seen_v1','all')}catch{}});
const p=await c.newPage();
// أبطئ تحميل الفيديو فقط لرؤية الشريط
await p.route('**/welcome-orbit-silent.mp4', async r=>{ await new Promise(x=>setTimeout(x,3500)); await r.continue(); });
await p.goto('http://127.0.0.1:5082/login',{waitUntil:'domcontentloaded'});
await p.waitForTimeout(3500);
const ins=p.locator('input');
await ins.nth(0).fill('student.ali'); await ins.nth(1).fill('Passw0rd!2026');
await p.locator('button.login-submit, button[type=submit]').first().click();
await p.waitForTimeout(2500);
const r=await p.evaluate(()=>({bar:!!document.querySelector('.vg-welcome-progress'),hint:(document.querySelector('.vg-welcome-hint')||{}).textContent||'',loader:!!document.querySelector('.vg-welcome-loading')}));
console.log('أثناء التحميل:',JSON.stringify(r));
await p.screenshot({path:'/home/user/work/welcome-loading.png'});
console.log('✓ لقطة التحميل');
await b.close();
