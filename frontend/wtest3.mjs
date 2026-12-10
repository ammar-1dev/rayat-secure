import { chromium } from 'playwright';
async function run(label, cdpOpts, role='Student'){
  const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage']});
  const c=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':role}});
  await c.addInitScript(()=>{try{localStorage.setItem('rayat_tours_seen_v1','all')}catch{}});
  const p=await c.newPage();
  if(cdpOpts){ const cdp=await c.newCDPSession(p); await cdp.send('Network.enable'); await cdp.send('Network.emulateNetworkConditions',cdpOpts); }
  const prefs=[];
  p.on('request',r=>{ if(r.headers()['x-prefetch'])prefs.push(r.url().split('/api/')[1]?.slice(0,30)); });
  const t0=Date.now();
  await p.goto('http://127.0.0.1:5082/student',{waitUntil:'domcontentloaded',timeout:40000}).catch(()=>{});
  await p.waitForTimeout(12000);
  const load=Date.now()-t0;
  console.log(`${label}: طلبات مسبقة=${prefs.length} ${prefs.length>0?'['+prefs.join(', ')+']':''} | تحميل=${load}ms | أعطال=${await p.locator('.vg-recovery').count()}`);
  await b.close();
}
await run('شبكة عادية', null);
await run('3G (بطيئة)', {offline:false,latency:400,downloadThroughput:180000,uploadThroughput:90000});
