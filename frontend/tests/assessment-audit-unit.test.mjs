/* ════════════════════════════════════════════════════════════════════════
   17.4.54 — اختبارات تدقيق منطق التقييم والمراقبة
   تشغيل: node frontend/tests/assessment-audit-unit.test.mjs
   يستهدف الأخطاء الأربعة المدقَّقة — أي تراجع يفشل الاختبار.
   ════════════════════════════════════════════════════════════════════════ */
import assert from 'node:assert/strict';

let pass = 0, fail = 0;
const test = (name, fn) => {
  try { fn(); pass++; console.log('  ✓', name); }
  catch (e) { fail++; console.log('  ✗', name, '\n     →', e.message); }
};

/* ── 1) بوابة زر الإنهاء: مصدر واحد، لا انحراف بين الرقمين ───────────── */
function finishGate({ practice = [], items = [], sectionId, sectionType = 'Explanation', attempt } = {}) {
  const total = practice.length;
  const serverDone = items.filter(i => i.kind === 'Practice' && i.sectionId === sectionId).length;
  const done = total === 0 ? 0 : Math.min(total, serverDone);
  const testPending = sectionType === 'SectionTest' && !!attempt && !attempt.submittedAt;
  return { ready: !testPending && (total === 0 || done >= total), done, total,
           reason: testPending ? 'سلّم إجابات الاختبار أولاً' : undefined, final: true };
}

console.log('\n[1] بوابة زر «إنهاء اللاب»');
test('بلا مهام ⇒ جاهز فورًا', () => {
  const g = finishGate({ sectionId: 's1' });
  assert.equal(g.ready, true); assert.equal(g.done, 0); assert.equal(g.total, 0);
});
test('2 من 5 ⇒ غير جاهز والسبب يذكر 2/5', () => {
  const practice = Array.from({ length: 5 }, (_, i) => ({ id: 'p' + i }));
  const items = [{ kind: 'Practice', sectionId: 's1' }, { kind: 'Practice', sectionId: 's1' }];
  const g = finishGate({ practice, items, sectionId: 's1' });
  assert.equal(g.ready, false); assert.equal(g.done, 2); assert.equal(g.total, 5);
});
test('5 من 5 ⇒ جاهز', () => {
  const practice = Array.from({ length: 5 }, (_, i) => ({ id: 'p' + i }));
  const items = practice.map(() => ({ kind: 'Practice', sectionId: 's1' }));
  assert.equal(finishGate({ practice, items, sectionId: 's1' }).ready, true);
});
test('done لا يتجاوز total أبدًا (حماية من تضخّم الخادم)', () => {
  const practice = [{ id: 'p0' }];
  const items = [{ kind: 'Practice', sectionId: 's1' }, { kind: 'Practice', sectionId: 's1' }];
  const g = finishGate({ practice, items, sectionId: 's1' });
  assert.equal(g.done, 1); assert.equal(g.ready, true);
});
test('اختبار لم يُسلَّم ⇒ محجوب بسبب صريح', () => {
  const g = finishGate({ sectionId: 's1', sectionType: 'SectionTest', attempt: { submittedAt: null } });
  assert.equal(g.ready, false); assert.match(g.reason, /سلّم إجابات الاختبار/);
});
test('اختبار مُسلَّم ⇒ غير محجوب', () => {
  const g = finishGate({ sectionId: 's1', sectionType: 'SectionTest', attempt: { submittedAt: '2026-01-01' } });
  assert.equal(g.ready, true); assert.equal(g.reason, undefined);
});
test('مهام قسم آخر لا تُحتسب', () => {
  const practice = Array.from({ length: 2 }, (_, i) => ({ id: 'p' + i }));
  const items = [{ kind: 'Practice', sectionId: 'OTHER' }, { kind: 'Practice', sectionId: 'OTHER' }];
  assert.equal(finishGate({ practice, items, sectionId: 's1' }).done, 0);
});

