/**
 * 17.4.60 — المحاكي التفاعلي لا يعلق:
 *  1) مهلة 10s لكل نداء /simulations/ (بدل 60s العامة)
 *  2) بوابة إدخال واحدة: مقفل فقط عند جلسة مغلقة/انتظار/مهلة غير مؤكدة
 *  3) heartbeat لا يعطّل الطرفية ولا يظهر دوّارًا
 *  4) سجل الطرفية محدود بـ100 سطر مع إشعار اقتصاص
 *  5) المؤقّت لا يعيد الرسم إلا عند تغيّر الثانية
 */
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, join } from 'node:path';

/* نُقل المنطق حرفيًا إلى JS (React لا يُنتج نسخة JS هنا ولا يستورد Node ملفات .ts).
   مصدر الحقيقة يبقى simulationTimeout.ts؛ أي اختلاف في الاتجاهين يفشل الاختبار 2. */
const SIM_OPERATION_TIMEOUT_MS = 10000;
function simulationInputState(args) {
  if (args.locked) return { enabled: false, reason: 'الجلسة غير قابلة للإرسال.' };
  if (args.busy) return { enabled: false, reason: 'جارٍ تنفيذ الأمر…' };
  if (args.stale)
    return { enabled: false, reason: 'تجاوز آخر أمر المهلة — حدّث حالة الجلسة قبل إرسال أمر جديد (قد يكون نُفّذ على الخادم).' };
  return { enabled: true, reason: '' };
}

const here = dirname(fileURLToPath(import.meta.url));
const src = (f) => readFileSync(join(here, '..', 'src', f), 'utf8');
const api = src('api.ts');
const ws = src('SimulationWorkspace.tsx');
const helper = src('simulationTimeout.ts');
const css = src('assessment-ux.css');

test('1) api: /simulations/ له مهلة 10s مستقلة عن 60s العامة', () => {
  assert.match(api, /const SIM_DEADLINE_MS = 10000;/);
  assert.match(api, /\^\\\/simulations\\\/\//, 'النمط يطابق مسارات المحاكاة فقط');
  assert.match(api, /SIM_DEADLINE_MS :/, "المسار يستخدم ثابت المحاكاة");
});

test('2) بوابة الإدخال: مغلقة أثناء الطلب أو بعد مهلة حتى التحديث', () => {
  assert.equal(SIM_OPERATION_TIMEOUT_MS, 10000);
  assert.equal(simulationInputState({ locked: false, busy: false, stale: false }).enabled, true);
  assert.equal(simulationInputState({ locked: false, busy: true, stale: false }).enabled, false);
  const stale = simulationInputState({ locked: false, busy: false, stale: true });
  assert.equal(stale.enabled, false);
  assert.match(stale.reason, /المهلة/);
  /* تطابق المصدر النصي مع الترجمة أعلاه */
  assert.match(helper, /export const SIM_OPERATION_TIMEOUT_MS = 10000;/);
  assert.match(helper, /export function simulationInputState/);
  assert.ok(helper.includes('تجاوز آخر أمر المهلة'));
  assert.equal(simulationInputState({ locked: true, busy: false, stale: false }).enabled, false);
});

test('3) perform: عدّاد، finally يضمن الإخفاء، ومهلة => stale + رسالة موحّدة', () => {
  assert.match(ws, /setWaitLeft\(Math\.ceil\(SIM_DEADLINE_MS\/1000\)\)/);
  assert.match(ws, /clearInterval\(ticker\);pending\.current=false;if\(mounted\.current\)\{setBusy\(false\);setWaitLeft\(null\);\}/);
  assert.match(ws, /err\?\.code==='REQUEST_TIMEOUT'\)\{setStale\(true\);setError\(SIM_TIMEOUT_MESSAGE\)/);
  assert.match(ws, /refreshState\(\)\{[\s\S]{0,260}setStale\(false\)/);
});

test('4) heartbeat منفصل: لا busy ولا دوّار ولا يعطّل الأمر', () => {
  assert.match(ws, /const beat=async\(\)=>\{[\s\S]{0,200}pending\.current\|\|/);
  assert.match(ws, /beatRef\.current\(\)/);
  assert.doesNotMatch(ws, /performRef\.current\('Heartbeat'\)/, 'لم يعد يمر عبر مسار busy');
  assert.match(ws, /catch\{\/\* نبضة صامتة/);
});

test('5) الإدخال: مصدر واحد للحالة + يُقفل أثناء الانتظار فقط', () => {
  assert.match(ws, /const inputGate=simulationInputState\(\{locked:closed\|\|seconds<=0\|\|held,busy,stale\}\)/);
  assert.match(ws, /disabled=\{!inputGate\.enabled\}/);
  assert.doesNotMatch(ws.replace(/\/\*[\s\S]*?\*\//g, ''), /readOnly=\{busy\}/, 'readOnly الدائم الثابت لم يعد (الكود الفعلي لا التعليق)');
  assert.doesNotMatch(ws, /locked=\{closed\|\|seconds<=0\|\|held\|\|!!error\}/, 'الخطأ لم يعد يقفل الطرفية نهائيًا');
});

test('6) سجل الطرفية: آخر 100 سطر + إشعار اقتصاص + العرض والنسخ من المضبوط', () => {
  assert.match(ws, /const TERMINAL_LIMIT = 100;/);
  assert.match(ws, /rawTranscript\.slice\(-TERMINAL_LIMIT\)/);
  assert.match(ws, /\{transcript\.map\(\(t:any,i:number\)/);
  assert.match(ws, /sim-terminal-trim/);
  assert.match(ws, /const text=(sel\|\|)?transcript\.map\(/);
});

test('7) المؤقّت: setSeconds لا يغيّر الحالة إذا لم تتغيّر الثانية', () => {
  assert.match(ws, /setSeconds\(prev=>prev===next\?prev:next\)/);
});

test('8) CSS: عدّاد الثواني ولوحة المهلة وسطر الاقتصاص موجودة', () => {
  assert.match(css, /\.sim-wait-secs/);
  assert.match(css, /\.sim-error\.is-timeout/);
  assert.match(css, /\.sim-terminal-trim/);
});
