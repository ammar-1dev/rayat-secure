/**
 * 17.4.57 — تثبيت إصلاحات UX الخمسة:
 *  1) تنبيه لا يبقى عالقًا (خطأ له مهلة إخفاء + تنظيف عند unmount)
 *  2) تخطيط السؤال/الفيديو مرن (شبكة 1fr+300px، بلا تمرير أفقي)
 *  3) عدّاد الإجابات فوري (محلي لا يعتمد على الخادم)
 *  4) الفيديو لا يبدو مجمّدًا (onWaiting/onCanPlay + غلاف تحميل)
 *  5) تدقيق: لا إرسال تلقائي في المحاكاة الحرة + حماية النقر المزدوج
 */
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, join } from 'node:path';

const here = dirname(fileURLToPath(import.meta.url));
const src = (f) => readFileSync(join(here, '..', 'src', f), 'utf8');
const ui = src('ui.tsx');
const exam = src('ExamQuestions.tsx');
const rich = src('RichPlayer.tsx');
const player = src('Player.tsx');
const css = src('assessment-ux.css');

test('1) التنبيه: مهلة إخفاء لكل الأنماط — لا "if (!bad)" يترك الخطأ عالقًا', () => {
  const block = ui.slice(ui.indexOf('const TOAST_MS'), ui.indexOf('export const useToast'));
  assert.doesNotMatch(block, /if\s*\(!bad\)\s*\n?\s*setTimeout/, 'الخطأ يجب أن يحصل على مؤقت أيضًا');
  assert.match(block, /setTimeout\(\(\) => dismiss\(id\), ms\)/);
  assert.match(block, /return \(\) => \{ map\.forEach\(\(t\) => clearTimeout\(t\)\); map\.clear\(\)/);
  assert.match(block, /const TOAST_MS = 3000;/);
  assert.match(block, /toast-timer/, 'شريط العدّ التنازلي مرتبط بنفس المدّة');
});

test('2) التخطيط: شبكة عمود+Lateral 300px وتنطوي — بلا عرض ثابت يولّد تراكبًا', () => {
  /* 17.4.59 — corrigé : في RTL يجب أن يسبق عمود الخريطة (يمين) الورقة (مركز)؛
     الترتيب المعكوس كان يُسحق الورقة إلى 300px ويُظهر «المركز الفارغ». */
  assert.match(css, /grid-template-columns:\s*300px\s*minmax\(0,\s*1fr\)/);
  assert.match(css, /@media \(min-width: 1001px\)/);
  assert.match(css, /\.learner-page \.video-canvas video[\s\S]{0,200}width:\s*100%/);
  assert.match(css, /max-height:\s*62vh/);
});

test('3) العدّاد: حالة محلية فورية + مزامنة سقفية، لا اعتماد خالص على props', () => {
  assert.match(exam, /const \[answeredCount,setAnsweredCount\]=useState\(0\)/);
  assert.match(exam, /setAnsweredCount\(n=>Math\.min\(n\+1,qs\.length\)\)/);
  assert.match(exam, /setAnsweredCount\(n=>Math\.max\(0,n-1\)\)/);
  assert.match(exam, /Math\.max\(answeredCount,Math\.min\(fromProps,qs\.length\)\)/);
  assert.match(exam, /onChange=\{e=>pick\(question\.id/, 'الاختيار يمر عبر pick فورًا');
  assert.match(exam, /useEffect\(\(\)=>\{setAnsweredCount\(0\)\},\[attempt\.id\]\)/, 'إعادة ضبط عند محاولة جديدة فقط — لا حلقة');
});

test('4) الفيديو: onWaiting/onCanPlay/preload=auto + غلاف تحميل بمؤقت أمان', () => {
  assert.match(rich, /preload="auto"/);
  assert.match(rich, /onWaiting=\{\(\) => markBuffering\(true/);
  assert.match(rich, /onCanPlay=\{\(\) => markBuffering\(false\)\}/);
  assert.match(rich, /onStalled=/);
  assert.match(rich, /const \[isBuffering, setIsBuffering\] = useState\(true\)/);
  assert.match(rich, /className="video-buffering"/);
  assert.match(rich, /bufferFallback\.current = setTimeout/, 'لا يبقى الغلاف للأبد');
  assert.match(rich, /role="status"/);
  assert.match(css, /\.video-buffering\s*\{[^}]*position:\s*absolute[^}]*pointer-events:\s*none/);
});

test('5) التدقيق: الإرسال التلقائي للمقيّد فقط + حماية النقر المزدوج', () => {
  assert.match(player, /\(attempt as any\)\.enforcedExpiry &&\s*\n\s*new Date\(\(attempt as any\)\.enforcedExpiry\)\.getTime\(\) <= now/);
  assert.match(rich, /const \[startingBusy, setStartingBusy\] = useState\(false\)/);
  assert.match(rich, /disabled=\{busy\|\|startingBusy\}/);
  assert.match(rich, /if \(starting\.current\) return;/);
  // ساعة الاختبار في الـHUD لا تعرض 0:00 في المحاكاة الحرة
  assert.match(exam, /enforcedExpiry/);
  assert.doesNotMatch(exam.slice(exam.indexOf('hudEnd'), exam.indexOf('hudEnd') + 400), /attempt\.expiresAt/, 'لم يعد يقرأ الخام');
});
