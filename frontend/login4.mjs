import { chromium } from 'playwright';
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage','--disable-gpu']});
const c=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':'Student'}});
const p=await c.newPage();
await p.goto('http://127.0.0.1:5082/login',{waitUntil:'domcontentloaded'});
await p.waitForTimeout(4000);
await p.locator('button:has-text("ادخل مساحتك")').first().click();
await p.waitForTimeout(4000);
const info=await p.evaluate(()=>({
  url:location.pathname,
  inputs:[...document.querySelectorAll('input,select,textarea')].map(i=>({tag:i.tagName,type:i.type,name:i.name,vis:i.offsetParent!==null})),
  txt:document.body.innerText.replace(/\s+/g,' ').slice(150,400)
}));
console.log('URL:',info.url);
console.log('حقول:',JSON.stringify(info.inputs));
console.log('نص:',info.txt);
await p.screenshot({path:'/home/user/work/login-step2.png',fullPage:true});
await b.close();
