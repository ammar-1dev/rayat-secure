import { chromium } from 'playwright';
const BASE='http://127.0.0.1:5082', LAB='59a36c58-bb8e-44bd-be12-29f32a765d1b';
const routes=[
 ['public','/'],['public','/login'],['public','/register'],['public','/policy'],
 ['Student','/student'],['Student','/dashboard'],['Student',`/play/${LAB}`],['Student',`/labs/${LAB}`],
 ['Student','/paths'],['Student','/library'],['Student','/achievements'],['Student','/certificates'],
 ['Student','/profile'],['Student','/notifications'],['Student','/assignments'],['Student','/review/r1'],
 ['Student','/results/r1'],['Student','/room/r1'],['Student','/skills/matrix'],['Student','/skills/recommend'],
 ['Student','/skills/review'],['Student','/roadmap'],['Student','/analytics'],['Student','/reports'],
 ['Student','/rooms'],['Student','/student-groups'],
 ['Admin','/admin'],['Admin','/admin/labs'],['Admin','/admin/users'],['Admin','/admin/categories'],
 ['Admin','/admin/taxonomy'],['Admin','/admin/achievements'],['Admin','/admin/backgrounds'],['Admin','/admin/paths'],
 ['Admin','/admin/reports'],['Admin','/admin/monitoring'],['Admin','/admin/environments'],['Admin','/admin/lab-transfer'],
 ['Admin',`/builder/${LAB}`],['Admin','/studio'],['Admin','/studio/editor'],['Admin','/studio/simulations'],
 ['Admin','/studio/versions'],['Admin','/studio/quality'],['Admin','/studio/maintenance'],['Admin','/studio/settings'],
 ['Doctor','/assignments/new'],['Doctor','/assignments'],['Admin','/library/manage'],
 ['SuperAdmin','/owner/security'],['SuperAdmin','/owner/policy'],['SuperAdmin','/owner/audit'],
 ['SuperAdmin','/owner/backups'],['SuperAdmin','/owner/resources'],['SuperAdmin','/owner/assignments'],
 ['SuperAdmin','/account/sessions'],['SuperAdmin','/account/change-password'],
];
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage','--disable-gpu']});
const rows=[];
for(const [role,path] of routes){
  const c=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':role}});
  await c.addInitScript(()=>{try{localStorage.setItem('rayat_tours_seen_v1','all');localStorage.setItem('rayat_theme','light')}catch{}});
  const p=await c.newPage(); const errs=[];
  p.on('pageerror',e=>errs.push(e.message.slice(0,80)));
  let ok=false,detail='';
  try{ await p.goto(BASE+path,{waitUntil:'domcontentloaded',timeout:25000}); }catch(e){ detail='GOTO-TIMEOUT'; }
  // انتظر حتى تختفي شاشة التحميل أو تنتهي المهلة
  for(let i=0;i<18;i++){
    await p.waitForTimeout(1000);
    const loading=await p.locator('.vg-inline-loading').count();
    const boundary=await p.locator('.vg-recovery').count();
    if(boundary){ detail='BOUNDARY'; break; }
    if(!loading && i>=3){ 
      const len=((await p.locator('body').innerText().catch(()=>''))||'').trim().length;
      if(len>250){ ok=true; } else { detail='EMPTY('+len+')'; }
      break;
    }
  }
  if(!ok && !detail) detail='STUCK-LOADING';
  if(errs.length) detail+=' ERR:'+errs[0];
  rows.push({role,path,ok,detail});
  await c.close();
}
await b.close();
const bad=rows.filter(r=>!r.ok);
console.log('═══ '+rows.length+' مساراً | سليم: '+(rows.length-bad.length)+' | مشاكل: '+bad.length);
bad.forEach(r=>console.log('  ✗ '+r.role.padEnd(10)+r.path.padEnd(26)+r.detail));
