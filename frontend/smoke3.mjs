import { chromium } from 'playwright';
const routes=[['SuperAdmin','/owner/policy'],['SuperAdmin','/owner/audit'],['SuperAdmin','/admin/users'],['Admin','/library/manage'],['Admin','/admin/categories'],['Admin','/admin/taxonomy'],['Student','/rooms'],['SuperAdmin','/account/sessions'],['Admin','/studio/settings'],['Admin','/admin/achievements']];
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage','--disable-gpu']});
for(const [role,path] of routes){
  const c=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':role}});
  await c.addInitScript(()=>{try{localStorage.setItem('rayat_tours_seen_v1','all');localStorage.setItem('rayat_theme','light')}catch{}});
  const p=await c.newPage(); const errs=[];
  p.on('pageerror',e=>errs.push(e.message.slice(0,80)));
  await p.goto('http://127.0.0.1:5082'+path,{waitUntil:'domcontentloaded',timeout:25000});
  await p.waitForTimeout(9000);  // 9 ثوانٍ — كافٍ للتحميل الأول
  const body=(await p.locator('body').innerText()).replace(/\s+/g,' ').trim();
  const loading=await p.locator('.vg-inline-loading').count();
  const boundary=await p.locator('.vg-recovery').count();
  const h1=await p.locator('h1').first().innerText().catch(()=>'');
  const ok=!loading&&!boundary&&body.length>250;
  console.log(`${ok?'✓':'✗'} ${path.padEnd(24)} len=${String(body.length).padStart(5)} loading=${loading} boundary=${boundary} h1="${h1.slice(0,26)}" ${errs.length?'ERR:'+errs[0]:''}`);
  await c.close();
}
await b.close();
