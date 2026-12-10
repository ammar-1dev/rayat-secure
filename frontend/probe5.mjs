import { chromium } from 'playwright';
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage','--disable-gpu']});
const c=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':'SuperAdmin'}});
await c.addInitScript(()=>{try{localStorage.setItem('rayat_tours_seen_v1','all');localStorage.setItem('rayat_theme','light')}catch{}});
const p=await c.newPage();
// سجّل كل استجابات policy
p.on('response',async r=>{ if(r.url().includes('/api/policy')){ try{ const t=await r.text(); console.log('RESP',r.status(),r.url().split('/api/')[1],t.slice(0,80)); }catch(e){} } });
p.on('requestfailed',r=>{if(r.url().includes('/api/policy'))console.log('FAILED',r.url().split('/api/')[1],r.failure()?.errorText);});
await p.goto('http://127.0.0.1:5082/owner/policy',{waitUntil:'domcontentloaded',timeout:20000});
await p.waitForTimeout(8000);
// افحص حالة الشبكة داخل الصفحة
const st=await p.evaluate(()=>document.querySelector('.vg-inline-loading')?'LOADING':'NOT-LOADING');
console.log('الحالة:',st);
// جرّب إعادة التحميل بالضغط على زر إن وُجد
const btns=await p.locator('button').allInnerTexts().catch(()=>[]);
console.log('أزرار:',btns.slice(0,8));
// انتظر أطول
await p.waitForTimeout(10000);
const st2=await p.evaluate(()=>document.querySelector('.vg-inline-loading')?'LOADING':'NOT-LOADING');
console.log('بعد 18 ثانية:',st2,(await p.locator('body').innerText()).replace(/\s+/g,' ').slice(120,300));
await c.close(); await b.close();
