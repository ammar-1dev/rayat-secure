import {test,expect} from '@playwright/test';
for(const fail of [false,true])test(`room exam start ${fail?'error displayed':'opens questions'}`,async({page})=>{
 let started=0;
 const user={id:'u1',username:'stu',fullName:'طالب',role:'Student',approval:'Approved',active:true};
 const sec={id:'sec1',title:'اختبار الغرفة',type:'SectionTest',points:100,content:'',blocks:[],practice:[],clarifications:[],test:{minutes:15,count:1,attempts:3,passPercentage:70}};
 const question={id:'q1',text:'سؤال تجريبي',type:'SingleChoice',weight:1,options:[{id:'a',text:'اختيار أول'},{id:'b',text:'اختيار ثان'}]};
 await page.addInitScript(()=>localStorage.setItem('rayat_tours_seen_v1',JSON.stringify({play:'seen'})));
 await page.route('**/api/**',r=>{const p=new URL(r.request().url()).pathname;
 if(p==='/api/auth/refresh')return r.fulfill({json:{accessToken:'test',user}});if(p.startsWith('/api/auth/page/'))return r.fulfill({json:{}});if(p==='/api/policy/status')return r.fulfill({json:{accepted:true}});if(p==='/api/student-guide')return r.fulfill({json:{required:false,version:1,hasActiveAttempt:false}});
 if(p==='/api/play/runs/run1'&&r.request().method()==='GET')return r.fulfill({json:{serverTime:new Date().toISOString(),run:{id:'run1',roomId:'room1',labId:'lab1',progress:{},finishedAt:null},lab:{id:'lab1',name:'اختبار',kind:'Exam',totalPoints:100},definition:{modules:[],finalTest:sec,assistant:{enabled:false}},attempts:[],items:[],videos:[]}});
 if(p.endsWith('/attempts')&&r.request().method()==='POST'){started++;return fail?r.fulfill({status:409,json:{message:'تعذر البدء بسبب إعداد تجريبي'}}):r.fulfill({json:{id:'attempt1',sectionId:'sec1',number:1,questions:[question],answers:{},monitoring:{held:false},serverTime:new Date().toISOString(),expiresAt:new Date(Date.now()+900000).toISOString()}})}
 return r.fulfill({json:{}})});
 await page.goto('/play/run1');await page.getByRole('button',{name:'بدء الاختبار',exact:true}).click();await expect.poll(()=>started).toBe(1);if(fail)await expect(page.getByRole('alert').filter({hasText:'تعذر البدء بسبب إعداد تجريبي'})).toBeVisible();else await expect(page.getByText('سؤال تجريبي')).toBeVisible();
});

test('a slow enter request never leaves the page frozen',async({page})=>{
 let starts=0;
 const user={id:'u1',username:'stu',fullName:'طالب',role:'Student',approval:'Approved',active:true};
 const sec={id:'sec1',title:'اختبار الغرفة',type:'SectionTest',points:100,content:'',blocks:[],practice:[],clarifications:[],test:{minutes:15,count:1,attempts:3,passPercentage:70}};
 await page.addInitScript(()=>localStorage.setItem('rayat_tours_seen_v1',JSON.stringify({play:'seen'})));
 await page.route('**/api/**',async r=>{const p=new URL(r.request().url()).pathname;
 if(p==='/api/auth/refresh')return r.fulfill({json:{accessToken:'test',user}});if(p.startsWith('/api/auth/page/'))return r.fulfill({json:{}});if(p==='/api/policy/status')return r.fulfill({json:{accepted:true}});
 if(p==='/api/play/runs/run1')return r.fulfill({json:{serverTime:new Date().toISOString(),run:{id:'run1',roomId:'room1',labId:'lab1',progress:{},finishedAt:null},lab:{id:'lab1',name:'اختبار',kind:'Exam',totalPoints:100},definition:{modules:[],finalTest:sec,assistant:{enabled:false}},attempts:[],items:[],videos:[]}});
 if(p==='/api/student-guide')return r.fulfill({json:{required:false,version:1,hasActiveAttempt:false}});if(p.endsWith('/attempts')&&r.request().method()==='POST'){starts++;return r.fulfill({json:{id:'attempt1',sectionId:'sec1',number:1,questions:[{id:'q1',text:'سؤال تجريبي',type:'SingleChoice',weight:1,options:[{id:'a',text:'اختيار'}]}],answers:{},monitoring:{held:false},serverTime:new Date().toISOString(),expiresAt:new Date(Date.now()+900000).toISOString()}})}
 if(p.endsWith('/enter')){await new Promise(resolve=>setTimeout(resolve,1800));return r.fulfill({json:{}})}return r.fulfill({json:{}})});
 await page.goto('/play/run1');await expect(page.locator('.vg-wait-overlay')).toBeVisible();await expect(page.locator('.route-ready-overlay')).toHaveCount(0);await expect(page.locator('.app')).toHaveAttribute('inert','');await expect(page.locator('.vg-wait-overlay')).toHaveCount(0,{timeout:8000});await expect(page.locator('.app')).not.toHaveAttribute('inert','');await page.getByRole('button',{name:'بدء الاختبار',exact:true}).click();await expect.poll(()=>starts).toBe(1);await expect(page.getByText('سؤال تجريبي')).toBeVisible();
});
