import { test, expect, Page } from "@playwright/test";
import { readFileSync } from "node:fs";
const fixture=()=>{test.skip(!process.env.CYBERLABS_COURSEWORK_FIXTURE,'Supply a fresh isolated integration fixture.');return JSON.parse(readFileSync(process.env.CYBERLABS_COURSEWORK_FIXTURE!, "utf8"));};
async function login(page: Page, f: any) {
  await page.goto("/login");
  await page
    .getByLabel("اسم المستخدم أو الرقم الأكاديمي", { exact: true })
    .fill(f.ownerUsername);
  await page.getByLabel("كلمة المرور", { exact: true }).fill(f.ownerPassword);
  await page.getByRole("button", { name: "تسجيل الدخول", exact: true }).click();
  await expect(page.locator(".vg-wait-overlay")).toHaveCount(0);
}
test("visual authoring has actual learner order, inline text/media, drag and keyboard reorder, checkpoint types, durable autosave and safe preview", async ({
  page,
  request,
}) => {
  test.setTimeout(240000);
  const f = fixture(),
    errors: string[] = [],
    plays: string[] = [];
  page.on("pageerror", (e) => errors.push(e.message));
  page.on("request", (r) => {
    if (r.url().includes("/api/play/")) plays.push(r.url());
  });
  page.on("dialog", (d) => d.accept());
  const auth = await request.post("/api/auth/login", {
      headers: { "X-CyberLabs": "1" },
      data: { username: f.ownerUsername, password: f.ownerPassword },
    }),
    token = (await auth.json()).accessToken,
    headers = { "X-CyberLabs": "1", Authorization: "Bearer " + token };
  const sid = crypto.randomUUID(),
    first = crypto.randomUUID();
  const response = await request.post("/api/manage/labs", {
    headers,
    data: {
      name: "مختبر التأليف البصري " + Date.now(),
      description: "مسودة اختبار معزولة بلا نتائج طلاب",
      kind: "Mixed",
      minutes: 15,
      totalPoints: 10,
      revision: 0,
      definition: {
        modules: [
          {
            id: crypto.randomUUID(),
            name: "وحدة الشبكات",
            points: 10,
            sections: [
              {
                id: sid,
                title: "شرح الشبكة",
                type: "Explanation",
                content: "المقدمة تظهر أولًا للطالب.",
                points: 10,
                blocks: [
                  {
                    id: first,
                    kind: "Text",
                    title: "الفكرة الأولى",
                    text: "نص أول قبل الصورة.",
                    points: 10,
                    checkpoints: [],
                  },
                ],
              },
            ],
          },
        ],
        finalTest: null,
      },
    },
  });
  expect(response.status()).toBe(200);
  const id = (await response.json()).id;
  await login(page, f);
  await page.setViewportSize({ width: 1700, height: 1100 });
  await page.goto("/builder/" + id+"?section="+sid);
  await page
    .locator(".builder-tree")
    .getByRole("button", { name: /شرح الشبكة/ })
    .click();
  await expect(page.locator(".visual-authoring")).toBeVisible();
  await expect(page.locator(".canvas-block")).toHaveCount(1);
  const intro = await page.locator(".canvas-reading").first().boundingBox(),
    block = await page.locator(".canvas-block").boundingBox();
  expect(intro!.y).toBeLessThan(block!.y);
  await page
    .getByRole("button", { name: "تحرير مقدمة القسم", exact: true })
    .click();
  await page
    .getByRole("textbox", { name: "مقدمة القسم", exact: true })
    .fill("المقدمة المحررة في موضعها الحقيقي.");
  await page
    .getByRole("button", { name: "عرض النص بتنسيق الطالب", exact: true })
    .click();
  await page.getByRole("button",{name:/إضافة عنصر إلى الشرح/}).click();
  await page
    .locator(".canvas-add .actions")
    .getByRole("button", { name: /نص/ })
    .click();
  await page
    .getByLabel("عنوان العنصر 2", { exact: true })
    .fill("الفكرة الثانية");
  await page
    .getByRole("textbox", { name: "نص العنصر 2", exact: true })
    .fill("نص ثانٍ، يأتي بعد النص الأول.");
  await page
    .getByRole("button", { name: "عرض النص بتنسيق الطالب", exact: true })
    .click();
  await expect(page.locator(".canvas-block")).toHaveCount(1);
  await page.getByRole("button", { name: "رفع العنصر 2", exact: true }).click();
  await expect(page.locator(".canvas-step-list button").first()).toContainText(
    "الفكرة الثانية",
  );
  await page.getByRole("button", { name: "خفض العنصر 1", exact: true }).click();
  await expect(page.locator(".canvas-step-list button").first()).toContainText(
    "الفكرة الأولى",
  );
  await page.getByRole("button",{name:/إضافة عنصر إلى الشرح/}).click();
  await page
    .locator(".canvas-add .actions")
    .getByRole("button", { name: /صورة/ })
    .click();
  await page
    .locator(".visual-canvas input[type=file]")
    .setInputFiles(process.env.CYBERLABS_TEST_IMAGE!);
  await expect(page.locator(".visual-canvas img.lesson-image")).toBeVisible();
  expect(
    await page
      .locator(".visual-canvas img.lesson-image")
      .evaluate((e: HTMLImageElement) => e.naturalWidth),
  ).toBeGreaterThan(0);
  await page.getByLabel("عنوان العنصر 3", { exact: true }).fill("شكل الشبكة");
  await page.getByRole("button",{name:/إضافة عنصر إلى الشرح/}).click();
  await page
    .locator(".canvas-add .actions")
    .getByRole("button", { name: /فيديو/ })
    .click();
  await page
    .locator(".visual-canvas input[type=file]")
    .setInputFiles(process.env.CYBERLABS_TEST_MP4!);
  await expect(page.locator(".visual-canvas video")).toBeVisible();
  await page.getByLabel("عنوان العنصر 4", { exact: true }).fill("شرح مرئي");
  await page.getByRole("button", {name:"إعدادات العنصر",exact:true}).click();
  await page
    .getByRole("button", { name: "إضافة سؤال فيديو", exact: true })
    .click();
  const cp = page.locator(".visual-inspector .checkpoint-editor");
  await cp.getByLabel("نوع سؤال الفيديو").selectOption("TrueFalse");
  await expect(cp.getByLabel("خيار سؤال الفيديو 1")).toHaveValue("صح");
  await cp.getByLabel("نوع سؤال الفيديو").selectOption("MultipleChoice");
  await cp.getByRole("button", { name: "إضافة خيار", exact: true }).click();
  await cp.getByLabel("إجابة صحيحة 3", { exact: true }).check();
  await expect(cp.getByLabel("إجابة صحيحة 1", { exact: true })).toBeChecked();
  await cp.getByLabel("نوع سؤال الفيديو").selectOption("SingleChoice");
  await expect(
    cp.getByLabel("إجابة صحيحة 3", { exact: true }),
  ).not.toBeChecked();
  const step = page.locator(".canvas-step-list button");
  await step.nth(2).dragTo(step.nth(1));
  await expect(step.nth(1)).toContainText("شكل الشبكة");
  await expect(page.getByText("✓ محفوظ", { exact: true })).toBeVisible();
  await page.reload();
  await page
    .locator(".builder-tree")
    .getByRole("button", { name: /شرح الشبكة/ })
    .click();
  await expect(page.locator(".canvas-step-list button").nth(1)).toContainText(
    "شكل الشبكة",
  );
  await expect(page.locator(".canvas-reading").first()).toContainText(
    "المقدمة المحررة",
  );
  await page
    .getByRole("button", { name: "عرض التسلسل كاملًا للتحرير", exact: true })
    .click();
  await expect(page.locator(".canvas-block")).toHaveCount(4);
  await page.screenshot({
    path: "../docs/testing-0.5.6/regression-visual-authoring.png",
    fullPage: true,
  });
  await page.setViewportSize({width:390,height:844});
  expect(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth)).toBeTruthy();
  await page.screenshot({path:'../docs/testing-0.5.6/regression-visual-mobile.png',fullPage:true});
  await page.setViewportSize({width:1700,height:1100});
  await page.getByRole("button", { name: "معاينة", exact: true }).click();
  await expect(page.getByRole("dialog")).toBeVisible();
  expect(plays).toEqual([]);
  await page.getByRole("button", { name: "إغلاق", exact: true }).click();
  const published = await request.post("/api/manage/labs/" + id + "/publish", {
    headers,
    data: { published: true },
  });
  expect(published.status(), await published.text()).toBe(200);
  await page.reload();
  await page
    .locator(".builder-tree")
    .getByRole("button", { name: /شرح الشبكة/ })
    .click();
  await expect(page.getByLabel("عنوان القسم", { exact: true })).toBeDisabled();
  await expect(
    page.getByRole("button", { name: "تحرير مقدمة القسم", exact: true }),
  ).toBeDisabled();
  await expect(
    page.locator(".visual-authoring [contenteditable=true]"),
  ).toHaveCount(0);
  expect(errors).toEqual([]);
});
test("coursework owner settings remain usable in mobile light layout", async ({
  page,
}) => {
  const f = fixture();
  await page.setViewportSize({ width: 390, height: 844 });
  await page.addInitScript(() =>
    localStorage.setItem("cyberlabs_theme", "light"),
  );
  await login(page, f);
  await page.goto("/owner/assignments");
  await expect(
    page.getByRole("heading", { name: "إدارة نظام التكاليف", exact: true }),
  ).toBeVisible();
  expect(
    await page.evaluate(
      () => document.documentElement.scrollWidth <= innerWidth,
    ),
  ).toBeTruthy();
  await page.screenshot({
    path: "../docs/testing-0.5.6/regression-coursework-mobile.png",
    fullPage: true,
  });
});
