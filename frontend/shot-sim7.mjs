import { chromium } from 'playwright';
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage']});
const ctx=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':'Admin'}});
const p=await ctx.newPage(); const dir='/home/user/work/sim-shots';
await p.addInitScript(()=>{try{localStorage.setItem('rayat_tours_seen_v1',JSON.stringify({simulation:'2020-01-01'}));}catch(e){}});
await p.goto('http://127.0.0.1:5082/studio/simulations',{waitUntil:'networkidle',timeout:60000});
await p.waitForTimeout(1800);
await p.locator('.sim-center-tabs button').nth(2).click(); await p.waitForTimeout(1600);
await p.evaluate(()=>window.scrollTo(0,document.body.scrollHeight)); await p.waitForTimeout(900);
await p.screenshot({path:dir+'/03c-test-clean.png'});
const open=p.locator('button:has-text("افتح اللاب")');
console.log('زر الفتح:',await open.count());
if(await open.count()){await open.first().click();await p.waitForTimeout(4500);
  await p.screenshot({path:dir+'/05-preview.png'});
  const term=p.locator('textarea').first();
  if(await term.count()){await term.fill('help');await term.press('Enter');await p.waitForTimeout(1800);await p.screenshot({path:dir+'/06-terminal.png'});}
}
console.log('done');
await b.close();
