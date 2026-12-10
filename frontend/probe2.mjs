import { chromium } from 'playwright';
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage','--disable-gpu']});
for (const [role,path] of [['SuperAdmin','/owner/security'],['Admin','/admin/categories'],['Student','/rooms']]){
  const c=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':role}});
  await c.addInitScript(()=>{try{localStorage.setItem('rayat_tours_seen_v1','all');localStorage.setItem('rayat_theme','light')}catch{}});
  const p=await c.newPage(); const errs=[];
  p.on('pageerror',e=>errs.push(e.message.slice(0,120)));
  p.on('console',m=>{if(m.type()==='error')errs.push('C:'+m.text().slice(0,120));});
  await p.goto('http://127.0.0.1:5082'+path,{waitUntil:'domcontentloaded',timeout:20000});
  await p.waitForTimeout(2500);
  const html=await p.evaluate(()=>{const r=document.querySelector('#root');return {root:r?r.innerHTML.slice(0,200):'NO ROOT', body:document.body.innerText.slice(0,100)}});
  console.log('════',role,path);
  console.log('  root:',html.root.replace(/\n/g,' ').slice(0,150));
  console.log('  body:',JSON.stringify(html.body));
  console.log('  errors:',errs.slice(0,2));
  await c.close();
}
await b.close();
