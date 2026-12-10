import { chromium } from 'playwright';
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage','--disable-gpu']});
const c=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':'Student'}});
const p=await c.newPage();
await p.goto('http://127.0.0.1:5082/login',{waitUntil:'domcontentloaded'});
await p.waitForTimeout(4000);
await p.locator('button:has-text("ادخل مساحتك")').first().click();
await p.waitForTimeout(2500);
const f=await p.evaluate(()=>{
  const form=document.querySelector('form'); if(!form)return 'NO FORM';
  return {html:form.outerHTML.slice(0,700), btns:[...form.querySelectorAll('button')].map(b=>({t:(b.textContent||'').trim().slice(0,30),type:b.type,cls:b.className.slice(0,40)}))};
});
console.log(JSON.stringify(f,null,1).slice(0,1100));
await b.close();
