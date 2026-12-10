import { chromium } from 'playwright';
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage']});
const ctx=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':'Admin'}});
const p=await ctx.newPage(); const dir='/home/user/work/sim-shots';
await p.goto('http://127.0.0.1:5082/studio/simulations',{waitUntil:'networkidle',timeout:60000});
await p.waitForTimeout(1500);
// تخطي الجولة إن ظهرت
for(let i=0;i<3;i++){const skip=p.locator('button:has-text("تخطي")');if(await skip.count()){await skip.first().click({force:true}).catch(()=>{});await p.waitForTimeout(500);}else break;}
await p.waitForTimeout(800);
await p.screenshot({path:dir+'/01-envs.png'});
await p.locator('.sim-center-tabs button').nth(1).click(); await p.waitForTimeout(1000);
await p.screenshot({path:dir+'/02-apps.png'});
await p.locator('.sim-center-tabs button').nth(2).click(); await p.waitForTimeout(1000);
await p.screenshot({path:dir+'/03-test.png'});
await p.locator('.sim-center-tabs button').nth(3).click(); await p.waitForTimeout(1000);
await p.screenshot({path:dir+'/04-transfer.png'});
console.log('done');
await b.close();
