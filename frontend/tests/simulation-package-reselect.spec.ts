import {test,expect} from '@playwright/test';

test('can reselect the same package and rejects an oversized replacement without retaining the old file',async({page})=>{
 const user={id:'author',username:'author',fullName:'مؤلف',role:'Doctor',approval:'Approved',active:true};
 let imports=0;
 await page.addInitScript(()=>localStorage.setItem('rayat_tours_seen_v1',JSON.stringify({simulation:'seen'})));
 await page.route('**/api/**',r=>{const p=new URL(r.request().url()).pathname;if(p==='/api/auth/refresh')return r.fulfill({json:{accessToken:'test',user}});if(p.startsWith('/api/auth/page/'))return r.fulfill({json:{}});if(p==='/api/policy/status')return r.fulfill({json:{accepted:true}});if(p==='/api/simulations/templates')return r.fulfill({json:{engines:[]}});if(p==='/api/simulations/library')return r.fulfill({json:{items:[]}});if(p==='/api/simulations/packages/import'){imports++;return r.fulfill({json:{items:[{id:'ext1',kind:'External',name:'محاكي',revision:0,canEdit:true}]}})}return r.fulfill({json:{}})});
 await page.goto('/studio/simulations');await page.getByRole('button',{name:'نقل الحزم'}).click();
 const file=page.locator('input[type=file]'),submit=page.getByRole('button',{name:'تحقق وأدرج الملف'}),pkg={name:'demo.rayatsimpkg',mimeType:'application/json',buffer:Buffer.from('{}')};
 await file.setInputFiles(pkg);await expect(page.getByText('الملف المحدد: demo.rayatsimpkg')).toBeVisible();await submit.click();await expect.poll(()=>imports).toBe(1);await page.getByRole('button',{name:'إغلاق',exact:true}).last().click();await expect(page.getByText('لم يُحدد ملف بعد.')).toBeVisible();
 await file.setInputFiles(pkg);await expect(submit).toBeEnabled();await expect(page.getByText('الملف المحدد: demo.rayatsimpkg')).toBeVisible();await submit.click();await expect.poll(()=>imports).toBe(2);await page.getByRole('button',{name:'إغلاق',exact:true}).last().click();await expect(page.getByText('لم يُحدد ملف بعد.')).toBeVisible();
 await file.setInputFiles(pkg);await expect(submit).toBeEnabled();await file.setInputFiles({name:'large.rayatsimpkg',mimeType:'application/json',buffer:Buffer.alloc(524289)});await expect(submit).toBeDisabled();await expect(page.getByText('لم يُحدد ملف بعد.')).toBeVisible();expect(imports).toBe(2);
});
