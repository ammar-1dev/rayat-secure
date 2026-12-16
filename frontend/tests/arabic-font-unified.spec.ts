import {test,expect} from '@playwright/test';
const user={id:'u1',username:'adm',fullName:'بشار',role:'Admin',approval:'Approved',active:true,catalog:true,mustChangePassword:false};
for(const theme of ['dark','light'])for(const width of [390,1440])test(`profile Arabic heading uses the unified local font: ${theme} ${width}`,async({page})=>{
 await page.setViewportSize({width,height:900});await page.addInitScript(t=>localStorage.setItem('rayat_theme',t),theme);
 await page.route('**/api/**',route=>{const p=new URL(route.request().url()).pathname;if(p==='/api/auth/refresh')return route.fulfill({json:{accessToken:'test',user}});if(p.startsWith('/api/auth/page/'))return route.fulfill({json:{}});if(p==='/api/users/me/appearance')return route.fulfill({json:{}});if(p==='/api/backgrounds')return route.fulfill({json:[]});if(p==='/api/assets')return route.fulfill({json:{items:[],total:0}});return route.fulfill({json:{}})});
 await page.goto('/profile');const heading=page.getByRole('heading',{name:'ملفي الشخصي',exact:true});await expect(heading).toBeVisible();
 const details=await heading.evaluate(async e=>{await document.fonts.ready;const style=getComputedStyle(e);return {family:style.fontFamily,loaded:document.fonts.check('700 20px "RayatSecure Display"','ملفي الشخصي'),weight:style.fontWeight}});
 expect(details.family.startsWith('"RayatSecure Display"')).toBe(true);expect(details.loaded).toBe(true);
 expect(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth)).toBe(true);
});
test('student greeting uses the same clear Arabic family',async({page})=>{
 const student={...user,role:'Student',studyProgram:'Bachelor',academicYear:1};
 await page.route('**/api/**',route=>{const p=new URL(route.request().url()).pathname;if(p==='/api/auth/refresh')return route.fulfill({json:{accessToken:'test',user:student}});if(p.startsWith('/api/auth/page/'))return route.fulfill({json:{}});if(p==='/api/policy/status')return route.fulfill({json:{accepted:true,policy:{published:true}}});if(p==='/api/play/my-progress')return route.fulfill({json:[]});return route.fulfill({json:{}})});
 await page.goto('/student');const heading=page.locator('.formal-welcome h2');await expect(heading).toBeVisible();await expect(heading).toContainText('بشار');expect(await heading.evaluate(el=>getComputedStyle(el).fontFamily)).toMatch(/^"RayatSecure Display"/);
});
test('Arabic vocalization loads in regular and bold Arabic font',async({page})=>{
 await page.goto('/login');
 const result=await page.evaluate(async()=>{const text='مَرْحَبًا بِكَ، مَسَاءُ الْخَيْرِ وَأَهْلًا وَسَهْلًا';await Promise.all([document.fonts.load('400 30px "RayatSecure Display"',text),document.fonts.load('700 30px "RayatSecure Display"',text)]);return {regular:document.fonts.check('400 30px "RayatSecure Display"',text),bold:document.fonts.check('700 30px "RayatSecure Display"',text)};});
 expect(result).toEqual({regular:true,bold:true});
});

test('body uses the original Arabic family while headings use the display family',async({page})=>{
 await page.goto('/login');const fonts=await page.evaluate(()=>{const s=getComputedStyle(document.documentElement);return {body:s.getPropertyValue('--vg-font-ar-body').trim(),display:s.getPropertyValue('--vg-font-ar-display').trim()}});
 expect(fonts.body).toMatch(/^['\"]?El Messiri/);expect(fonts.display).toMatch(/^['\"]?RayatSecure Display/);
});
