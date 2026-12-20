import {test,expect} from '@playwright/test';
for(const viewport of [{width:1440,height:1000},{width:390,height:844}])test(`one library and three work areas at ${viewport.width}px`,async({page})=>{
 await page.setViewportSize(viewport);
 const user={id:'author',username:'author',fullName:'مؤلف',role:'Doctor',approval:'Approved',active:true};
 const items=[
  {id:'env',kind:'Environment',name:'بيئة شبكة تدريبية',engine:'Router',version:'1',active:true,shared:false,canEdit:true,document:{commands:[],devices:[],accent:'teal'}},
  {id:'app',kind:'App',name:'تطبيق مهام التدريب',engine:'Router',version:'1',active:true,shared:false,canEdit:true,document:{goals:[],accent:'teal'}},
  {id:'ext',kind:'External',name:'تصميم خارجي تجريبي',engine:'External',version:'1',active:true,shared:false,canEdit:true,document:{html:'<main>demo</main>'}}
 ];
 await page.addInitScript(()=>localStorage.setItem('rayat_tours_seen_v1',JSON.stringify({simulation:'seen'})));
 await page.route('**/api/**',r=>{const p=new URL(r.request().url()).pathname;if(p==='/api/auth/refresh')return r.fulfill({json:{accessToken:'test',user}});if(p.startsWith('/api/auth/page/'))return r.fulfill({json:{}});if(p==='/api/policy/status')return r.fulfill({json:{accepted:true}});if(p==='/api/simulations/templates')return r.fulfill({json:{engines:[]}});if(p==='/api/simulations/library')return r.fulfill({json:{items}});return r.fulfill({json:{}})});
 await page.goto('/studio/simulations');await expect(page.locator('.route-ready-overlay')).toHaveCount(0);
 const nav=page.getByRole('navigation',{name:'مركز إضافات المحاكاة'});await expect(nav.getByRole('button')).toHaveCount(3);
 const library=nav.getByRole('button',{name:'مكتبة المحاكيات'});await expect(library).toHaveAttribute('aria-current','page');
 await expect(page.getByRole('heading',{name:'بيئة شبكة تدريبية'})).toBeVisible();await expect(page.getByRole('heading',{name:'تطبيق مهام التدريب'})).toBeVisible();await expect(page.getByRole('heading',{name:'تصميم خارجي تجريبي'})).toBeVisible();
 await expect(page.locator('.route-ready-overlay')).toHaveCount(0);await expect(page.locator('.vg-wait-overlay')).toHaveCount(0);
 if(process.env.SIM_LAYOUT_CAPTURE==='1')await page.screenshot({path:`/home/user/audit/sim-three-tabs-${viewport.width}.png`,fullPage:true});
 const search=page.getByRole('textbox',{name:'بحث في إضافات المحاكاة'});await search.click();await page.keyboard.insertText('خارجي');await expect(search).toHaveValue('خارجي');await expect(page.getByRole('heading',{name:'تصميم خارجي تجريبي'})).toBeVisible();await expect(page.getByRole('heading',{name:'بيئة شبكة تدريبية'})).toHaveCount(0);await search.clear();await expect(page.getByRole('heading',{name:'بيئة شبكة تدريبية'})).toBeVisible();
 await nav.getByRole('button',{name:'الربط والتجربة'}).click();await expect(page.getByRole('heading',{name:'البيئة والتطبيق، معًا.'})).toBeVisible();
 await nav.getByRole('button',{name:'نقل الحزم'}).click();await expect(page.getByRole('heading',{name:'أدرج إضافاتك من ملف'})).toBeVisible();await library.click();await expect(page.getByRole('heading',{name:'تصميم خارجي تجريبي'})).toBeVisible();
 const overflow=await page.evaluate(()=>document.documentElement.scrollWidth>window.innerWidth+1);expect(overflow).toBe(false);
});
