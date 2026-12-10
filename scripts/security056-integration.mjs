// ISOLATED TEST DATABASE ONLY. Changes CAPTCHA settings; creates synthetic accounts/images.
// No SQL access is needed by this suite. Supply CYBERLABS_TEST_CAPTCHA (a PNG whose solution is 2).
import assert from "node:assert/strict";
import { readFile, writeFile } from "node:fs/promises";
import { randomUUID as uuid } from "node:crypto";
const base = process.env.CYBERLABS_TEST_URL || "http://127.0.0.1:5080";
assert.equal(
  process.env.CYBERLABS_ISOLATED_TEST,
  "YES",
  "Explicit isolated-test confirmation required",
);
let checks = 0;
const ok = (v, m) => {
  assert.ok(v, m);
  checks++;
  console.log("PASS " + m);
};
class Client {
  cookies = {};
  token = "";
  async req(path, method = "GET", body, expected = 200, extra = {}) {
    const headers = {
      "X-CyberLabs": "1",
      ...(this.token ? { Authorization: "Bearer " + this.token } : {}),
      Cookie: Object.entries(this.cookies)
        .map(([k, v]) => k + "=" + v)
        .join("; "),
      ...extra,
    };
    if (body !== undefined && !(body instanceof FormData)) {
      headers["Content-Type"] = "application/json";
      body = JSON.stringify(body);
    }
    for (const k of Object.keys(headers))
      if (headers[k] === null) delete headers[k];
    const r = await fetch(base + "/api" + path, { method, headers, body });
    for (const value of r.headers.getSetCookie()) {
      const [k, v] = value.split(";")[0].split("=");
      this.cookies[k] = v;
    }
    const text = await r.text();
    let data;
    try {
      data = JSON.parse(text);
    } catch {
      data = text;
    }
    if (expected !== null) {
      assert.ok(
        (Array.isArray(expected) ? expected : [expected]).includes(r.status),
        path + ": " + r.status + " " + text.slice(0, 500),
      );
      checks++;
    }
    return { status: r.status, data, headers: r.headers };
  }
  async login(username, password, captcha, expected = 200) {
    const r = await this.req(
      "/auth/login",
      "POST",
      { username, password, captcha },
      expected,
    );
    if (r.status === 200) this.token = r.data.accessToken;
    return r;
  }
  async challenge(purpose = "Login") {
    return (await this.req("/auth/captcha/challenge", "POST", { purpose }))
      .data;
  }
}
const ownerName = process.env.CYBERLABS_OWNER_USERNAME || "owner",
  password = process.env.CYBERLABS_OWNER_PASSWORD,
  owner = new Client();
await owner.login(ownerName, password);
let settings = (await owner.req("/owner/security")).data;
ok(
  !settings.enabled,
  "initial bank disabled, no login bypass after activation",
);
const suffix = Date.now(),
  temp = "SecurityTemp934!" + uuid().slice(0, 8),
  changed = "SecurityChanged934!" + uuid().slice(0, 8);
async function user(role, n) {
  const username = "sec" + suffix + n;
  let u = (
    await owner.req("/users/accounts", "POST", {
      username,
      fullName: "مستخدم اختبار أمان " + n,
      role,
      password: temp,
      confirmPassword: temp,
      ...(role === "Student"
        ? { universityId: "SEC_" + username, academicYear: 2 }
        : {}),
    })
  ).data;
  const c = new Client();
  await c.login(username, temp);
  await c.req("/auth/password", "POST", {
    currentPassword: temp,
    newPassword: changed,
  });
  await c.login(username, changed);
  if (role === "Student") {
    const p = (await c.req("/policy")).data;
    await c.req("/policy/accept", "POST", { version: p.version, accept: true });
  }
  return { client: c, username, id: u.id, password: changed };
}
const student = await user("Student", "s"),
  admin = await user("Admin", "a"),
  doctor = await user("Doctor", "d");
for (const u of [student, admin, doctor])
  await u.client.req("/owner/security", "GET", undefined, 403);
