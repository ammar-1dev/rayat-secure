import { test, expect, type Page } from '@playwright/test';
import { resolve } from 'node:path';

const isolated = process.env.RayatSecure_DESIGN_TEST_CONSENT === 'ISOLATED';
const password = process.env.RayatSecure_TEST_PASSWORD || '';
const owner = process.env.RayatSecure_TEST_OWNER || '';
const errors = new Map<Page, string[]>();
test.beforeEach(async ({ page }) => { errors.set(page, []); page.on('pageerror', e => errors.get(page)!.push(e.message)); });
test.afterEach(async ({ page }) => { await page.request.post('/api/auth/logout', { headers: { 'X-CyberLabs': '1' } }).catch(() => {}); expect(errors.get(page)).toEqual([]); });
async function noOverflow(page: Page) { expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1)).toBeTruthy(); }
async function signIn(page: Page, username: string) { await page.goto('/login'); await page.getByLabel('اسم المستخدم أو الرقم الأكاديمي', { exact: true }).fill(username); await page.getByLabel('كلمة المرور', { exact: true }).fill(password); await page.getByRole('button', { name: 'تسجيل الدخول', exact: true }).click(); await expect(page.locator('.vg-welcome-dialog')).toBeVisible(); await page.locator('.vg-slide-thumb').press('Enter'); }

test('Light surfaces are white; authentication fields have visible borders on both themes', async ({ page }) => {
  for (const theme of ['light', 'dark']) {
    await page.setViewportSize({ width: 1440, height: 900 });
    await page.addInitScript(t => { localStorage.setItem('rayat_theme', t); localStorage.setItem('cyberlabs_theme', t); }, theme);
    await page.goto('/register'); await expect(page.getByRole('heading', { name: 'انضم إلى مساحة التعلّم' })).toBeVisible();
    const fields = await page.locator('.formal-register-form input:not([type=checkbox]),.formal-register-form select').evaluateAll(nodes => nodes.map(el => { const s = getComputedStyle(el); return { bg: s.backgroundColor, color: s.color, border: s.borderBottomWidth, style: s.borderBottomStyle }; }));
    expect(fields.length).toBeGreaterThanOrEqual(6); for (const f of fields) { expect(f.bg).toBe('rgb(255, 255, 255)'); expect(f.color).not.toBe(f.bg); expect(parseFloat(f.border)).toBeGreaterThanOrEqual(2); expect(f.style).toBe('solid'); }
    await expect(page.getByText('تعذر تحميل حالة التسجيل', { exact: true })).toHaveCount(0); await expect(page.getByRole('button', { name: 'إعادة التحقق من إتاحة التسجيل' })).toHaveCount(0);
    await page.screenshot({ path: test.info().outputPath('register-' + theme + '-desktop.png'), fullPage: true });
    for (const width of [360, 390, 768, 1440]) { await page.setViewportSize({ width, height: 900 }); await noOverflow(page); }
    await page.setViewportSize({ width: 1440, height: 900 }); await page.goto('/login'); const border = await page.locator('.vg-access-field>div').first().evaluate(el => getComputedStyle(el).borderBottomWidth); expect(parseFloat(border)).toBeGreaterThanOrEqual(2);
    if (theme === 'light') {
      await page.screenshot({ path: test.info().outputPath('login-light-desktop.png') }); await page.goto('/'); await expect(page.locator('.vg-hero')).toBeVisible();
      expect(await page.locator('.vg-hero').evaluate(el => getComputedStyle(el).getPropertyValue('--surface').trim())).toBe('#fff');
      expect(await page.locator('.vg-hero h1').evaluate(el => getComputedStyle(el).color)).toBe('rgb(16, 45, 56)');
      expect(await page.locator('html').evaluate(el => getComputedStyle(el).getPropertyValue('--vg-bg').trim())).toBe('#fff');
      await page.screenshot({ path: test.info().outputPath('home-light-desktop.png'), fullPage: true });
      await page.setViewportSize({ width: 390, height: 844 }); await noOverflow(page); await page.screenshot({ path: test.info().outputPath('home-light-mobile.png'), fullPage: true });
    }
  }
});

