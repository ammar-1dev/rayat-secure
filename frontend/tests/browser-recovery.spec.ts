import {test,expect} from '@playwright/test';
const user={id:'u1',username:'stu',fullName:'طالب تجريبي',role:'Student',approval:'Approved',active:true,mustChangePassword:false};
test('a student blocked by a different browser can request approval',async({page})=>{
 let requested=false;
 await page.route('**/api/**',route=>{
  const path=new URL(route.request().url()).pathname;
  if(path==='/api/policy/status')return route.fulfill({json:{accepted:true}});
  if(path==='/api/auth/refresh')return route.fulfill({json:{accessToken:'test',user}});
  if(path.startsWith('/api/auth/page/'))return route.fulfill({json:{}});
  if(path==='/api/play/runs/run1')return route.fulfill({status:409,json:{code:'ASSESSMENT_BROWSER_CHANGED',message:'المحاولة مرتبطة بمتصفح آخر؛ راجع المراقب.'}});
  if(path==='/api/assessment/approval/request'){requested=route.request().postDataJSON().runId==='run1';return route.fulfill({json:{state:'Requested'}})}
  return route.fulfill({status:404,json:{message:'غير متاح في الاختبار'}});
 });
 await page.goto('/play/run1');
 const button=page.getByRole('button',{name:'طلب اعتماد متصفح بديل'});
 await expect(button).toBeVisible();await button.click();await expect.poll(()=>requested).toBe(true);
});
test('a student blocked from a bound room can request a new browser',async({page})=>{
 let requested=false;
 await page.route('**/api/**',route=>{
  const path=new URL(route.request().url()).pathname;
  if(path==='/api/policy/status')return route.fulfill({json:{accepted:true}});
  if(path==='/api/auth/refresh')return route.fulfill({json:{accessToken:'test',user}});
  if(path.startsWith('/api/auth/page/'))return route.fulfill({json:{}});
  if(path==='/api/rooms/room1')return route.fulfill({status:409,json:{code:'ROOM_BROWSER_CHANGED',message:'الغرفة مرتبطة بمتصفح آخر؛ راجع مشرف الغرفة.'}});
  if(path==='/api/rooms/room1/browser-request'){requested=route.request().method()==='POST';return route.fulfill({json:{state:'Requested'}})}
  if(path==='/api/play/my-progress')return route.fulfill({json:[]});
  return route.fulfill({status:404,json:{message:'غير متاح في الاختبار'}});
 });
 await page.goto('/rooms/room1');
 const button=page.getByRole('button',{name:'طلب اعتماد متصفح بديل'});
 await expect(button).toBeVisible();await button.click();await expect.poll(()=>requested).toBe(true);
});
