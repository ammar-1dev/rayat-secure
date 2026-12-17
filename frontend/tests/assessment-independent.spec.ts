import {test,expect} from '@playwright/test';
const user={id:'u1',username:'adm',fullName:'مشرف',role:'Admin',approval:'Approved',active:true,catalog:true,mustChangePassword:false};
const sec={id:'sec1',title:'اختبار نهائي',titleEn:'',type:'SectionTest',points:10,content:'',blocks:[],practice:[],questions:[],clarifications:[],flags:[],test:{minutes:15,count:1,attempts:3,cooldownMinutes:0,passPercentage:70,penalties:[0,10,20],allowAnswerReview:true}};
test('assessment options can be selected independently',async({page})=>{
 await page.addInitScript(()=>localStorage.setItem('rayat_tours_seen_v1',JSON.stringify({builder:'seen'})));
 await page.route('**/api/**',route=>{const p=new URL(route.request().url()).pathname;
  if(p==='/api/auth/refresh')return route.fulfill({json:{accessToken:'test',user}});
  if(p.startsWith('/api/auth/page/'))return route.fulfill({json:{}});
  if(p==='/api/policy/status')return route.fulfill({json:{accepted:true}});
  if(p==='/api/manage/labs/lab1')return route.fulfill({json:{lab:{id:'lab1',name:'اختبار',kind:'Exam',totalPoints:10,minutes:15,revision:0,firstPublishedAt:null},definition:{modules:[],finalTest:sec,skills:[],objectives:'',tools:'',notes:'',difficulty:'Beginner'}}});
  if(p==='/api/manage/labs')return route.fulfill({json:[]});return route.fulfill({json:{}});
 });
 await page.goto('/builder/lab1?section=sec1');await page.getByRole('button',{name:'فتح الإعدادات التفصيلية'}).click();
 const monitor=page.getByLabel('رصد مغادرة التبويب واعتماد المتصفح');const timer=page.getByLabel('تفعيل المؤقت الإلزامي');const clipboard=page.getByLabel('تعطيل النسخ واللصق');const split=page.getByLabel('عرض السؤال والخيارات بالتناوب');const all=page.getByLabel('اشتراط الإجابة عن كل الأسئلة قبل التسليم');const browser=page.getByLabel('ربط المحاولة بالمتصفح الذي يبدأها');
 await expect(monitor).not.toBeChecked();await expect(timer).not.toBeChecked();await expect(clipboard).not.toBeChecked();await expect(split).not.toBeChecked();await expect(all).not.toBeChecked();
 const review=page.getByLabel('السماح للطالب بمراجعة إجاباته بعد التسليم');await expect(review).toBeChecked();await review.uncheck();await expect(review).not.toBeChecked();await expect(monitor).not.toBeChecked();await review.check();await monitor.check();await expect(timer).not.toBeChecked();await expect(clipboard).not.toBeChecked();await monitor.uncheck();await split.check();await expect(split).toBeChecked();await expect(monitor).not.toBeChecked();await expect(clipboard).not.toBeChecked();await timer.check();await all.check();await browser.check();await expect(monitor).not.toBeChecked();await expect(split).toBeChecked();await expect(all).toBeChecked();await expect(browser).toBeChecked();
});
