import { chromium } from 'playwright';
const routes=[['Student','/results/r1'],['Student','/skills/recommend'],['Admin','/studio'],['Student','/dashboard'],['Admin','/assignments/new']];
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage','--disable-gpu']});
for(const [role,path] of routes){
  const c=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':role}});
  await c.addInitScript(()=>{try{localStorage.setItem('rayat_tours_seen_v1','all');localStorage.setItem('rayat_theme','light')}catch{}});
  const p=await c.newPage(); const errs=[];
  p.on('console',m=>{if(m.type()==='error'){const t=m.text(); if(/TypeError|Cannot|undefined is not/.test(t))errs.push(t.replace(/\n/g,' | ').slice(0,280));}});
  p.on('pageerror',e=>errs.push('PE:'+e.message.slice(0,150)));
  await p.goto('http://127.0.0.1:5082'+path,{waitUntil:'domcontentloaded',timeout:25000});
  await p.waitForTimeout(9000);
  const txt=(await p.locator('body').innerText()).replace(/\s+/g,' ').trim();
  console.log('════',role,path);
  console.log('  نص:',txt.slice(0,140));
  if(errs.length)console.log('  ERR:',errs[0]);
  await c.close();
}
await b.close();
