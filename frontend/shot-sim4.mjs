import { chromium } from 'playwright';
const b=await chromium.launch({headless:true,args:['--no-sandbox','--disable-dev-shm-usage']});
const ctx=await b.newContext({viewport:{width:1440,height:900},locale:'ar',extraHTTPHeaders:{'X-Preview-Role':'Admin'}});
const p=await ctx.newPage(); const dir='/home/user/work/sim-shots';
await p.addInitScript(()=>{try{localStorage.setItem('rayat_tours_seen_v1',JSON.stringify({sim_center:'2020-01-01',sim_editor:'2020-01-01',sim_tabs:'2020-01-01',sim_hero:'2020-01-01',studio:'2020-01-01',student:'2020-01-01',welcome:'2020-01-01'}));}catch(e){}});
await p.goto('http://127.0.0.1:5082/studio/simulations',{waitUntil:'networkidle',timeout:60000});
await p.waitForTimeout(2200);
// إن ظهرت الجولة، اضغط Escape
await p.keyboard.press('Escape').catch(()=>{}); await p.waitForTimeout(600);
await p.screenshot({path:dir+'/01-envs.png'});
await p.locator('.sim-center-tabs button').nth(1).click(); await p.waitForTimeout(1000);
await p.screenshot({path:dir+'/02-apps.png'});
await p.locator('.sim-center-tabs button').nth(2).click(); await p.waitForTimeout(1200);
await p.screenshot({path:dir+'/03-test.png'});
await p.locator('.sim-center-tabs button').nth(3).click(); await p.waitForTimeout(1000);
await p.screenshot({path:dir+'/04-transfer.png'});
console.log('done');
await b.close();
