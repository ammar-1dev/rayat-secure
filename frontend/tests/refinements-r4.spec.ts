import {test,expect,type Page} from '@playwright/test';
import {contrastRatio} from '../src/geometry';
const isolated=process.env.RayatSecure_DESIGN_TEST_CONSENT==='ISOLATED';
const username=process.env.RayatSecure_TEST_STUDENT||'',password=process.env.RayatSecure_TEST_PASSWORD||'';
const faults=new Map<Page,string[]>();
test.beforeEach(async({page})=>{const list:string[]=[];faults.set(page,list);page.on('pageerror',e=>list.push(e.message));});
test.afterEach(async({page})=>{await page.request.post('/api/auth/logout',{headers:{'X-CyberLabs':'1'}}).catch(()=>{});expect(faults.get(page)).toEqual([]);});
async function choose(page:Page,theme='light',motion='reduced'){
 await page.addInitScript(({theme,motion})=>{localStorage.setItem('rayat_theme',theme);localStorage.setItem('cyberlabs_theme',theme);localStorage.setItem('rayat_motion',motion);},{theme,motion});
}
async function filmIsPlaying(page:Page){
 const film=page.locator('.vg-welcome-film video');await expect(film).toHaveCount(1);await expect.poll(()=>film.evaluate((v:HTMLVideoElement)=>!v.paused&&v.currentTime>0&&v.muted&&v.volume===0)).toBeTruthy();
 await expect(page.locator('.vg-welcome-still,.vg-film-control,.vg-skip-alternative,.vg-welcome-start,.vg-welcome-problem')).toHaveCount(0);
 await expect(page.getByText('تقليل الحركة مفعّل.',{exact:false})).toHaveCount(0);
 expect(await film.evaluate(v=>getComputedStyle(v).objectFit)).toBe('cover');
 expect(await film.evaluate((v:HTMLVideoElement)=>v.controls)).toBe(false);
 return film;
}
async function differentFrames(page:Page,selector:string){
 const mark=page.locator(selector);await expect(mark).toBeVisible();
 const first=await mark.evaluate(el=>({transform:getComputedStyle(el).transform,name:getComputedStyle(el).animationName,duration:getComputedStyle(el).animationDuration,state:getComputedStyle(el).animationPlayState,time:el.getAnimations()[0]?.currentTime}));
 await page.waitForTimeout(260);
 const second=await mark.evaluate(el=>({transform:getComputedStyle(el).transform,time:el.getAnimations()[0]?.currentTime}));
 expect(first.name).toBe('vg-loading-turn');expect(first.state).toBe('running');expect(second.transform).not.toBe(first.transform);expect(Number(second.time)).toBeGreaterThan(Number(first.time));return{first,second};
}

for(const preference of ['system','saved']as const)test(`Explicit login autoplays the selected film with ${preference} reduced motion and only the slide visible`,async({page,context})=>{
 test.skip(!isolated||!username||!password,'Authorized isolated credentials only.');
 await page.emulateMedia({reducedMotion:preference==='system'?'reduce':'no-preference'});await choose(page,'light',preference==='saved'?'reduced':'full');
 await page.goto('/login');await page.getByLabel('اسم المستخدم أو الرقم الأكاديمي',{exact:true}).fill(username);await page.getByLabel('كلمة المرور',{exact:true}).fill(password);await page.getByRole('button',{name:'تسجيل الدخول',exact:true}).click();
 await expect(page.locator('html')).toHaveAttribute('data-motion','reduced');const film=await filmIsPlaying(page);const started=await film.evaluate((v:HTMLVideoElement)=>v.currentTime);await page.waitForTimeout(450);expect(await film.evaluate((v:HTMLVideoElement)=>v.currentTime)).toBeGreaterThan(started);
 // No separate skip/pause/play chrome in the normal welcome. Tab remains on the one grip.
 await expect(page.locator('.vg-welcome-dialog button')).toHaveCount(1);await expect(page.locator('.vg-slide-thumb')).toBeVisible();
 await page.keyboard.press('Tab');await expect(page.locator('.vg-slide-thumb')).toBeFocused();await page.keyboard.press('Shift+Tab');await expect(page.locator('.vg-slide-thumb')).toBeFocused();expect(context.pages()).toHaveLength(1);
 if(preference==='system')await page.screenshot({path:test.info().outputPath('r4-autoplay-reduced-motion.png')});
 await page.locator('.vg-slide-thumb').press('Enter');await expect(page.locator('.vg-welcome-dialog')).toHaveCount(0);await expect(page.locator('.app')).not.toHaveAttribute('inert','');await expect(page).toHaveURL(/\/student$/);
});

