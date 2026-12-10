import { test, expect, Page } from "@playwright/test";
import { readFileSync } from "node:fs";
const fixture = () =>
  JSON.parse(readFileSync(process.env.CYBERLABS_FIXTURE_FILE!, "utf8"));
const A = "11111111-1111-4111-8111-111111111111",
  S = "22222222-2222-4222-8222-222222222222",
  B = "33333333-3333-4333-8333-333333333333";
async function mockBuilder(
  page: Page,
  options: { delay?: number; fail?: number } = {},
) {
  let puts: any[] = [];
  let fail = options.fail || 0;
  let model: any = {
    lab: {
      id: A,
      name: "مسودة الفيديو",
      description: "اختبار حفظ",
      kind: "Mixed",
      totalPoints: 10,
      minutes: 10,
      published: false,
      firstPublishedAt: null,
      revision: 0,
    },
    definition: {
      modules: [
        {
          id: "module",
          name: "وحدة الاختبار",
          points: 10,
          sections: [
            {
              id: S,
              title: "قسم الفيديو",
              type: "Explanation",
              points: 10,
              content: "",
              expectedMinutes: 0,
              practice: [],
              blocks: [
                {
                  id: B,
                  kind: "Video",
                  title: "فيديو أصلي",
                  text: "",
                  points: 10,
                  durationSeconds: 8,
                  assetId: "asset-video",
                  checkpoints: [],
                },
              ],
            },
          ],
        },
      ],
      finalTest: null,
    },
  };
  const errors: string[] = [];
  page.on("pageerror", (e) => errors.push(e.message));
  await page.route("**/api/**", async (route) => {
    const u = new URL(route.request().url()),
      path = u.pathname,
      method = route.request().method();
    const reply = (data: any, status = 200) =>
      route.fulfill({
        status,
        contentType: "application/json",
        body: JSON.stringify(data),
      });
    if (path === "/api/auth/refresh")
      return reply({
        accessToken: "mock",
        user: {
          id: "owner",
          username: "owner",
          fullName: "مالك الاختبار",
          role: "SuperAdmin",
          approval: "Approved",
          active: true,
          mustChangePassword: false,
        },
      });
    if (path === "/api/manage/labs/" + A && method === "GET")
      return reply(model);
    if (
      path === "/api/manage/labs/44444444-4444-4444-8444-444444444444" &&
      method === "GET"
    )
      return reply({
        ...structuredClone(model),
        lab: {
          ...model.lab,
          id: "44444444-4444-4444-8444-444444444444",
          name: "مسودة أخرى",
        },
      });
    if (path === "/api/assets/upload") {
      await new Promise((r) => setTimeout(r, 800));
      return reply({
        id: "late-asset",
        name: "new.mp4",
        durationSeconds: 8,
        bytes: 20,
      });
    }
    if (path === "/api/manage/labs/" + A && method === "PUT") {
      const body = route.request().postDataJSON();
      puts.push(body);
      if (options.delay) await new Promise((r) => setTimeout(r, options.delay));
      if (fail) {
        const status = fail;
        fail = 0;
        return reply(
          {
            message:
              status === 409 ? "تعارض نسخة للاختبار" : "فشل حفظ للاختبار",
            code: status === 409 ? "CONCURRENT_UPDATE" : "VALIDATION_ERROR",
          },
          status,
        );
      }
      model = {
        lab: { ...model.lab, ...body, revision: model.lab.revision + 1 },
        definition: body.definition,
      };
      delete model.lab.definition;
      return reply({ ...model.lab, definition: model.definition });
    }
    if (path === "/api/assets")
      return reply({
        total: 1,
        items: [
          {
            id: "asset-video",
            name: "lesson.mp4",
            bytes: 1024,
            durationSeconds: 8,
          },
        ],
      });
    if (path.endsWith("/content"))
      return route.fulfill({ status: 204, body: "" });
    return reply({ items: [], total: 0 });
  });
  await page.goto("/builder/" + A+"?section="+S);
  await expect(
    page.getByRole("heading", { name: "مسودة الفيديو", exact: true }),
  ).toBeVisible();
  await page
    .locator(".builder-tree")
    .getByRole("button", { name: /قسم الفيديو/ })
    .click();
  if(await page.getByRole("button",{name:"فتح الإعدادات التفصيلية",exact:true}).count())await page.getByRole("button",{name:"فتح الإعدادات التفصيلية",exact:true}).click();
  return { puts, errors, get: () => model };
}
test("No-op save then editing an attached video issues a real save and survives reload", async ({
  page,
}) => {
  const m = await mockBuilder(page);
  await page.getByRole("button", { name: "حفظ", exact: true }).click();
  await expect(page.locator(".save-status")).toHaveText("✓ محفوظ");
  expect(m.puts).toHaveLength(0);
  await page
    .getByLabel("عنوان الكتلة", { exact: true })
    .fill("عنوان فيديو محفوظ");
  await page.getByRole("button", { name: "حفظ", exact: true }).click();
  await expect.poll(() => m.puts.length).toBe(1);
  await expect(page.locator(".save-status")).toHaveText("✓ محفوظ");
  expect(m.get().definition.modules[0].sections[0].blocks[0].title).toBe(
    "عنوان فيديو محفوظ",
  );
  expect(m.get().definition.modules[0].sections[0].blocks[0].assetId).toBe(
    "asset-video",
  );
  await page.reload();
  await page
    .locator(".builder-tree")
    .getByRole("button", { name: /قسم الفيديو/ })
    .click();
  if(await page.getByRole("button",{name:"فتح الإعدادات التفصيلية",exact:true}).count())await page.getByRole("button",{name:"فتح الإعدادات التفصيلية",exact:true}).click();
  await expect(page.getByLabel("عنوان الكتلة", { exact: true })).toHaveValue(
    "عنوان فيديو محفوظ",
  );
  expect(m.errors).toEqual([]);
});
test("No-op save does not block subsequent autosave", async ({ page }) => {
  const m = await mockBuilder(page);
  await page.getByRole("button", { name: "حفظ", exact: true }).click();
  await page
    .getByLabel("عنوان الكتلة", { exact: true })
    .fill("حفظ تلقائي بعد حفظ فارغ");
  await expect.poll(() => m.puts.length).toBe(1);
  await expect(page.locator(".save-status")).toHaveText("✓ محفوظ");
});
test("Changes made while a save is in flight are drained with the next revision", async ({
  page,
}) => {
  const m = await mockBuilder(page, { delay: 700 });
  const field = page.getByLabel("عنوان الكتلة", { exact: true });
  await field.fill("النسخة الأولى");
  await page.getByRole("button", { name: "حفظ", exact: true }).click();
  await expect.poll(() => m.puts.length).toBe(1);
  await field.fill("التعديل الأحدث");
  await expect.poll(() => m.puts.length).toBe(2);
  await expect(page.locator(".save-status")).toHaveText("✓ محفوظ");
  expect(m.puts[1].revision).toBe(1);
  expect(m.get().definition.modules[0].sections[0].blocks[0].title).toBe(
    "التعديل الأحدث",
  );
});
test("Failed save remains dirty; explicit retry confirms server persistence", async ({
  page,
}) => {
  const m = await mockBuilder(page, { fail: 400 });
  await page
    .getByLabel("عنوان الكتلة", { exact: true })
    .fill("تعديل يحتاج إعادة حفظ");
  await page.getByRole("button", { name: "حفظ", exact: true }).click();
  await expect(page.locator(".save-status")).toContainText("غير محفوظة");
  await expect(page.getByText("فشل حفظ للاختبار").first()).toBeVisible();
  await page.getByRole("button", { name: "حفظ", exact: true }).click();
  await expect(page.locator(".save-status")).toHaveText("✓ محفوظ");
  expect(m.puts).toHaveLength(2);
});
test("Revision conflict never silently overwrites the server", async ({
  page,
}) => {
  const m = await mockBuilder(page, { fail: 409 });
  await page.getByLabel("عنوان الكتلة", { exact: true }).fill("تعارض");
  await page.getByRole("button", { name: "حفظ", exact: true }).click();
  await expect(page.getByText("تعارض نسخة للاختبار").first()).toBeVisible();
  await page.getByRole("button", { name: "حفظ", exact: true }).click();
  await expect(
    page.getByText(/تعارض نسخة: افتح نسخة جديدة/).first(),
  ).toBeVisible();
  expect(m.puts).toHaveLength(1);
  expect(m.get().lab.revision).toBe(0);
});
test("Point diagnostics expose section allowance, usage and excess without preventing draft save", async ({
  page,
}) => {
  const m = await mockBuilder(page);
  await page.getByLabel("نقاط إكمال الكتلة", { exact: true }).fill("25");
  await expect(page.locator(".budget-panel")).toContainText("التجاوز");
  await expect(page.locator(".budget-panel")).toContainText("15");
  await expect(page.locator(".budget-panel")).toContainText("فيديو أصلي");
  await page.getByRole("button", { name: "حفظ", exact: true }).click();
  await expect(page.locator(".save-status")).toHaveText("✓ محفوظ");
  expect(m.puts[0].definition.modules[0].sections[0].blocks[0].points).toBe(25);
});
test("Checkpoint authoring supports all three types and multi-correct option editing", async ({
  page,
}) => {
  await mockBuilder(page);
  await page.getByRole("button", { name: "سؤال فيديو", exact: true }).click();
  const editor = page.locator(".checkpoint-editor");
  await editor.getByLabel("نوع سؤال الفيديو").selectOption("TrueFalse");
  await expect(editor.getByLabel("خيار سؤال الفيديو 1")).toHaveValue("صح");
  await expect(editor.getByLabel("خيار سؤال الفيديو 2")).toHaveValue("خطأ");
  await editor.getByLabel("نوع سؤال الفيديو").selectOption("MultipleChoice");
  await editor.getByRole("button", { name: "إضافة خيار" }).click();
  await editor.getByLabel("إجابة صحيحة 3").check();
  await expect(editor.getByLabel("إجابة صحيحة 1")).toBeChecked();
  await expect(editor.getByLabel("إجابة صحيحة 3")).toBeChecked();
  await editor.getByLabel("نوع سؤال الفيديو").selectOption("SingleChoice");
  await expect(editor.locator("input[type=radio]:checked")).toHaveCount(1);
});
async function login(page: Page, username: string, password: string) {
  await page.goto("/login");
  await page.getByLabel("اسم المستخدم أو الرقم الأكاديمي", { exact: true }).fill(username);
  await page.getByLabel("كلمة المرور", { exact: true }).fill(password);
  await page.getByRole("button", { name: "تسجيل الدخول", exact: true }).click();
  await expect(page.getByRole("heading", { name: /أهلًا،/ })).toBeVisible();
}
test("Completed deep links show results; read-only lessons have no exam or tracking UI", async ({
  page,
}) => {
  test.skip(!process.env.CYBERLABS_FIXTURE_FILE);
  const f = fixture();
  await login(page, f.finishedUsername, f.password);
  await page.goto("/play/" + f.finishedRunId);
  await expect(page).toHaveURL("/results/" + f.finishedRunId);
  await expect(
    page.getByRole("heading", { name: "ملخص اللاب المنتهي" }),
  ).toBeVisible();
  await expect(page.locator(".result-metrics")).toContainText("92.5 / 100");
  await expect(page.locator(".exam-result li")).toHaveCount(2);
  await page.getByRole("link", { name: "مراجعة الشرح — اطلاع فقط" }).click();
  await expect(page).toHaveURL("/review/" + f.finishedRunId);
  await expect(
    page.locator(
      ".question,.checkpoint-question,.score,.attempt-bar,.practice-panel,.video-progress",
    ),
  ).toHaveCount(0);
  await expect(page.locator(".review-lesson video")).toHaveCount(1);
  const writes: string[] = [];
  page.on("request", (r) => {
    if (r.method() !== "GET" && r.url().includes("/api/play/"))
      writes.push(r.url());
  });
  await page
    .locator(".review-lesson video")
    .evaluate((v: HTMLVideoElement) => v.play());
  await page.waitForTimeout(2300);
  expect(writes).toEqual([]);
  await page.setViewportSize({ width: 390, height: 844 });
  expect(
    await page.evaluate(
      () => document.documentElement.scrollWidth <= innerWidth,
    ),
  ).toBeTruthy();
});
test("Live enrollment, automatic content/section advance, batch exams, retries and final locking", async ({
  page,
}) => {
  test.skip(!process.env.CYBERLABS_FIXTURE_FILE);
  test.setTimeout(90000);
  const f = fixture(),
    errors: string[] = [];
  page.on("pageerror", (e) => errors.push(e.message));
  page.on("dialog", (d) => d.accept());
  await login(page, f.username, f.password);
  await page.goto("/labs/" + f.labId);
  await expect(
    page.getByRole("heading", { name: "ماذا ستتعلم في هذا اللاب؟" }),
  ).toBeVisible();
  await page
    .getByRole("button", { name: "التسجيل في اللاب", exact: true })
    .click();
  await expect(page).toHaveURL("/labs/" + f.labId);
  await page.getByRole("button", { name: "ابدأ اللاب", exact: true }).click();
  await expect(page).toHaveURL(/\/play\//);
  const runId = page.url().split("/").pop()!;
  await expect(page.locator(".lesson h2")).toHaveText("المقدمة");
  await expect(page.locator('.assistant-compose textarea')).toBeDisabled();
  await page.locator('.clarification-card button').click();await expect(page.locator('.assistant-answer')).toContainText(f.clarification.answer);
  await page.reload();await page.locator('.clarification-card button').click();await expect(page.locator('.assistant-answer')).toContainText(f.clarification.answer);
  await expect(page.locator('.clarification-card')).toContainText('دون خصم جديد');
  await page
    .getByRole("button", { name: "التالي — حفظ التقدم", exact: true })
    .click();
  await expect(page.locator(".lesson h2")).toHaveText("تعلّم بالفيديو");
  await page
    .getByRole("button", { name: "التالي — حفظ التقدم", exact: true })
    .click();
  await page.getByRole('button',{name:'ملء الشاشة / عودة',exact:true}).click();
  await expect.poll(()=>page.evaluate(()=>!!document.fullscreenElement)).toBeTruthy();
  await page.getByRole("button", { name: "بدء / استئناف المشاهدة" }).click();
  for (const cp of f.checkpoints) {
    const form = page.locator(".checkpoint-question");
    await expect(
      form.getByRole("heading", { name: cp.question.text }),
    ).toBeVisible({ timeout: 15000 });
    for (const o of cp.question.options.filter((x: any) => x.correct))
      await form.getByLabel(o.text, { exact: true }).check();
    await form.getByRole("button", { name: "تحقق من الإجابة" }).click();
    await expect(page.locator(".vg-wait-overlay")).toBeVisible();
    expect(await page.evaluate(()=>!!document.fullscreenElement?.querySelector(".vg-wait-overlay"))).toBeTruthy();
    await expect(form.getByText('إجابة صحيحة، أحسنت!')).toBeVisible();
    expect(await page.locator('.verified-video video').evaluate((v:HTMLVideoElement)=>v.paused)).toBeTruthy();
    const bounds=await form.boundingBox(),stage=await page.locator('.verified-video').boundingBox();expect(bounds!.y).toBeGreaterThanOrEqual(stage!.y);expect(bounds!.y).toBeLessThan(stage!.y+stage!.height);
    await form.getByRole('button',{name:'مواصلة الفيديو',exact:true}).click();
    await expect(form).toHaveCount(0);
  }
  await expect(page.locator(".lesson h2")).toHaveText("اختبار شامل", {
    timeout: 15000,
  });
  await page.getByRole("button", { name: "بدء الاختبار", exact: true }).click();
  await expect(page.locator(".question")).toHaveCount(2);
  await expect(page.locator(".exam-batch-note")).toContainText(
    "جميع أسئلة المحاولة",
  );
  for (let i = 0; i < f.questions.length; i++) {
    const q = f.questions[i],
      box = page
        .locator(".question")
        .filter({
          has: page.getByRole("heading", { name: new RegExp(q.text) }),
        });
    for (const o of q.options.filter((o: any) =>
      i === 0 ? !o.correct : o.correct,
    ))
      await box.getByLabel(o.text, { exact: true }).check();
  }
  await page.getByRole("button", { name: "تسليم الاختبار كاملًا" }).click();
  await expect(page.locator('.attempt-result-page')).toContainText('66.67%');
  await page.getByRole('button',{name:'تأكيد النتيجة وعرض مراجعة الإجابات'}).click();
  await expect(page.locator(".guidance")).toHaveCount(1);
  await expect(page.locator('.review-option')).toHaveCount(3);
  await expect(page.locator('.review-option.correct')).toHaveCount(0);
  await expect(page.getByText('إجابة صحيحة لم تخترها')).toHaveCount(0);
  await page.getByRole('button',{name:'متابعة الوحدة'}).click();
  await expect(page.locator('.question')).toHaveCount(0);
  await page.getByRole("button", { name: "محاولة أخرى", exact: true }).click();
  await expect(page.locator(".attempt-bar")).toContainText("المحاولة 2");
  for (const q of f.questions) {
    const box = page
      .locator(".question")
      .filter({ has: page.getByRole("heading", { name: new RegExp(q.text) }) });
    for (const o of q.options.filter((o: any) => o.correct))
      await box.getByLabel(o.text, { exact: true }).check();
  }
  await page.getByRole("button", { name: "تسليم الاختبار كاملًا" }).click();
  await expect(page.locator('.attempt-result-page')).toContainText('100%');
  await expect(page.locator('.attempt-result-page')).toContainText('90.5 / 100');
  await page.getByRole('button',{name:'إنهاء اللاب والعودة للرئيسية'}).click();
  await expect(page).toHaveURL('/');
  await page.goto('/play/'+runId);
  await expect(page).toHaveURL("/results/" + runId);
  await expect(page.locator(".result-metrics")).toContainText("90.5 / 100");
  await page.goto("/labs/" + f.labId);
  await expect(
    page.getByRole("link", { name: "عرض ملخص النتيجة" }),
  ).toBeVisible();
  await expect(
    page.getByRole("button", { name: "ابدأ اللاب", exact: true }),
  ).toHaveCount(0);
  expect(errors).toEqual([]);
});

test("A late upload cannot mutate another lab after SPA navigation", async ({
  page,
}) => {
  const m = await mockBuilder(page);
  await page
    .locator('input[type=file][accept*=".mp4"]')
    .setInputFiles({
      name: "new.mp4",
      mimeType: "video/mp4",
      buffer: Buffer.from("mock upload"),
    });
  await page.evaluate(() => {
    history.pushState({}, "", "/builder/44444444-4444-4444-8444-444444444444");
    window.dispatchEvent(new PopStateEvent("popstate"));
  });
  await expect(
    page.getByRole("heading", { name: "مسودة أخرى", exact: true }),
  ).toBeVisible();
  await page.waitForTimeout(1100);
  await expect(page.locator(".save-status")).toHaveText("✓ محفوظ");
  expect(m.puts).toHaveLength(0);
  expect(m.errors).toEqual([]);
});

test('Rich editor persists selection bold, font, size, color, two list items and clarification cost',async({page})=>{
 const m=await mockBuilder(page);await page.getByRole('button',{name:'إضافة سؤال توضيحي',exact:true}).click();await page.getByLabel('تكلفة كشف الحل',{exact:true}).fill('1');const editor=page.getByRole('textbox',{name:'الحل التوضيحي',exact:true}),toolbar=editor.locator('..');await editor.fill('نص منسق\nعنصر ثان');await editor.press('Control+a');await toolbar.getByTitle('عريض',{exact:true}).click();await toolbar.getByLabel('نوع الخط',{exact:true}).selectOption('Arial');await toolbar.getByLabel('حجم الخط',{exact:true}).selectOption('5');await toolbar.getByLabel('لون الخط',{exact:true}).fill('#dc3456');await toolbar.getByRole('button',{name:'قائمة',exact:true}).click();
 await page.getByRole('button',{name:'حفظ',exact:true}).click();await expect(page.locator('.save-status')).toHaveText('✓ محفوظ');const question=m.get().definition.modules[0].sections[0].clarifications[0];const blocks=JSON.parse(question.answer.slice(8));expect(blocks.filter((b:any)=>b.tag==='li')).toHaveLength(2);const runs=blocks.flatMap((b:any)=>b.runs).filter((r:any)=>r.text.trim());expect(runs.every((r:any)=>r.bold&&r.font==='Arial'&&r.size===24&&r.color==='#dc3456')).toBeTruthy();expect(question.cost).toBe(1);await page.reload();await page.locator('.builder-tree').getByRole('button',{name:/قسم الفيديو/}).click();await page.getByRole('button',{name:'فتح الإعدادات التفصيلية',exact:true}).click();await expect(page.getByRole('textbox',{name:'الحل التوضيحي',exact:true}).locator('li')).toHaveCount(2);expect(await page.getByRole('textbox',{name:'الحل التوضيحي',exact:true}).locator('li span').first().evaluate((e:HTMLElement)=>e.style.color)).toBe('rgb(220, 52, 86)');expect(m.errors).toEqual([]);
});
test('Achievement scope and resource remain selected while changing rule and saving',async({page})=>{test.skip(!process.env.CYBERLABS_FIXTURE_FILE);const f=fixture();const errors:string[]=[];page.on('pageerror',e=>errors.push(e.message));await page.goto('/login');await page.getByLabel('اسم المستخدم أو الرقم الأكاديمي',{exact:true}).fill(f.ownerUsername);await page.getByLabel('كلمة المرور',{exact:true}).fill(f.ownerPassword);await page.getByRole('button',{name:'تسجيل الدخول',exact:true}).click();await page.waitForURL('/admin');await page.goto('/admin/achievements');await page.getByRole('button',{name:'إنجاز جديد',exact:true}).click();const modal=page.getByRole('dialog');await modal.getByLabel('اسم الإنجاز',{exact:true}).fill('إنجاز اختبار '+Date.now());await modal.getByLabel('نطاق الإنجاز',{exact:true}).selectOption('Lab');await expect(modal.getByLabel('المورد المرتبط',{exact:true}).locator('option')).not.toHaveCount(1);await modal.getByLabel('المورد المرتبط',{exact:true}).selectOption(f.labId);await modal.getByLabel('شرط المنح',{exact:true}).selectOption('Points');await expect(modal.getByLabel('نطاق الإنجاز',{exact:true})).toHaveValue('Lab');await expect(modal.getByLabel('المورد المرتبط',{exact:true})).toHaveValue(f.labId);await modal.getByRole('button',{name:'حفظ التعريف',exact:true}).click();await expect(modal).toHaveCount(0);expect(errors).toEqual([]);});
test('Homepage branding, separate filters, legal page and mobile layout',async({page})=>{await page.goto('/');await expect(page.locator('.vg-wordmark').first()).toContainText('RayatSecure');await page.locator('.vg-filter-popover summary').click();await expect(page.getByLabel('المستوى الدراسي',{exact:true})).toBeVisible();await expect(page.getByLabel('الصعوبة',{exact:true})).toBeVisible();await page.setViewportSize({width:390,height:844});expect(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth)).toBeTruthy();await page.goto('/policy');await expect(page.getByRole('heading',{name:'الخصوصية والبيانات',exact:true})).toBeVisible();await page.goto('/register');await expect(page.locator('input[type=checkbox]')).not.toBeChecked();await expect(page.getByRole('button',{name:'إنشاء الحساب',exact:true})).toBeEnabled();});
