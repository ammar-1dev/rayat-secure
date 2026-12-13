import { useEffect, useRef } from 'react';
import { createPortal } from 'react-dom';
import { ShieldAlert, ArrowRight, LogOut, Timer, Eye, LockKeyhole, Ban } from 'lucide-react';

/** سبب الحظر: مشتق من قرار الخادم + نوع المخالفة. النص جاهز للعرض، والخادم يبقى المرجع. */
export type BanReason = 'denied' | 'hidden' | 'reload' | 'clipboard' | 'device' | 'unknown';

const REASONS: Record<BanReason, { title: string; body: string; icon: typeof Ban }> = {
  denied: {
    title: 'تم حظر الجلسة',
    body: 'لقد حاولت الخروج من وضع الاختبار، مما يعتبر مخالفة لقواعد المراقبة. رُفض استكمال الجلسة بقرار المراقب.',
    icon: Ban,
  },
  hidden: {
    title: 'تم حظر الجلسة',
    body: 'لقد حاولت الخروج من وضع الاختبار، مما يعتبر مخالفة لقواعد المراقبة. سُجلت مغادرة النافذة أثناء الجلسة المراقبة.',
    icon: Eye,
  },
  reload: {
    title: 'تم حظر الجلسة',
    body: 'أعدت تحميل الصفحة أثناء الاختبار المراقب، وهو ما يعتبر مخالفة لقواعد المراقبة.',
    icon: Timer,
  },
  clipboard: {
    title: 'تم حظر الجلسة',
    body: 'استخدمت النسخ أو اللصق أثناء الاختبار المراقب، وهو ما يعتبر مخالفة لقواعد المراقبة.',
    icon: LockKeyhole,
  },
  device: {
    title: 'تم حظر الجلسة',
    body: 'لوحظ استخدام متصفح أو جهاز غير معتمد على هذه المحاولة، وهو ما يعتبر مخالفة لقواعد المراقبة.',
    icon: ShieldAlert,
  },
  unknown: {
    title: 'تم حظر الجلسة',
    body: 'سُجلت مخالفة لقواعد المراقبة أثناء هذه الجلسة. لا يمكن متابعة الاختبار.',
    icon: ShieldAlert,
  },
};

/**
 * 17.4.52 — نافذة حظر الجلسة.
 * تُعرض عند `monitoring.decision === 'Denied'` فقط (الحظر النهائي).
 * «الانتظار المؤقت» يبقى شريط assessment-hold غير الحاجب حتى يقرر المراقب.
 * وصولية: تركيز محاصر داخل النافذة، Escape لا يغلقها (قرار خادم)، aria-modal.
 */
export function SessionBannedModal({
  reason = 'unknown',
  attemptId,
  onReturn,
}: {
  reason?: BanReason;
  attemptId?: string;
  onReturn: () => void;
}) {
  const ref = useRef<HTMLDivElement>(null);
  const meta = REASONS[reason] || REASONS.unknown;
  const Icon = meta.icon;

  useEffect(() => {
    const node = ref.current;
    if (!node) return;
    node.focus({ preventScroll: true });
    const trap = (e: KeyboardEvent) => {
      if (e.key !== 'Tab') return;
      const f = node.querySelectorAll<HTMLElement>(
        'button:not([disabled]), [href], input, select, textarea, [tabindex]:not([tabindex="-1"])',
      );
      if (!f.length) return;
      const first = f[0],
        last = f[f.length - 1];
      if (e.shiftKey && document.activeElement === first) {
        e.preventDefault();
        last.focus();
      } else if (!e.shiftKey && document.activeElement === last) {
        e.preventDefault();
        first.focus();
      }
    };
    node.addEventListener('keydown', trap);
    return () => node.removeEventListener('keydown', trap);
  }, []);

  return createPortal(
    <div className="banned-backdrop" role="presentation">
      <div
        ref={ref}
        tabIndex={-1}
        role="alertdialog"
        aria-modal="true"
        aria-labelledby="banned-title"
        aria-describedby="banned-body"
        className="banned-modal"
      >
        <span className="banned-icon" aria-hidden="true">
          <Icon size={38} strokeWidth={1.7} />
        </span>
        <h2 id="banned-title">{meta.title}</h2>
        <p id="banned-body">{meta.body}</p>
        <div className="banned-facts" role="note">
          <span>
            <Timer size={13} aria-hidden="true" /> وقت الاختبار لا يتوقف
          </span>
          {attemptId && (
            <span>
              <LockKeyhole size={13} aria-hidden="true" /> جلسة محمية
            </span>
          )}
        </div>
        <button type="button" className="banned-return" onClick={onReturn} autoFocus>
          <LogOut size={17} aria-hidden="true" />
          العودة إلى لوحة التحكم
          <ArrowRight size={16} aria-hidden="true" />
        </button>
        <small className="banned-note">
          سُجّل هذا الحدث في سجل المراقبة وسيراجعه المشرف.
        </small>
      </div>
    </div>,
    document.body,
  );
}

/**
 * 17.4.54 — سبب الحظر يُشتق من بيانات الخادم فقط.
 * الخادم يعيد decision + (اختياريًا) reason من آخر واقعة مسجلة.
 * لا نخمّن من أحداث المتصفح المحلية: الخادم هو مرجع الحقيقة.
 */
export function banReasonOf(m: any): BanReason {
  if (!m) return 'unknown';
  const raw = String(m.reason || m.violation || '').toLowerCase();
  if (raw.includes('hidden')) return 'hidden';
  if (raw.includes('reload')) return 'reload';
  if (raw.includes('clipboard')) return 'clipboard';
  if (raw.includes('device') || raw.includes('browser')) return 'device';
  if (m.decision === 'Denied') return 'denied';
  return 'unknown';
}
