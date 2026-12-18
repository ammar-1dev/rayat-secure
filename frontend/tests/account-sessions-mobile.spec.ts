import {test,expect} from '@playwright/test';
for(const theme of ['light','dark'])test(`mobile sessions list, reauthentication and revoke ${theme}`,async({page})=>{
 await page.setViewportSize({width:390,height:844});await page.addInitScript(t=>{localStorage.setItem('rayat_theme',t);localStorage.setItem('rayat_tours_seen_v1',JSON.stringify({profile:'seen',student:'seen'}))},theme);
 let rows=[{family:'11111111-1111-4111-8111-111111111111',current:true,lastRenewedAt:'2026-12-16T12:00:00Z',expiresAt:'2026-12-23T12:00:00Z'},{family:'22222222-2222-4222-8222-222222222222',current:false,lastRenewedAt:'2026-12-15T12:00:00Z',expiresAt:'2026-12-22T12:00:00Z'}],attempts=0;
 await page.route('**/api/**',r=>{const p=new URL(r.request().url()).pathname;
 if(p==='/api/auth/refresh')return r.fulfill({json:{accessToken:'mock',user:{id:'student1',username:'amm',fullName:'عمار',role:'Student',approval:'Approved',active:true}}});
 if(p==='/api/backgrounds')return r.fulfill({json:[]});
 if(p==='/api/policy/status')return r.fulfill({json:{accepted:true}});
 if(p==='/api/auth/sessions')return r.fulfill({json:rows});
 if(p.endsWith('/revoke')){attempts++;if(r.request().postDataJSON().currentPassword!=='correct')return r.fulfill({status:403,json:{message:'كلمة المرور الحالية غير صحيحة.'}});rows=rows.filter(x=>x.current);return r.fulfill({json:{}})}
 return r.fulfill({json:{}})});
 await page.goto('/profile');await expect(page.locator('.profile-large')).toBeVisible();await page.getByRole('button',{name:'فتح القائمة'}).first().click();await expect(page.locator('.vg-mobile-sessions')).toHaveCount(0);await page.getByRole('button',{name:'إغلاق القائمة'}).first().click();await page.locator('main').getByRole('link',{name:'جلسات حسابي'}).click();await expect(page).toHaveURL(/\/account\/sessions$/);
 await expect(page.getByText('هذه جلستك الحالية')).toBeVisible();await expect(page.getByText('جلسة أخرى للحساب')).toBeVisible();await expect(page.getByRole('button',{name:'إنهاء هذه الجلسة'})).toHaveCount(1);
 await page.getByRole('button',{name:'إنهاء هذه الجلسة'}).click();let dialog=page.getByRole('dialog');await dialog.getByLabel('كلمة المرور الحالية').fill('wrong');await dialog.getByRole('button',{name:'تأكيد إنهاء الجلسة'}).click();await expect.poll(()=>attempts).toBe(1);await expect(dialog).toBeVisible();await expect(page.getByText('كلمة المرور الحالية غير صحيحة.')).toBeVisible();await dialog.getByLabel('كلمة المرور الحالية').fill('correct');await dialog.getByRole('button',{name:'تأكيد إنهاء الجلسة'}).click();await expect(dialog).toHaveCount(0);await expect(page.getByText('جلسة أخرى للحساب')).toHaveCount(0);await expect(page.getByText('هذه جلستك الحالية')).toBeVisible();
});
