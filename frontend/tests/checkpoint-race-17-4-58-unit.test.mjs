/**
 * 17.4.58 — سباق بلوغ سؤال الفيديو (خادمي).
 * ترجمة أمينة لـ ContentRules.AdvanceVideo بعد الإصلاح: تثبت أن الطالب العالق عند
 * السؤال لا تُرفض إجابته أبدًا، وأن القفز من البداية إلى السؤال ما زال ممنوعًا.
 */
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, join } from 'node:path';

const here = dirname(fileURLToPath(import.meta.url));
const domain = readFileSync(join(here, '..', '..', 'backend', 'src', 'CyberLabs.Domain', 'RichContent.cs'), 'utf8');

const Require = (ok, msg, code) => { if (!ok) throw new Error(code || 'RULE'); };

/** نسخة الجافاسكربت المطابقة للسطور المعدّلة — تُستخدم لاختبار السلوك لا النص فقط */
function advance(v, position, duration, checkpoint, now) {
  const elapsed = Math.max(0, now - v.LastHeartbeatAt), allowance = Math.min(12, elapsed * 1.1);
  const near = checkpoint != null && position >= checkpoint - 0.5 && position <= checkpoint + 0.5
    && checkpoint - v.VerifiedSeconds <= 2.5;
  if (!near) Require(position <= v.VerifiedSeconds + allowance + 0.05, 's', 'VIDEO_SEEK_BLOCKED');
  if (checkpoint != null) Require(position <= checkpoint + 0.5, 's', 'CHECKPOINT_REQUIRED');
  let verified = Math.min(position, Math.min(duration, v.VerifiedSeconds + allowance));
  if (checkpoint != null) verified = Math.min(verified, checkpoint);
  if (near && checkpoint != null) verified = checkpoint;
  return Math.max(v.VerifiedSeconds, verified);
}

test('الكود الخادمي يحوي قاعدة بلوغ السؤال (nearCheckpoint) لا الزمن فقط', () => {
  assert.match(domain, /var nearCheckpoint=checkpoint\.HasValue&&position>=checkpoint\.Value-\.5/);
  assert.match(domain, /if\(!nearCheckpoint\)Rules\.Require\(position<=v\.VerifiedSeconds\+allowance\+\.05/);
  assert.match(domain, /if\(nearCheckpoint&&checkpoint\.HasValue\)verified=checkpoint\.Value/);
  // الحماية الأصلية من القفز والتجاوز ما زالت موجودة نصًا
  assert.match(domain, /VIDEO_SEEK_BLOCKED/);
  assert.match(domain, /أجب عن سؤال الفيديو قبل المتابعة/);
});

test('طالب عند 29.62s أمام سؤال 30s: النبضة تُثبت 30s — كل إجابة تُقبل', () => {
  const cp = 30, stuck = { VerifiedSeconds: 29.62, LastHeartbeatAt: 0 };
  for (const dt of [0, 0.2, 0.3, 0.5, 1, 2.4]) {
    assert.equal(advance({ ...stuck }, cp, 120, cp, dt), cp, `dt=${dt}`);
  }
});

test('القفز من البداية إلى السؤال يبقى مرفوضًا', () => {
  for (const dt of [0.2, 1, 2]) {
    assert.throws(() => advance({ VerifiedSeconds: 0, LastHeartbeatAt: 0 }, 30, 120, 30, dt), /VIDEO_SEEK_BLOCKED/);
  }
});

test('تجاوز السؤال أو تعديل موضع بعيد يبقى مرفوضًا', () => {
  const stuck = { VerifiedSeconds: 29.62, LastHeartbeatAt: 0 };
  assert.throws(() => advance({ ...stuck }, 31, 120, 30, 1), /VIDEO_SEEK_BLOCKED/);
  assert.throws(() => advance({ ...stuck }, 45, 120, 30, 1), /VIDEO_SEEK_BLOCKED|CHECKPOINT_REQUIRED/);
});
