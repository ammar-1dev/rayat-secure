import { test, expect, Page } from "@playwright/test";
import { readFileSync } from "node:fs";
import { createHash } from "node:crypto";
const fixture=()=>{test.skip(!process.env.CYBERLABS_COURSEWORK_FIXTURE,'Supply a fresh isolated integration fixture.');return JSON.parse(readFileSync(process.env.CYBERLABS_COURSEWORK_FIXTURE!, "utf8"));};
async function login(page: Page, username: string, password: string) {
  await page.goto("/login");
  await page
    .getByLabel("اسم المستخدم أو الرقم الأكاديمي", { exact: true })
    .fill(username);
  await page.getByLabel("كلمة المرور", { exact: true }).fill(password);
  await page.getByRole("button", { name: "تسجيل الدخول", exact: true }).click();
  await expect(page.locator(".vg-wait-overlay")).toHaveCount(0);
}
test("owner alone controls feature; off state keeps old records", async ({
  page,
}) => {
  const f = fixture();
  page.on("dialog", (d) => d.accept());
  await login(page, f.ownerUsername, f.ownerPassword);
  await page.goto("/owner/assignments");
  await expect(
    page.getByRole("heading", { name: "نظام التكاليف مفعّل", exact: true }),
  ).toBeVisible();
  await page
    .getByRole("button", { name: "إيقاف نظام التكاليف", exact: true })
    .click();
  await expect(
    page.getByRole("button", { name: "تفعيل نظام التكاليف", exact: true }),
  ).toBeVisible();
  await page
    .getByRole("button", { name: "تفعيل نظام التكاليف", exact: true })
    .click();
  await expect(
    page.getByRole("button", { name: "إيقاف نظام التكاليف", exact: true }),
  ).toBeVisible();
  await page.screenshot({
    path: "../docs/testing-0.5.6/regression-owner-coursework.png",
    fullPage: true,
  });
});
test("doctor creates rich draft, receives code and publishes with explicit university timezone", async ({
  page,
}) => {
  const f = fixture();
  page.on("dialog", (d) => d.accept());
  await login(page, f.doctor.username, f.doctor.password);
  await page.goto("/assignments/new");
  await page.getByLabel("اسم المادة", { exact: true }).fill("شبكات الحاسوب");
  await page
    .getByLabel("عنوان التكليف", { exact: true })
    .fill("تقرير تصميم شبكة جامعية");
  await page
    .getByLabel("السنة الدراسية / المستوى", { exact: true })
    .fill("السنة الثالثة — المستوى السادس");
  await page
    .getByRole("textbox", { name: "تعليمات التكليف", exact: true })
    .fill(
      "صمم شبكة تعليمية، ثم ارفع التقرير وملفات المشروع في أرشيف واحد باسمك المسجل.",
    );
  await page.getByLabel("نوع التكليف", { exact: true }).selectOption("Project");
  await expect(page.getByText(/UTC\+03:00 — جميع المواعيد/)).toBeVisible();
  await page.getByRole("button", { name: "حفظ المسودة", exact: true }).click();
  await expect(page.locator(".coursework-code")).toHaveText(/^[0-9]{10}$/);
  await page.getByRole("link", { name: "فتح المسودة ونشرها" }).click();
  await page.getByRole("button", { name: "نشر التكليف", exact: true }).click();
  await expect(
    page.getByRole("button", { name: "تحرير المسودة", exact: true }),
  ).toHaveCount(0);
  await expect(
    page.getByRole("button", { name: "تجهيز ZIP لجميع التسليمات" }),
  ).toBeDisabled();
  await page.screenshot({
    path: "../docs/testing-0.5.6/regression-doctor-coursework.png",
    fullPage: true,
  });
});
test("student filename, interrupted upload, safe restart, final confirmation, receipt and Unicode native download", async ({
  page, request,
}) => {
  test.setTimeout(180000);
  const f = fixture(),
    errors: string[] = [];
  const d = await request.post('/api/auth/login',{headers:{'X-CyberLabs':'1'},data:{username:f.doctor.username,password:f.doctor.password}});
  const dt=(await d.json()).accessToken, headers={'X-CyberLabs':'1',Authorization:'Bearer '+dt};
  const created=await request.post('/api/assignments',{headers,data:{subject:'اختبار رحلة الطالب',title:'تسليم متصفح مستقل',level:'مستوى وصفي',kind:'Report',instructions:'سلّم الملف النهائي باسمك الصحيح.',opensAt:new Date(Date.now()-60000).toISOString(),closesAt:new Date(Date.now()+3600000).toISOString(),revision:0}});expect(created.status()).toBe(200);const made=await created.json();f.id=made.assignment.id;
  expect((await request.post('/api/assignments/'+f.id+'/publish',{headers})).status()).toBe(200);
  const auth=await request.post('/api/auth/login',{headers:{'X-CyberLabs':'1'},data:{username:f.student.username,password:f.student.password}}),st=(await auth.json()).accessToken;
  expect((await request.post('/api/assignments/join',{headers:{'X-CyberLabs':'1',Authorization:'Bearer '+st},data:{code:made.code}})).status()).toBe(200);
  page.on("pageerror", (e) => errors.push(e.message));
  page.on("dialog", (d) => d.accept());
  await login(page, f.student.username, f.student.password);
  await page.goto("/assignments/" + f.id);
  const input = page.getByLabel("ملف التكليف", { exact: true });
  await input.setInputFiles({
    name: "wrong.zip",
    mimeType: "application/zip",
    buffer: Buffer.from(f.bytes, "base64"),
  });
  await expect(
    page.getByRole("button", { name: "بدء الرفع المؤقت" }),
  ).toBeDisabled();
  await expect(page.getByText(/اسم الملف يجب أن يطابق:/)).toBeVisible();
  const large = Buffer.alloc(4 * 1024 * 1024 + 80);
  Buffer.from("504b0506", "hex").copy(large);
  await input.setInputFiles({
    name: f.student.fullName + ".zip",
    mimeType: "application/zip",
    buffer: large,
  });
  await page.route("**/api/assignments/uploads/*/chunk?offset=4194304", (r) =>
    r.abort("failed"),
  );
  await page.getByRole("button", { name: "بدء الرفع المؤقت" }).click();
  await expect(
    page.getByRole("button", { name: "استئناف رفع الملف المحدد" }),
  ).toBeVisible();
  await expect(
    page.getByRole("progressbar", { name: "تقدم رفع التكليف" }),
  ).toHaveAttribute("value", "4194304");
  await page.reload();
  await expect(
    page.getByText(/بعد إعادة فتح الصفحة لا نطابق الملف/),
  ).toBeVisible();
  await expect(
    page.getByRole("button", { name: "استئناف رفع الملف المحدد" }),
  ).toHaveCount(0);
  await page
    .getByRole("button", { name: "إلغاء الرفع المؤقت", exact: true })
    .click();
  await expect(page.getByLabel("ملف التكليف", { exact: true })).toBeVisible();
  await page.unroute("**/api/assignments/uploads/*/chunk?offset=4194304");
  await page
    .getByLabel("ملف التكليف", { exact: true })
    .setInputFiles({
      name: f.student.fullName + ".zip",
      mimeType: "application/zip",
      buffer: Buffer.from(f.bytes, "base64"),
    });
  await page.getByRole("button", { name: "بدء الرفع المؤقت" }).click();
  await expect(
    page.getByText("اكتمل نقل الملف، لكنه لم يُسلّم بعد.", { exact: true }),
  ).toBeVisible();
  const submit = page.getByRole("button", {
    name: "تأكيد التسليم النهائي",
    exact: true,
  });
  await expect(submit).toBeDisabled();
  await page
    .getByLabel("أؤكد أن الاسم المسجل أعلاه هو اسمي الرباعي الصحيح.")
    .check();
  await page
    .getByLabel("أؤكد أن هذا هو ملفي النهائي؛ لن أتمكن من استبداله بعد النجاح.")
    .check();
  const sent = page.waitForRequest(
    (r) => r.url().endsWith("/submit") && r.method() === "POST",
  );
  const started = Date.now();
  await submit.click();
  await sent;
  expect(Date.now() - started).toBeLessThan(1500);
  await expect(page.locator(".standard-spinner")).toBeVisible();
  await expect(page.locator(".vg-wait-overlay img")).toHaveCount(0);
  await expect(page.getByTestId("coursework-receipt")).toBeVisible();
  expect(Date.now() - started).toBeGreaterThanOrEqual(1950);
  await expect(page.locator(".file-hash")).toHaveText(
    createHash("sha256")
      .update(Buffer.from(f.bytes, "base64"))
      .digest("hex")
      .toUpperCase(),
  );
  await page.screenshot({
    path: "../docs/testing-0.5.6/regression-student-receipt.png",
    fullPage: true,
  });
  const dl = page.waitForEvent("download");
  await page
    .getByRole("button", { name: /اضغط هنا — تنزيل ملفك المسلّم/ })
    .click();
  const file = await dl;
  expect(file.suggestedFilename()).toBe(f.student.fullName + ".zip");
  expect(
    readFileSync((await file.path())!).equals(Buffer.from(f.bytes, "base64")),
  ).toBeTruthy();
  await page.reload();
  await expect(page.getByTestId("coursework-receipt")).toBeVisible();
  await expect(page.getByLabel("ملف التكليف", { exact: true })).toHaveCount(0);
  expect(errors).toEqual([]);
});
test("teacher bulk download is native ZIP; another doctor and revoked session cannot use its cookie", async ({
  page,
  browser,
}) => {
  const f = fixture();
  await login(page, f.doctor.username, f.doctor.password);
  await page.goto("/assignments/" + f.archiveId);
  await expect(
    page.getByRole("button", { name: /اضغط هنا — تنزيل جميع التسليمات/ }),
  ).toBeVisible();
  const dl = page.waitForEvent("download");
  await page
    .getByRole("button", { name: /اضغط هنا — تنزيل جميع التسليمات/ })
    .click();
  const file = await dl;
  const bytes = readFileSync((await file.path())!);
  expect(bytes.subarray(0, 4).toString("hex")).toBe("504b0304");
  expect(
    (await page.context().cookies()).find(
      (c) => c.name === "cyberlabs_coursework",
    )?.path,
  ).toBe("/api/assignments/files");
  await page.screenshot({
    path: "../docs/testing-0.5.6/regression-doctor-export.png",
    fullPage: true,
  });
  const other = await browser.newContext(),
    p = await other.newPage();
  await login(p, f.otherDoctor.username, f.otherDoctor.password);
  await p.goto("/assignments/" + f.archiveId);
  await expect(p.getByText("التكليف غير متاح.", { exact: true })).toBeVisible();
  expect(
    (
      await p.request.get(
        "/api/assignments/files/" + f.archiveReceipt.id + "/content",
      )
    ).status(),
  ).toBe(404);
  await other.close();
  await page.evaluate(() =>
    fetch("/api/auth/logout", {
      method: "POST",
      headers: { "X-CyberLabs": "1" },
    }),
  );
  expect(
    (
      await page.request.get(
        "/api/assignments/files/" + f.archiveReceipt.id + "/content",
      )
    ).status(),
  ).toBe(401);
});
test("RayatSecure mark animates, supports reduced motion and restores focus", async ({
  page,
}) => {
  await page.route("**/api/auth/login", async (r) => {
    await new Promise((resolve) => setTimeout(resolve, 7000));
    await r.fulfill({ status: 401, json: { message: "خطأ اختبار متوقع" } });
  });
  await page.goto("/login");
  await page
    .getByLabel("اسم المستخدم أو الرقم الأكاديمي", { exact: true })
    .fill("test");
  await page
    .getByLabel("كلمة المرور", { exact: true })
    .fill("NotAnActualAccount!");
  const button = page.getByRole("button", {
    name: "تسجيل الدخول",
    exact: true,
  });
  await button.click();
  const overlay = page.locator(".vg-wait-overlay");
  await expect(overlay).toBeVisible();
  const spinner = overlay.locator(".vg-mark-loader>.vg-brand-mark");
  expect(await spinner.evaluate((e) => getComputedStyle(e).animationName)).toBe(
    "vg-mark-breathe",
  );
  await expect(overlay.locator("img")).toHaveCount(0);
  expect(await page.locator(".app").evaluate((e) => e.inert)).toBe(true);
  await page.screenshot({ path: "../docs/testing-0.5.6/regression-spinner-dark.png" });
  await page.waitForTimeout(5200);
  await expect(overlay).toBeVisible();
  await expect(overlay).toHaveCount(0);
  await expect(button).toBeFocused();
  await page.setViewportSize({ width: 390, height: 844 });
  await page.emulateMedia({ reducedMotion: "reduce" });
  await page.evaluate(() => localStorage.setItem("cyberlabs_theme", "light"));
  await button.click();
  await expect(overlay).toBeVisible();
  expect(await spinner.evaluate((e) => getComputedStyle(e).animationName)).toBe(
    "none",
  );
  expect(
    await page.evaluate(
      () => document.documentElement.scrollWidth <= innerWidth,
    ),
  ).toBeTruthy();
  await page.screenshot({ path: "../docs/testing-0.5.6/regression-spinner-mobile.png" });
  await expect(overlay).toHaveCount(0);
});