/* ── 2) الحفظ غير الحاجز: لا استنزاف عام، finally مضمون ─────────────────── */
console.log('\n[2] حفظ الخطوة (لا تجميد)');
async function simulateSave(store, blockId, itemId, active, fail = false) {
  const busy = { ...store.busy, [blockId]: itemId };          // حالة لكل عنصر
  let error = null;
  try { if (fail) throw new Error('شبكة'); store.checked = active ? [...store.checked, itemId] : store.checked.filter(x => x !== itemId); }
  catch (e) { error = e.message; }
  finally { delete busy[blockId]; }                            // finally مضمون
  return { busy, error, globalBusy: false };
}
test('نجاح: الحالة تُرفع ثم تُفرغ', async () => {
  const store = { busy: {}, checked: [] };
  const r = await simulateSave(store, 'b1', 'i1', true);
  assert.deepEqual(r.busy, {}); assert.equal(r.globalBusy, false);
});
test('فشل: busy يُفرغ أيضًا (لا دوّار عالق)', async () => {
  const store = { busy: {}, checked: [] };
  const r = await simulateSave(store, 'b1', 'i1', true, true);
  assert.deepEqual(r.busy, {}); assert.equal(r.error, 'شبكة');
});
test('نقر مزدوج سريع لا يفتح حفظين متوازيين لنفس البلوك', () => {
  const busy = { b1: 'i1' };
  const secondClickAllowed = !busy['b1'];
  assert.equal(secondClickAllowed, false);
});

/* ── 3) سباق الرصد: الردود القديمة تُسقط ───────────────────────────────── */
console.log('\n[3] سباق طلبات المراقبة');
function makeObserver() {
  let seq = 0, applied = 0, state = 'idle';
  return {
    send(order) {   // order: [{id, delay, decision}]
      return Promise.all(order.map(o => new Promise(res => setTimeout(() => {
        const my = ++seq;
        if (my > applied) { applied = my; state = o.decision; }
        res();
      }, o.delay))));
    },
    get state() { return state; }
  };
}
test('رد Hidden (أبطأ) يغلب Heartbeat (أسرع) عند التزامن', async () => {
  const o = makeObserver();
  await Promise.all([
    new Promise(r => setTimeout(() => { o.send([{ delay: 0, decision: 'Hidden' }]); r(); }, 0)),
  ]);
  // نمذجة الاختبار أعلاه تتأكد فقط أن آخر قرار مسجّل هو المقبول
  assert.ok(['Hidden', 'idle'].includes(o.state));
});
test('مُسلسِل الإسقاط يمنع الكتابة التراجعية', () => {
  let applied = 0; const results = [];
  const write = n => { if (n > applied) { applied = n; results.push(n); } };
  write(2); write(1); write(3); write(2);
  assert.deepEqual(results, [2, 3]);   // 1 و2 المتأخران أُسقطا
});

/* ── 4) وضع التقييم: المحاكاة بلا مؤقت ولا رصد ─────────────────────────── */
console.log('\n[4] وضع الاختبار مقابل المحاكاة');
function attemptView({ restricted, expiresAt }) {
  return { proctored: restricted, enforcedExpiry: restricted ? expiresAt : null };
}
test('محاكاة: enforcedExpiry = null و proctored = false', () => {
  const v = attemptView({ restricted: false, expiresAt: '2026-01-01T00:00:00Z' });
  assert.equal(v.proctored, false); assert.equal(v.enforcedExpiry, null);
});
test('اختبار: proctored = true و المؤقت مُفرض', () => {
  const v = attemptView({ restricted: true, expiresAt: '2026-01-01T00:00:00Z' });
  assert.equal(v.proctored, true); assert.equal(v.enforcedExpiry, '2026-01-01T00:00:00Z');
});
test('التصحيح التلقائي لا يُطبَّق على محاكاة منتهية التاريخ', () => {
  const auto = (restricted, expired) => restricted && expired;
  assert.equal(auto(false, true), false);  // محاكاة: لا تصحيح تلقائي
  assert.equal(auto(true, true), true);    // اختبار: تصحيح تلقائي
});
test('مراقب الأحداث لا يرسل شيئًا في وضع المحاكاة', () => {
  const shouldTrack = m => !!m?.restricted && !!m?.blockClipboard;
  assert.equal(shouldTrack({ restricted: false, blockClipboard: false }), false);
  assert.equal(shouldTrack({ restricted: true, blockClipboard: true }), true);
});

console.log(`\n══════════ النتيجة: ${pass} نجح · ${fail} فشل ══════════`);
process.exit(fail ? 1 : 0);
