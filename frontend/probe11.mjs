import { chromium } from 'playwright';
const routes=[['Student','/dashboard'],['Student','/room/r1'],['Student','/analytics'],['Student','/reports'],['Student','/student-groups'],['Admin','/analytics'],['Admin','/reports'],['Admin','/student-groups']];
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage','--disable-gpu']});
for(const [role,path] of routes){
  const c=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':role}});
  await c.addInitScript(()=>{try{localStorage.setItem('rayat_tours_seen_v1','all');localStorage.setItem('rayat_theme','light')}catch{}});
  const p=await c.newPage();
  await p.goto('http://127.0.0.1:5082'+path,{waitUntil:'domcontentloaded',timeout:25000});
  await p.waitForTimeout(6000);
  const txt=(await p.locator('body').innerText()).replace(/\s+/g,' ').trim();
  let verdict='?';
  if(/الصفحة غير موجودة/.test(txt)) verdict='404 مقصود';
  else if(/الوصول غير مسموح/.test(txt)) verdict='حجب دور مقصود';
  else if(txt.length>250) verdict='يعمل ✓';
  console.log(`${role.padEnd(8)} ${path.padEnd(18)} → ${verdict}`);
  await c.close();
}
await b.close();