test('Real policy opens in this document; all registration values and keyboard focus survive', async ({ page, context }) => {
  await page.goto('/register'); await page.getByLabel('الاسم الكامل', { exact: true }).fill('طالب اختبار الحفاظ على البيانات'); await page.getByLabel('الرقم الجامعي', { exact: true }).fill('QA_POLICY_KEEP'); await page.getByLabel('المستوى الدراسي', { exact: true }).selectOption('Bachelor:4'); await page.getByLabel('اسم المستخدم', { exact: true }).fill('qa_policy_keep'); await page.getByLabel('كلمة المرور', { exact: true }).fill('Synthetic-Only-934!'); await page.getByLabel('تأكيد كلمة المرور', { exact: true }).fill('Synthetic-Only-934!');
  const trigger = page.getByRole('button', { name: 'اقرأ شروط الاستخدام وسياسة الخصوصية', exact: true }); await trigger.click(); const modal = page.getByRole('dialog', { name: 'شروط الاستخدام وسياسة الخصوصية', exact: true }); await expect(modal).toBeVisible(); await expect(modal.getByText('نسخة السياسة:', { exact: false })).toBeVisible(); expect(context.pages()).toHaveLength(1); await expect(page).toHaveURL(/\/register$/);
  await expect(page.getByText('الموقع مفتوح في نافذة أخرى', { exact: true })).toHaveCount(0); for (let i = 0; i < 10; i++) await page.keyboard.press('Tab'); expect(await page.evaluate(() => !!document.activeElement?.closest('.vg-policy-dialog'))).toBeTruthy(); await page.screenshot({ path: test.info().outputPath('policy-in-place.png') }); await page.keyboard.press('Escape'); await expect(modal).toHaveCount(0); await expect(trigger).toBeFocused();
  await expect(page.getByLabel('الاسم الكامل', { exact: true })).toHaveValue('طالب اختبار الحفاظ على البيانات'); await expect(page.getByLabel('الرقم الجامعي', { exact: true })).toHaveValue('QA_POLICY_KEEP'); await expect(page.getByLabel('المستوى الدراسي', { exact: true })).toHaveValue('Bachelor:4'); await expect(page.getByLabel('اسم المستخدم', { exact: true })).toHaveValue('qa_policy_keep'); await expect(page.getByLabel('كلمة المرور', { exact: true })).toHaveValue('Synthetic-Only-934!'); await expect(page.getByLabel('تأكيد كلمة المرور', { exact: true })).toHaveValue('Synthetic-Only-934!'); await expect(page.getByRole('checkbox')).not.toBeChecked();
  expect(await page.evaluate(() => Object.values(localStorage).some(v => v.includes('Synthetic-Only-934!')) || Object.values(sessionStorage).some(v => v.includes('Synthetic-Only-934!')))).toBeFalsy(); await expect(page.locator('.app')).not.toHaveAttribute('inert', '');
});

test('A full selected video really completes before welcome closes; no early timeout', async ({ page }) => {
  await page.goto('/login'); await page.getByRole('button', { name: 'شاهد الترحيب', exact: true }).click(); const film = page.locator('.vg-welcome-film video'); await expect(film).toBeVisible();
  await expect.poll(() => film.evaluate((v: HTMLVideoElement) => v.readyState >= 2 && !v.paused)).toBeTruthy();
  const start = Date.now(); const duration = await film.evaluate((v: HTMLVideoElement) => v.duration); expect(duration).toBeGreaterThan(10);
  await page.waitForTimeout(6500); await expect(page.locator('.vg-welcome-dialog')).toBeVisible(); await expect(page.locator('.vg-welcome-film video')).toHaveCount(1);
  await expect(page.getByRole('button', { name: 'حركي', exact: true })).toHaveCount(0); await expect(page.getByRole('button', { name: 'مداري', exact: true })).toHaveCount(0);
  await expect(page.locator('.vg-welcome-dialog')).toHaveCount(0, { timeout: 30000 }); expect(Date.now() - start).toBeGreaterThan((duration - 1) * 1000); await expect(page.getByRole('button', { name: 'شاهد الترحيب', exact: true })).toBeFocused();
});

test('Fullscreen mobile controls: centered slide, cover crop, no backdrop dismissal', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 }); await page.goto('/login'); await page.getByRole('button', { name: 'شاهد الترحيب', exact: true }).click(); await expect(page.locator('.vg-welcome-film video')).toBeVisible();
  expect(await page.locator('.vg-welcome-dialog').evaluate(el => ({ w: el.clientWidth, h: el.clientHeight }))).toEqual({ w: 390, h: 844 }); const skip = page.locator('.vg-slide-thumb'); const bounds = (await page.locator('.vg-slide-skip').boundingBox())!; expect(Math.abs(bounds.x + bounds.width / 2 - 195)).toBeLessThan(1); expect(bounds.y).toBeGreaterThan(650); expect(await page.locator('.vg-welcome-film video').evaluate(el => getComputedStyle(el).objectFit)).toBe('cover');
  await page.mouse.click(12, 12); await expect(page.locator('.vg-welcome-dialog')).toBeVisible(); await expect.poll(() => page.locator('.vg-welcome-film video').evaluate((v: HTMLVideoElement) => v.currentTime)).toBeGreaterThan(4); await noOverflow(page); await page.screenshot({ path: test.info().outputPath('welcome-mobile.png') }); await skip.press('Enter'); await expect(page.locator('.vg-welcome-dialog')).toHaveCount(0);
});

