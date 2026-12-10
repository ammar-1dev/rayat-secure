import { chromium } from 'playwright';
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage']});
const c=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':'Student'}});
await c.addInitScript(()=>{try{localStorage.setItem('rayat_tours_seen_v1','all')}catch{}});
const p=await c.newPage();
let api=0, bytes=0;
p.on('response',async r=>{ if(r.url().includes('/api/')){ api++; try{ bytes+=(await r.body()).length; }catch{} } });
await p.goto('http://127.0.0.1:5082/student',{waitUntil:'domcontentloaded',timeout:30000});
await p.waitForTimeout(3000);
const at3s={api,bytes};
await p.waitForTimeout(15000);
console.log(`حتى 3s: ${at3s.api} طلب API، ${(at3s.bytes/1024).toFixed(0)}KB`);
console.log(`حتى 18s: ${api} طلب، ${(bytes/1024).toFixed(0)}KB (الفرق: ${api-at3s.api} طلب)`);
// قياس أداء الرسم
const perf=await p.evaluate(()=>{const n=performance.getEntriesByType('navigation')[0];return {dom:n?Math.round(n.domContentLoadedEventEnd):0,load:n?Math.round(n.loadEventEnd):0};});
console.log('DOM:',perf.dom+'ms | load:',perf.load+'ms');
await b.close();
