import { chromium } from 'playwright';
const b = await chromium.launch({ headless:true, args:['--no-sandbox','--disable-dev-shm-usage','--disable-gpu'] });
const LAB='59a36c58-bb8e-44bd-be12-29f32a765d1b';
const c = await b.newContext({ viewport:{width:1440,height:900}, locale:'ar', extraHTTPHeaders:{'X-Preview-Role':'Student'} });
await c.addInitScript(()=>{try{localStorage.setItem('rayat_theme','light');localStorage.removeItem('rayat_tours_seen_v1')}catch{}});
const p = await c.newPage();
await p.goto(`http://127.0.0.1:5082/play/${LAB}?section=s5`,{waitUntil:'domcontentloaded',timeout:25000});
await p.waitForTimeout(4000);
// ابحث عن أي زر يبدأ الاختبار
const btns = await p.locator('button').allInnerTexts();
console.log('أزرار الصفحة:', btns.filter(x=>x.trim()).slice(0,14).map(x=>x.slice(0,28)));
// اضغط "ابدأ الاختبار" إن وُجد
for (const t of ['ابدأ الاختبار','ابدأ','بدء الاختبار','الاختبار']) {
  const b2 = p.locator(`button:has-text("${t}")`).first();
  if (await b2.count()) { await b2.click({timeout:2000}).catch(()=>{}); console.log('ضغط:', t); await p.waitForTimeout(4000); break; }
}
console.log('بعد المحاولة: tour tip =', await p.locator('.tour-tip').count());
console.log('مفاتيح:', await p.evaluate(()=>[...document.querySelectorAll('[data-tour]')].map(e=>e.dataset.tour)));
await p.screenshot({path:'/home/user/work/exam2.png'});
await c.close(); await b.close();
