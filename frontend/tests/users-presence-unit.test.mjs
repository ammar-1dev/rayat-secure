import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, join } from 'node:path';

const here = dirname(fileURLToPath(import.meta.url));
const ui = readFileSync(join(here, '..', 'src', 'AdminPages.tsx'), 'utf8');
const api = readFileSync(join(here, '..', '..', 'backend', 'src', 'CyberLabs.Api', 'AuthEndpoints.cs'), 'utf8');
const { friendlyDeviceName } = await import('../src/deviceLabel.mjs');

test('admin user list refreshes live-presence data and supports online/offline filtering', () => {
  assert.match(ui, /window\.setInterval\(q\.reload, 15_000\)/);
  assert.match(ui, /تصفية الحسابات حسب الاتصال/);
  assert.match(ui, /value="online">المتصلون الآن/);
  assert.match(ui, /value="offline">غير المتصلين/);
  assert.match(ui, /&online=" \+ \(onlineFilter === "online"\)/);
});

test('presence is derived from a live lease and unrevoked, unexpired matching session', () => {
  assert.match(api, /if\(online\.HasValue\)Security\.Admin\(actor\)/);
  assert.match(api, /p\.UntilUtc>now/);
  assert.match(api, /!s\.Revoked&&s\.ExpiresAt>now/);
  assert.match(api, /p\.BrowserId\} equals new\{s\.UserId,s\.Family,BrowserId=s\.BrowserId!\.Value\}/);
});

test('only administrators receive the device identifier and browser agent; no proxy IP is presented as a user IP', () => {
  assert.match(api, /if\(actor\.Role is "Admin" or "SuperAdmin"\)/);
  assert.match(api, /browserId=onlineNow/);
  assert.match(api, /browserAgent=onlineNow/);
  assert.match(ui, /friendlyDeviceName\(u\.browserAgent\)/);
  assert.match(ui, /browserId\|\|/);
  assert.match(ui, /اسم الجهاز تقديري/);
});

test('friendly device label approximates device family and browser from the user agent', () => {
  assert.equal(friendlyDeviceName('Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/123.0 Safari/537.36'), 'حاسوب Windows · Chrome');
  assert.equal(friendlyDeviceName('Mozilla/5.0 (iPhone; CPU iPhone OS 17_0 like Mac OS X) Version/17.0 Mobile Safari/604.1'), 'هاتف iPhone · Safari');
  assert.equal(friendlyDeviceName('Mozilla/5.0 (Linux; Android 14; Pixel 8) AppleWebKit/537.36 Chrome/123.0 Mobile Safari/537.36'), 'هاتف Android · Chrome');
  assert.equal(friendlyDeviceName('Mozilla/5.0 (Windows NT 10.0) AppleWebKit/537.36 Edg/123.0'), 'حاسوب Windows · Microsoft Edge');
});
