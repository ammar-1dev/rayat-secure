import { Component, createContext, useCallback, useContext, useEffect, useId, useRef, useState, type ErrorInfo, type ReactNode } from 'react';
import { createPortal } from 'react-dom';
import { useBlocker, useLocation } from 'react-router-dom';
import { useDialogFocus } from './useDialogFocus';

const DirtyContext = createContext<(id: string, dirty: boolean, label: string) => void>(() => {});
/** A single router blocker coordinates all forms; no credentials or form values are persisted. */
export function UnsavedProvider({ children }: { children: ReactNode }) {
  const [dirty, setDirty] = useState<Record<string, string>>({});
  const update = useCallback((id: string, value: boolean, label: string) => setDirty(old => {
    if (value && old[id] === label || !value && !old[id]) return old;
    const next = { ...old }; if (value) next[id] = label; else delete next[id]; return next;
  }), []);
  const hasChanges = Object.keys(dirty).length > 0;
  const blocker = useBlocker(({ currentLocation, nextLocation }) => hasChanges && currentLocation.pathname !== nextLocation.pathname);
  useEffect(() => {
    if (!hasChanges) return;
    const unload = (event: BeforeUnloadEvent) => { event.preventDefault(); event.returnValue = ''; };
    window.addEventListener('beforeunload', unload); return () => window.removeEventListener('beforeunload', unload);
  }, [hasChanges]);
  return <DirtyContext.Provider value={update}>{children}{blocker.state === 'blocked' && <LeaveDialog labels={Object.values(dirty)} onStay={() => blocker.reset()} onLeave={() => { setDirty({}); blocker.proceed(); }}/>}</DirtyContext.Provider>;
}
export function useUnsaved(dirty: boolean, label: string) {
  const id = useId(), update = useContext(DirtyContext);
  useEffect(() => { update(id, dirty, label); return () => update(id, false, label); }, [id, update, dirty, label]);
}
function LeaveDialog({ labels, onStay, onLeave }: { labels: string[]; onStay: () => void; onLeave: () => void }) {
  const ref = useRef<HTMLDivElement>(null); useDialogFocus(ref, onStay);
  return createPortal(<div className="vg-policy-overlay"><div ref={ref} className="vg-confirm-dialog" role="alertdialog" aria-modal="true" aria-labelledby="unsaved-title" tabIndex={-1}><h2 id="unsaved-title">لديك تعديلات غير محفوظة</h2><p>{[...new Set(labels)].join('، ')}. ابقَ في هذا القسم واحفظها، أو غادر وتجاهل التعديلات.</p><div className="actions"><button type="button" className="primary" onClick={onStay}>البقاء والعودة للحفظ</button><button type="button" onClick={onLeave}>مغادرة دون حفظ</button></div></div></div>, document.body);
}
export class InterfaceBoundary extends Component<{ children: ReactNode; onReset?: () => void }, { error: boolean; reference: string }> {
  state = { error: false, reference: '' };
  static getDerivedStateFromError() { return { error: true, reference: 'UI-' + crypto.randomUUID().slice(0, 8).toUpperCase() }; }
  componentDidCatch(_error: Error, _info: ErrorInfo) { /* Do not leak props, tokens, content or stack traces. */ }
  render() {
    if (!this.state.error) return this.props.children;
    return <section dir="rtl" className="vg-recovery" role="alert">
      <span className="vg-recovery-glow" aria-hidden="true" />
      <div className="vg-recovery-shield" aria-hidden="true">
        <svg viewBox="0 0 120 120" width="104" height="104" fill="none">
          <defs>
            <linearGradient id="vgRecoveryGrad" x1="0" y1="0" x2="1" y2="1">
              <stop offset="0" stopColor="var(--u-cyan)"/>
              <stop offset="55%" stopColor="var(--u-cyan-2)"/>
              <stop offset="100%" stopColor="var(--u-cyan-3)"/>
            </linearGradient>
          </defs>
          <path d="M60 5 109 33v54L60 115 11 87V33Z" stroke="url(#vgRecoveryGrad)" strokeWidth="2.4" strokeLinejoin="round" opacity=".85"/>
          <path d="M60 19 96 40v40L60 101 24 80V40Z" stroke="url(#vgRecoveryGrad)" strokeWidth="1.2" strokeLinejoin="round" opacity=".45"/>
          <circle cx="60" cy="60" r="25" stroke="url(#vgRecoveryGrad)" strokeWidth="1" opacity=".3"/>
          <path d="M60 44v20" stroke="var(--u-cyan)" strokeWidth="5.5" strokeLinecap="round"/>
          <circle cx="60" cy="76" r="3.6" fill="var(--u-cyan)"/>
        </svg>
      </div>
      <h1 className="vg-recovery-title">تعذّر عرض هذا القسم</h1>
      <p className="vg-recovery-text">لم نُعد إرسال أي عملية. يمكنك محاولة عرض القسم مجددًا، أو تحديث الصفحة إذا استمرت المشكلة.</p>
      <p className="vg-recovery-ref">مرجع العرض: <b dir="ltr">{this.state.reference}</b></p>
      <div className="actions vg-recovery-actions">
        <button type="button" className="vg-recovery-btn" onClick={() => { this.setState({ error: false }); this.props.onReset?.(); }}>
          العودة للمسار
          <svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d="M19 12H5"/><path d="m12 19-7-7 7-7"/></svg>
        </button>
        <button type="button" className="vg-recovery-btn-ghost" onClick={() => location.reload()}>تحديث الصفحة</button>
      </div>
    </section>;
  }
}
export function RouteBoundary({ children }: { children: ReactNode }) {
  const { pathname } = useLocation(); return <InterfaceBoundary key={pathname}>{children}</InterfaceBoundary>;
}
