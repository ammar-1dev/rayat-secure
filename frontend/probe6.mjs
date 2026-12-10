import { chromium } from 'playwright';
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage','--disable-gpu']});
const c=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':'Admin'}});
await c.addInitScript(()=>{try{localStorage.setItem('rayat_tours_seen_v1','all');localStorage.setItem('rayat_theme','light')}catch{}});
const p=await c.newPage();
p.on('console',m=>{if(m.type()==='error'){const t=m.text(); if(t.includes('TypeError')||t.includes('at ')) console.log('ERR:',t.replace(/\n/g,' | ').slice(0,300));}});
await p.goto('http://127.0.0.1:5082/library/manage',{waitUntil:'domcontentloaded',timeout:25000});
await p.waitForTimeout(8000);
await c.close(); await b.close();
