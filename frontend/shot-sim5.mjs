import { chromium } from 'playwright';
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage']});
const ctx=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':'Admin'}});
const p=await ctx.newPage(); const dir='/home/user/work/sim-shots';
await p.addInitScript(()=>{try{localStorage.setItem('rayat_tours_seen_v1',JSON.stringify({sim_center:'2020-01-01',sim_editor:'2020-01-01',sim_tabs:'2020-01-01',sim_hero:'2020-01-01',studio:'2020-01-01',student:'2020-01-01',welcome:'2020-01-01'}));}catch(e){}});
await p.goto('http://127.0.0.1:5082/studio/simulations',{waitUntil:'networkidle',timeout:60000});
await p.waitForTimeout(1800);
await p.locator('.sim-center-tabs button').nth(2).click(); await p.waitForTimeout(1500);
// اضغط زر "معاينة" إن وُجد
const prev=p.locator('button:has-text("معاينة")');
console.log('أزرار معاينة:',await prev.count());
if(await prev.count()){await prev.first().click();await p.waitForTimeout(4000);}
await p.screenshot({path:dir+'/05-preview.png'});
// اكتب أمراً في الطرفية
const term=p.locator('textarea').first();
if(await term.count()){await term.fill('help');await term.press('Enter');await p.waitForTimeout(1500);await p.screenshot({path:dir+'/06-terminal.png'});}
console.log('done', p.url());
await b.close();
