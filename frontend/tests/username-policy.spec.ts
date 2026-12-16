import {test,expect} from '@playwright/test';
test('registration requires exactly three supported username characters',async({page})=>{
 await page.route('**/api/**',r=>r.fulfill({status:404,json:{code:'NOT_FOUND'}}));
 await page.goto('/register');const input=page.locator('input[name="username"]');await expect(input).toBeVisible();await expect(page.getByText('3 محارف بالضبط: أحرف إنجليزية وأرقام وشرطة سفلية.',{exact:true})).toBeVisible();
 for(const [name,valid] of [['ab',false],['abc',true],['a_1',true],['ab-',false],['abcd',false],['a'.repeat(32),false]] as [string,boolean][]){await input.fill(name);expect(await input.evaluate((el:HTMLInputElement)=>el.checkValidity()),name).toBe(valid)}
});
