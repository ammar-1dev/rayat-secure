import {test,expect,Page} from '@playwright/test';
import {readFileSync} from 'node:fs';
import {createHash} from 'node:crypto';
const fixture=()=>{test.skip(!process.env.CYBERLABS_ZIP_FIXTURE_FILE,'Supply a fresh isolated integration fixture.');return JSON.parse(readFileSync(process.env.CYBERLABS_ZIP_FIXTURE_FILE!,'utf8'));};
async function login(page:Page,name:string,password:string){await page.goto('/login');await page.getByLabel('اسم المستخدم أو الرقم الأكاديمي',{exact:true}).fill(name);await page.getByLabel('كلمة المرور',{exact:true}).fill(password);await page.getByRole('button',{name:'تسجيل الدخول',exact:true}).click();await expect(page.locator('.vg-wait-overlay')).toHaveCount(0);}

test('waiting sends immediately, shows the RayatSecure mark for 2–5 seconds and prevents repeated click',async({page})=>{
 let count=0,received=0;
 await page.route('**/api/auth/login',r=>{count++;received=Date.now();return r.fulfill({status:401,json:{message:'اختبار خطأ معروف'}})});
 await page.goto('/login');await page.getByLabel('اسم المستخدم أو الرقم الأكاديمي',{exact:true}).fill('testuser');await page.getByLabel('كلمة المرور',{exact:true}).fill('Password934!');
 const began=Date.now();await page.getByRole('button',{name:'تسجيل الدخول',exact:true}).click();
 await expect(page.locator('.vg-wait-overlay')).toBeVisible();expect(received-began).toBeLessThan(1500);
 expect(await page.locator('.app').evaluate((e:HTMLElement)=>e.inert)).toBeTruthy();
 await page.locator('form').evaluate((f:HTMLFormElement)=>{f.requestSubmit();f.requestSubmit();f.requestSubmit()});
 await page.screenshot({path:'../docs/testing-0.5.6/regression-wait-desktop.png'});
 await expect(page.getByRole('alert')).toContainText('اختبار خطأ معروف');const duration=Date.now()-began;expect(duration).toBeGreaterThanOrEqual(1950);expect(duration).toBeLessThan(6500);expect(count).toBe(1);
 expect(await page.locator('.app').evaluate((e:HTMLElement)=>e.inert)).toBeFalsy();
});
test('slow response keeps waiting beyond five seconds; mobile reduced motion is respected',async({page})=>{
 await page.setViewportSize({width:390,height:844});await page.emulateMedia({reducedMotion:'reduce'});let release:()=>void=()=>{};
 const gate=new Promise<void>(r=>release=r);
 await page.route('**/api/auth/login',async r=>{await gate;await r.fulfill({status:503,json:{message:'خطأ الخادم التجريبي'}})});
 await page.goto('/login');await page.getByLabel('اسم المستخدم أو الرقم الأكاديمي',{exact:true}).fill('testuser');await page.getByLabel('كلمة المرور',{exact:true}).fill('Password934!');await page.getByRole('button',{name:'تسجيل الدخول',exact:true}).click();
 await expect(page.locator('.vg-wait-card')).toBeVisible();expect(await page.locator('.vg-mark-loader>.vg-brand-mark').evaluate(e=>getComputedStyle(e).animationName)).toBe('none');
 expect(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth)).toBeTruthy();await page.screenshot({path:'../docs/testing-0.5.6/regression-wait-mobile-reduced.png'});
 await page.waitForTimeout(5200);await expect(page.locator('.vg-wait-overlay')).toBeVisible();await expect(page.getByRole('alert')).toHaveCount(0);release();await expect(page.getByRole('alert')).toContainText('خطأ الخادم التجريبي');
});
test('student ZIP assignment persists across reload, exact download, and answer-only review',async({page})=>{
 const f=fixture(),errors:string[]=[];page.on('pageerror',e=>errors.push(e.message));page.on('dialog',d=>d.accept());await login(page,f.username,f.password);await page.goto('/play/'+f.runId);
 await expect(page.locator('.task-zip-card code')).toBeVisible();const sha=await page.locator('.task-zip-card code').innerText();
 await page.reload();await expect(page.locator('.task-zip-card code')).toHaveText(sha);
 const downloading=page.waitForEvent('download');await page.getByRole('button',{name:/تنزيل ملفي/}).click();const download=await downloading;const bytes=readFileSync((await download.path())!);expect(createHash('sha256').update(bytes).digest('hex')).toBe(sha.toLowerCase());expect(download.suggestedFilename()).toMatch(/\.zip$/);
 await expect(page.locator('.vg-wait-overlay')).toHaveCount(0);await page.getByRole('button',{name:'اختبار المراجعة',exact:true}).click();const attemptResponse=page.waitForResponse(r=>r.url().endsWith('/attempts')&&r.request().method()==='POST');await page.getByRole('button',{name:'بدء الاختبار',exact:true}).click();const timing=await (await attemptResponse).json();const receivedAt=Date.now();await expect(page.locator('.question')).toHaveCount(3);const display=await page.locator('.attempt-bar b').innerText();const [minutes,seconds]=display.split(':').map(Number);const expected=(Date.parse(timing.expiresAt)-Date.parse(timing.serverTime)-(Date.now()-receivedAt))/1000;expect(Math.abs(minutes*60+seconds-expected)).toBeLessThan(1.8);
 for(const q of f.questions){const box=page.locator('.question').filter({has:page.getByRole('heading',{name:new RegExp(q.text)})});const option=q.type==='SingleChoice'?q.options[1]:q.options[0];await box.getByLabel(option.text,{exact:true}).check();}
 let posted=0;page.on('request',r=>{if(r.url().endsWith('/submit'))posted=Date.now()});const began=Date.now();await page.getByRole('button',{name:'تسليم الاختبار كاملًا',exact:true}).click();await expect(page.locator('.vg-wait-overlay')).toBeVisible();expect(posted-began).toBeLessThan(1500);await expect(page.locator('.attempt-result-page')).toContainText('33.33%');
 await page.getByRole('button',{name:'تأكيد النتيجة وعرض مراجعة الإجابات'}).click();await expect(page.locator('.review-option')).toHaveCount(3);await expect(page.locator('.guidance')).toHaveCount(2);await expect(page.locator('.guidance').first()).toContainText('إرشاد بعد التسليم');
 await expect(page.locator('.attempt-result-page')).not.toContainText(f.questions[0].options[0].text);await expect(page.locator('.attempt-result-page')).not.toContainText(f.questions[1].options[2].text);await expect(page.locator('.review-option.correct,.review-option.incorrect')).toHaveCount(0);await page.screenshot({path:'../docs/testing-0.5.6/regression-answer-review.png',fullPage:true});expect(errors).toEqual([]);
});
test('author adds two ZIP variants with independent flags, automatic hashes and draft autosave',async({page,request})=>{
 const f=fixture();const auth=await request.post('/api/auth/login',{headers:{'X-CyberLabs':'1'},data:{username:f.ownerUsername,password:f.ownerPassword}});const token=(await auth.json()).accessToken;
 const id=crypto.randomUUID(),lab=await request.post('/api/manage/labs',{headers:{'X-CyberLabs':'1',Authorization:'Bearer '+token},data:{name:'باني ZIP '+Date.now(),description:'مسودة ملفات ZIP للاختبار',kind:'Mixed',totalPoints:10,minutes:10,definition:{modules:[{id:crypto.randomUUID(),name:'وحدة',points:10,sections:[{id,title:'مهمة ZIP جديدة',type:'Task',taskMode:'ZipPool',points:10,taskVariants:[]}]}],finalTest:null},revision:0}});expect(lab.status()).toBe(200);const lid=(await lab.json()).id;
 await login(page,f.ownerUsername,f.ownerPassword);await page.goto('/builder/'+lid+'?section='+id);await page.getByRole('button',{name:/مهمة ZIP جديدة/}).click();
 for(let i=1;i<=2;i++){
  await page.getByRole('button',{name:'إضافة ملف ZIP للمهمة'}).click();const card=page.locator('.task-variant').nth(i-1);await expect(card.locator('input[type=file]')).toHaveAttribute('accept','.zip');await card.locator('input[type=file]').setInputFiles(process.env['CYBERLABS_ZIP'+i]!);await expect(card.locator('code')).toBeVisible();await card.getByLabel('فلاغ الملف '+i,{exact:true}).fill(`RAYAT{case-${i}}`);await expect(page.getByText('✓ محفوظ',{exact:true})).toBeVisible();
 }
 await page.reload();await page.getByRole('button',{name:/مهمة ZIP جديدة/}).click();await expect(page.locator('.task-variant')).toHaveCount(2);await expect(page.locator('.task-variant code')).toHaveCount(2);await expect(page.getByText('الفلاغ محفوظ؛ اتركه فارغًا للإبقاء عليه، أو أدخل بديلًا.')).toHaveCount(2);await page.screenshot({path:'../docs/testing-0.5.6/regression-zip-author.png',fullPage:true});
});
