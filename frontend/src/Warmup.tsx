/**
 * Warmup — تسخين ذكي بعد جاهزية الصفحة.
 *
 * يُركَّب مرة واحدة داخل App، ولا يفعل شيئاً حتى:
 *   ١) تُنهى الصفحة الأولى رسمها (أول إطار + طلب واحد هادئ)،
 *   ٢) يفرغ المعالج (requestIdleCallback).
 *
 * ثم — وبترتيب أولوية — يُهيّئ ما سيحتاجه المستخدم على الأرجح:
 *   • حزمة المسار التالي حسب دوره (لا يُحمَّل مسار لا يملك صلاحيته).
 *   • فيديو الترحيب (إن وُجد) — مقطع أول ١ ميجابايت فقط لبداية فورية.
 *   • أغلفة المختبرات الظاهرة في القائمة.
 *
 * لا يرسل أي بيانات، ولا يخزّن شيئاً بشكل دائم، ولا يعمل على شبكة بطيئة
 * أو عند تفعيل «توفير البيانات». راجع prefetch.ts للتفاصيل.
 */
import { useEffect } from 'react';
import { useAuth } from './ui';
import { prefetchAllowed, prefetchData, prefetchImage, prefetchMedia, prefetchRoute } from './prefetch';

/** المسار التالي المتوقع لكل دور — يُحمَّل مسبقاً بحزمة واحدة فقط. */
function nextRouteFor(role?: string): (() => Promise<unknown>) | null {
  switch (role) {
    case 'Student':
      return () => import('./Player');
    case 'Doctor':
      return () => import('./Coursework');
    case 'Admin':
    case 'SuperAdmin':
      return () => import('./AdminPages');
    default:
      return null;
  }
}

export function Warmup() {
  const { user } = useAuth();
  const role = user?.role;

  useEffect(() => {
    if (!user || !prefetchAllowed()) return;

    let cancelled = false;
    const timers: number[] = [];

    const later = (fn: () => void, ms: number) => {
      const id = window.setTimeout(() => { if (!cancelled) fn(); }, ms);
      timers.push(id);
    };

    // ١) ننتظر أول هدوء في المعالج بعد إتمام الرسم.
    const ric = (window as any).requestIdleCallback as ((cb: () => void, o?: { timeout: number }) => number) | undefined;
    const start = () => {
      if (cancelled) return;

      // ٢) حزمة المسار التالي — أثقل شيء، ولهذا يبدأ أولاً في الخلفية.
      const r = nextRouteFor(role);
      if (r) prefetchRoute(r);

      // ٣) بيانات مساعدة صغيرة تُسرّع الانتقال (لا تُطلب إلا لأدوارها).
      later(() => prefetchData('/policy'), 6000);
      later(() => prefetchData('/labs?page=1'), 8000);

      // ٤) فيديو الترحيب: يُطلب جزءه الأول فقط ليفتح فوراً عند أول ظهور.
      later(() => {
        fetch('/api/studio/welcome', { credentials: 'same-origin', headers: { 'X-Prefetch': '1' } })
          .then((r2) => (r2.ok ? r2.json() : null))
          .then((bank: any) => {
            if (cancelled || !bank) return;
            const videos: any[] = Array.isArray(bank.videos) ? bank.videos : [];
            const chosen = videos.find((v) => v.key === bank.activeKey) || videos[0];
            if (chosen?.url) prefetchMedia(chosen.url);
          })
          .catch(() => { /* صامت */ });
      }, 1500);

      // ٥) أغلفة المختبرات — صور فقط، وتُترك للمتصفح يقرر التوقيت.
      later(() => {
        fetch('/api/labs?page=1', { credentials: 'same-origin', headers: { 'X-Prefetch': '1' } })
          .then((r3) => (r3.ok ? r3.json() : null))
          .then((page: any) => {
            if (cancelled || !page) return;
            const items: any[] = Array.isArray(page.items) ? page.items : [];
            items
              .filter((l) => l.coverAssetId)
              .slice(0, 6)
              .forEach((l) => prefetchImage('/api/assets/' + l.coverAssetId + '/content'));
          })
          .catch(() => { /* صامت */ });
      }, 14000);
    };

    // ننتظر إطارين ثم نُسلّم الأمر للمعالج الخامل.
    const raf = requestAnimationFrame(() => requestAnimationFrame(() => {
      if (ric) ric(start, { timeout: 3000 });
      else window.setTimeout(start, 1200);
    }));

    return () => {
      cancelled = true;
      cancelAnimationFrame(raf);
      timers.forEach(clearTimeout);
    };
  }, [role, user]);

  return null;
}
