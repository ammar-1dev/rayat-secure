import { chromium } from 'playwright';
const routes=[['Admin','/admin/achievements'],['Admin','/studio/settings'],['SuperAdmin','/owner/policy'],['SuperAdmin','/owner/audit'],['SuperAdmin','/admin/users'],['Admin','/library/manage']];
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage','--disable-gpu']});
for(const [role,path] of routes){
  const c=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':role}});
  await c.addInitScript(()=>{try{localStorage.setItem('rayat_tours_seen_v1','all');localStorage.setItem('rayat_theme','light')}catch{}});
  const p=await c.newPage(); const errs=[],api=[];
  p.on('pageerror',e=>errs.push(e.message.slice(0,150)));
  p.on('console',m=>{if(m.type()==='error')errs.push('C:'+m.text().slice(0,150));});
  p.on('response',r=>{if(r.url().includes('/api/')&&r.status()>=400)api.push(r.status()+' '+r.url().split('/api/')[1].slice(0,45));});
  await p.goto('http://127.0.0.1:5082'+path,{waitUntil:'networkidle',timeout:25000}).catch(()=>{});
  await p.waitForTimeout(2000);
  const txt=(await p.locator('body').innerText()).replace(/\s+/g,' ').trim();
  console.log('════════',role,path);
  console.log('  النص:', txt.slice(0,180));
  console.log('  API:', api.slice(0,4), '| ERR:', errs.slice(0,2));
  await c.close();
}
await b.close();
