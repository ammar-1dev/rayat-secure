import { chromium } from 'playwright';
const b = await chromium.launch({ headless:true, args:['--no-sandbox','--disable-dev-shm-usage','--disable-gpu'] });
const LAB='59a36c58-bb8e-44bd-be12-29f32a765d1b';
const c = await b.newContext({ viewport:{width:1440,height:900}, locale:'ar', extraHTTPHeaders:{'X-Preview-Role':'Student'} });
await c.addInitScript(()=>{try{localStorage.setItem('rayat_theme','light');localStorage.removeItem('rayat_tours_seen_v1')}catch{}});
const p = await c.newPage();
await p.goto(`http://127.0.0.1:5082/play/${LAB}`,{waitUntil:'domcontentloaded',timeout:30000});
await p.waitForTimeout(4500);
// اقبل جولة play: اضغط "التالي" 3 مرات ثم أنهاها
for (let i=0;i<5;i++){ const n=p.locator('.tour-tip button:has-text("التالي"), .tour-tip button:has-text("إنهاء")').first(); if(await n.count()){ await n.click().catch(()=>{}); await p.waitForTimeout(600);} else break; }
await p.waitForTimeout(800);
// افتح قسم الاختبار
const toc = p.locator('button:has-text("الفهرس")').first(); if (await toc.count()) { await toc.click().catch(()=>{}); await p.waitForTimeout(1000); }
await p.locator('button.tree-item').filter({hasText:'الاختبار الختامي'}).first().click();
await p.waitForTimeout(2500);
console.log('قبل البدء — مفاتيح:', await p.evaluate(()=>[...document.querySelectorAll('[data-tour]')].map(e=>e.dataset.tour)));
const start = p.locator('button:has-text("بدء الاختبار")').first();
console.log('زر بدء الاختبار:', await start.count());
if (await start.count()) {
  await start.click({timeout:6000}); await p.waitForTimeout(4000);
  const keys = await p.evaluate(()=>[...document.querySelectorAll('[data-tour]')].map(e=>e.dataset.tour));
  console.log('بعد البدء ✓ مفاتيح:', keys);
  console.log('بيانات الجولة:', await p.evaluate(()=>{const t=document.querySelector('[data-tour-active],.tour-tip'); const h=document.querySelector('.tour-tip h4,.tour-tip h3,.tour-tip strong'); return {tip:!!t, title:h?h.textContent:''}}));
  // التقط 3 خطوات الجولة
  for (let s=1;s<=3;s++){
    const t = p.locator('.tour-tip').first();
    const txt = await t.innerText().catch(()=>'—');
    console.log(`خطوة ${s}:`, txt.replace(/\n/g,' / ').slice(0,110));
    await p.screenshot({path:`/home/user/work/exam-step${s}.png`});
    const nx = p.locator('.tour-tip button:has-text("التالي"), .tour-tip button:has-text("إنهاء"), .tour-tip button:has-text("تم")').first();
    if (await nx.count()) { await nx.click().catch(()=>{}); await p.waitForTimeout(1200); } else break;
  }
  console.log('بعد الجولة — الأسئلة:', await p.locator('.question').count(), '| خريطة الأسئلة:', await p.locator('.exam-question-map').count());
}
await c.close(); await b.close();
