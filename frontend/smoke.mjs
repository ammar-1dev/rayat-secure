import { chromium } from 'playwright';
const BASE='http://127.0.0.1:5082';
const LAB='59a36c58-bb8e-44bd-be12-29f32a765d1b';
const routes=[
  ['public','/'],['public','/login'],['public','/register'],['public','/policy'],
  ['Student','/student'],['Student','/dashboard'],['Student',`/play/${LAB}`],['Student',`/labs/${LAB}`],
  ['Student','/paths'],['Student','/library'],['Student','/achievements'],['Student','/certificates'],
  ['Student','/profile'],['Student','/notifications'],['Student','/assignments'],['Student','/review/r1'],
  ['Student','/results/r1'],['Student','/room/r1'],['Student','/skills/matrix'],['Student','/skills/recommend'],
  ['Student','/skills/review'],['Student','/roadmap'],['Student','/analytics'],['Student','/reports'],
  ['Admin','/admin'],['Admin','/admin/labs'],['Admin','/admin/users'],['Admin','/admin/categories'],
  ['Admin','/admin/taxonomy'],['Admin','/admin/achievements'],['Admin','/admin/backgrounds'],['Admin','/admin/paths'],
  ['Admin','/admin/reports'],['Admin','/admin/monitoring'],['Admin','/admin/environments'],['Admin','/admin/lab-transfer'],
  ['Admin',`/builder/${LAB}`],['Admin','/studio'],['Admin','/studio/editor'],['Admin','/studio/simulations'],
  ['Admin','/studio/versions'],['Admin','/studio/quality'],['Admin','/studio/maintenance'],['Admin','/studio/settings'],
  ['SuperAdmin','/owner/security'],['SuperAdmin','/owner/policy'],['SuperAdmin','/owner/audit'],
  ['SuperAdmin','/owner/backups'],['SuperAdmin','/owner/resources'],['SuperAdmin','/owner/assignments'],
  ['SuperAdmin','/account/sessions'],['SuperAdmin','/account/change-password'],['SuperAdmin','/admin/users'],
  ['Admin','/assignments/new'],['Admin','/library/manage'],['Student','/rooms'],['Student','/student-groups'],
];
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage','--disable-gpu']});
const rows=[];
for(const [role,path] of routes){
  const c=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':role}});
  await c.addInitScript(()=>{try{localStorage.setItem('rayat_theme','light');localStorage.setItem('rayat_tours_seen_v1','all')}catch{}});
  const p=await c.newPage();
  const errs=[],api404=[];
  p.on('pageerror',e=>errs.push(e.message.slice(0,90)));
  p.on('response',r=>{const u=r.url(); if(u.includes('/api/')&&r.status()>=400) api404.push(r.status()+' '+u.replace('http://127.0.0.1:5082','').slice(0,50));});
  try{
    await p.goto(BASE+path,{waitUntil:'domcontentloaded',timeout:20000});
    await p.waitForTimeout(2200);
    const boundary=await p.locator('.vg-recovery').count();
    const body=((await p.locator('body').innerText())||'').trim();
    const empty = body.length<80;
    const loading=/جار[يى] التحميل|Loading/i.test(body)&&body.length<200;
    rows.push({role,path,boundary,empty,loading,len:body.length,errs:[...new Set(errs)].slice(0,2),api404:[...new Set(api404)].slice(0,3)});
  }catch(e){ rows.push({role,path,timeout:true,err:e.message.slice(0,60)}); }
  await c.close();
}
await b.close();
const bad=rows.filter(r=>r.timeout||r.boundary>0||r.empty||r.loading||r.api404?.length||r.errs?.length);
console.log('═══ النتيجة: '+rows.length+' مساراً — سليم: '+(rows.length-bad.length)+' | مشاكل: '+bad.length);
for(const r of bad) console.log(JSON.stringify(r));
console.log('═══ كل المسارات السليمة:');
console.log(rows.filter(r=>!bad.includes(r)).map(r=>r.path).join(' '));
