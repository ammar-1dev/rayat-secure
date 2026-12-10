import { chromium } from 'playwright';
const routes=[['Doctor','/assignments/new'],['Admin','/analytics'],['Admin','/reports'],['Admin','/student-groups'],['Student','/rooms']];
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage','--disable-gpu']});
for(const [role,path] of routes){
  const c=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':role}});
  await c.addInitScript(()=>{try{localStorage.setItem('rayat_tours_seen_v1','all');localStorage.setItem('rayat_theme','light')}catch{}});
  const p=await c.newPage();
  await p.goto('http://127.0.0.1:5082'+path,{waitUntil:'domcontentloaded',timeout:25000});
  await p.waitForTimeout(9000);
  const txt=(await p.locator('body').innerText()).replace(/\s+/g,' ').trim();
  const forbidden=/الوصول غير مسموح|غير موجودة|تعذّر عرض/.test(txt);
  console.log(`${forbidden?'✗':'✓'} ${role.padEnd(8)} ${path.padEnd(20)} len=${txt.length} ${forbidden?txt.slice(80,160):''}`);
  await c.close();
}
await b.close();
