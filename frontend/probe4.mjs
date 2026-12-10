import { chromium } from 'playwright';
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage','--disable-gpu']});
for(const [role,path] of [['SuperAdmin','/owner/policy'],['SuperAdmin','/admin/users'],['Admin','/library/manage']]){
  const c=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':role}});
  await c.addInitScript(()=>{try{localStorage.setItem('rayat_tours_seen_v1','all');localStorage.setItem('rayat_theme','light')}catch{}});
  const p=await c.newPage(); const reqs=[];
  p.on('request',r=>{ if(r.url().includes('/api/')) reqs.push(r.url().split('/api/')[1].slice(0,50)); });
  p.on('requestfailed',r=>{ if(r.url().includes('/api/')) reqs.push('FAILED '+r.url().split('/api/')[1].slice(0,40)+' '+r.failure()?.errorText); });
  await p.goto('http://127.0.0.1:5082'+path,{waitUntil:'domcontentloaded',timeout:20000});
  await p.waitForTimeout(6000);
  console.log('════',role,path,'→ طلبات API:',JSON.stringify([...new Set(reqs)].slice(0,8)));
  await c.close();
}
await b.close();
