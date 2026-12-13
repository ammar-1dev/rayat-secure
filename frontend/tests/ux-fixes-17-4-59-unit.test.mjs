/**
 * 17.4.59 — صفحة الاختبار: عمود الخريطة يمينًا (RTL)، تذييل واضح، جوال قابل للاستخدام.
 */
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, join } from 'node:path';

const here = dirname(fileURLToPath(import.meta.url));
const css = readFileSync(join(here, '..', 'src', 'assessment-ux.css'), 'utf8');
const exam = readFileSync(join(here, '..', 'src', 'ExamQuestions.tsx'), 'utf8');
const present = readFileSync(join(here, '..', 'src', 'assessmentPresentation.ts'), 'utf8');

test('1) الجذر: عمود الخريطة 300px أولًا ثم الورقة (اتجاه RTL)', () => {
  assert.match(css, /grid-template-columns: 300px minmax\(0, 1fr\)/);
  assert.doesNotMatch(css, /grid-template-columns: minmax\(0, 1fr\) 300px/, 'الترتيب المعكوس هو علّة «المركز الفارغ»');
});

test('2) الورقة لا تتجاوز عمودها + الخيارات بطاقات متوهجة', () => {
  assert.match(css, /\.r8-assessment-stage > \.exam-paper \{[^}]*min-width: 0/);
  assert.match(css, /answer-option\.checked \{[^}]*box-shadow/);
  assert.match(css, /option-letter \{ order: -1; \}/, 'علامة الاختيار على يمين الخيار');
});

test('3) خريطة الأسئلة: رمادي/أخضر/سماوي ممتلئ', () => {
  assert.match(css, /exam-question-map nav button \{[\s\S]{0,220}rgba\(143, 163, 191, \.08\)/);
  assert.match(css, /nav button\.answered \{[\s\S]{0,160}rgba\(52, 211, 153, \.16\)/);
  assert.match(css, /nav button\.current \{[\s\S]{0,160}background: #22D3EE/);
});

test('4) التذييل: التالي سماوي ممتلئ + تسليم بحدّ أحمر مع تأكيد موجود مسبقًا', () => {
  assert.match(css, /\.exam-nav-btn\.is-next:not\(:disabled\) \{[\s\S]{0,180}linear-gradient/);
  assert.match(css, /\.exam-submit-ghost \{[\s\S]{0,200}rgba\(255, 64, 108, \.55\)/);
  assert.match(exam, /تسليم الاختبار/);
  assert.match(present, /export function examFooterActions/);
});

test('5) الجوال: عمود واحد + خريطة قابلة للطي + شريط عائم فوق شريط الحالة', () => {
  assert.match(css, /@media \(max-width: 1000px\)[\s\S]{0,400}grid-template-columns: minmax\(0, 1fr\) !important/);
  assert.match(css, /\.exam-map-toggle[\s\S]{0,120}display: flex/);
  assert.match(css, /\.exam-mobile-fab \{[\s\S]{0,220}bottom: calc\(58px/);
  assert.match(exam, /exam-mobile-fab/);
});

test('6) التايمر: من enforcedExpiry فقط، ويتحول لنبض عند ≤ 300 ثانية', () => {
  assert.match(exam, /const lowTime=remaining!=null&&remaining<=300/);
  assert.match(exam, /exam-map-timer/);
  assert.match(css, /@keyframes examLowPulse/);
});