await new Client().req("/owner/security", "GET", undefined, 401);
await owner.req(
  "/owner/security/captcha",
  "PUT",
  { enabled: true, version: settings.version, password },
  400,
);
const image = await readFile(process.env.CYBERLABS_TEST_CAPTCHA);
async function upload(
  bytes,
  name = "challenge.png",
  answers = "2\n٢",
  expected = 200,
) {
  const f = new FormData();
  f.append("image", new Blob([bytes]), name);
  f.append("title", "صورة اختبار " + suffix);
  f.append("answers", answers);
  return (await owner.req("/owner/security/images", "POST", f, expected)).data;
}
await upload(Buffer.from("<svg/>"), "image.svg", "2", 415);
await upload(Buffer.alloc(524289), "image.png", "2", 413);
await upload(image, "image.png", "", 400);
await upload(image, "image.png", "x".repeat(129), 400);
await upload(Buffer.from("not-an-image"), "image.png", "2", [400, 415]);
const bank = await upload(image);
ok(!bank.active && !bank.testedAt, "upload cannot activate itself");
await owner.req(
  "/owner/security/images/" + bank.id,
  "PUT",
  { title: "صورة اختبار", active: true },
  400,
);
let test = (
  await owner.req("/owner/security/images/" + bank.id + "/test", "POST", {
    id: bank.id,
    answer: "wrong",
  })
).data;
ok(!test.correct, "owner incorrect test fails");
test = (
  await owner.req("/owner/security/images/" + bank.id + "/test", "POST", {
    id: bank.id,
    answer: " ٢ ",
  })
).data;
ok(test.correct, "Arabic numeral accepted");
await owner.req("/owner/security/images/" + bank.id, "PUT", {
  title: "صورة اختبار",
  active: true,
});
settings = (await owner.req("/owner/security")).data;
ok(
  !JSON.stringify(settings).match(/answer|hash/i),
  "owner metadata does not disclose solution hashes",
);
await owner.req(
  "/owner/security/captcha",
  "PUT",
  { enabled: true, version: settings.version - 1, password },
  409,
);
await owner.req("/owner/security/captcha", "PUT", {
  enabled: true,
  version: settings.version,
  password,
});
const c = new Client();
await c.login(student.username, changed, undefined, 400);
const missing = (
  await c.login(student.username, changed, { id: uuid(), answer: "2" }, 400)
).data;
ok(missing.code === "CAPTCHA_EXPIRED", "invented proof rejected");
await c.req("/auth/captcha/challenge", "POST", { purpose: "Refresh" }, 400);
let ch = await c.challenge();
ok(
  !JSON.stringify(ch).match(/answer|imageId|title/i),
  "public challenge contains no bank identity or answer",
);
const bytes = await c.req("/auth/captcha/" + ch.id + "/image");
ok(
  bytes.headers.get("content-type") === "image/webp",
  "bank image normalized to WebP",
);
ok(
  bytes.headers.get("cache-control") === "no-store",
  "private image cannot be cached",
);
await new Client().req(
  "/auth/captcha/" + ch.id + "/image",
  "GET",
  undefined,
  404,
);
await new Client().login(
  student.username,
  changed,
  { id: ch.id, answer: "2" },
  400,
);
await c.login(student.username, changed, { id: ch.id, answer: "9" }, 400);
await c.login(student.username, changed, { id: ch.id, answer: "2" }, 400);
await c.req("/auth/captcha/" + ch.id + "/image", "GET", undefined, 404);
ch = await c.challenge();
await c.login(student.username, "wrong", { id: ch.id, answer: "2" }, 401);
await c.login(student.username, changed, { id: ch.id, answer: "2" }, 400);
ch = await c.challenge("Register");
await c.login(student.username, changed, { id: ch.id, answer: "2" }, 400);
const registration = {
  username: "reg" + suffix,
  fullName: "طالب اختبار التسجيل",
  universityId: "R" + suffix,
  academicYear: 2,
  password: changed,
  confirmPassword: changed,
  policyVersion: (await c.req("/policy")).data.version,
  acceptPolicy: true,
};
await c.req("/auth/register", "POST", registration, 400);
await c.req("/auth/register", "POST", {
  ...registration,
  captcha: { id: ch.id, answer: "۲" },
});
await c.req(
  "/auth/register",
  "POST",
  { ...registration, captcha: { id: ch.id, answer: "2" } },
  400,
);
ch = await c.challenge();
const newer = await c.challenge();
await c.login(student.username, changed, { id: ch.id, answer: "2" }, 400);
await c.login(student.username, changed, { id: newer.id, answer: " ２ " });
await c.login(student.username, changed, { id: newer.id, answer: "2" }, 400);
ch = await c.challenge();
const race = await Promise.all(
  Array.from({ length: 8 }, () =>
    c.login(doctor.username, changed, { id: ch.id, answer: "2" }, [200, 400]),
  ),
);
ok(
  race.filter((r) => r.status === 200).length === 1,
  "eight concurrent submissions issue exactly one login",
);
ch = await c.challenge();
await owner.req("/owner/security/images/" + bank.id, "PUT", {
  title: "عنوان مُحدّث",
  active: true,
});
await c.login(student.username, changed, { id: ch.id, answer: "2" }, 400);
await owner.req(
  "/owner/security/images/" + bank.id,
  "PUT",
  { title: "عنوان", active: false },
  400,
);
await owner.req(
  "/owner/security/images/" + bank.id,
  "PUT",
  { title: "عنوان", active: true, answers: ["3"] },
  400,
);
const fresh = new Client();
for (let i = 0; i < 12; i++) await fresh.challenge();
await fresh.req("/auth/captcha/challenge", "POST", { purpose: "Login" }, 429);
await owner.req(
  "/owner/security/maintenance",
  "POST",
  { currentPassword: "wrong", newPassword: "" },
  403,
);
await owner.req("/auth/logout", "POST", {}, 403, { "X-CyberLabs": null });
await owner.req("/auth/logout", "POST", {}, 403, {
  Origin: "https://cross-site.invalid",
});
await owner.req("/users/accounts", "POST", {}, 403, { "X-CyberLabs": null });
const sessions = (await owner.req("/auth/sessions")).data;
ok(
  sessions.some((s) => s.current) &&
    !JSON.stringify(sessions).match(/hash|accessToken/i),
  "session list has current marker but no tokens",
);
const otherOwner = new Client(),
  proof = await otherOwner.challenge();
