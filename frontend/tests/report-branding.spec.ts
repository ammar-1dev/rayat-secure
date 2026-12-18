import { test, expect } from '@playwright/test';
const user={id:'u1',username:'adm',fullName:'مشرف',role:'Admin',approval:'Approved',active:true,catalog:true,mustChangePassword:false};
const dataset={key:'students',label:'الطلاب',description:'بيانات الطلاب',dateMeaning:'التاريخ',columns:[{key:'fullName',label:'الاسم',type:'text'}],defaults:['fullName'],rooms:false,groups:false,students:true,labs:false,people:true};
test('administrator can upload, enable and disable a report logo',async({page})=>{
 let enabled=false,logo='',institution='',writes=0;
 await page.route('**/api/**',route=>{const path=new URL(route.request().url()).pathname,method=route.request().method();
  if(path==='/api/auth/refresh')return route.fulfill({json:{accessToken:'test',user}});
  if(path.startsWith('/api/auth/page/'))return route.fulfill({json:{}});
  if(path==='/api/policy/status')return route.fulfill({json:{accepted:true,policy:{published:true}}});
  if(path==='/api/reporting/catalog')return route.fulfill({json:{datasets:[dataset],scope:'المصرح به',generalAllowed:true,limits:{rows:5000,students:250,questions:10000,fileMiB:64,hours:6,perUser:4}}});
  if(path==='/api/reporting/jobs')return route.fulfill({json:{items:[]}});
  if(path==='/api/reporting/branding'){if(method==='PUT'){const data=route.request().postDataJSON();enabled=data.enabled;logo=data.removeLogo?'':data.logoPng||logo;institution=data.institution??institution;writes++}return route.fulfill({json:{enabled,logoPng:logo,institution}})}
  return route.fulfill({json:{}});
 });
 await page.goto('/admin/reports');
 await expect(page.getByRole('heading',{name:'هوية التقارير'})).toBeVisible();
 await expect(page.locator('.route-ready-overlay')).toHaveCount(0);await page.waitForTimeout(1500);
 await page.getByLabel('اسم الجهة في التقارير').fill('جامعة الاختبار');
 await page.getByRole('button',{name:'حفظ اسم الجهة'}).click();await expect.poll(()=>institution).toBe('جامعة الاختبار');expect(enabled).toBe(false);
 await page.getByLabel('اختيار صورة شعار التقارير').setInputFiles({name:'logo.png',mimeType:'image/png',buffer:Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVQIHWP4z8DwHwAFgAI/ScLttAAAAABJRU5ErkJggg==','base64')});
 await page.getByRole('button',{name:'حفظ وتفعيل الشعار'}).click();
 await expect(page.getByText('تم حفظ إعداد الشعار للتقارير الجديدة.')).toBeVisible();expect(enabled).toBe(true);expect(logo).not.toBe('');
 await page.getByRole('button',{name:'إيقاف الشعار'}).click();await expect(page.getByText('الشعار غير مفعّل')).toBeVisible();expect(writes).toBe(3);expect(enabled).toBe(false);
 page.once('dialog',d=>d.accept());await page.getByRole('button',{name:'حذف الشعار'}).click();await expect(page.getByText('تم حذف شعار التقارير.')).toBeVisible();expect(logo).toBe('');expect(writes).toBe(4);expect(institution).toBe('جامعة الاختبار');
});
