import { chromium } from 'playwright';
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage']});
const c=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':'Student'}});
await c.addInitScript(()=>{try{localStorage.setItem('rayat_tours_seen_v1','all')}catch{}});
const p=await c.newPage();
await p.goto('http://127.0.0.1:5082/login',{waitUntil:'domcontentloaded'});
await p.waitForTimeout(4000);
const ins=p.locator('input');
await ins.nth(0).fill('student.ali'); await ins.nth(1).fill('Passw0rd!2026');
await p.locator('button.login-submit, button[type=submit]').first().click();
await p.waitForTimeout(3000);
const r=await p.evaluate(()=>({
  overlay:!!document.querySelector('.vg-welcome-overlay'),
  bar:!!document.querySelector('.vg-welcome-progress'),
  pct:(document.querySelector('.vg-welcome-progress')||{}).getAttribute?.('aria-valuenow'),
  hint:(document.querySelector('.vg-welcome-hint')||{}).textContent||'',
  video:!!document.querySelector('.vg-welcome-film video')
}));
console.log('الترحيب بعد الدخول:',JSON.stringify(r));
await p.screenshot({path:'/home/user/work/welcome-new.png'});
console.log('لقطة ✓');
await b.close();
