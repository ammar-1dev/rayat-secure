import {test,expect} from '@playwright/test';
for(const blocked of [false,true])test(`practical clipboard follows policy ${blocked}`,async({page})=>{
 const user={id:'u1',username:'stu',fullName:'طالب',role:'Student',approval:'Approved',active:true};
 const activity={buttonLabel:'افتح المحاكي',minutes:15,clockPolicy:'Wall',allowReset:true,maxAttempts:2,environment:{name:'بيئة الاختبار',engine:'Linux',engineVersion:'1',version:'1.0.0',accent:'teal',commands:['help'],view:'FilesAndTerminal'},app:{name:'محاكاة تجريبية',instructions:'اكتب أمرًا',goals:[]}};
 const sec={id:'sec1',title:'تقييم عملي',type:'Practical',points:100,content:'',blocks:[],practice:[],clarifications:[],simulation:activity,test:{minutes:15,attempts:2,passPercentage:70,restricted:false,blockClipboard:blocked}};
 const attempt={id:'attempt1',monitoring:{held:false,restricted:false,blockClipboard:blocked,warningCount:0},submittedAt:null};
 const session={id:'sess1',number:1,status:'Open',revision:0,remainingSeconds:900,activity,prompt:'student@lab:~$',transcript:[],goals:[],files:[],devices:[],links:[],attempt};
 await page.addInitScript(()=>localStorage.setItem('rayat_tours_seen_v1',JSON.stringify({play:'seen'})));
 await page.route('**/api/**',r=>{const p=new URL(r.request().url()).pathname;
 if(p==='/api/auth/refresh')return r.fulfill({json:{accessToken:'test',user}});if(p.startsWith('/api/auth/page/'))return r.fulfill({json:{}});if(p==='/api/policy/status')return r.fulfill({json:{accepted:true}});if(p==='/api/student-guide')return r.fulfill({json:{required:false,version:1,hasActiveAttempt:false}});
 if(p==='/api/play/runs/run1')return r.fulfill({json:{serverTime:new Date().toISOString(),run:{id:'run1',roomId:'room1',labId:'lab1',progress:{},finishedAt:null},lab:{id:'lab1',name:'مختبر',kind:'Exam',totalPoints:100},definition:{modules:[],finalTest:sec,assistant:{enabled:false}},attempts:[],items:[],videos:[]}});
 if(p.includes('/simulations/runs/')&&p.endsWith('/open'))return r.fulfill({json:session});if(p.includes('/simulations/sessions/'))return r.fulfill({json:session});return r.fulfill({json:{}})});
 await page.goto('/play/run1');await expect(page.locator('.route-ready-overlay')).toHaveCount(0);await expect(page.locator('.vg-wait-overlay')).toHaveCount(0);await page.getByRole('button',{name:'افتح المحاكي'}).click();const workspace=page.locator('[data-simulation-workspace]');await expect(workspace).toBeVisible();
 await expect(page.getByRole('button',{name:'نسخ المخرجات'})).toBeDisabled({timeout:blocked?5000:1}).catch(async()=>{if(blocked)throw Error('copy should be disabled');await expect(page.getByRole('button',{name:'نسخ المخرجات'})).toBeEnabled()});
 const prevented=await page.locator('textarea[aria-label="أمر المحاكاة"]').evaluate(el=>{const event=new InputEvent('beforeinput',{bubbles:true,cancelable:true,inputType:'insertFromPaste',data:'test'});el.dispatchEvent(event);return event.defaultPrevented});expect(prevented).toBe(blocked);
});
