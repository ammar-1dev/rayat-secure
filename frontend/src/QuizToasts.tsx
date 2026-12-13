import { useCallback, useEffect, useRef, useState } from 'react';
import { createPortal } from 'react-dom';
import { AlertTriangle, CheckCircle2, Info, X } from 'lucide-react';

export type ToastTone = 'error' | 'success' | 'info';
type Toast = { id: number; text: string; tone: ToastTone; ms: number };

/**
 * 17.4.56 — تنبيهات سيبرانية ذاتية الإخفاء.
 * - خطأ: خلفية داكنة + نص أحمر نيون + حد متوهج + شريط عدّ تنازلي.
 * - لا تبقى عالقة: setTimeout يُزيلها، ومؤقت الإيقاف عند المرور بالماوس (pauseOnHover)
 *   لأن المستخدم يقرأ — ثم يكمل من حيث توقف.
 */
export function useToasts(defaultMs = 3000) {
  const [items, setItems] = useState<Toast[]>([]);
  const timers = useRef(new Map<number, { timeout: any; startedAt: number; left: number }>());

  const dismiss = useCallback((id: number) => {
    const t = timers.current.get(id);
    if (t) { clearTimeout(t.timeout); timers.current.delete(id); }
    setItems((list) => list.filter((x) => x.id !== id));
  }, []);

  const push = useCallback((text: string, tone: ToastTone = 'error', ms = defaultMs) => {
    const id = Date.now() + Math.random();
    setItems((list) => [...list.filter((x) => x.text !== text).slice(-2), { id, text, tone, ms }]);
    const timeout = setTimeout(() => dismiss(id), ms);
    timers.current.set(id, { timeout, startedAt: Date.now(), left: ms });
    return id;
  }, [defaultMs, dismiss]);

  const pause = useCallback((id: number) => {
    const t = timers.current.get(id);
    if (!t) return;
    clearTimeout(t.timeout);
    t.left = Math.max(0, t.left - (Date.now() - t.startedAt));
  }, []);

  const resume = useCallback((id: number) => {
    const t = timers.current.get(id);
    if (!t) return;
    t.startedAt = Date.now();
    t.timeout = setTimeout(() => dismiss(id), t.left);
    timers.current.set(id, t);
  }, [dismiss]);

  useEffect(() => () => { timers.current.forEach((t) => clearTimeout(t.timeout)); timers.current.clear(); }, []);

  const view = createPortal(
    <div className="cy-toasts" role="region" aria-label="تنبيهات" aria-live="polite">
      {items.map((t) => (
        <div
          key={t.id}
          className={'cy-toast tone-' + t.tone + (t.tone === 'error' ? ' is-alert' : '')}
          role={t.tone === 'error' ? 'alert' : 'status'}
          onMouseEnter={() => pause(t.id)}
          onMouseLeave={() => resume(t.id)}
        >
          <span className="cy-toast-icon" aria-hidden="true">
            {t.tone === 'error' ? <AlertTriangle size={17} /> : t.tone === 'success' ? <CheckCircle2 size={17} /> : <Info size={17} />}
          </span>
          <span className="cy-toast-text">{t.text}</span>
          <button type="button" className="cy-toast-close" onClick={() => dismiss(t.id)} aria-label="إغلاق التنبيه">
            <X size={14} />
          </button>
          <i className="cy-toast-timer" style={{ animationDuration: t.ms + 'ms' }} aria-hidden="true" />
        </div>
      ))}
    </div>,
    document.body,
  );

  return { push, dismiss, toasts: view };
}
