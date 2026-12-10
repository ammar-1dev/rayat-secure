// R10 visual/state verification against an authorized disposable real runtime.
// No response mocks, timer substitution, score injection or production credentials.
import{createRequire}from'node:module';import fs from'node:fs';import assert from'node:assert/strict';
const require=createRequire(new URL('../frontend/package.json',import.meta.url)),{chromium,expect:be}=require('@playwright/test'),expect=be.configure({timeout:18000});
assert.equal(process.env.RayatSecure_DESIGN_TEST_CONSENT,'ISOLATED');assert.ok(process.env.RayatSecure_R10_FIXTURE);
const file=process.env.RayatSecure_R10_FIXTURE,s=JSON.parse(fs.readFileSync(file,'utf8')),base=process.env.CYBERLABS_TEST_URL||'http://127.0.0.1:5080',Q=process.env.RayatSecure_TEST_OUTPUT||new URL('../test-results/r10',import.meta.url).pathname;
fs.mkdirSync(Q+'/private',{recursive:true});
const e={checks:[],pageErrors:[],api5xx:[],viewportMeasurements:[],resultFacts:[],networkMocks:false,clockPatched:false,gradingPatched:false,themeSwitch:'Actual existing theme button, not a DOM-only theme override',zoomScope:'CSS viewport equivalents:640px at200% and320px at400% of1280px; native Windows/browser chrome zoom not certified.'};
let b,p,context;const out=()=>fs.writeFileSync(Q+'/interface-polish-r10-evidence.json',JSON.stringify(e,null,2));
const ok=(value,name)=>{assert.ok(value,name);e.checks.push({name,passed:true});out();console.log('PASS '+name)};
async function close(){if(p)await p.request.post(base+'/api/auth/logout',{headers:{'X-CyberLabs':'1'}}).catch(()=>{});if(context)await context.close();p=null;context=null}
async function enter(alias){
 await close();context=await b.newContext({viewport:{width:1440,height:900},locale:'ar'});p=await context.newPage();p.on('pageerror',x=>e.pageErrors.push(x.message));p.on('response',r=>{if(r.status()>=500&&new URL(r.url()).pathname.startsWith('/api/'))e.api5xx.push(r.status())});
 const user=s.users[alias];assert.ok(user,'Fresh synthetic learner alias '+alias+' is required.');
 await p.goto(base+'/login');await p.getByLabel('اسم المستخدم أو الرقم الأكاديمي',{exact:true}).fill(user.username);await p.getByLabel('كلمة المرور',{exact:true}).fill(user.password);await p.getByRole('button',{name:'تسجيل الدخول',exact:true}).click();await p.locator('.vg-slide-thumb').press('Enter');await p.locator('.vg-profile').waitFor();
}
async function theme(value){
 if(await p.locator('html').getAttribute('data-theme')!==value)await p.getByRole('button',{name:'تبديل المظهر',exact:true}).click();
 await expect(p.locator('html')).toHaveAttribute('data-theme',value);await expect(p.getByRole('button',{name:'تبديل المظهر',exact:true})).toHaveAttribute('aria-pressed',String(value==='light'));await p.evaluate(()=>document.fonts.ready);await p.waitForTimeout(100);
}
async function clearToasts(){const buttons=p.locator('.toast button[aria-label="إغلاق"]');while(await buttons.count())await buttons.first().click()}
async function screenshot(name){await clearToasts();await p.mouse.move(-20,-20);await p.waitForTimeout(80);await p.screenshot({path:Q+'/private/'+name+'.png',fullPage:false})}
async function start(labId){
 await p.goto(base+'/labs/'+labId);const enroll=p.getByRole('button',{name:'التسجيل في اللاب',exact:true}),ready=p.getByRole('button',{name:/^(ابدأ اللاب|متابعة اللاب)$/});await expect(enroll.or(ready)).toBeVisible();if(await enroll.isVisible())await enroll.click();await ready.click();await p.waitForURL(/\/play\//);const run=p.url().split('/play/')[1];
 const response=p.waitForResponse(r=>r.request().method()==='POST'&&new URL(r.url()).pathname.endsWith('/attempts')&&r.status()===200);await p.getByRole('button',{name:'بدء الاختبار',exact:true}).click();const attempt=await(await response).json();await p.locator('.exam-paper').waitFor();await clearToasts();return{run,attempt};
}
async function measure(view){
 await p.setViewportSize({width:view[0],height:view[1]});await p.evaluate(()=>scrollTo(0,0));await p.waitForTimeout(130);
 return p.evaluate(()=>{
  const box=sel=>{const el=document.querySelector(sel);if(!el)return null;const r=el.getBoundingClientRect();return{x:r.x,y:r.y,w:r.width,h:r.height,right:r.right,bottom:r.bottom}};
  const buttons=[...document.querySelectorAll('.exam-paper-nav>button')].map(el=>{const r=el.getBoundingClientRect(),hit=document.elementFromPoint(r.x+r.width/2,r.y+r.height/2);return{disabled:el.disabled,w:r.width,h:r.height,hit:el.contains(hit),bottom:r.bottom}});
  return{width:innerWidth,height:innerHeight,scrollWidth:document.documentElement.scrollWidth,scrollHeight:document.documentElement.scrollHeight,paper:box('.exam-paper'),map:box('.exam-question-map'),buttons,question:box('.exam-paper>.question')};
 });
}
try{
 b=await chromium.launch({headless:true});await enter('polish');await p.goto(base+'/?search=RayatSecure');await expect(p.locator('.lab-card')).toHaveCount(3);
 const cards=await p.locator('.lab-card').evaluateAll(es=>es.map(el=>{const r=el.getBoundingClientRect();return{w:r.width,h:r.height,y:r.y,font:parseFloat(getComputedStyle(el.querySelector('h3')).fontSize),description:!!el.querySelector('.lab-body>p'),coverHeight:el.querySelector('.lab-visual').getBoundingClientRect().height}}));
 ok(cards.every(c=>!c.description&&c.font<=15&&c.w<400&&c.h/c.w<1.2&&c.h/c.w>.75),'same chamfered catalogue cards are compact and near-square, with small titles and no long technical description');
 await expect(p.locator('.lab-card .card-start')).toHaveCount(3);await expect(p.locator('.lab-card .card-workspace-link')).toHaveCount(3);ok(true,'each compact card keeps both exploration and its labeled workspace destination');
 for(const t of['dark','light']){
  await p.setViewportSize({width:1440,height:900});await theme(t);
  const art=p.locator('.vg-core-art img').first();await expect.poll(()=>art.evaluate(el=>el.complete&&el.naturalWidth>0)).toBe(true);
  ok((await art.getAttribute('src')).includes(t==='light'?'core-light.webp':'core.webp'),'real '+t+' toggle uses the corresponding existing local artwork, not a tinted wrong-theme image');
  if(t==='light'){
   const bg=await p.evaluate(()=>({body:getComputedStyle(document.body).backgroundColor,network:getComputedStyle(document.querySelector('.vg-ambient-network')).backgroundImage,meta:document.querySelector('meta[name="theme-color"]').content}));
   ok(bg.body==='rgb(238, 244, 238)'&&bg.network.startsWith('url("data:image/svg+xml')&&!bg.network.includes('network-light.webp')&&bg.meta==='#eef4ee','day theme genuinely uses the pale-sage canvas and matching sparse ornament with no blue bitmap winning the cascade');
  }
  await screenshot('catalog-'+t+'-r10');
  for(const width of[1440,1024,768,390,320]){await p.setViewportSize({width,height:900});await p.waitForTimeout(80);ok(await p.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1),'catalogue, search, filters and retained leaderboard reflow without horizontal overflow: '+t+' '+width+'px')}
 }
 await p.setViewportSize({width:1440,height:900});await p.goto(base+'/labs/'+s.polishId);await expect(p.locator('.journey-banner')).toContainText(s.polishModel.description);ok(true,'omitting list-card prose does not remove the full description from the real enrollment overview');
 const {run,attempt}=await start(s.polishId);assert.equal(attempt.questions.length,5);assert.ok(attempt.questions.every(q=>q.options.every(o=>!('correct'in o))));
 ok(true,'the actual server supplies five randomized questions without a pre-submission correctness flag');
 const initialIndex=attempt.questions.findIndex(q=>q.type!=='MultipleChoice');await p.locator('.exam-question-map nav button').nth(initialIndex).click();let q=attempt.questions[initialIndex],authored=s.polishModel.definition.finalTest.questions.find(x=>x.id===q.id),wrong=authored.options.find(o=>!o.correct),right=authored.options.find(o=>o.correct);
 const option=text=>p.locator('.answer-option').filter({has:p.locator('.option-copy',{hasText:text})});
 await option(wrong.text).click();await expect(option(wrong.text).locator('.option-selected-label')).toHaveText('اختيارك');await option(right.text).click();await expect(option(right.text).locator('input')).toBeChecked();await expect(option(wrong.text).locator('input')).not.toBeChecked();await expect(p.locator('.answer-option.checked')).toHaveCount(1);
 ok(true,'changing a single answer moves the visible selection label/check and clears the former choice without implying a correct grade');
 await p.getByRole('button',{name:'علامة للمراجعة',exact:true}).click();await expect(p.locator('.exam-question-map nav button').nth(initialIndex)).toHaveAttribute('aria-current','step');await expect(p.getByRole('button',{name:'محدد للمراجعة',exact:true})).toHaveAttribute('aria-pressed','true');
 ok(true,'question map and bookmark expose current/review state text and semantics in addition to color');
 for(const t of['dark','light']){
  await theme(t);
  const colors=await p.evaluate(()=>{const chosen=document.querySelector('.answer-option.checked'),other=document.querySelector('.answer-option:not(.checked)');return{selected:getComputedStyle(chosen).backgroundColor,other:getComputedStyle(other).backgroundColor,border:getComputedStyle(chosen).borderTopWidth,label:chosen.querySelector('.option-selected-label').textContent}});
  ok(colors.selected!==colors.other&&colors.border==='2px'&&colors.label==='اختيارك','selected answer has an explicit two-pixel border, contrasting fill and neutral choice label in '+t);
  for(const view of[[1440,900],[1366,768],[1024,768],[768,1024],[390,844],[320,720]]){
   const m=await measure(view);e.viewportMeasurements.push({theme:t,kind:'paper',...m});
   ok(m.scrollWidth<=m.width+1&&m.scrollHeight<=m.height+2&&m.buttons.every(x=>x.w>=24&&x.h>=32&&x.hit&&x.bottom<=m.height),'ordinary short assessment and actionable footer fit one viewport with no overlapping launcher: '+t+' '+view.join('×'));
   if(view[0]>780)ok(m.map.x>m.paper.x,'question map remains on the right in '+t+' '+view[0]+'px');
   if(view[0]===390||view[0]===1366)await screenshot('assessment-'+t+'-'+view[0]+'-r10');
  }
 }
 await p.setViewportSize({width:1366,height:768});await theme('dark');
 for(const[i,question]of attempt.questions.entries()){
  await p.locator('.exam-question-map nav button').nth(i).click();const authored=s.polishModel.definition.finalTest.questions.find(x=>x.id===question.id),chosen=i<3?authored.options.filter(o=>o.correct):[authored.options.find(o=>!o.correct)];for(const o of chosen)await option(o.text).click();await expect(p.getByText('الإجابات محفوظة',{exact:true})).toBeVisible();
 }
 let submissions=0;p.on('request',r=>{if(new URL(r.url()).pathname==='/api/play/attempts/'+attempt.id+'/submit')submissions++});
 const gradeResponse=p.waitForResponse(r=>new URL(r.url()).pathname==='/api/play/attempts/'+attempt.id+'/submit'&&r.status()===200);p.once('dialog',d=>d.accept());await p.getByRole('button',{name:'تسليم الاختبار كاملًا',exact:true}).click();const grade=await(await gradeResponse).json();
 ok(grade.percentage===60&&grade.passed===false&&grade.awardedPoints===0&&!grade.labFinished&&submissions===1,'real three-of-five grading remains60%, failed and0points; visual polish never changes the server score');
 e.resultFacts.push({case:'failed',percentage:grade.percentage,passed:grade.passed,awardedPoints:grade.awardedPoints,threshold:80,labFinished:grade.labFinished});
 await expect(p.locator('#attempt-result-title')).toHaveText('لم تنجح في هذه المحاولة');await expect(p.locator('.result-your-score strong')).toContainText('60%');await expect(p.locator('.result-metrics>div').nth(1)).toContainText('80%');
 await expect(p.locator('.r8-result.is-failed')).toBeVisible();await expect(p.locator('.result-details')).not.toHaveAttribute('open','');await expect(p.locator('.result-review-hint')).toContainText('مرة واحدة');
 ok(await p.locator('.result-actions .primary').count()===1,'failure leads with the explicit outcome, score and threshold, one dominant action and a short visible one-use-review warning');
 for(const t of['dark','light'])for(const view of[[1366,768],[390,844],[320,720]]){
  await p.setViewportSize({width:view[0],height:view[1]});await theme(t);await p.evaluate(()=>scrollTo(0,0));
  const fit=await p.locator('.result-actions').evaluate(el=>el.getBoundingClientRect().bottom<=innerHeight&&document.documentElement.scrollWidth<=innerWidth+1);ok(fit,'failed result essentials and actions are above the fold in '+t+' '+view.join('×'));
  if(view[0]!==320)await screenshot('failed-'+t+'-'+view[0]+'-r10');
 }
 await p.setViewportSize({width:1366,height:768});await theme('dark');
 let reviewRequest;const requestPromise=p.waitForRequest(r=>new URL(r.url()).pathname==='/api/play/attempts/'+attempt.id+'/review'),reviewResponse=p.waitForResponse(r=>new URL(r.url()).pathname==='/api/play/attempts/'+attempt.id+'/review'&&r.status()===200);
 await p.getByRole('button',{name:'مراجعة إجاباتي',exact:true}).click();reviewRequest=await requestPromise;const response=await reviewResponse,review=await response.json();
 assert.equal(review.questions.filter(q=>q.correct).length,3);assert.equal(review.questions.filter(q=>!q.correct).length,2);
 ok(review.questions.every(q=>Array.isArray(q.selectedAnswers)&&!('options'in q)&&!('correctAnswers'in q))&&response.headers()['cache-control'].includes('no-store'),'one-use review returns only chosen answers/status and private no-store feedback, without correct unselected solutions');
 await expect(p.locator('.result-review-question')).toHaveCount(5);await expect(p.locator('.result-review-question.is-incorrect .guidance')).toHaveCount(2);await expect(p.getByRole('button',{name:'مراجعة إجاباتي',exact:true})).toHaveCount(0);
 ok(true,'review shows the five actual selected answers, text/icon statuses and guidance for the two wrong answers only');
 const headers=await reviewRequest.allHeaders(),again=await p.request.post(base+'/api/play/attempts/'+attempt.id+'/review',{headers:{Authorization:headers.authorization,'X-RayatSecure-Tab':headers['x-rayat-tab'],'X-CyberLabs':'1'}});
 ok(again.status()===410&&(await again.json()).code==='REVIEW_CONSUMED','a second direct review request is still denied by the actual server with410 REVIEW_CONSUMED');
 await screenshot('review-failed-r10');await p.getByRole('button',{name:'متابعة الوحدة',exact:true}).click();await p.goto(base+'/results/'+run);await expect(p.locator('.result-fail-row .result-row-status')).toHaveText('لم تنجح');await expect(p.locator('.result-fail-row')).toContainText('60%');await expect(p.locator('.result-emblem h2')).toHaveText('ملخص التقدم');await expect(p.locator('.result-saved-note')).toHaveCount(0);
 ok(true,'returning to the persistent summary retains failure and60% without reopening review or falsely declaring the unfinished failed lab complete');
 s.polishFailedRunId=run;fs.writeFileSync(file,JSON.stringify(s,null,2));
 await enter('passed');const pass=await start(s.polishId);
 for(const[i,question]of pass.attempt.questions.entries()){await p.locator('.exam-question-map nav button').nth(i).click();const model=s.polishModel.definition.finalTest.questions.find(q=>q.id===question.id);for(const chosen of model.options.filter(o=>o.correct))await p.locator('.answer-option').filter({hasText:chosen.text}).click();await expect(p.getByText('الإجابات محفوظة',{exact:true})).toBeVisible()}
 const passResponse=p.waitForResponse(r=>new URL(r.url()).pathname==='/api/play/attempts/'+pass.attempt.id+'/submit'&&r.status()===200);p.once('dialog',d=>d.accept());await p.getByRole('button',{name:'تسليم الاختبار كاملًا',exact:true}).click();const passGrade=await(await passResponse).json();
 await expect(p.locator('#attempt-result-title')).toHaveText('نجحت في هذه المحاولة');await expect(p.locator('.r8-result.is-passed')).toBeVisible();ok(passGrade.passed&&passGrade.percentage===100&&passGrade.awardedPoints===100,'a real successful submission uses the distinct success title/icon and retains100/100, not the failure palette');e.resultFacts.push({case:'passed',percentage:passGrade.percentage,passed:passGrade.passed,awardedPoints:passGrade.awardedPoints,threshold:80});
 for(const t of['dark','light']){await p.setViewportSize({width:1366,height:768});await theme(t);await screenshot('passed-'+t+'-r10')}
 await p.goto(base+'/results/'+pass.run);await expect(p.locator('.result-pass-row .result-row-status')).toHaveText('ناجح');await expect(p.locator('.result-saved-note')).toBeVisible();ok(true,'the completed passed lab keeps a neutral saved-result notice and an explicit successful attempt status');
 s.polishPassedRunId=pass.run;fs.writeFileSync(file,JSON.stringify(s,null,2));
 await enter('long');const long=await start(s.longId);await p.locator('.exam-question-map nav button').last().click();ok(long.attempt.questions[0].text.length>2000&&long.attempt.questions[0].options.every(o=>o.text.length>400),'long-text checks use genuinely authored server questions and options, not injected DOM or mocked responses');
 for(const t of['dark','light']){
  await theme(t);
  for(const view of[[1366,768],[390,844],[320,720],[640,400]]){
   const m=await measure(view);e.viewportMeasurements.push({theme:t,kind:'long-question',...m});ok(m.scrollWidth<=m.width+1,'long question and all choices reflow with no horizontal overflow at '+t+' '+view.join('×'));
   const question=p.locator('.exam-paper>.question');await question.focus();await question.press('End');await expect.poll(()=>question.evaluate(el=>el.scrollTop+el.clientHeight>=el.scrollHeight-3)).toBe(true);
   await expect(question).toContainText('نهاية نص السؤال الطويل.');await expect(question).toContainText('نهاية الخيار الأخير.');
   const last=question.locator('.answer-option').last();await last.click();await expect(last.locator('input')).toBeChecked();
   await p.locator('.exam-paper-nav .exam-submit').scrollIntoViewIfNeeded();await expect(p.locator('.exam-paper-nav .exam-submit')).toBeEnabled();
   const hit=await p.locator('.exam-paper-nav .exam-submit').evaluate(el=>{const r=el.getBoundingClientRect();return el.contains(document.elementFromPoint(r.x+r.width/2,r.y+r.height/2))});ok(hit,'keyboard scrolling reaches the complete long text and last answer while final submission stays accessible: '+t+' '+view.join('×'));
  }
 }
 await p.setViewportSize({width:390,height:844});await theme('light');await p.evaluate(()=>scrollTo(0,0));await screenshot('long-question-mobile-r10');
 ok(e.pageErrors.length===0&&e.api5xx.length===0,'no page errors or API5xx across actual R10 themes, grading, review, mobile reflow and long-content journeys');e.allPassed=true;out();
}catch(error){e.failure=error.stack;out();if(p)await p.screenshot({path:Q+'/private/polish-r10-failure.png',fullPage:true,timeout:15000}).catch(()=>{});throw error}
finally{out();await close();if(b)await b.close()}
