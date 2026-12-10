import { chromium } from 'playwright';
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage','--disable-gpu']});
const c=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':'Student'}});
await c.addInitScript(()=>{try{localStorage.setItem('rayat_tours_seen_v1','all')}catch{}});
const p=await c.newPage(); const errs=[];
p.on('console',m=>{if(m.type()==='error')errs.push(m.text().slice(0,120));});
p.on('response',r=>{if(r.url().includes('/api/auth/login'))console.log('  LOGIN API →',r.status());});
await p.goto('http://127.0.0.1:5082/login',{waitUntil:'domcontentloaded'});
await p.waitForTimeout(4500);
// اضغط زر الدخول الرئيسي
const enter=p.locator('button:has-text("ادخل مساحتك")').first();
console.log('زر ادخل مساحتك:',await enter.count());
if(await enter.count()){await enter.click(); await p.waitForTimeout(2500);}
// الآن املأ الحقول
await p.locator('input[type=text]').first().fill('student',{timeout:8000});
await p.locator('input[type=password]').first().fill('Passw0rd!2026');
console.log('املأنا الحقول ✓');
const sub=p.locator('button[type=submit]').first();
console.log('زر submit:',await sub.count(), await sub.innerText().catch(()=>''));
await sub.click().catch(e=>console.log('CLICK:',e.message.slice(0,60)));
await p.waitForTimeout(7000);
console.log('URL بعد الدخول:',p.url().replace('http://127.0.0.1:5082',''));
const txt=(await p.locator('body').innerText()).replace(/\s+/g,' ').trim();
console.log('نص:',txt.slice(60,240));
if(errs.length)console.log('ERR:',errs.slice(0,2));
await p.screenshot({path:'/home/user/work/login-after.png'});
await b.close();
