import {test,expect} from '@playwright/test';
test('room doctor can open recorded student simulation work',async({page})=>{
 const user={id:'doctor',username:'doctor',fullName:'دكتور',role:'Doctor',approval:'Approved',active:true};
 await page.addInitScript(()=>localStorage.setItem('rayat_tours_seen_v1',JSON.stringify({room:'seen'})));
 await page.route('**/api/**',r=>{const p=new URL(r.request().url()).pathname;
  if(p==='/api/auth/refresh')return r.fulfill({json:{accessToken:'test',user}});if(p.startsWith('/api/auth/page/'))return r.fulfill({json:{}});if(p==='/api/policy/status')return r.fulfill({json:{accepted:true}});
  if(p==='/api/rooms/room1')return r.fulfill({json:{room:{id:'room1',name:'غرفة',status:'Closed',showTopThree:false,expiresAt:null},labs:[],members:[{id:'student1',fullName:'طالب',username:'student',universityId:'1',joinedAt:null}],leaderboard:[]}});
  if(p==='/api/rooms/room1/results')return r.fulfill({json:[]});
  if(p==='/api/simulations/review/rooms/room1/students/student1/sessions')return r.fulfill({json:{page:1,total:1,items:[{id:'session1',lab:'مختبر',number:1,status:'Submitted',percentage:100,createdAt:'2026-01-01T00:00:00Z'}]}});
  if(p==='/api/simulations/review/rooms/room1/students/student1/sessions/session1/events')return r.fulfill({json:{sessionId:'session1',page:1,total:1,items:[{sequence:1,kind:'Command',input:'pwd',output:'/home/student',createdAt:'2026-01-01T00:00:00Z'}],note:'الأحداث تبدأ عند تفعيل التسجيل'}});
  if(p==='/api/simulations/review/rooms/room1/students/student1/sessions/session1')return r.fulfill({json:{id:'session1',lab:'مختبر',app:'تطبيق',environment:'بيئة',status:'Submitted',percentage:100,passed:true,createdAt:'2026-01-01T00:00:00Z',submittedAt:null,goals:[{title:'هدف',complete:true}],transcript:[{prompt:'$',input:'echo hello',output:'hello'}],files:[{path:'/file.txt',content:'<script>bad()</script>',permissions:'644'}],sketch:[],devices:[],notes:'السجل المحفوظ محدود بآخر 80 مدخلة'}});
  if(p.includes('/monitor'))return r.fulfill({json:{items:[],students:[]}});return r.fulfill({json:{}});
 });
 await page.goto('/rooms/room1');await page.getByRole('button',{name:'عرض عمل المحاكيات'}).click();const modal=page.getByRole('dialog',{name:'عمل الطالب في المحاكيات · طالب'});await expect(modal).toBeVisible();await modal.getByRole('button',{name:/مختبر · المحاولة 1/}).click();await expect(modal.getByText('echo hello',{exact:false})).toBeVisible();await modal.getByText('/file.txt',{exact:false}).click();await expect(modal.locator('pre').filter({hasText:'<script>bad()</script>'})).toBeVisible();await expect(modal.getByText(/آخر 80 مدخلة/)).toBeVisible();await expect(modal.getByText('pwd',{exact:false})).toBeVisible();
});