test('Owner settings upload, preview, choose one film, persist and delete an inactive upload', async ({ page }) => {
  test.skip(!isolated || !owner || !password, 'Requires an authorized isolated database and owner account.'); test.setTimeout(150000);
  await signIn(page, owner); await page.goto('/studio/settings'); await expect(page.getByRole('heading', { name: 'الترحيب والهوية والنصوص', exact: true })).toBeVisible(); const manager = page.locator('#welcome-videos'); await expect(manager.getByRole('radio')).toHaveCount(2);
  await manager.getByRole('radio', { name: /الترحيب الحركي/ }).check(); await manager.getByRole('button', { name: 'حفظ اختيار الترحيب', exact: true }).click(); await expect(manager.getByRole('button', { name: 'حفظ اختيار الترحيب', exact: true })).toBeDisabled(); await page.reload(); await expect(manager.getByRole('radio', { name: /الترحيب الحركي/ })).toBeChecked();
  const publicConfig = await page.request.get('/api/auth/welcome'); expect((await publicConfig.json()).key).toBe('kinetic');
  await manager.getByRole('button', { name: 'معاينة الترحيب الحركي', exact: true }).click(); await expect(page.locator('.vg-welcome-film video')).toHaveAttribute('src', '/brand/welcome-kinetic-silent.mp4'); await page.locator('.vg-slide-thumb').press('Enter');
  await manager.getByLabel('إضافة فيديو ترحيبي', { exact: true }).setInputFiles(resolve('public/brand/welcome-orbit-silent.mp4')); await expect(manager.getByRole('radio')).toHaveCount(3); const uploaded = manager.locator('.vg-welcome-video-item').filter({ hasText: 'welcome-orbit-silent.mp4' }); await expect(uploaded.getByRole('radio')).toBeChecked(); await expect(manager.getByText('اختيار جديد غير محفوظ.', { exact: true })).toBeVisible();
  await manager.getByRole('button', { name: 'حفظ اختيار الترحيب', exact: true }).click(); await expect(uploaded.getByText('المعروض حاليًا', { exact: true })).toBeVisible(); await expect(uploaded.getByRole('button', { name: 'حذف welcome-orbit-silent.mp4', exact: true })).toBeDisabled(); await page.screenshot({ path: test.info().outputPath('owner-welcome-settings.png'), fullPage: true });
  await page.getByRole('button', { name: 'فتح القائمة', exact: true }).click(); await page.getByRole('button', { name: 'تسجيل الخروج', exact: true }).click();
  await page.goto('/login'); await page.getByLabel('اسم المستخدم أو الرقم الأكاديمي', { exact: true }).fill(owner); await page.getByLabel('كلمة المرور', { exact: true }).fill(password); await page.getByRole('button', { name: 'تسجيل الدخول', exact: true }).click(); await expect(page.locator('.vg-welcome-film video')).toHaveAttribute('src', /\/api\/auth\/welcome\/[a-f0-9-]{36}\/content/); await expect.poll(() => page.locator('.vg-welcome-film video').evaluate((v: HTMLVideoElement) => v.readyState >= 2 && v.muted && v.volume === 0)).toBeTruthy(); await page.locator('.vg-slide-thumb').press('Enter'); await page.goto('/studio/settings');
  await manager.getByRole('radio', { name: /الترحيب المداري/ }).check(); await manager.getByRole('button', { name: 'حفظ اختيار الترحيب', exact: true }).click(); await expect(uploaded.getByText('المعروض حاليًا', { exact: true })).toHaveCount(0); await uploaded.getByRole('button', { name: 'حذف welcome-orbit-silent.mp4', exact: true }).click(); await page.getByRole('dialog', { name: 'حذف فيديو غير نشط' }).getByRole('button', { name: 'تأكيد الحذف', exact: true }).click(); await expect(manager.getByRole('radio')).toHaveCount(2);
});
