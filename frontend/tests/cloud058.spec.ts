import {test,expect} from '@playwright/test';
import {readFileSync} from 'node:fs';
const path=process.env.CYBERLABS_CLOUD_FIXTURE;
test.skip(!path,'Use an isolated cloud/restored-copy fixture, never a teaching installation.');
for(const mode of ['cloud','local'] as const){
 test(`058 ${mode}: retained owner, published frontend and private CAPTCHA bank`,async({browser})=>{
  const f=JSON.parse(readFileSync(path!,'utf8'));
  const context=await browser.newContext({baseURL:f[mode],ignoreHTTPSErrors:mode==='cloud'&&process.env.CYBERLABS_TEST_TLS==='1'});
  const page=await context.newPage();const errors:string[]=[];page.on('pageerror',e=>errors.push(e.message));
  await page.goto('/login',{waitUntil:'domcontentloaded'});await expect(page.getByText('0.5.8',{exact:false}).first()).toBeVisible();
  await page.getByLabel('اسم المستخدم أو الرقم الأكاديمي',{exact:true}).fill(f.username);await page.getByLabel('كلمة المرور',{exact:true}).fill(f.password);
  await page.getByRole('button',{name:'تسجيل الدخول',exact:true}).click();await expect(page.locator('.vg-wait-overlay')).toHaveCount(0);await expect(page).not.toHaveURL(/login/);
  await page.goto('/owner/security',{waitUntil:'domcontentloaded'});await expect(page.getByRole('heading',{name:'أمان الدخول وبنك الكابتشا'})).toBeVisible();await expect(page.locator('.captcha-bank-card').first()).toBeVisible();
  await expect.poll(()=>page.locator('.bank-picture img').first().evaluate((e:HTMLImageElement)=>e.naturalWidth)).toBeGreaterThan(0);
  await page.screenshot({path:`../docs/testing-0.5.8/${mode}-retained-bank.png`,fullPage:true});expect(errors).toEqual([]);await context.close();
 });
}
