import {test,expect} from '@playwright/test';
const lab={total:1,items:[{id:'lab1',name:'مختبر فعلي',kind:'Mixed',totalPoints:10,minutes:5}]};
const board=[{username:'aaa',points:18},{username:'bbb',points:5}];
for(const failed of [false,true]) test(`catalog waits for both responses and handles failure=${failed}`,async({page})=>{
 let releaseLabs!:()=>void, releaseBoard!:()=>void;
 const waitLabs=new Promise<void>(r=>releaseLabs=r), waitBoard=new Promise<void>(r=>releaseBoard=r);
 await page.route('**/api/**',async route=>{const path=new URL(route.request().url()).pathname;
  if(path==='/api/labs'){await waitLabs;return route.fulfill({json:lab})}
  if(path==='/api/leaderboard'){await waitBoard;return failed?route.fulfill({status:503,json:{message:'تعذر الاتصال'}}):route.fulfill({json:board})}
  return route.fulfill({status:401,json:{code:'UNAUTHORIZED'}})
 });
 await page.goto('/labs');await expect(page.locator('.catalog-initial-loader')).toBeVisible();
 await expect(page.locator('.ck-shell')).toHaveCount(0); releaseLabs();
 await expect(page.locator('.catalog-initial-loader')).toBeVisible();await expect(page.locator('.ck-shell')).toHaveCount(0);
 releaseBoard();await expect(page.locator('.catalog-initial-loader')).toHaveCount(0);await expect(page.locator('.ck-shell')).toBeVisible();
 await expect(page.getByText('مختبر فعلي',{exact:true})).toBeVisible();
 if(failed){await expect(page.getByText('تعذر تحميل الترتيب حاليًا.',{exact:false})).toBeVisible();await expect(page.getByRole('button',{name:'إعادة المحاولة'})).toBeVisible()}
 else {await expect(page.locator('.top5-entry')).toHaveCount(2);await expect(page.getByText('جارٍ تحميل الترتيب…')).toHaveCount(0);await expect(page.locator('.ck-cards-skeleton')).toHaveCount(0)}
});
