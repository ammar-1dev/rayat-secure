import {test,expect} from '@playwright/test';
const labs=Array.from({length:9},(_,i)=>({id:`lab-${i+1}`,name:`مختبر ${String(i+1).padStart(2,'0')}`,description:'اختبار للترقيم',kind:'Mixed',totalPoints:10,minutes:5}));
async function mock(page:import('@playwright/test').Page,items=labs){
 await page.route('**/api/**',r=>{const u=new URL(r.request().url());if(u.pathname==='/api/leaderboard')return r.fulfill({json:[]});if(u.pathname==='/api/labs'){const search=u.searchParams.get('search')||'',filtered=items.filter(x=>x.name.includes(search)),n=Number(u.searchParams.get('page')||1),size=Number(u.searchParams.get('pageSize')||12);return r.fulfill({json:{total:filtered.length,items:filtered.slice((n-1)*size,n*size)}})}return r.fulfill({status:401,json:{code:'UNAUTHORIZED'}})});
}
for(const width of [390,1440])test(`nine labs: eight then one, correct page selected and back ${width}`,async({page})=>{
 await page.setViewportSize({width,height:900});await page.emulateMedia({reducedMotion:'reduce'});await mock(page);let request:URL|undefined;page.on('request',r=>{if(r.url().includes('/api/labs?'))request=new URL(r.url())});
 await page.goto('/labs');await expect(page.locator('.ck-card')).toHaveCount(8);expect(request?.searchParams.get('pageSize')).toBe('8');await expect(page.getByRole('button',{name:'1',exact:true})).toHaveAttribute('aria-current','page');await expect(page.getByText('مختبر 09',{exact:true})).toHaveCount(0);
 await page.getByRole('button',{name:'2',exact:true}).click();await expect(page).toHaveURL(/page=2/);await expect(page.locator('.ck-card')).toHaveCount(1);await expect(page.getByText('مختبر 09',{exact:true})).toBeVisible();await expect(page.getByRole('button',{name:'2',exact:true})).toHaveAttribute('aria-current','page');await expect(page.getByText('لا توجد مختبرات متاحة الآن')).toHaveCount(0);
 await page.getByRole('button',{name:'السابق',exact:true}).click();await expect(page.locator('.ck-card')).toHaveCount(8);await expect(page.getByRole('button',{name:'1',exact:true})).toHaveAttribute('aria-current','page');expect(await page.evaluate(()=>document.documentElement.scrollWidth-innerWidth)).toBeLessThanOrEqual(1);
});
test('direct second page and filtered results reset to first page',async({page})=>{
 await mock(page);await page.goto('/labs?page=2');await expect(page.locator('.route-ready-overlay')).toHaveCount(0);await expect(page.locator('.ck-card')).toHaveCount(1);await expect(page.getByText('مختبر 09',{exact:true})).toBeVisible();await page.getByPlaceholder('ابحث عن لاب…').fill('مختبر 01');await expect(page.locator('.ck-card')).toHaveCount(1);await expect(page.getByText('مختبر 01',{exact:true})).toBeVisible();await expect(page).not.toHaveURL(/page=2/);
});
test('out of range page offers a way back instead of saying all labs are unavailable',async({page})=>{
 await mock(page);await page.goto('/labs?page=3');await expect(page.getByText('لا توجد مختبرات في هذه الصفحة')).toBeVisible();await page.getByRole('button',{name:'العودة إلى الصفحة الأولى'}).click();await expect(page.locator('.ck-card')).toHaveCount(8);
});
test('page numbers remain reachable after page seven',async({page})=>{
 const rows=Array.from({length:65},(_,i)=>({id:`l${i}`,name:`مختبر ${i+1}`,description:'تجربة',kind:'Mixed',totalPoints:10,minutes:5}));await mock(page,rows);await page.goto('/labs?page=8');await expect(page.locator('.ck-card')).toHaveCount(8);await expect(page.getByRole('button',{name:'8',exact:true})).toHaveAttribute('aria-current','page');await page.getByRole('button',{name:'9',exact:true}).click();await expect(page.locator('.ck-card')).toHaveCount(1);await expect(page.getByRole('button',{name:'9',exact:true})).toHaveAttribute('aria-current','page');
});
