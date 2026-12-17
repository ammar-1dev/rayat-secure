import {test,expect} from '@playwright/test';
const user={id:'u1',username:'adm',fullName:'مشرف',role:'Admin',approval:'Approved',active:true,catalog:true,mustChangePassword:false};
const sec={id:'sec1',title:'اختبار نهائي',titleEn:'',type:'SectionTest',points:10,content:'',blocks:[],practice:[],questions:[],clarifications:[],flags:[],test:{minutes:15,count:1,attempts:3,cooldownMinutes:0,passPercentage:70,penalties:[0,10,20],allowAnswerReview:true}};
for(const published of [false,true])test(`review option works for ${published?'published':'draft'} exam`,async({page})=>{
 let update:any=null;
 await page.addInitScript(()=>localStorage.setItem('rayat_tours_seen_v1',JSON.stringify({builder:'seen'})));
 await page.route('**/api/**',route=>{const p=new URL(route.request().url()).pathname,m=route.request().method();
  if(p==='/api/auth/refresh')return route.fulfill({json:{accessToken:'test',user}});
  if(p.startsWith('/api/auth/page/'))return route.fulfill({json:{}});
  if(p==='/api/policy/status')return route.fulfill({json:{accepted:true}});
  if(p==='/api/manage/labs/lab1/sections/sec1/answer-review'&&m==='PUT'){update=route.request().postDataJSON();return route.fulfill({json:update})}
  if(p==='/api/manage/labs/lab1')return route.fulfill({json:{lab:{id:'lab1',name:'اختبار',kind:'Exam',totalPoints:10,minutes:15,revision:0,firstPublishedAt:published?'2026-01-01T00:00:00Z':null},definition:{modules:[],finalTest:sec,skills:[],objectives:'',tools:'',notes:'',difficulty:'Beginner'}}});
  if(p==='/api/manage/labs')return route.fulfill({json:[]});
  return route.fulfill({json:{}});
 });
 page.on('dialog',d=>d.accept());await page.goto('/builder/lab1?section=sec1');
 if(!published)await page.getByRole('button',{name:'فتح الإعدادات التفصيلية'}).click();
 const toggle=page.getByLabel('السماح للطالب بمراجعة إجاباته بعد التسليم');await expect(toggle).toBeChecked();await toggle.click();await expect(toggle).not.toBeChecked();
 if(published)await expect.poll(()=>update?.allowAnswerReview).toBe(false);
});
