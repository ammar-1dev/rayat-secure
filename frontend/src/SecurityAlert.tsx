import { useId } from 'react';
import { createPortal } from 'react-dom';
import './security-alert.css';

export type SecurityAlertProps = {
  /** عنوان التنبيه */
  title?: string;
  /** نص الشرح — يُمرَّر فيه رسالة الخادم الفعلية */
  message?: string;
  /** رمز الخطأ التقني المعروض في الشارة (مثل ERR_SESSION_TIMEOUT_403) */
  code?: string;
  /** زر إعادة المحاولة */
  onRetry?: () => void;
  /** زر تسجيل الدخول */
  onLogin?: () => void;
  /** نص الشارة العلوية */
  chip?: string;
};

const ShieldIcon = () => (
  <svg width="52" height="52" viewBox="0 0 24 24" fill="none" stroke="var(--sa-warn)" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
    <path d="M12 2.5 4.5 5.5v6c0 5 3.2 8.4 7.5 10 4.3-1.6 7.5-5 7.5-10v-6L12 2.5Z" />
    <line x1="12" y1="8" x2="12" y2="12.6" />
    <circle cx="12" cy="15.8" r=".9" fill="var(--sa-warn)" stroke="none" />
  </svg>
);

const RefreshIcon = () => (
  <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
    <path d="M21 12a9 9 0 1 1-2.64-6.36" />
    <polyline points="21 3 21 9 15 9" />
  </svg>
);

const LoginIcon = () => (
  <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
    <path d="M15 3h4a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2h-4" />
    <polyline points="10 17 15 12 10 7" />
    <line x1="15" y1="12" x2="3" y2="12" />
  </svg>
);

const CodeIcon = () => (
  <svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="var(--sa-code)" strokeWidth="2" aria-hidden="true">
    <path d="m18 16 4-4-4-4M6 8l-4 4 4 4M14.5 4l-5 16" />
  </svg>
);

/**
 * صفحة تنبيه أمني — بديل SinglePage وPageSession المسطّح.
 * خلفية HUD حيّة + بطاقة زجاجية + رمز خطأ حقيقي من الخادم.
 */
export function SecurityAlert({
  title = 'تعذر تفعيل هذه الصفحة',
  message = 'لقد انتهت الجلسة أو أُغلقت هذه النافذة من جهة الخادم حفاظًا على أمان حسابك. أعد المحاولة الآن، وإن تكرر التنبيه فسجّل الدخول من جديد.',
  code = 'ERR_SESSION_TIMEOUT_403',
  onRetry,
  onLogin,
  chip = 'SECURITY ALERT · ACCESS MONITOR',
}: SecurityAlertProps) {
  const id = useId().replace(/:/g, '');
  const titleId = `sa-title-${id}`;
  const descId = `sa-desc-${id}`;
  const retry = onRetry ?? (() => location.reload());
  const login = onLogin ?? (() => { location.href = '/login'; });

  return createPortal(
    <div className="sa-screen" dir="rtl" data-theme={document.documentElement.dataset.theme || "dark"}
      data-screen-theme={document.documentElement.dataset.theme || "dark"}>
      {/* الخلفية الحيّة */}
      <div className="sa-bg" aria-hidden="true">
        <div className="sa-orb a" />
        <div className="sa-orb b" />
        <div className="sa-orb c" />
        <div className="sa-rings"><i /><i /><i /></div>
        <div className="sa-grid" />
        <div className="sa-radar" />
        <div className="sa-axis-h" />
        <div className="sa-axis-v" />
      </div>

      <div className="sa-content">
        {/* البطاقة الزجاجية */}
        <section className="sa-card" role="alertdialog" aria-modal="true" aria-labelledby={titleId} aria-describedby={descId}>
          <span className="sa-bracket tl" aria-hidden="true" /><span className="sa-bracket tr" aria-hidden="true" />
          <span className="sa-bracket bl" aria-hidden="true" /><span className="sa-bracket br" aria-hidden="true" />
          <div className="sa-scan" aria-hidden="true" />

          <div className="sa-chip-row">
            <span className="sa-chip"><span className="sa-chip-dot" aria-hidden="true" />{chip}</span>
          </div>

          <div className="sa-shield-wrap" aria-hidden="true">
            <span className="sa-shield-glow" />
            <span className="sa-shield-ring" />
            <span className="sa-shield-core"><ShieldIcon /></span>
          </div>

          <h1 id={titleId} className="sa-title">{title}</h1>
          <p id={descId} className="sa-desc">
            {message}
            <span className="sa-cursor" aria-hidden="true" />
          </p>

          <div className="sa-code-row">
            <code className="sa-code"><CodeIcon />{code}</code>
          </div>

          <div className="sa-actions">
            <button type="button" className="sa-btn-primary" onClick={retry}>
              <RefreshIcon />إعادة المحاولة
            </button>
            <button type="button" className="sa-btn-ghost" onClick={login}>
              <LoginIcon />تسجيل الدخول
            </button>
          </div>

          <footer className="sa-foot" aria-hidden="true">
            <span>RAYATSECURE · <b>SECURE SESSION GUARD</b></span>
            <span className="sa-ready"><i />SYS.ONLINE</span>
          </footer>
        </section>

        <p className="sa-hint">
          رمز الحالة <code>403</code> · إن تكررت المشكلة راجع مسؤول المنصة مع الاحتفاظ برمز الخطأ.
        </p>
      </div>
    </div>,
    document.body,
  );
}
