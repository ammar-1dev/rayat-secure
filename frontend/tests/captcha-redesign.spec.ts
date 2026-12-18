import {test,expect} from '@playwright/test';
const img=Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVQIHWP4z8DwHwAFgAI/ScLttAAAAABJRU5ErkJggg==','base64');
for(const theme of ['light','dark']) for(const width of [320,390,1440]) for(const path of ['/login','/register']) test(`captcha ${path} ${theme} ${width}`,async({page})=>{
 await page.setViewportSize({width,height:900});await page.addInitScript(t=>localStorage.setItem('rayat_theme',t),theme);
 let challenges=0;let lastPurpose='';
 await page.route('**/api/**',route=>{const p=new URL(route.request().url()).pathname;
  if(p==='/api/auth/captcha/status')return route.fulfill({json:{enabled:true}});
  if(p==='/api/auth/captcha/challenge'){challenges++;lastPurpose=route.request().postDataJSON().purpose;return route.fulfill({json:{id:'challenge-'+challenges,imageUrl:'/api/auth/captcha/image-test',expiresAt:new Date(Date.now()+180000).toISOString()}})}
  if(p==='/api/auth/captcha/image-test')return route.fulfill({contentType:'image/png',body:img});
  return route.fulfill({status:404,json:{}});
 });
 await page.goto(path);const box=page.locator('.captcha-box');await expect(box).toBeVisible();await expect(box.getByText('أنا لست روبوتًا')).toBeVisible();await expect(box.getByText(/لا أستطيع استخدام الصورة/)).toHaveCount(0);
 await box.getByRole('checkbox').click();expect(lastPurpose).toBe(path==='/login'?'Login':'Register');await expect(box.getByRole('button',{name:'تكبير صورة التحقق'})).toBeVisible();await expect(box.getByLabel('حل صورة التحقق')).toBeVisible();
 await expect(box.getByLabel('حل صورة التحقق')).toHaveAttribute('placeholder','اكتب الرمز الظاهر في الصورة');await box.getByLabel('حل صورة التحقق').fill('123456');
 await box.getByRole('button',{name:'صورة تحقق أخرى'}).click();expect(challenges).toBe(2);await expect(box.getByLabel('حل صورة التحقق')).toHaveValue('');
 await box.getByRole('button',{name:'تكبير صورة التحقق'}).click();await expect(page.getByRole('dialog')).toBeVisible();await page.keyboard.press('Escape');
 const results=await box.evaluate(el=>{const img=el.querySelector('.captcha-picture')!.getBoundingClientRect(), ans=el.querySelector('.captcha-answer')!.getBoundingClientRect(),reload=el.querySelector('.captcha-reload')!.getBoundingClientRect();return {imageWidth:img.width,overlap:!(ans.right<=reload.left||reload.right<=ans.left||ans.bottom<=reload.top||reload.bottom<=ans.top),screenOverflow:document.documentElement.scrollWidth>innerWidth+1,text:getComputedStyle(el.querySelector('.captcha-check')!).color}});
 expect(results.imageWidth).toBeGreaterThan(180);expect(results.overlap).toBe(false);expect(results.screenOverflow).toBe(false);expect(results.text).not.toBe('rgba(0, 0, 0, 0)');
});
test('login sends captcha proof and discards it after a rejected login',async({page})=>{
 let proof:any,starts=0;await page.route('**/api/**',route=>{let p=new URL(route.request().url()).pathname;
 if(p==='/api/auth/captcha/status')return route.fulfill({json:{enabled:true}});
 if(p==='/api/auth/captcha/challenge')return route.fulfill({json:{id:'00000000-0000-4000-8000-000000000001',expiresAt:new Date(Date.now()+180000).toISOString(),imageUrl:'/api/auth/captcha/image-test'}});
 if(p==='/api/auth/captcha/image-test')return route.fulfill({contentType:'image/png',body:img});
 if(p==='/api/auth/login'){starts++;proof=route.request().postDataJSON().captcha;return route.fulfill({status:400,json:{message:'محاولة تجريبية'}})}
 return route.fulfill({status:404,json:{}})});
 await page.goto('/login');await expect(page.locator('.route-ready-overlay')).toHaveCount(0);await expect(page.locator('.captcha-check')).toBeVisible();await page.waitForTimeout(1500);await page.getByLabel('اسم المستخدم أو الرقم الأكاديمي').fill('test');await page.getByLabel('كلمة المرور',{exact:true}).fill('testpassword');await page.getByRole('button',{name:'تسجيل الدخول',exact:true}).click();expect(starts).toBe(0);await expect(page.getByText(/اضغط أنا لست روبوتًا/)).toBeVisible();await page.locator('.captcha-check').click();await page.getByLabel('حل صورة التحقق').fill('123456');await page.getByRole('button',{name:'تسجيل الدخول',exact:true}).click();await expect.poll(()=>starts).toBe(1);expect(proof).toEqual({id:'00000000-0000-4000-8000-000000000001',answer:'123456'});await expect(page.getByLabel('حل صورة التحقق')).toHaveCount(0);
});
