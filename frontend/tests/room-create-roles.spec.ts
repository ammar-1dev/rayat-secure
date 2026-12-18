import {test,expect} from '@playwright/test';
for(const role of ['Doctor','Admin','SuperAdmin','Student'])test(`room create role ${role}`,async({page})=>{
 await page.addInitScript(()=>localStorage.setItem('rayat_tours_seen_v1',JSON.stringify({student:'seen'})));
 await page.route('**/api/**',r=>{const p=new URL(r.request().url()).pathname;
 if(p==='/api/auth/refresh')return r.fulfill({json:{accessToken:'mock',user:{id:'u1',username:'test',fullName:'اختبار',role,approval:'Approved',active:true}}});
 if(p==='/api/policy/status')return r.fulfill({json:{accepted:true}});
 if(p==='/api/rooms/paged'||p==='/api/labs')return r.fulfill({json:{items:[],total:0}});
 if(p.startsWith('/api/auth/page/'))return r.fulfill({json:{}});
 if(p==='/api/backgrounds')return r.fulfill({json:[]});
 return r.fulfill({status:404,json:{message:'mock'}})});
 await page.goto('/rooms');await expect(page.getByRole('heading',{name:'الغرف التنافسية'})).toBeVisible();const create=page.getByRole('button',{name:'إنشاء غرفة'});if(role==='Student')await expect(create).toHaveCount(0);else{await expect(create).toBeVisible();await create.click();await expect(page.getByRole('dialog',{name:'غرفة تنافسية جديدة'})).toBeVisible();}
});
