import { chromium } from 'playwright';
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage']});
const c=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':'Student'}});
await c.addInitScript(()=>{try{localStorage.setItem('rayat_tours_seen_v1','all')}catch{}});
const p=await c.newPage();
await p.goto('http://127.0.0.1:5082/student',{waitUntil:'domcontentloaded',timeout:30000});
await p.waitForTimeout(8000);
const w=await p.evaluate(()=>({
  overlay: !!document.querySelector('.vg-welcome-overlay'),
  video: !!document.querySelector('.vg-welcome-film video'),
  bar: !!document.querySelector('.vg-welcome-progress'),
  pct: (document.querySelector('.vg-welcome-progress')||{}).getAttribute?.('aria-valuenow')
}));
console.log('الترحيب:',JSON.stringify(w));
if(w.overlay){ await p.screenshot({path:'/home/user/work/welcome-new.png'}); console.log('لقطة ✓'); }
await b.close();
