import {test,expect} from '@playwright/test';
test.skip(process.env.CYBERLABS_ISOLATED_TEST!=='YES'||!process.env.CYBERLABS_OWNER_PASSWORD,'Use an explicitly isolated server with synthetic owner credentials.');
for(const width of [1440,390])test(`Owner backup page ${width}px`,async({page})=>{
 const errors:string[]=[];page.on('pageerror',e=>errors.push(e.message));await page.setViewportSize({width,height:900});
 await page.goto('/login');await page.getByLabel('اسم المستخدم أو الرقم الأكاديمي',{exact:true}).fill(process.env.CYBERLABS_OWNER_USERNAME||'owner');await page.getByLabel('كلمة المرور',{exact:true}).fill(process.env.CYBERLABS_OWNER_PASSWORD!);await page.getByRole('button',{name:'تسجيل الدخول',exact:true}).click();await page.waitForURL('**/admin');await page.goto('/owner/backups');
 await expect(page.getByRole('heading',{name:'النسخ الاحتياطي والاستعادة',exact:true})).toBeVisible();await expect(page.getByLabel('الفترة بالدقائق',{exact:true})).toBeVisible();await expect(page.getByRole('heading',{name:'سجل النسخ',exact:true})).toBeVisible();
 await expect.poll(()=>page.evaluate(()=>document.documentElement.scrollWidth<=window.innerWidth+2)).toBeTruthy();expect(errors).toEqual([]);
});