await otherOwner.login(ownerName, password, { id: proof.id, answer: "2" });
const otherFamily = (await otherOwner.req("/auth/sessions")).data.find(
  (s) => s.current,
).family;
await student.client.req(
  "/auth/sessions/" + otherFamily + "/revoke",
  "POST",
  { currentPassword: changed, newPassword: "" },
  404,
);
await owner.req(
  "/auth/sessions/" + otherFamily + "/revoke",
  "POST",
  { currentPassword: "wrong", newPassword: "" },
  403,
);
await owner.req("/auth/sessions/" + otherFamily + "/revoke", "POST", {
  currentPassword: password,
  newPassword: "",
});
await otherOwner.req("/auth/me", "GET", undefined, 401);
await otherOwner.req("/auth/refresh", "POST", {}, 401);
// Disable only with current owner password; static images are not MFA and no TOTP is added.
settings = (await owner.req("/owner/security")).data;
await owner.req("/owner/security/captcha", "PUT", {
  enabled: false,
  version: settings.version,
  password,
});
const r1 = new Client();
await r1.login(doctor.username, changed);
const originalCookie = { ...r1.cookies };
await r1.req("/auth/refresh", "POST", {});
r1.cookies = originalCookie;
await r1.req("/auth/refresh", "POST", {}, 401);
const r2 = new Client();
await r2.login(admin.username, changed);
const rr = await Promise.all([
  r2.req("/auth/refresh", "POST", {}, [200, 401]),
  r2.req("/auth/logout", "POST", {}),
]);
if (rr[0].status === 200) r2.token = rr[0].data.accessToken;
await r2.req("/auth/me", "GET", undefined, 401);
await r2.req("/auth/refresh", "POST", {}, 401);
const cp = new Client();
await cp.login(student.username, changed);
const newPassword = "SecurityNew934!" + uuid().slice(0, 8);
const pair = await Promise.all([
  cp.req("/auth/refresh", "POST", {}, [200, 401]),
  student.client.req("/auth/password", "POST", {
    currentPassword: changed,
    newPassword,
  }),
]);
if (pair[0].status === 200) cp.token = pair[0].data.accessToken;
await cp.req("/auth/me", "GET", undefined, 401);
await cp.req("/auth/refresh", "POST", {}, 401);
await new Client().login(student.username, changed, undefined, 401);
await new Client().login(student.username, newPassword);
const fixture = {
  base,
  ownerUsername: ownerName,
  ownerPassword: password,
  imageId: bank.id,
  student: { username: student.username, password: newPassword },
  doctor: { username: doctor.username, password: changed },
};
if (process.env.CYBERLABS_SECURITY_FIXTURE)
  await writeFile(
    process.env.CYBERLABS_SECURITY_FIXTURE,
    JSON.stringify(fixture),
    { mode: 0o600 },
  );
console.log("SUCCESS: " + checks + " security056 HTTP/assertion checks.");
