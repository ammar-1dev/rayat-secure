import {createRequire} from 'node:module';
import fs from 'node:fs'; import assert from 'node:assert/strict';
const require=createRequire(new URL('../frontend/package.json',import.meta.url));
const {chromium,expect:baseExpect}=require('@playwright/test');
const expect=baseExpect.configure({timeout:15000});
// Run only on an explicitly authorized isolated database with a fresh approved learner.
// The private fixture is the imported comprehensive demo model, never included in a release.
assert.equal(process.env.RayatSecure_DESIGN_TEST_CONSENT,'ISOLATED');
assert.ok(process.env.RayatSecure_R5_DEMO_FIXTURE && process.env.RayatSecure_TEST_PASSWORD);
const Q=process.env.RayatSecure_TEST_OUTPUT || new URL('../test-results/player-r5',import.meta.url).pathname;
fs.mkdirSync(Q+'/private',{recursive:true});
const s=JSON.parse(fs.readFileSync(process.env.RayatSecure_R5_DEMO_FIXTURE,'utf8')),c={password:process.env.RayatSecure_TEST_PASSWORD};
const base=process.env.CYBERLABS_TEST_URL||'http://127.0.0.1:5080';
const result={release:'R5',checks:[],pageErrors:[],api5xx:[],networkMocks:false,clockOrVideoPositionPatched:false};let browser,page,latest;
const out=()=>fs.writeFileSync(Q+'/player-browser-evidence.json',JSON.stringify(result,null,2));
function ok(value,name){assert.ok(value,name);result.checks.push({name,pass:true});console.log('PASS '+name);out()}
const visible=(l,timeout=15000)=>l.waitFor({state:'visible',timeout});
const click=async label=>page.getByRole('button',{name:label,exact:true}).click();
async function pickSection(prefix){
 const panel=page.locator('#lab-map-panel'); if(!await panel.isVisible())await click('إظهار خريطة اللاب');
 await panel.locator('.tree-item').filter({hasText:prefix}).click();
 await click('إخفاء خريطة اللاب');
}
try{
 browser=await chromium.launch({headless:true});const context=await browser.newContext({viewport:{width:1440,height:1000},locale:'ar'});page=await context.newPage();
 let confirms=0,reveals=0;page.on('dialog',d=>{confirms++;d.accept()});page.on('pageerror',e=>result.pageErrors.push(e.message));
 page.on('response',async r=>{const path=new URL(r.url()).pathname;if(/^\/api\/play\/runs\/[^/]+$/.test(path)&&r.request().method()==='GET'&&r.status()===200)latest=await r.json().catch(()=>latest);if(path.endsWith('/reveal')&&r.request().method()==='POST')reveals++;if(path.startsWith('/api/')&&r.status()>=500)result.api5xx.push({path,status:r.status()})});
 await page.goto(base+'/login');await page.getByLabel('اسم المستخدم أو الرقم الأكاديمي',{exact:true}).fill(s.browserUsername);await page.getByLabel('كلمة المرور',{exact:true}).fill(c.password);await click('تسجيل الدخول');await visible(page.locator('.vg-slide-thumb'));await page.locator('.vg-slide-thumb').press('Enter');await visible(page.locator('.vg-profile'));ok(true,'fresh approved learner signs in through the real form and welcome');
 await page.goto(base+'/labs/'+s.mainImportedId);await click('التسجيل في اللاب');await page.getByRole('button',{name:/^(ابدأ اللاب|متابعة اللاب)$/}).click();await page.waitForURL(/\/play\//);await visible(page.locator('.continuous-lesson'));ok(true,'actual imported comprehensive lab opens the production-built R5 player');
 await expect(page.locator('.learning-block')).toHaveCount(10);await expect(page.locator('.content-stepper,.block-journey')).toHaveCount(0);ok(true,'all ten authored explanation elements coexist in order with no element stepper');
 await expect(page.locator('#lab-map-panel')).toBeHidden();await expect(page.locator('#lab-help-panel')).toBeHidden();ok(true,'map and assistant start collapsed and occupy no permanent columns');
 await expect(page.locator('.content-language-toggle')).toHaveCount(1);await expect(page.locator('.bilingual-switch')).toHaveCount(0);await visible(page.getByRole('heading',{name:'Rich explanation and self-review',exact:true}));await visible(page.getByRole('heading',{name:'Start here: understand, then apply',exact:true}));ok(true,'exactly one top language button controls section and block text with no repeated switches');
 await page.getByRole('button',{name:'عرض شرح القسم كاملًا بالعربية',exact:true}).click();await visible(page.getByRole('heading',{name:'01 | الشرح الغني وأدوات المراجعة الذاتية',exact:true}));await visible(page.getByRole('heading',{name:'ابدأ هنا: الفهم ثم التطبيق',exact:true}));await visible(page.getByText('HTTPS يحمي النقل باستخدام TLS، لكنه ليس شهادة بأن كل محتوى الموقع آمن.',{exact:true}));ok(true,'one click switches the full section title, introduction and translated blocks to authored Arabic');
 await expect(page.locator('.focus-continuous-steps > li')).toHaveCount(s.mainImported.definition.modules[0].sections[0].blocks.find(b=>b.kind==='Steps').focusItems.length);await expect(page.locator('.focus-steps-nav,.focus-steps-controls')).toHaveCount(0);ok(true,'all authored procedural steps are rendered together as a vertical list');
 await page.locator('.focus-checklist input[type=checkbox]').first().check();await page.getByRole('button',{name:'عرض شرح القسم كاملًا بالإنجليزية',exact:true}).click();await expect(page.locator('.focus-checklist input[type=checkbox]').first()).toBeChecked();await page.getByRole('button',{name:'عرض شرح القسم كاملًا بالعربية',exact:true}).click();ok(true,'whole-section language changes preserve independent self-review interaction state');
 await page.waitForFunction(()=>{const img=document.querySelector('img.lesson-image');return img?.complete&&img.naturalWidth>0});ok(true,'real normalized lesson image decodes in the continuous document');
 for(const tone of ['Note','Example','Warning','Summary'])await expect(page.locator('.focus-callout.tone-'+tone)).toHaveCount(1);ok(true,'all four callout tones remain present together');
 await page.locator('.focus-reveal button').first().click();await page.locator('.focus-accordion button').first().click();ok(true,'authored reveal and accordion interactions remain usable inside the full section');
 await page.evaluate(()=>scrollTo(0,0));await page.screenshot({path:Q+'/private/player-r5-desktop-dark.png',fullPage:false});
 // Panels are independent foldouts, not always-on sidebars, and showing them has no charge.
 await click('إظهار خريطة اللاب');await expect(page.locator('#lab-map-panel')).toBeVisible();await click('إظهار المساعد');await expect(page.locator('#lab-help-panel')).toBeVisible();await expect(page.locator('#lab-map-panel')).toBeVisible();await click('إخفاء خريطة اللاب');await expect(page.locator('#lab-help-panel')).toBeVisible();ok(reveals===0&&confirms===0,'independent show/hide controls work without revealing or charging any clarification');
 const free=page.locator('.clarification-card').filter({hasText:'كيف أستخدم عناصر التركيز؟'});await free.getByRole('button').click();await visible(free.locator('.assistant-answer'));const firstReveals=reveals;await click('إخفاء المساعد');await click('إظهار المساعد');await expect(free.locator('.assistant-answer')).toBeVisible();ok(reveals===firstReveals,'hiding and reopening assistant retains the authored revealed answer without another request');
 await click('إغلاق المساعد');await expect(page.getByRole('button',{name:'إظهار المساعد',exact:true})).toBeFocused();ok(true,'foldout close returns keyboard focus to its own toggle');
 // One deliberate read-confirmation posts the actual required zero-point focus blocks too.
 await click('حفظ قراءة القسم');await expect(page.getByRole('button',{name:'القراءة محفوظة',exact:true})).toBeDisabled();await expect.poll(()=>latest?.items.filter(i=>s.mainImported.definition.modules[0].sections[0].blocks.some(b=>b.id===i.itemId)).length).toBe(10);ok(latest.run.points===15,'one reading save records all ten real blocks including eight zero-point focus items, awarding exactly 15 reading points');
 await expect(page.getByRole('heading',{name:'01 | الشرح الغني وأدوات المراجعة الذاتية',exact:true})).toBeVisible();ok(true,'saving reading no longer auto-jumps away from the current section');
 for(const [label,answer]of[['اكتب اسم بروتوكول الويب المشفّر.','https'],['اكتب اسم خوارزمية البصمة المذكورة.','SHA-256'],['اكتب عدد المحارف السداسية العشرية المعتاد لبصمة SHA-256.','64']]){
  const form=page.locator('.practice-question').filter({has:page.getByLabel(label,{exact:true})});await form.getByLabel(label,{exact:true}).fill(answer);await form.getByRole('button',{name:'تحقق من التدريب',exact:true}).click();await visible(form.getByText('تم الإنجاز ✓',{exact:true}));
 }
 await expect.poll(()=>latest?.run.progress[s.mainImported.definition.modules[0].sections[0].id]).toBe(30);ok(true,'all three actual practice answers preserve first-section 30/30 without premature navigation');
 const practiceBox=await page.locator('.practice-panel').boundingBox(),continueBox=await page.locator('.journey-next').boundingBox();ok(continueBox.y>=practiceBox.y+practiceBox.height,'practice is visually before the section continuation action');
 await click('متابعة إلى القسم التالي');await visible(page.locator('.verified-video'));ok(true,'explicit continuation advances to the next section only after its real requirements are satisfied');
 const video=page.locator('.verified-video video');await page.waitForFunction(()=>document.querySelector('.verified-video video')?.readyState>=1);ok(await video.evaluate(v=>Math.abs(v.duration-30)<.2),'real imported H.264 video exposes its genuine 30-second duration');
 const sec=s.mainImported.definition.modules[0].sections[1];await click('بدء / استئناف المشاهدة');
 for(const [i,cp]of sec.blocks[0].checkpoints.entries()){
  const question=page.getByRole('region',{name:'سؤال الفيديو',exact:true});await visible(question,22000);await visible(question.getByRole('heading',{name:cp.question.text,exact:true}));ok(await video.evaluate(v=>v.paused),'video really pauses at checkpoint '+cp.seconds);
  if(i===0){const wrong=cp.question.options.find(o=>!o.correct);await question.getByLabel(wrong.text,{exact:true}).check();await question.getByRole('button',{name:'تحقق من الإجابة',exact:true}).click();await visible(question.getByText('الإجابة غير صحيحة؛ حاول مجددًا.',{exact:true}));ok(await video.evaluate(v=>v.paused),'wrong video answer keeps the question visible and playback paused')}
  for(const o of cp.question.options.filter(o=>o.correct))await question.getByLabel(o.text,{exact:true}).check();
  await question.getByRole('button',{name:'تحقق من الإجابة',exact:true}).click();await expect(question).toHaveCount(0);await expect.poll(()=>video.evaluate((v,seconds)=>!v.paused&&v.currentTime>seconds,cp.seconds)).toBe(true);
  await expect(page.locator('.checkpoint-success')).toHaveCount(0);await expect(page.getByRole('button',{name:'مواصلة الفيديو',exact:true})).toHaveCount(0);ok(true,'correct '+cp.question.type+' answer directly resumes playback at '+cp.seconds+' seconds without any success/continue prompt');
  if(i===0){await page.evaluate(()=>scrollTo(0,0));await page.screenshot({path:Q+'/private/player-r5-video-resuming.png',fullPage:false})}
 }
 await expect.poll(()=>latest?.run.progress[sec.id],{timeout:16000}).toBe(30);ok(true,'verified elapsed viewing plus all checkpoint answers still grants exactly 30 video-section points');
 await pickSection('08ب |');await click('حفظ قراءة القسم');const zero=s.mainImported.definition.modules.flatMap(m=>m.sections).find(x=>x.title.startsWith('08ب |'));await expect.poll(()=>Object.prototype.hasOwnProperty.call(latest?.run.progress||{},zero.id)).toBe(true);ok(latest.run.progress[zero.id]===0,'plain zero-point section still requires and records a genuine server-authorized completion');
 await pickSection('07 |');await click('بدء الاختبار');await visible(page.locator('.attempt-bar'));ok(await page.locator('.question input').count()>=12,'actual graded assessment still renders all authorized answer inputs');
 const saved=page.waitForResponse(r=>r.request().method()==='PUT'&&new URL(r.url()).pathname.endsWith('/answers')&&Object.values(r.request().postDataJSON().answers).flat().length===1);await page.locator('.question input').first().check();await saved;await visible(page.getByText('الإجابات محفوظة',{exact:true}));await page.reload();await pickSection('07 |');await visible(page.locator('.attempt-bar'));ok(await page.locator('.question input:checked').count()===1,'real assessment autosave survives reload after the layout rewrite');
 // Both themes, document widths, simultaneous optional panels, and assessment input layout.
 for(const theme of ['dark','light']){
  await page.evaluate(theme=>{document.documentElement.dataset.theme=theme;document.querySelector('.app')?.classList.toggle('light',theme==='light');localStorage.setItem('rayat_theme',theme)},theme);
  for(const width of [1440,768,390,320]){await page.setViewportSize({width,height:1000});await page.waitForTimeout(90);ok(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1),'no page horizontal overflow in real assessment: '+theme+' '+width+'px')}
 }
 await pickSection('01 |');await expect(page.locator('.learning-block')).toHaveCount(10);
 const colorSamples=[];
 for(const theme of ['dark','light']){
  await page.evaluate(theme=>{document.documentElement.dataset.theme=theme;document.querySelector('.app')?.classList.toggle('light',theme==='light')},theme);
  colorSamples.push(...await page.locator('.learner-document').evaluate(root=>{
   const ctx=document.createElement('canvas').getContext('2d',{willReadFrequently:true});
   const rgb=color=>{ctx.clearRect(0,0,1,1);ctx.fillStyle=color;ctx.fillRect(0,0,1,1);return [...ctx.getImageData(0,0,1,1).data].slice(0,3)};
   const lum=xs=>xs.map(x=>{x/=255;return x<=.04045?x/12.92:((x+.055)/1.055)**2.4}).reduce((n,x,i)=>n+x*[.2126,.7152,.0722][i],0);
   const bg=lum(rgb(getComputedStyle(root).backgroundColor));
   return [...root.querySelectorAll('span[data-authored-color]')].map(el=>{const fg=lum(rgb(getComputedStyle(el).color));return(Math.max(bg,fg)+.05)/(Math.min(bg,fg)+.05)});
  }));
  for(const width of [1440,768,390,320]){
   await page.setViewportSize({width,height:1000});await page.waitForTimeout(90);ok(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1),'continuous full explanation has no page horizontal overflow: '+theme+' '+width+'px');
   if(width===1440||width===390){await page.evaluate(()=>scrollTo(0,0));await page.screenshot({path:Q+'/private/player-r5-'+theme+'-'+width+'.png',fullPage:false})}
  }
 }
 ok(colorSamples.length>=4&&colorSamples.every(r=>r>=4.5),'sampled authored text colors adapt readably to both reader themes without modifying stored rich text');
 await page.setViewportSize({width:390,height:1000});await click('إظهار خريطة اللاب');await click('إظهار المساعد');ok(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1),'both optional panels remain usable and non-overflowing on a 390px phone');
 ok(context.pages().length===1,'full journey remains in one browser page');ok(!result.pageErrors.length&&!result.api5xx.length,'no JavaScript page errors or API 5xx in actual R5 player journey');result.allPassed=true;out();
 await page.request.post(base+'/api/auth/logout',{headers:{'X-CyberLabs':'1'}}).catch(()=>{});
 await context.close();
}catch(e){result.failure=e.stack;out();if(page)await page.screenshot({path:Q+'/private/player-browser-failure.png',fullPage:true}).catch(()=>{});throw e}
finally{out();if(page)await page.request.post(base+'/api/auth/logout',{headers:{'X-CyberLabs':'1'}}).catch(()=>{});if(browser)await browser.close()}