test('Search waiting mark actually rotates in both themes and both motion preferences, then clears with results',async({page})=>{
 for(const theme of ['light','dark'])for(const motion of ['full','reduced']){
  await page.emulateMedia({reducedMotion:motion==='reduced'?'reduce':'no-preference'});await choose(page,theme,motion);await page.goto('/');await expect(page.locator('.lab-card').first()).toBeVisible();
  const path='**/api/labs?*';await page.route(path,async route=>{if(new URL(route.request().url()).searchParams.get('search')==='r4-moving-mark'){await new Promise(resolve=>setTimeout(resolve,1800));}await route.continue();});
  await page.getByPlaceholder('ابحث عن لاب…').fill('r4-moving-mark');const loader=page.locator('.vg-inline-loading');await expect(loader).toBeVisible();const frames=await differentFrames(page,'.vg-inline-loading .vg-mark-loader>.vg-brand-mark');expect(frames.first.duration).toBe(motion==='reduced'?'5.6s':'2.8s');
  expect(await loader.locator(':scope>span').evaluate(el=>getComputedStyle(el).clip)).toContain('rect');await expect(page.locator('.standard-spinner')).toHaveCount(0);
  if(theme==='light'&&motion==='reduced')await page.screenshot({path:test.info().outputPath('r4-search-rotating-mark.png')});
  await expect(loader).toHaveCount(0);await expect(page.getByRole('heading',{name:'لا توجد نتائج مطابقة',exact:true})).toBeVisible();await page.unroute(path);
 }
});

test('The real wait overlay also turns under reduced motion and releases focus after a failed login',async({page})=>{
 await page.emulateMedia({reducedMotion:'reduce'});await choose(page,'light','reduced');
 await page.route('**/api/auth/login',async route=>{await new Promise(resolve=>setTimeout(resolve,1600));await route.continue();});await page.goto('/login');
 await page.getByLabel('اسم المستخدم أو الرقم الأكاديمي',{exact:true}).fill('qa_r4_invalid_motion');await page.getByLabel('كلمة المرور',{exact:true}).fill('Synthetic-Invalid-R4-935!');const submit=page.getByRole('button',{name:'تسجيل الدخول',exact:true});await submit.click();
 await expect(page.locator('.vg-wait-overlay')).toBeVisible();await differentFrames(page,'.vg-wait-card .vg-mark-loader>.vg-brand-mark');
 expect(await page.locator('#vg-wait-title').evaluate(el=>getComputedStyle(el).clip)).toContain('rect');await expect(page.locator('.vg-wait-overlay')).toHaveCount(0);await expect(page.getByRole('alert')).toContainText('بيانات الدخول');await expect(page.locator('.vg-welcome-dialog')).toHaveCount(0);await expect(page.locator('.app')).not.toHaveAttribute('inert','');
});

test('An actual media failure has a retry-only error fallback; recovery autoplays and never adds pause or extra skip',async({page})=>{
 await page.emulateMedia({reducedMotion:'reduce'});await choose(page);await page.route('**/brand/welcome-*-silent.mp4',route=>route.abort('failed'));
 await page.goto('/login');await page.getByRole('button',{name:'شاهد الترحيب',exact:true}).click();await expect(page.locator('.vg-welcome-problem')).toBeVisible();await expect(page.locator('.vg-welcome-still,.vg-film-control,.vg-skip-alternative')).toHaveCount(0);await expect(page.locator('.vg-slide-thumb')).toBeVisible();
 await page.unroute('**/brand/welcome-*-silent.mp4');await page.getByRole('button',{name:'إعادة المحاولة',exact:true}).click();await filmIsPlaying(page);await expect(page.locator('.vg-welcome-dialog button')).toHaveCount(1);await page.locator('.vg-slide-thumb').press('End');await expect(page.locator('.vg-welcome-dialog')).toHaveCount(0);
});

