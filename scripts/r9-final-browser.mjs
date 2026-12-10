// Isolated real-runtime checks for the final R9 correction. Never target production.
import {createRequire} from 'node:module';
import fs from 'node:fs';
import assert from 'node:assert/strict';
import {randomBytes} from 'node:crypto';
const require=createRequire(new URL('../frontend/package.json',import.meta.url));
const {chromium,request,expect:baseExpect}=require('@playwright/test');
const expect=baseExpect.configure({timeout:20000});
assert.equal(process.env.RayatSecure_DESIGN_TEST_CONSENT,'ISOLATED');
assert.ok(process.env.RayatSecure_R9_FIXTURE);
const s=JSON.parse(fs.readFileSync(process.env.RayatSecure_R9_FIXTURE,'utf8'));
const base=process.env.CYBERLABS_TEST_URL||'http://127.0.0.1:5080';
const Q=process.env.RayatSecure_TEST_OUTPUT||new URL('../test-results/r9',import.meta.url).pathname;
fs.mkdirSync(Q+'/private',{recursive:true});
const evidence={checks:[],pageErrors:[],api5xx:[],networkResponsesMocked:false,clockPatched:false};
const output=()=>fs.writeFileSync(Q+'/final-corrections-r9-evidence.json',JSON.stringify(evidence,null,2));
const ok=(value,name)=>{assert.ok(value,name);evidence.checks.push({name,passed:true});output();console.log('PASS '+name)};
let browser,admin,page,token='',last=0;
const tab=randomBytes(32).toString('hex');
async function api(path,method='GET',data,status=200){
 if(token&&!path.startsWith('/auth/')&&Date.now()-last>30000){await api('/auth/page/claim','POST',{token:tab});last=Date.now()}
 const r=await admin.fetch(base+'/api'+path,{method,data,headers:{'X-CyberLabs':'1','X-RayatSecure-Tab':tab,...(token?{Authorization:'Bearer '+token}:{})}});
 assert.equal(r.status(),status,path);return(await r.text()).trim()?r.json():null;
}
async function enter(user,lab){
 page=await browser.newPage({viewport:{width:1440,height:1000},locale:'ar'});
 page.on('pageerror',e=>evidence.pageErrors.push(e.message));
 page.on('response',r=>{if(r.status()>=500&&new URL(r.url()).pathname.startsWith('/api/'))evidence.api5xx.push(r.status())});
 await page.goto(base+'/login');await page.getByLabel('اسم المستخدم أو الرقم الأكاديمي',{exact:true}).fill(user.username);
 await page.getByLabel('كلمة المرور',{exact:true}).fill(user.password);await page.getByRole('button',{name:'تسجيل الدخول',exact:true}).click();
 await page.locator('.vg-slide-thumb').press('Enter');await page.locator('.vg-profile').waitFor();
 await page.goto(base+'/labs/'+lab);await page.getByRole('button',{name:'التسجيل في اللاب',exact:true}).click();
 await page.getByRole('button',{name:/^(ابدأ اللاب|متابعة اللاب)$/}).click();await page.waitForURL(/\/play\//);
 return page.url().split('/play/')[1];
}
try{
 admin=await request.newContext();const login=await api('/auth/login','POST',s.operator);token=login.accessToken;await api('/auth/page/claim','POST',{token:tab});last=Date.now();
 browser=await chromium.launch({headless:true});
 await enter(s.users.single,s.singleId);
 let response=page.waitForResponse(r=>r.request().method()==='POST'&&new URL(r.url()).pathname.endsWith('/attempts')&&r.status()===200);
 await page.getByRole('button',{name:'بدء الاختبار',exact:true}).click();const attempt=await(await response).json();
 ok(attempt.questions.length===1,'a genuine published one-question assessment starts with exactly one server question');
 await expect(page.locator('.exam-paper-nav .exam-submit')).toBeEnabled();await expect(page.getByRole('button',{name:'السؤال التالي',exact:true})).toHaveCount(0);
 await expect(page.getByRole('button',{name:'السؤال السابق',exact:true})).toBeDisabled();
 ok(true,'the sole question immediately exposes full submission instead of a dead next action');
 let submissions=0;page.on('request',r=>{if(new URL(r.url()).pathname==='/api/play/attempts/'+attempt.id+'/submit')submissions++});
 let confirmation='';page.once('dialog',async d=>{confirmation=d.message();await d.dismiss()});
 await page.getByRole('button',{name:'تسليم الاختبار كاملًا',exact:true}).click();
 await expect(page.locator('.exam-paper-nav .exam-submit')).toBeEnabled();
 ok(confirmation==='تأكيد تسليم الإجابات؟'&&submissions===0,'canceling the real submit confirmation sends no grading request and keeps the paper open');
 const q=s.singleModel.definition.finalTest.questions.find(q=>q.id===attempt.questions[0].id);
 const answer=page.locator('.exam-paper .answer-option').filter({hasText:q.options.find(o=>o.correct).text});
 await answer.click();await expect(answer.locator('input')).toBeChecked();await expect(page.getByText('الإجابات محفوظة',{exact:true})).toBeVisible();
 ok(true,'the one-question answer still autosaves to the actual server before final submission');
 for(const theme of ['dark','light'])for(const width of [1440,390,320]){
  await page.setViewportSize({width,height:1000});await page.evaluate(t=>document.documentElement.dataset.theme=t,theme);
  const button=page.locator('.exam-paper-nav .exam-submit');await button.scrollIntoViewIfNeeded();await expect(button).toBeEnabled();
  const fit=await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+2);ok(fit,'single-question full-submit remains visible and page fits '+theme+' '+width+'px');
 }
 await page.setViewportSize({width:1440,height:1000});await page.evaluate(()=>document.documentElement.dataset.theme='dark');
 await page.screenshot({path:Q+'/private/single-question-r9.png',fullPage:false});
 response=page.waitForResponse(r=>new URL(r.url()).pathname==='/api/play/attempts/'+attempt.id+'/submit'&&r.status()===200);
 page.once('dialog',d=>d.accept());await page.getByRole('button',{name:'تسليم الاختبار كاملًا',exact:true}).click();
 const grade=await(await response).json();ok(grade.percentage===100&&grade.labFinished&&submissions===1,'accepting confirmation submits exactly once and the actual one-question assessment grades100/100');
 await page.request.post(base+'/api/auth/logout',{headers:{'X-CyberLabs':'1'}});await page.close();page=null;
 await enter(s.users.denied,s.examId);
 response=page.waitForResponse(r=>new URL(r.url()).pathname.endsWith('/attempts')&&r.status()===409);await page.getByRole('button',{name:'بدء الاختبار',exact:true}).click();await response;
 response=page.waitForResponse(r=>new URL(r.url()).pathname==='/api/assessment/approval/request'&&r.status()===200);await page.getByRole('button',{name:'طلب اعتماد هذا المتصفح',exact:true}).click();
 const approval=await(await response).json();await api('/assessment/approval/'+approval.id,'POST',{approve:true});
 response=page.waitForResponse(r=>r.request().method()==='POST'&&new URL(r.url()).pathname.endsWith('/attempts')&&r.status()===200);await page.getByRole('button',{name:'بدء الاختبار',exact:true}).click();
 const restricted=await(await response).json();await page.reload();await page.getByRole('heading',{name:'تم حظر المتابعة مؤقتًا',exact:true}).waitFor();
 const monitor=await api('/assessment/monitor');const held=monitor.attempts.find(a=>a.id===restricted.id);assert.ok(held.monitoring.held);
 await api('/assessment/attempts/'+restricted.id+'/decision','POST',{warningId:held.monitoring.lastWarningId,allow:false});
 await page.getByRole('heading',{name:'تم حظر المتابعة بقرار المراقب',exact:true}).waitFor({timeout:24000});
 await expect(page.locator('.assessment-hold p')).toHaveText('رُفض الاستكمال؛ وقت الاختبار مستمر.');await expect(page.locator('.exam-paper')).toHaveCount(0);await expect(page.locator('.attempt-bar small')).toBeHidden();
 ok(true,'a real monitor denial displays the distinct concise denial notice rather than pretending approval is merely pending');
 await expect(page.getByRole('button',{name:'طلب اعتماد هذا المتصفح',exact:true})).toHaveCount(0);await expect(page.getByRole('button',{name:'تسليم الاختبار كاملًا',exact:true})).toHaveCount(0);
 ok((await page.locator('.assessment-hold').innerText()).length<120,'denied continuation keeps one short notice and no duplicate approval or submission controls');
 const final=await api('/assessment/monitor');const denied=final.attempts.find(a=>a.id===restricted.id);
 ok(Date.parse(denied.expiresAt)===Date.parse(restricted.expiresAt)&&denied.monitoring.held,'denial leaves the original server deadline and held state unchanged');
 await page.screenshot({path:Q+'/private/monitor-denied-r9.png',fullPage:false});
 ok(!evidence.pageErrors.length&&!evidence.api5xx.length,'no page errors or API5xx in actual single-question cancellation/submission and monitor-denial journeys');
 evidence.allPassed=true;
}catch(error){evidence.failure=error.stack;if(page)await page.screenshot({path:Q+'/private/final-correction-failure.png',fullPage:true}).catch(()=>{});throw error}
finally{output();if(page)await page.request.post(base+'/api/auth/logout',{headers:{'X-CyberLabs':'1'}}).catch(()=>{});if(admin){await api('/auth/logout','POST',{}).catch(()=>{});await admin.dispose()}if(browser)await browser.close()}
