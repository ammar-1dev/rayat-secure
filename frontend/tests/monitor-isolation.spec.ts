import { test, expect } from '@playwright/test';

const user = {id:'u1',username:'adm',fullName:'مشرف',role:'Admin',approval:'Approved',active:true,catalog:true,mustChangePassword:false};
const result = {
 labs:[{id:'lab1',name:'مختبر واحد',sections:[{id:'s1',title:'الاختبار الأول'},{id:'s2',title:'الاختبار الثاني'}]},{id:'lab2',name:'مختبر آخر',sections:[{id:'s3',title:'الاختبار الثالث'}]}],
 approvals:[],approved:[],attempts:[
  {id:'a1',labId:'lab1',sectionId:'s1',studentId:'t1',fullName:'طالب أول',universityId:'1',expiresAt:'2099-01-01T00:00:00Z',monitoring:{warningCount:0,held:false}},
  {id:'a2',labId:'lab1',sectionId:'s2',studentId:'t2',fullName:'طالب ثان',universityId:'2',expiresAt:'2099-01-01T00:00:00Z',monitoring:{warningCount:0,held:false}},
  {id:'a3',labId:'lab2',sectionId:'s3',studentId:'t3',fullName:'طالب ثالث',universityId:'3',expiresAt:'2099-01-01T00:00:00Z',monitoring:{warningCount:0,held:false}}
 ]
};

test('monitor filters simultaneous labs and their tests separately', async ({page}) => {
 await page.route('**/api/**', route => {
  const path = new URL(route.request().url()).pathname;
  if(path==='/api/auth/refresh') return route.fulfill({json:{accessToken:'test',user}});
  if(path.startsWith('/api/auth/page/')) return route.fulfill({json:{}});
  if(path==='/api/assessment/monitor') return route.fulfill({json:result});
  return route.fulfill({status:404,json:{message:'غير متاح للاختبار'}});
 });
 await page.goto('/admin/monitoring');
 await expect(page.locator('.route-ready-overlay')).toHaveCount(0);
 const lab=page.getByLabel('اختيار المختبر للمراقبة');
 await expect(lab).toBeVisible();
 await expect(page.getByText('طالب أول')).toHaveCount(0);
 await lab.selectOption('lab1');
 await expect(page.getByText('طالب أول')).toBeVisible();
 await expect(page.getByText('طالب ثان')).toBeVisible();
 await expect(page.getByText('طالب ثالث')).toHaveCount(0);
 await page.getByLabel('اختيار الاختبار للمراقبة').selectOption('s2');
 await expect(page.getByText('طالب أول')).toHaveCount(0);
 await expect(page.getByText('طالب ثان')).toBeVisible();
 await lab.selectOption('lab2');
 await expect(page.getByText('طالب ثالث')).toBeVisible();
 await expect(page.getByText('طالب ثان')).toHaveCount(0);
});
