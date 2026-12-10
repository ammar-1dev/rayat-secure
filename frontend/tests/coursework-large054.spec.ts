// Optional 250 MB real file test. Needs disposable server, private fixture and local archive.
import { test, expect } from "@playwright/test";
import { readFileSync, createReadStream } from "node:fs";
import { createHash } from "node:crypto";
async function sha(path: string) {
  const hash = createHash("sha256");
  for await (const b of createReadStream(path)) hash.update(b);
  return hash.digest("hex");
}
test("exact 250 MB archive uses bounded chunks and native full download; oversized selection is rejected", async ({
  page,
  request,
}) => {
  test.skip(!process.env.CYBERLABS_COURSEWORK_MAX_FILE);
  test.setTimeout(300000);
  const f = JSON.parse(
    readFileSync(process.env.CYBERLABS_COURSEWORK_FIXTURE!, "utf8"),
  );
  const d = await request.post("/api/auth/login", {
      headers: { "X-CyberLabs": "1" },
      data: { username: f.doctor.username, password: f.doctor.password },
    }),
    dt = (await d.json()).accessToken,
    headers = { "X-CyberLabs": "1", Authorization: "Bearer " + dt };
  const made = await request.post("/api/assignments", {
    headers,
    data: {
      subject: "اختبار الحد 250MB",
      title: "ملف تجريبي كبير",
      level: "اختبار معزول",
      kind: "Project",
      instructions:
        "أرشيف ZIP صناعي للتحقق من الرفع والتنزيل، وليس اختبار سعة طلاب متزامنين.",
      opensAt: new Date(Date.now() - 60000).toISOString(),
      closesAt: new Date(Date.now() + 3600000).toISOString(),
      revision: 0,
    },
  });
  expect(made.status()).toBe(200);
  const a = await made.json();
  expect(
    (
      await request.post("/api/assignments/" + a.assignment.id + "/publish", {
        headers,
      })
    ).status(),
  ).toBe(200);
  const s = await request.post("/api/auth/login", {
      headers: { "X-CyberLabs": "1" },
      data: { username: f.student.username, password: f.student.password },
    }),
    st = (await s.json()).accessToken;
  expect(
    (
      await request.post("/api/assignments/join", {
        headers: { "X-CyberLabs": "1", Authorization: "Bearer " + st },
        data: { code: a.code },
      })
    ).status(),
  ).toBe(200);
  page.on("dialog", (d) => d.accept());
  await page.goto("/login");
  await page
    .getByLabel("اسم المستخدم أو الرقم الأكاديمي", { exact: true })
    .fill(f.student.username);
  await page
    .getByLabel("كلمة المرور", { exact: true })
    .fill(f.student.password);
  await page.getByRole("button", { name: "تسجيل الدخول", exact: true }).click();
  await expect(page.locator(".vg-wait-overlay")).toHaveCount(0);
  await page.goto("/assignments/" + a.assignment.id);
  await page
    .getByLabel("ملف التكليف", { exact: true })
    .setInputFiles(process.env.CYBERLABS_COURSEWORK_OVERSIZE_FILE!);
  await expect(
    page.getByText("الحد الأقصى 250MB؛ لا يُقبل ملف فارغ.", { exact: true }),
  ).toBeVisible();
  await expect(
    page.getByRole("button", { name: "بدء الرفع المؤقت" }),
  ).toBeDisabled();
  await page
    .getByLabel("ملف التكليف", { exact: true })
    .setInputFiles(process.env.CYBERLABS_COURSEWORK_MAX_FILE!);
  let chunks = 0;
  const lengths: number[] = [];
  page.on("request", (r) => {
    if (r.url().includes("/chunk?offset=")) {
      chunks++;
      lengths.push(Number(new URL(r.url()).searchParams.get("offset")));
    }
  });
  const start = Date.now();
  await page.getByRole("button", { name: "بدء الرفع المؤقت" }).click();
  await expect(
    page.getByText("اكتمل نقل الملف، لكنه لم يُسلّم بعد.", { exact: true }),
  ).toBeVisible({ timeout: 180000 });
  expect(chunks).toBe(60);
  expect(lengths.every((n, i) => n === i * 4194304)).toBeTruthy();
  await expect(
    page.getByRole("progressbar", { name: "تقدم رفع التكليف" }),
  ).toHaveAttribute("value", "250000000");
  await page
    .getByLabel("أؤكد أن الاسم المسجل أعلاه هو اسمي الرباعي الصحيح.")
    .check();
  await page
    .getByLabel("أؤكد أن هذا هو ملفي النهائي؛ لن أتمكن من استبداله بعد النجاح.")
    .check();
  await page.getByRole("button", { name: "تأكيد التسليم النهائي" }).click();
  await expect(page.getByTestId("coursework-receipt")).toBeVisible({
    timeout: 30000,
  });
  const expected = await sha(process.env.CYBERLABS_COURSEWORK_MAX_FILE!);
  await expect(page.locator(".file-hash")).toHaveText(expected.toUpperCase());
  const dl = page.waitForEvent("download");
  await page
    .getByRole("button", { name: /اضغط هنا — تنزيل ملفك المسلّم/ })
    .click();
  const file = await dl;
  expect(await sha((await file.path())!)).toBe(expected);
  console.log(
    JSON.stringify({
      bytes: 250000000,
      chunks,
      sha256: expected,
      elapsedMs: Date.now() - start,
      nativeFullDownload: true,
    }),
  );
});
