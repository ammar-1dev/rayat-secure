import { chromium } from 'playwright';
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage','--disable-gpu']});
const c=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':'Student'}});
const p=await c.newPage();
await p.goto('http://127.0.0.1:5082/login',{waitUntil:'domcontentloaded'});
await p.waitForTimeout(6000);
const info=await p.evaluate(()=>({
  inputs:[...document.querySelectorAll('input')].map(i=>({type:i.type,name:i.name,ph:i.placeholder,vis:i.offsetParent!==null})),
  btns:[...document.querySelectorAll('button')].map(b=>(b.textContent||'').trim().slice(0,25)).filter(Boolean).slice(0,8),
  url:location.pathname, txt:document.body.innerText.replace(/\s+/g,' ').slice(0,150)
}));
console.log(JSON.stringify(info,null,1).slice(0,900));
await p.screenshot({path:'/home/user/work/login.png'});
await b.close();
