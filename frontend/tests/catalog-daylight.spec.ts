import {test,expect} from '@playwright/test';
for(const theme of ['light','dark'])for(const width of [320,390,768,1440])test(`catalog day styling stays isolated ${theme} ${width}`,async({page})=>{
 await page.setViewportSize({width,height:900});await page.emulateMedia({reducedMotion:'reduce'});await page.addInitScript(t=>localStorage.setItem('rayat_theme',t),theme);
 await page.route('**/api/**',r=>{const p=new URL(r.request().url()).pathname;if(p==='/api/leaderboard')return r.fulfill({json:['aaa','bbb','ccc','ddd','eee'].map((username,i)=>({username,points:5-i}))});if(p==='/api/labs')return r.fulfill({json:{total:1,items:[{id:'lab1',name:'مختبر آمن',kind:'Mixed',totalPoints:10,minutes:5}]}});return r.fulfill({status:404,json:{}})});
 await page.goto('/labs');await expect(page.locator('.route-ready-overlay')).toHaveCount(0);await page.evaluate(()=>document.fonts.ready);await expect(page.locator('.top5-entry')).toHaveCount(5);
 const result=await page.evaluate(()=>{const board=document.querySelector('.top5-board')!;const info=()=>({background:getComputedStyle(board).background,shadow:getComputedStyle(board).boxShadow});const applied=info();const tag=document.querySelector<HTMLStyleElement>('style[data-vite-dev-id*="catalog-daylight.css"]');if(!tag?.sheet)throw Error('daylight stylesheet not found');tag.sheet.disabled=true;const without=info();tag.sheet.disabled=false;return {applied,without,overflow:document.documentElement.scrollWidth-innerWidth}});
 expect(result.overflow).toBeLessThanOrEqual(1);
 if(theme==='dark')expect(result.applied).toEqual(result.without);else{expect(result.applied.shadow).not.toEqual(result.without.shadow)}
});
