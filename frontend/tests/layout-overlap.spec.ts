import {test,expect} from '@playwright/test';
const samples=[{username:'test_learner',points:36},{username:'aaa',points:18},{username:'bbb',points:5},{username:'ccc',points:3},{username:'ddd',points:1}];
for(const theme of ['dark','light'])for(const width of [320,390,768,1024,1440])test(`catalog starts with leaderboard without intro ${theme} ${width}`,async({page})=>{
 await page.setViewportSize({width,height:900});await page.emulateMedia({reducedMotion:'reduce'});await page.addInitScript(t=>localStorage.setItem('rayat_theme',t),theme);
 await page.route('**/api/**',route=>{const path=new URL(route.request().url()).pathname;if(path==='/api/leaderboard')return route.fulfill({json:samples});if(path==='/api/labs')return route.fulfill({json:{total:1,items:[{id:'lab1',name:'مختبر',description:'تجربة',kind:'Mixed',totalPoints:10,minutes:5}]}});return route.fulfill({status:401,json:{code:'UNAUTHORIZED'}})});
 await page.goto('/labs');await expect(page.locator('.route-ready-overlay')).toHaveCount(0);await expect(page.locator('.top5-entry')).toHaveCount(5);await expect(page.getByText('SECURE PERIMETER')).toHaveCount(0);await expect(page.getByText('اكتشف المختبرات',{exact:true})).toHaveCount(0);await expect(page.locator('.ck-cmdbar-head')).toHaveCount(0);
 const top=(await page.locator('.ck-topglass').boundingBox())!,board=(await page.locator('.top5-board').boundingBox())!,filters=(await page.locator('.ck-cmdbar-row2').boundingBox())!,challenge=(await page.locator('.challenge-promo').boundingBox())!;
 expect(board.y-top.y).toBeLessThan(35);expect(filters.y).toBeGreaterThanOrEqual(board.y+board.height-1);expect(challenge.y).toBeGreaterThanOrEqual(filters.y+filters.height-1);expect(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1)).toBeTruthy();
});
