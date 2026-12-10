import { chromium } from 'playwright';
const routes=[
  ['Admin','/admin/categories'],['Admin','/admin/taxonomy'],['Admin','/admin/achievements'],
  ['Admin','/studio/settings'],['SuperAdmin','/owner/security'],['SuperAdmin','/owner/policy'],
  ['SuperAdmin','/owner/audit'],['SuperAdmin','/owner/backups'],['SuperAdmin','/owner/resources'],
  ['SuperAdmin','/owner/assignments'],['SuperAdmin','/account/sessions'],['SuperAdmin','/account/change-password'],
  ['SuperAdmin','/admin/users'],['Admin','/library/manage'],['Student','/rooms'],
];
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage','--disable-gpu']});
for(const [role,path] of routes){
  const c=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':role}});
  await c.addInitScript(()=>{try{localStorage.setItem('rayat_tours_seen_v1','all');localStorage.setItem('rayat_theme','light')}catch{}});
  const p=await c.newPage(); const errs=[],api=[];
  p.on('pageerror',e=>errs.push(e.message.slice(0,100)));
  p.on('response',r=>{if(r.url().includes('/api/')&&r.status()>=400)api.push(r.status()+' '+r.url().split('/api/')[1].slice(0,40));});
  await p.goto('http://127.0.0.1:5082'+path,{waitUntil:'networkidle',timeout:25000}).catch(()=>{});
  await p.waitForTimeout(1500);
  const body=((await p.locator('body').innerText())||'').trim();
  const boundary=await p.locator('.vg-recovery').count();
  const h1=await p.locator('h1').first().innerText().catch(()=>'');
  const ok = body.length>200 && !boundary;
  console.log(`${ok?'✓':'✗'} ${role.padEnd(10)} ${path.padEnd(28)} len=${String(body.length).padStart(5)} h1="${h1.slice(0,28)}" ${boundary?'BOUNDARY':''} ${api.length?'API:'+api.slice(0,2):''} ${errs.length?'ERR:'+errs[0]:''}`);
  await c.close();
}
await b.close();