test('A rejected browser play promise has recovery only after the rejection and the recovery uses the same silent film',async({page})=>{
 await page.emulateMedia({reducedMotion:'reduce'});await choose(page);
 // Fault injection only: model a real browser NotAllowedError without claiming that
 // Chromium's normal silent-autoplay policy rejected this otherwise playable MP4.
 await page.addInitScript(()=>{
  const original=HTMLMediaElement.prototype.play;
  Object.assign(window,{r4AllowPlay:false});
  HTMLMediaElement.prototype.play=function(){
   if(this instanceof HTMLVideoElement&&this.closest('.vg-welcome-film')&&!(window as any).r4AllowPlay){this.autoplay=false;this.pause();return Promise.reject(new DOMException('Injected browser autoplay denial','NotAllowedError'));}
   return original.call(this);
  };
 });
 await page.goto('/login');await expect(page.locator('.vg-welcome-start')).toHaveCount(0);await page.getByRole('button',{name:'شاهد الترحيب',exact:true}).click();
 const recovery=page.getByRole('button',{name:'المتصفح منع التشغيل التلقائي — تشغيل الترحيبية',exact:true});await expect(recovery).toBeVisible();await expect(page.locator('.vg-slide-thumb')).toBeVisible();await expect(page.locator('.vg-film-control,.vg-skip-alternative,.vg-welcome-still')).toHaveCount(0);expect(await page.locator('.vg-welcome-film video').evaluate((v:HTMLVideoElement)=>v.paused)).toBe(true);
 const sameVideo=await page.locator('.vg-welcome-film video').elementHandle();await page.evaluate(()=>Object.assign(window,{r4AllowPlay:true}));await recovery.click();const film=await filmIsPlaying(page);expect(await sameVideo!.evaluate(el=>el===document.querySelector('.vg-welcome-film video'))).toBe(true);await expect(page.locator('.vg-welcome-dialog button')).toHaveCount(1);await film.evaluate((v:HTMLVideoElement)=>v.dispatchEvent(new Event('ended')));await expect(page.locator('.vg-welcome-dialog')).toHaveCount(0);
});

test('Premium day palette keeps white surfaces and visible network detail with stronger ink, labels and brand contrast',async({page})=>{
 await page.emulateMedia({reducedMotion:'no-preference'});await choose(page,'light','full');
 for(const path of ['/login','/register','/']){
  await page.goto(path);await page.evaluate(()=>document.fonts.ready);await expect(page.locator('html')).toHaveAttribute('data-theme','light');
  const tokens=await page.locator('html').evaluate(el=>{const s=getComputedStyle(el);return Object.fromEntries(['--vg-bg','--vg-surface','--vg-text','--vg-muted','--vg-accent','--control-line'].map(k=>[k,s.getPropertyValue(k).trim()]));});
  expect(tokens['--vg-bg']).toBe('#fff');expect(tokens['--vg-surface']).toBe('#fff');expect(contrastRatio(tokens['--vg-text'],'#ffffff')).toBeGreaterThanOrEqual(12);expect(contrastRatio(tokens['--vg-muted'],'#ffffff')).toBeGreaterThanOrEqual(8);expect(contrastRatio(tokens['--vg-accent'],'#deedf3')).toBeGreaterThanOrEqual(5.5);expect(contrastRatio(tokens['--control-line'],'#ffffff')).toBeGreaterThanOrEqual(4.5);
  expect(await page.locator('.vg-brand-mark .mark-v').first().evaluate(el=>getComputedStyle(el).stroke)).toBe('rgb(16, 91, 82)');
  if(path==='/login'){
   expect(await page.locator('.vg-ambient-network').evaluate(el=>getComputedStyle(el).opacity)).toBe('1');expect(await page.locator('.formal-auth-art>p').evaluate(el=>getComputedStyle(el).fontWeight)).toBe('500');
   const form=await page.locator('.auth-form').boundingBox(),story=await page.locator('.formal-auth-art').boundingBox();expect(story!.x+story!.width).toBeLessThan(form!.x);
  }
  await page.screenshot({path:test.info().outputPath('r4-day-'+(path==='/'?'home':path.slice(1))+'-1440.png'),fullPage:true});
  for(const width of [390,320,1440]){await page.setViewportSize({width,height:900});expect(await page.evaluate(()=>document.documentElement.scrollWidth)).toBeLessThanOrEqual(width);}
 }
});
