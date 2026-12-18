import { test, expect } from '@playwright/test';
const asset1='a1111111-1111-4111-8111-111111111111', asset2='a2222222-2222-4222-8222-222222222222';
const bg1='b1111111-1111-4111-8111-111111111111', bg2='b2222222-2222-4222-8222-222222222222';
const png=Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVQIHWP4z8DwHwAFgAI/ScLttAAAAABJRU5ErkJggg==','base64');
for(const width of [390,1440]) for(const theme of ['light','dark']) test(`profile wallpaper persists and changes ${width} ${theme}`,async({page})=>{
 let selected=bg1; const user=()=>({id:'student1',username:'amm',fullName:'عمار',role:'Student',approval:'Approved',active:true,catalog:false,mustChangePassword:false,backgroundId:selected});
 await page.setViewportSize({width,height:900});await page.emulateMedia({reducedMotion:'reduce'});await page.addInitScript(t=>{localStorage.setItem('rayat_theme',t);localStorage.setItem('rayat_tours_seen_v1',JSON.stringify({profile:'seen',student:'seen'}))},theme);
 await page.route('**/api/**',route=>{const path=new URL(route.request().url()).pathname,method=route.request().method();
  if(path==='/api/auth/refresh')return route.fulfill({json:{accessToken:'test',user:user()}});
  if(path.startsWith('/api/auth/page/'))return route.fulfill({json:{}});
  if(path==='/api/policy/status')return route.fulfill({json:{accepted:true}});
  if(path==='/api/backgrounds')return route.fulfill({json:[{id:bg1,assetId:asset1,active:true,name:'الخلفية الأولى',url:'/api/assets/'+asset1+'/content'},{id:bg2,assetId:asset2,active:true,name:'الخلفية الثانية',url:'/api/assets/'+asset2+'/content'}]});
  if(path.startsWith('/api/assets/')&&path.endsWith('/content'))return route.fulfill({status:200,contentType:'image/png',body:png});
  if(path==='/api/profile/background'&&method==='PATCH'){selected=route.request().postDataJSON().backgroundId;return route.fulfill({json:user()})}
  if(path==='/api/student-guide')return route.fulfill({json:{completed:true}});
  return route.fulfill({json:{}});
 });
 await page.goto('/profile');const wallpaper=page.locator('.user-wallpaper');await expect(wallpaper.locator('img')).toHaveAttribute('src','/api/assets/'+asset1+'/content');
 const select=page.getByLabel('الخلفية المعتمدة');await select.selectOption(bg2);await page.getByRole('button',{name:'حفظ الخلفية'}).click();await expect(wallpaper.locator('img')).toHaveAttribute('src','/api/assets/'+asset2+'/content');
 await page.reload();await expect(wallpaper.locator('img')).toHaveAttribute('src','/api/assets/'+asset2+'/content');await expect(page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1)).resolves.toBe(true);
 await select.selectOption('');await page.getByRole('button',{name:'حفظ الخلفية'}).click();await expect(wallpaper).toHaveCount(0);
});