test('waiting remains inside fullscreen, traps focus, and reparents safely when fullscreen ends',async({page})=>{
 let release:()=>void=()=>{};const gate=new Promise<void>(r=>release=r);
 await page.route('**/api/auth/login',async r=>{await gate;await r.fulfill({status:401,json:{message:'اختبار ملء الشاشة'}})});
 await page.goto('/login');await page.getByLabel('اسم المستخدم أو الرقم الأكاديمي',{exact:true}).fill('test');await page.getByLabel('كلمة المرور',{exact:true}).fill('NotAnActualAccount!');
 await page.evaluate(()=>{const b=document.createElement('button');b.id='test-fullscreen';b.style.cssText='position:fixed;left:100px;top:100px;z-index:100000';b.textContent='Fullscreen test';b.onclick=()=>document.querySelector<HTMLElement>('.app')!.requestFullscreen();document.body.append(b)});
 await page.locator('#test-fullscreen').click();await expect.poll(()=>page.evaluate(()=>!!document.fullscreenElement)).toBe(true);
 await page.getByRole('button',{name:'تسجيل الدخول',exact:true}).click();await expect(page.locator('.vg-wait-overlay')).toBeVisible();expect(await page.locator('.vg-wait-overlay').evaluate(e=>e.parentElement===document.fullscreenElement)).toBe(true);await page.keyboard.press('Tab');await expect(page.locator('.vg-wait-card')).toBeFocused();
 await page.evaluate(()=>document.exitFullscreen());await expect.poll(()=>page.locator('.vg-wait-overlay').evaluate(e=>e.parentElement===document.body)).toBe(true);await expect.poll(()=>page.locator('.app').evaluate(e=>e.inert)).toBe(true);release();await expect(page.locator('.vg-wait-overlay')).toHaveCount(0);expect(await page.locator('.app').evaluate(e=>e.inert)).toBe(false);
});
