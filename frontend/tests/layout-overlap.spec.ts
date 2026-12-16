import {test,expect} from '@playwright/test';
const samples=[{username:'test_learner',points:36},{username:'aaa',points:18},{username:'bbb',points:5},{username:'ccc',points:3},{username:'ddd',points:1}];
for(const theme of ['dark','light'])for(const width of [320,390,768,1024,1440])test(`catalog heading avoids overlap ${theme} ${width}`,async({page})=>{
 await page.setViewportSize({width,height:900});await page.emulateMedia({reducedMotion:'reduce'});await page.addInitScript(t=>localStorage.setItem('rayat_theme',t),theme);
 await page.route('**/api/**',route=>{const path=new URL(route.request().url()).pathname;if(path==='/api/leaderboard')return route.fulfill({json:samples});if(path==='/api/labs')return route.fulfill({json:{total:1,items:[{id:'lab1',name:'مختبر',description:'تجربة',kind:'Mixed',totalPoints:10,minutes:5}]}});return route.fulfill({status:401,json:{code:'UNAUTHORIZED'}})});
 await page.goto('/labs');await expect(page.locator('.ck-cmd-title h1')).toBeVisible();await page.evaluate(()=>document.fonts.ready);
 const eyebrow=(await page.locator('.ck-cmd-title .ck-eyebrow').boundingBox())!,title=(await page.locator('.ck-cmd-title h1').boundingBox())!,subtitle=(await page.locator('.ck-cmd-title .ck-cmd-sub').boundingBox())!;
 expect(title.y).toBeGreaterThanOrEqual(eyebrow.y+eyebrow.height+7);expect(subtitle.y).toBeGreaterThanOrEqual(title.y+title.height+7);
 const lineHeight=await page.locator('.ck-cmd-title h1').evaluate(el=>({line:parseFloat(getComputedStyle(el).lineHeight),font:parseFloat(getComputedStyle(el).fontSize)}));expect(lineHeight.line/lineHeight.font).toBeGreaterThanOrEqual(1.5);
 expect(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1)).toBeTruthy();await expect(page.locator('.top5-entry')).toHaveCount(5);
});
