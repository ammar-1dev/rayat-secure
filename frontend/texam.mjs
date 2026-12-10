import { chromium } from 'playwright';
const b = await chromium.launch({ headless:true, args:['--no-sandbox','--disable-dev-shm-usage','--disable-gpu'] });
const LAB='59a36c58-bb8e-44bd-be12-29f32a765d1b';
const c = await b.newContext({ viewport:{width:1440,height:900}, locale:'ar', extraHTTPHeaders:{'X-Preview-Role':'Student'} });
await c.addInitScript(()=>{try{localStorage.setItem('rayat_theme','light');localStorage.removeItem('rayat_tours_seen_v1')}catch{}});
const p = await c.newPage();
p.on('pageerror', e => console.log('PAGEERR>', String(e).slice(0,200)));
// نحاول الوصول لقسم الاختبار مباشرة
await p.goto(`http://127.0.0.1:5082/play/${LAB}?section=s5`,{waitUntil:'domcontentloaded',timeout:25000});
await p.waitForTimeout(5000);
await p.addStyleTag({content:'*,*::before,*::after{animation-duration:.001s!important;transition-duration:.001s!important}'}).catch(()=>{});
await p.waitForTimeout(600);
console.log('عنوان الصفحة:', (await p.evaluate(()=>document.body.innerText)).slice(0,120).replace(/\n/g,'⋅'));
console.log('tour tip:', await p.locator('.tour-tip').count());
console.log('مفاتيح data-tour:', await p.evaluate(()=>[...document.querySelectorAll('[data-tour]')].map(e=>e.dataset.tour)));
// جرّب فتح الفهرس واختيار الاختبار
const tree = p.locator('.tree-item').last();
if (await tree.count()) {
  await tree.click({timeout:2000}).catch(()=>{});
  await p.waitForTimeout(3000);
  console.log('── بعد اختيار الاختبار:');
  console.log('tour tip:', await p.locator('.tour-tip').count());
  console.log('العنوان:', await p.locator('.tour-title').first().innerText().catch(()=>'—'));
  console.log('المفاتيح:', await p.evaluate(()=>[...document.querySelectorAll('[data-tour]')].map(e=>e.dataset.tour)));
  await p.screenshot({path:'/home/user/work/exam-check.png'});
}
await c.close(); await b.close();
