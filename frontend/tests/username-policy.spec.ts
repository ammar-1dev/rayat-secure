import {test,expect} from '@playwright/test';
test('registration requires a username of four to thirty-two supported characters',async({page})=>{
 await page.route('**/api/**',r=>r.fulfill({status:404,json:{code:'NOT_FOUND'}}));
 await page.goto('/register');const input=page.locator('input[name="username"]');await expect(input).toBeVisible();await expect(page.getByText('4–32 محرفًا: أحرف إنجليزية وأرقام وشرطة سفلية.',{exact:true})).toBeVisible();
 for(const [name,valid] of [['abc',false],['abcd',true],['ab_1',true],['ab-1',false],['a'.repeat(32),true],['a'.repeat(33),false]] as [string,boolean][]){await input.fill(name);expect(await input.evaluate((el:HTMLInputElement)=>el.checkValidity()),name).toBe(valid)}
});
