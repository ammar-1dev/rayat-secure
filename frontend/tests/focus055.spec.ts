import { test, expect, Page } from "@playwright/test";
import { readFileSync } from "node:fs";
const fixture=()=>{test.skip(!process.env.CYBERLABS_FOCUS_FIXTURE,'Supply a fresh isolated integration fixture.');return JSON.parse(readFileSync(process.env.CYBERLABS_FOCUS_FIXTURE!, "utf8"));};
const dir = "../docs/testing-0.5.6/";
test.use({ actionTimeout: 15000 });
test.beforeEach(async ({ page }) => {
  await page.addInitScript(() =>
    localStorage.setItem("cyberlabs_theme", "light"),
  );
});
async function login(page: Page, name: string, password: string) {
  await page.goto("/login");
  await page
    .getByLabel("اسم المستخدم أو الرقم الأكاديمي", { exact: true })
    .fill(name);
  await page.getByLabel("كلمة المرور", { exact: true }).fill(password);
  await page.getByRole("button", { name: "تسجيل الدخول", exact: true }).click();
  await expect(page.locator(".vg-wait-overlay")).toHaveCount(0);
  await expect(page).not.toHaveURL(/login/);
  if (page.url().includes("welcome")) {
    await page.getByRole("checkbox").check();
    await page.getByRole("button", { name: "موافق — ابدأ رحلتي" }).click();
  }
}
async function saved(page: Page) {
  await expect(page.getByText("✓ محفوظ", { exact: true })).toBeVisible();
  await expect(page.locator(".error")).toHaveCount(0);
}
async function ownerHeaders(request: any, f: any) {
  const a = await request.post("/api/auth/login", {
    headers: { "X-CyberLabs": "1" },
    data: { username: f.ownerUsername, password: f.ownerPassword },
  });
  expect(a.status()).toBe(200);
  return {
    "X-CyberLabs": "1",
    Authorization: "Bearer " + (await a.json()).accessToken,
  };
}
test("055 actual wizard → author all five aids → autosave → safe preview → publish lock", async ({
  page,
  request,
  browser,
}) => {
  test.setTimeout(240000);
  const f = fixture(),
    headers = await ownerHeaders(request, f),
    errors: string[] = [],
    play: string[] = [];
  page.on("pageerror", (e) => errors.push(e.message));
  page.on("request", (r) => {
    if (r.url().includes("/api/play/")) play.push(r.url());
  });
  await page.setViewportSize({ width: 1600, height: 1050 });
  await login(page, f.ownerUsername, f.ownerPassword);
  await page.goto("/admin/labs");
  await page.getByRole("button", { name: "إنشاء لاب", exact: true }).click();
  await page
    .getByLabel("اسم اللاب", { exact: true })
    .fill("رحلة التأليف البصري " + Date.now());
  await page
    .getByLabel("الوصف والهدف")
    .fill("شرح وتفكير ومراجعة ذاتية، ثم تدريب قصير.");
  await page.getByLabel("إجمالي النقاط").fill("10");
  await page.screenshot({ path: dir + "01-create-basics.png", fullPage: true });
  await page
    .getByRole("button", { name: "متابعة إلى الهيكل ←", exact: true })
    .click();
  await page.getByLabel("اسم الوحدة الأولى").fill("وحدة الفهم والتطبيق");
  await page.getByLabel("عنوان القسم الأول").fill("درس منظم خطوة بخطوة");
  await page
    .getByRole("button", { name: "إنشاء المسودة وكتابة المحتوى ←" })
    .click();
  await expect(page).toHaveURL(/builder\//);
  await expect(page.locator(".visual-authoring")).toBeVisible();
  const labId = new URL(page.url()).pathname.split("/").pop()!,
    sectionId = new URL(page.url()).searchParams.get("section")!;
  const kinds = [
    ["قائمة مراجعة", "Checklist"],
    ["خطوات متتابعة", "Steps"],
    ["بطاقات التفكير", "Reveal"],
    ["تفاصيل قابلة للطي", "Accordion"],
    ["مثال / تنبيه / خلاصة", "Callout"],
  ];
  for (const [label, kind] of kinds) {
    await page.getByRole("button", { name: /إضافة عنصر إلى الشرح/ }).click();
    await page
      .locator(".canvas-add .actions button")
      .filter({ hasText: label })
      .click();
    await expect(page.locator(".focus-editor")).toBeVisible();
    if (kind === "Callout") {
      await page.getByLabel("طابع الصندوق").selectOption("Summary");
      await page
        .getByRole("textbox", { name: "نص عنصر التركيز", exact: true })
        .fill("خلاصة: وثّق، تحقق، ثم فسّر دون تعميم.");
    } else {
      await page
        .getByLabel("عنوان النقطة 1", { exact: true })
        .fill("أتأكد من مصدر المعلومة");
      await page
        .getByLabel("عنوان النقطة 2", { exact: true })
        .fill("أربط الاستنتاج بالدليل");
      if (kind !== "Checklist") {
        await page
          .getByRole("textbox", { name: "تفصيل النقطة 1", exact: true })
          .fill("ابدأ بمصدر واضح يمكن الرجوع إليه.");
        await page
          .getByRole("textbox", { name: "تفصيل النقطة 2", exact: true })
          .fill("اجعل سبب استنتاجك قابلًا للتحقق.");
      }
    }
    await page
      .getByRole("button", { name: "إغلاق تحرير العنصر", exact: true })
      .click();
  }
  await page.getByRole("button", { name: /إضافة عنصر إلى الشرح/ }).click();
  await page
    .locator(".canvas-add .actions button")
    .filter({ hasText: "شرح منسق وروابط" })
    .click();
  await page
    .getByRole("textbox", { name: "نص العنصر 6", exact: true })
    .fill("نهاية الشرح: التدريب يساعدك على تطبيق ما تعلمته.");
  await page
    .locator(".canvas-block")
    .getByRole("button", { name: "عرض النص بتنسيق الطالب", exact: true })
    .click();
  await page
    .getByRole("button", { name: "إعدادات العنصر", exact: true })
    .click();
  await page.getByLabel("نقاط إكمال العنصر", { exact: true }).fill("8");
  await page.getByLabel("إغلاق لوحة الإعدادات", { exact: true }).click();
  await page.getByRole("button", { name: "+ تدريب", exact: true }).click();
  await page
    .getByLabel("نص التدريب 1", { exact: true })
    .fill("اكتب كلمة دليل.");
  await page.locator(".practice-author-card summary").click();
  await page
    .locator(".practice-author-card")
    .getByLabel("الإجابات المقبولة: إجابة في كل سطر")
    .fill("دليل");
  await page
    .locator(".practice-author-card")
    .getByLabel("تلميح")
    .fill("أربع حروف تبدأ بالدال.");
  await page
    .locator(".practice-author-card")
    .getByLabel("نقاط التدريب")
    .fill("2");
  await saved(page);
  await page
    .getByRole("button", { name: "عرض التسلسل كاملًا للتحرير", exact: true })
    .click();
  await expect(page.locator(".focus-widget")).toHaveCount(5);
  await page.screenshot({
    path: dir + "02-author-all-elements.png",
    fullPage: true,
  });
  await page
    .locator(".practice-panel")
    .screenshot({ path: dir + "03-organized-practice.png" });
  await page.reload();
  await expect(page.locator(".canvas-step-list button")).toHaveCount(6);
  await saved(page);
  const get = await request.get("/api/manage/labs/" + labId, { headers }),
    data = await get.json();
  expect(
    data.definition.modules[0].sections[0].blocks
      .slice(0, 5)
      .map((b: any) => b.kind),
  ).toEqual(kinds.map((k) => k[1]));
  expect(data.definition.modules[0].sections[0].practice[0].points).toBe(2);
  await page.getByRole("button", { name: "معاينة", exact: true }).click();
  await expect(page.getByRole("dialog")).toBeVisible();
  await expect(page.getByRole("dialog").locator(".focus-widget")).toHaveCount(
    5,
  );
  await page
    .getByRole("dialog")
    .locator(".focus-checklist input")
    .first()
    .check();
  expect(play).toEqual([]);
  await page.getByRole("button", { name: "إغلاق", exact: true }).click();
  await page.getByRole("button", { name: "فحص النشر", exact: true }).click();
  await expect(page.getByText(/اللاب اجتاز قواعد النشر/)).toBeVisible();
  await page.screenshot({
    path: dir + "04-review-before-publish.png",
    fullPage: true,
  });
  expect(
    (
      await request.post("/api/manage/labs/" + labId + "/publish", {
        headers,
        data: { published: true },
      })
    ).status(),
  ).toBe(200);
  await page.goto("/builder/" + labId + "?section=" + sectionId);
  await expect(page.getByLabel("عنوان القسم", { exact: true })).toBeDisabled();
  expect(errors).toEqual([]);
  // The exact definition authored above must work in a real student session too.
  const loginResponse=await request.post('/api/auth/login',{headers:{'X-CyberLabs':'1'},data:{username:f.username,password:f.password}});
  const studentHeaders={'X-CyberLabs':'1',Authorization:'Bearer '+(await loginResponse.json()).accessToken};
  expect((await request.post('/api/play/labs/'+labId+'/enroll',{headers:studentHeaders,data:{}})).status()).toBe(200);
  const started=await request.post('/api/play/labs/'+labId+'/start',{headers:studentHeaders,data:{}});
  expect(started.status()).toBe(200);const runId=(await started.json()).id;
  const context=await browser.newContext(),student=await context.newPage();
  await login(student,f.username,f.password);await student.goto('/play/'+runId);
  await expect(student.locator('.focus-checklist input')).toHaveCount(2);
  await expect(student.locator('.focus-checklist')).toContainText('أتأكد من مصدر المعلومة');
  await student.locator('.focus-checklist input').first().check();await student.reload();
  await expect(student.locator('.focus-checklist input:checked')).toHaveCount(1);
  const untouched=await (await request.get('/api/play/runs/'+runId,{headers:studentHeaders})).json();
  expect(untouched.items).toHaveLength(0);expect(untouched.run.points).toBe(0);
  for(let i=0;i<6;i++)await student.locator('.learning-block').getByRole('button',{name:/^التالي/}).click();
  await expect(student.locator('.vg-wait-overlay')).toHaveCount(0);
  await student.locator('.practice-panel input').fill('دليل');
  await expect(student.locator('.practice-panel input')).toHaveValue('دليل');
  await student.locator('.practice-panel').getByRole('button',{name:/تحقق/}).click();
  await expect(student).toHaveURL(new RegExp('/results/'+runId));
  expect((await (await request.get('/api/play/runs/'+runId,{headers:studentHeaders})).json()).run.points).toBe(10);
  await context.close();
});
test("055 checklist 4/7 → reload/session scope → every widget and retained training → explanation review", async ({
  page,
  request,
}) => {
  test.setTimeout(180000);
  const f = fixture();
  await page.setViewportSize({ width: 1440, height: 1000 });
  await login(page, f.username, f.password);
  const events: string[] = [],
    errors: string[] = [];
  page.on("pageerror", (e) => errors.push(e.message));
  page.on("request", (r) => {
    if (r.method() === "POST" && r.url().includes("/api/play/"))
      events.push(r.url());
  });
  await page.goto("/play/" + f.runId);
  await expect(page.locator(".focus-checklist input")).toHaveCount(7);
  for (let i = 0; i < 4; i++)
    await page.locator(".focus-checklist input").nth(i).check();
  await expect(page.locator(".focus-count")).toHaveText("4 من 7");
  expect(events).toEqual([]);
  await page.screenshot({
    path: dir + "05-student-checklist-desktop.png",
    fullPage: true,
  });
  await page.reload();
  await expect(page.locator(".focus-checklist input:checked")).toHaveCount(4);
  await page.setViewportSize({ width: 390, height: 844 });
  expect(
    await page.evaluate(
      () => document.documentElement.scrollWidth <= innerWidth,
    ),
  ).toBeTruthy();
  await page
    .locator(".focus-widget")
    .screenshot({ path: dir + "06-checklist-mobile.png" });
  await page.emulateMedia({ reducedMotion: "reduce" });
  await page.locator(".focus-checklist input").nth(4).focus();
  await page.keyboard.press("Space");
  await expect(page.locator(".focus-count")).toHaveText("5 من 7");
  await page.keyboard.press("Space");
  await expect(page.locator(".focus-count")).toHaveText("4 من 7");
  await page
    .locator(".learning-block")
    .getByRole("button", { name: /^التالي/ })
    .click();
  await expect(page.locator(".focus-steps")).toBeVisible();
  await page
    .getByRole("button", { name: "الخطوة التالية", exact: true })
    .click();
  await expect(page.locator(".focus-step-body")).toContainText(
    "تحقق من البصمة",
  );
  await page
    .locator(".focus-widget")
    .screenshot({ path: dir + "07-steps-mobile.png" });
  await page
    .locator(".learning-block")
    .getByRole("button", { name: /^التالي/ })
    .click();
  await page.locator(".focus-reveal .focus-disclosure button").first().click();
  await expect(
    page.locator(".focus-reveal .focus-disclosure-body").first(),
  ).toBeVisible();
  await page
    .locator(".focus-widget")
    .screenshot({ path: dir + "08-think-reveal.png" });
  await page
    .locator(".learning-block")
    .getByRole("button", { name: /^التالي/ })
    .click();
  await page
    .locator(".focus-accordion .focus-disclosure button")
    .first()
    .click();
  await expect(
    page.locator(".focus-accordion .focus-disclosure-body").first(),
  ).toBeVisible();
  await page
    .locator(".learning-block")
    .getByRole("button", { name: /^التالي/ })
    .click();
  await expect(page.locator(".focus-callout")).toBeVisible();
  await page
    .locator(".learning-block")
    .getByRole("button", { name: /^التالي/ })
    .click();
  await page
    .locator(".learning-block")
    .getByRole("button", { name: /^التالي/ })
    .click();
  await expect(page.locator(".practice-panel")).toBeVisible();
  await page.locator(".practice-panel input").fill("wrong");
  await page
    .locator(".practice-panel")
    .getByRole("button", { name: /تحقق/ })
    .click();
  await expect(page.locator(".practice-panel")).toContainText("اسمها يتكون");
  await page.locator(".practice-panel input").fill("SHA256");
  await page
    .locator(".practice-panel")
    .getByRole("button", { name: /تحقق/ })
    .click();
  await expect(page).toHaveURL(new RegExp("/results/" + f.runId));
  await page.goto("/review/" + f.runId);
  await expect(page.locator(".focus-widget")).toHaveCount(5);
  await expect(page.locator(".practice-panel")).toHaveCount(0);
  const posts = events.length;
  await page.locator(".focus-checklist input").first().check();
  await page.locator(".focus-reveal .focus-disclosure button").first().click();
  expect(events.length).toBe(posts);
  expect(errors).toEqual([]);
});
test("055 mobile panel tabs, keyboard palette, dark focus rendering and no horizontal overflow", async ({
  page,
}) => {
  const f = fixture();
  await page.setViewportSize({ width: 390, height: 844 });
  await login(page, f.ownerUsername, f.ownerPassword);
  await page.goto("/builder/" + f.draftId + "?section=" + f.sectionId);
  await expect(page.locator(".visual-canvas")).toBeVisible();
  await expect(page.locator(".builder-tree")).toBeHidden();
  await page.getByRole("button", { name: "هيكل الدرس", exact: true }).click();
  await expect(page.locator(".builder-tree")).toBeVisible();
  await expect(page.locator(".editor")).toBeHidden();
  await page
    .getByRole("button", { name: "مساحة الكتابة", exact: true })
    .click();
  await page
    .getByRole("button", { name: "إعدادات القسم والعناصر", exact: true })
    .click();
  await expect(page.locator(".visual-inspector")).toBeVisible();
  await expect(page.locator(".visual-canvas")).toBeHidden();
  await page.getByLabel("إغلاق لوحة الإعدادات", { exact: true }).click();
  await page.getByRole("button", { name: /إضافة عنصر إلى الشرح/ }).focus();
  await page.keyboard.press("Enter");
  await expect(page.locator(".canvas-add .actions button")).toHaveCount(8);
  expect(
    await page.evaluate(
      () => document.documentElement.scrollWidth <= innerWidth,
    ),
  ).toBeTruthy();
  await page.screenshot({
    path: dir + "09-mobile-author-palette.png",
    fullPage: true,
  });
  await page.getByRole("button", { name: "تغيير المظهر", exact: true }).click();
  await expect(page.locator(".app")).toHaveClass(/dark/);
  await page
    .locator(".focus-widget")
    .screenshot({ path: dir + "10-dark-checklist.png" });
  expect(
    await page.evaluate(
      () => document.documentElement.scrollWidth <= innerWidth,
    ),
  ).toBeTruthy();
});
