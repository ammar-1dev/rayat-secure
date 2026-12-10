// Destructive synthetic-data checks. NEVER point this at a university/production database.
// Supply RayatSecure_DESIGN_TEST_CONSENT=ISOLATED, RayatSecure_TEST_{OWNER,STUDENT,DOCTOR,ADMIN,FORCED,PASSWORD}.
// Optional CYBERLABS_TEST_URL and RayatSecure_WELCOME_REPORT; no credentials/cookies are written to the report.
import assert from 'node:assert/strict';
import { randomBytes, randomUUID, createHash } from 'node:crypto';
import { readFile, writeFile } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';
if (process.env.RayatSecure_DESIGN_TEST_CONSENT !== 'ISOLATED') throw new Error('Explicit isolated-test consent is required.');
const base = process.env.CYBERLABS_TEST_URL || 'http://127.0.0.1:5080';
const password = process.env.RayatSecure_TEST_PASSWORD;
assert.ok(password && process.env.RayatSecure_TEST_OWNER, 'Supply an isolated owner/password via environment.');
const report = { environment: 'isolated API / PostgreSQL; synthetic data only', cases: [] };
const passed = (name, detail = {}) => { report.cases.push({ name, status: 'passed', ...detail }); console.log('PASS ' + name); };
class Client {
  cookies = new Map(); token = ''; tab = randomBytes(32).toString('hex');
  async request(path, { method = 'GET', body, raw, status = 200, native = false, headers = {} } = {}) {
    const r = await fetch(base + '/api' + path, { method, headers: {
      'X-CyberLabs': '1', ...(!native ? { 'X-RayatSecure-Tab': this.tab } : {}),
      ...(this.token && !native ? { Authorization: 'Bearer ' + this.token } : {}),
      ...(this.cookies.size ? { Cookie: [...this.cookies].map(([k, v]) => k + '=' + v).join('; ') } : {}),
      'Content-Type': raw ? 'application/octet-stream' : 'application/json', ...headers,
    }, body: raw ?? (body === undefined ? undefined : JSON.stringify(body)) });
    for (const c of r.headers.getSetCookie()) { const pair = c.split(';')[0], index = pair.indexOf('='); this.cookies.set(pair.slice(0, index), pair.slice(index + 1)); }
    const data = Buffer.from(await r.arrayBuffer());
    assert.equal(r.status, status, method + ' ' + path + ': unexpected HTTP status');
    return { json: () => JSON.parse(data.toString() || 'null'), data, headers: r.headers };
  }
  async login(username) { const r = (await this.request('/auth/login', { method: 'POST', body: { username, password } })).json(); this.token = r.accessToken; await this.request('/auth/page/claim', { method: 'POST', body: { token: this.tab } }); return r.user; }
  async logout() { await this.request('/auth/logout', { method: 'POST', body: {} }); this.token = ''; }
}
const owner = new Client(), anon = new Client(); const uploads = [];
let originalKey = 'orbit';
const bank = async () => (await owner.request('/manage/studio/welcome')).json();
const select = async key => { const s = await bank(); return (await owner.request('/manage/studio/welcome', { method: 'PUT', body: { key, revision: s.revision } })).json(); };
try {
  await owner.login(process.env.RayatSecure_TEST_OWNER);
  const initial = await bank(); originalKey = initial.activeKey;
  assert.deepEqual(initial.videos.filter(v => v.builtIn).map(v => v.key), ['orbit', 'kinetic']); assert.equal(initial.maxUploads, 20); assert.equal(initial.maxBytes, 256 * 1024 * 1024); passed('Both approved films and explicit video quotas remain available');
  await anon.request('/manage/studio/welcome', { status: 401 }); passed('Anonymous users cannot read the owner video library');
  await select('kinetic'); assert.equal((await anon.request('/auth/welcome')).json().key, 'kinetic'); passed('Only the saved selection is exposed by the public welcome configuration');
  const stale = (await owner.request('/manage/studio/welcome', { method: 'PUT', body: { key: 'orbit', revision: initial.revision }, status: 409 })).json(); assert.equal(stale.code, 'WELCOME_CONFLICT'); passed('A stale settings revision cannot silently overwrite the selection');
  for (const key of ['https://example.invalid/file.mp4', '../../private/file', randomUUID()]) await owner.request('/manage/studio/welcome', { method: 'PUT', body: { key, revision: (await bank()).revision }, status: 400 }); passed('External URLs, paths and unrelated asset IDs are rejected');
  const data = await readFile(fileURLToPath(new URL('../frontend/public/brand/welcome-kinetic-silent.mp4', import.meta.url)));
  for (const name of ['qa-first.mp4', 'qa-second.mp4']) {
    const a = (await owner.request('/assets/upload?purpose=WelcomeVideo&name=' + name, { method: 'POST', raw: data })).json(); uploads.push(a); assert.equal(a.purpose, 'WelcomeVideo'); assert.equal(a.mime, 'video/mp4'); assert.equal(a.bytes, data.length); assert.equal(a.sha256.toLowerCase(), createHash('sha256').update(data).digest('hex')); assert.ok(a.durationSeconds >= 14 && a.durationSeconds <= 16);
  }
  passed('Multiple real MP4 uploads pass container, duration, size and SHA-256 validation');
  await anon.request('/auth/welcome/' + uploads[0].id + '/content', { status: 404 }); await anon.request('/assets/' + uploads[0].id + '/content', { status: 401 }); passed('An unselected upload is not publicly readable by either route');
  const privatePreview = await owner.request('/assets/' + uploads[0].id + '/content', { native: true, status: 206, headers: { Range: 'bytes=0-63' } }); assert.equal(privatePreview.data.length, 64); passed('The owner can preview an unpublished upload through the existing private native-cookie route');
  await select(uploads[0].id); const active = (await anon.request('/auth/welcome')).json(); assert.equal(active.key, uploads[0].id); assert.match(active.url, /^\/api\/auth\/welcome\/[a-f0-9-]+\/content$/);
  const range = await anon.request('/auth/welcome/' + uploads[0].id + '/content', { status: 206, headers: { Range: 'bytes=0-63' } }); assert.equal(range.headers.get('content-type'), 'video/mp4'); assert.equal(range.data.length, 64); assert.deepEqual(range.data, data.subarray(0, 64)); passed('Exactly the selected uploaded film supports native same-origin MIME and byte ranges');
  const inUse = (await owner.request('/assets/' + uploads[0].id, { method: 'DELETE', status: 409 })).json(); assert.equal(inUse.code, 'WELCOME_VIDEO_IN_USE'); passed('Deleting the active welcome is blocked on the server');
  await select(uploads[1].id); await anon.request('/auth/welcome/' + uploads[0].id + '/content', { status: 404 }); passed('Switching the selection immediately revokes the old public content URL');
  for (const role of ['STUDENT', 'DOCTOR', 'ADMIN']) {
    assert.ok(process.env['RayatSecure_TEST_' + role], 'Supply the isolated ' + role + ' account'); const c = new Client();
    try { await c.login(process.env['RayatSecure_TEST_' + role]); await c.request('/manage/studio/welcome', { status: 403 }); await c.request('/manage/studio/welcome', { method: 'PUT', body: { key: 'orbit', revision: (await bank()).revision }, status: 403 }); await c.request('/assets/upload?purpose=WelcomeVideo&name=forbidden.mp4', { method: 'POST', raw: Buffer.from('not a video'), status: 403 }); await c.request('/assets/' + uploads[0].id + '/content', { native: true, status: 403 }); passed(role + ' cannot manage, upload or privately preview a welcome'); }
    finally { await c.logout().catch(() => {}); }
  }
  const forced = new Client();
  try { const u = await forced.login(process.env.RayatSecure_TEST_FORCED); assert.ok(u.mustChangePassword); await forced.request('/auth/welcome'); await forced.request('/manage/studio/welcome', { status: 403 }); passed('Welcome works during the forced-password gate without granting access to management APIs'); }
  finally { await forced.logout().catch(() => {}); }
  for (const [name, raw] of [['bad.html', Buffer.from('<script>bad</script>')], ['bad.mp4', Buffer.from('this is not an MP4 container')]]) await owner.request('/assets/upload?purpose=WelcomeVideo&name=' + name, { method: 'POST', raw, status: 415 }); passed('An unsupported extension and a corrupt video are both rejected');
  await owner.request('/manage/studio/welcome', { method: 'PUT', body: { key: 'orbit', revision: (await bank()).revision }, headers: { Origin: 'https://untrusted.example.invalid' }, status: 403 }); passed('The existing same-origin write protection is still enforced');
  await owner.logout(); await owner.request('/assets/' + uploads[0].id + '/content', { native: true, status: 401 }); passed('Logout revokes private preview cookies; public selection is deliberately separate');
} finally {
  // Restore configuration first, then remove ONLY this run's synthetic uploads.
  if (!owner.token) await owner.login(process.env.RayatSecure_TEST_OWNER);
  await select(originalKey);
  for (const a of uploads) await owner.request('/assets/' + a.id, { method: 'DELETE' });
  await owner.logout();
}
report.passed = report.cases.length; report.failed = 0; report.productionSecretsIncluded = false;
if (process.env.RayatSecure_WELCOME_REPORT) await writeFile(process.env.RayatSecure_WELCOME_REPORT, JSON.stringify(report, null, 2) + '\n');
console.log('SUCCESS: ' + report.passed + ' isolated welcome integration cases.');
