import {test,expect} from '@playwright/test';
const routes=[['/','.cl'],['/labs','.ck-shell'],['/login','.auth-form'],['/register','.formal-register-form']] as const;
for(const width of [390,1440]) for(const [path,ready] of routes)test(`same typography in both themes ${path} ${width}`,async({page})=>{
 await page.setViewportSize({width,height:900});await page.emulateMedia({reducedMotion:'reduce'});
 await page.route('**/api/**',r=>{const p=new URL(r.request().url()).pathname;if(p==='/api/leaderboard')return r.fulfill({json:['aaa','bbb','ccc','ddd','eee'].map((username,i)=>({username,points:5-i}))});if(p==='/api/labs')return r.fulfill({json:{total:1,items:[{id:'lab1',name:'مختبر',kind:'Mixed',totalPoints:10,minutes:5}]}});return r.fulfill({status:404,json:{}})});
 await page.goto(path);await expect(page.locator(ready).first()).toBeVisible();await expect(page.locator('.route-ready-overlay')).toHaveCount(0);await page.evaluate(()=>document.fonts.ready);
 const diffs=await page.evaluate(()=>{const root=document.documentElement,app=document.querySelector('.app');const set=(t:string)=>{root.dataset.theme=t;for(const node of [root,document.body]){node.classList.toggle('light-theme',t==='light');node.classList.toggle('dark-theme',t==='dark')}app?.classList.toggle('light',t==='light');app?.classList.toggle('dark',t==='dark')};const props=['fontFamily','fontSize','fontWeight','lineHeight','letterSpacing'] as const;
 const nodes=[...document.querySelectorAll<HTMLElement>('.app *')].filter(el=>(el.children.length===0&&!!el.textContent?.trim()||el.matches('input,select,textarea'))&&el.getClientRects().length>0);
 set('dark');const dark=nodes.map(el=>props.map(k=>getComputedStyle(el)[k]));set('light');return nodes.flatMap((el,i)=>{const c=getComputedStyle(el);const changed=props.filter((k,j)=>c[k]!==dark[i][j]);return changed.length?[`${el.tagName}.${el.className}: ${changed.map(k=>`${k} ${dark[i][props.indexOf(k)]} / ${c[k]}`).join(', ')}`]:[]})});expect(diffs).toEqual([]);
});
