import { chromium } from 'playwright';
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage']});
const ctx=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':'Admin'}});
const p=await ctx.newPage(); const dir='/home/user/work/sim-shots';
await p.addInitScript(()=>{localStorage.setItem('rayat_tours_seen_v1','all');});
await p.goto('http://127.0.0.1:5082/studio/simulations',{waitUntil:'networkidle',timeout:60000});
await p.waitForTimeout(2000);
await p.screenshot({path:dir+'/01-envs.png'});
// التطبيقات
await p.locator('.sim-center-tabs button').nth(1).click(); await p.waitForTimeout(1200);
await p.screenshot({path:dir+'/02-apps.png'});
// الربط والتجربة
await p.locator('.sim-center-tabs button').nth(2).click(); await p.waitForTimeout(1200);
await p.screenshot({path:dir+'/03-test.png'});
// نقل الحزم
await p.locator('.sim-center-tabs button').nth(3).click(); await p.waitForTimeout(1200);
await p.screenshot({path:dir+'/04-transfer.png'});
// إنشاء بيئة مرنة — نافذة المحرر
await p.locator('.sim-center-tabs button').nth(0).click(); await p.waitForTimeout(800);
const btns=await p.locator('.sim-template-buttons button').allTextContents(); console.log('أزرار القوالب:',btns);
await p.locator('.sim-template-buttons button').last().click(); await p.waitForTimeout(2000);
await p.screenshot({path:dir+'/05-editor.png',fullPage:false});
// فتح محرر بيئة موجودة (مرن) لعرض الأوامر
await p.keyboard.press('Escape').catch(()=>{}); await p.waitForTimeout(600);
console.log('OK');
await b.close();
