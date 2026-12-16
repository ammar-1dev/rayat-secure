import {test, expect} from '@playwright/test';
const user={id:'u1',username:'tst',fullName:'مستخدم اختبار',role:'Admin',approval:'Approved',active:true,catalog:true,mustChangePassword:false};
test('admin page waits for both initial data requests, then reveals errors without blocking',async({page})=>{
 let releaseStats!:()=>void,releaseAnalytics!:()=>void; const stats=new Promise<void>(r=>releaseStats=r),analytics=new Promise<void>(r=>releaseAnalytics=r);
 await page.route('**/api/**',async route=>{const p=new URL(route.request().url()).pathname;
 if(p==='/api/auth/refresh')return route.fulfill({json:{accessToken:'test',user}});
 if(p.startsWith('/api/auth/page/'))return route.fulfill({json:{}});
 if(p==='/api/manage/stats'){await stats;return route.fulfill({json:{students:9,labs:2,rooms:1}})}
 if(p==='/api/manage/analytics'){await analytics;return route.fulfill({status:503,json:{message:'تعذر تحميل التحليلات'}})}
 return route.fulfill({status:404,json:{message:'غير متاح في الاختبار'}})});
 await page.goto('/admin');await expect(page.locator('.route-ready-overlay')).toBeVisible();
 await page.waitForTimeout(700);await expect(page.locator('.route-ready-overlay')).toBeVisible();releaseStats();
 await page.waitForTimeout(450);await expect(page.locator('.route-ready-overlay')).toBeVisible();releaseAnalytics();
 await expect(page.locator('.route-ready-overlay')).toHaveCount(0);await expect(page.getByRole('heading',{name:'لوحة الإدارة'})).toBeVisible();await expect(page.getByText('تعذر تحميل التحليلات')).toBeVisible();
});
test('library waits for its manually loaded categories and items',async({page})=>{
 let release!:()=>void;const wait=new Promise<void>(r=>release=r);
 await page.route('**/api/**',async route=>{const p=new URL(route.request().url()).pathname;
 if(p==='/api/auth/refresh')return route.fulfill({json:{accessToken:'test',user}});
 if(p.startsWith('/api/auth/page/'))return route.fulfill({json:{}});
 if(p==='/api/library/categories')return route.fulfill({json:[]});
 if(p==='/api/library/items'){await wait;return route.fulfill({json:{total:0,items:[]}})}
 return route.fulfill({status:404,json:{message:'غير متاح في الاختبار'}})});
 await page.goto('/library');await expect(page.locator('.route-ready-overlay')).toBeVisible();await page.waitForTimeout(900);await expect(page.locator('.route-ready-overlay')).toBeVisible();release();
 await expect(page.locator('.route-ready-overlay')).toHaveCount(0);await expect(page.getByRole('heading',{name:'المكتبة',exact:true})).toBeVisible();
});
test('prolonged loading offers an escape without claiming the page is ready',async({page})=>{
 test.setTimeout(45000);let release!:()=>void;const wait=new Promise<void>(r=>release=r);
 await page.route('**/api/**',async route=>{const p=new URL(route.request().url()).pathname;
 if(p==='/api/auth/refresh')return route.fulfill({json:{accessToken:'test',user}});
 if(p.startsWith('/api/auth/page/'))return route.fulfill({json:{}});
 if(p==='/api/manage/stats'){await wait;return route.fulfill({json:{students:1}})}
 if(p==='/api/manage/analytics')return route.fulfill({json:{summary:{},trend:[]}});
 return route.fulfill({status:404,json:{message:'غير متاح في الاختبار'}})});
 await page.goto('/admin');await expect(page.locator('.route-ready-overlay')).toBeVisible();
 const escape=page.getByRole('button',{name:'عرض الصفحة والتحقق من حالة التحميل'});await expect(escape).toBeVisible({timeout:30000});await escape.click();await expect(page.locator('.route-ready-overlay')).toHaveCount(0);await expect(page.locator('.app')).not.toHaveAttribute('inert','');release();
});
