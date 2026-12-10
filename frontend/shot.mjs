import { chromium } from 'playwright';
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage']});
const p=await (await b.newContext({viewport:{width:900,height:1200},locale:'ar'})).newPage();
await p.goto('file:///home/user/work/dalil-html-17.3.4.html',{waitUntil:'load',timeout:60000});
await p.evaluate(()=>document.fonts.ready); await p.waitForTimeout(1000);
// اذهب لقسم الإصلاحات
const el=p.locator('h1:has-text("إصلاحات 17.3.3")').first();
await el.scrollIntoViewIfNeeded().catch(()=>{});
await p.waitForTimeout(800);
await p.screenshot({path:'/home/user/work/fix-section.png'});
console.log('✓ لقطة');
await b.close();
