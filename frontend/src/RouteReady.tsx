import {createContext, useContext, useEffect, useMemo, useState, type ReactNode} from 'react';
import {createPortal} from 'react-dom';
import {LaserLogoLoader} from './LaserLogoLoader';

type ReadyGate = {begin: () => () => void; subscribe: (fn: () => void) => () => void; snapshot: () => boolean; start: () => void; showPage: () => void};
const Context = createContext<ReadyGate | null>(null);
function createGate(): ReadyGate {
  let pending = 0, ready = false, timer: ReturnType<typeof setTimeout> | undefined;
  const listeners = new Set<() => void>();
  const schedule = () => {
    clearTimeout(timer);
    if (!ready && pending === 0) timer = setTimeout(() => { if (!pending && !ready) {ready = true; listeners.forEach(fn => fn());} }, 350);
  };
  return {
    begin() {
      if (ready) return () => {};
      pending++; clearTimeout(timer); let finished = false;
      return () => {if (finished) return; finished = true; pending = Math.max(0, pending - 1); schedule();};
    },
    subscribe(fn) {listeners.add(fn); return () => {listeners.delete(fn);};},
    snapshot() {return ready;}, start: schedule,
    showPage() {clearTimeout(timer); ready = true; listeners.forEach(fn => fn());},
  };
}
/** Registers only initial page work. Later filtering, polling and edits never re-cover the page. */
export function useInRouteReadyBoundary() { return useContext(Context) !== null; }
export function useInitialPending(active: boolean) {
  const gate = useContext(Context);
  useEffect(() => {if (active && gate) return gate.begin();}, [gate, active]);
}
export function RouteReadyBoundary({children}: {children: ReactNode}) {
  const gate = useMemo(createGate, []), [ready, setReady] = useState(false), [slow, setSlow] = useState(false);
  useEffect(() => {const unsubscribe = gate.subscribe(() => setReady(gate.snapshot())); gate.start(); return unsubscribe;}, [gate]);
  useEffect(() => {if (ready) return; const t = setTimeout(() => setSlow(true), 25000); return () => clearTimeout(t);}, [ready]);
  useEffect(() => {
    if (ready) return;
    const app = document.querySelector<HTMLElement>('.app');
    const previous = app?.inert ?? false;
    if (app) app.inert = true;
    return () => {if (app) app.inert = previous;};
  }, [ready]);
  return <Context.Provider value={gate}>{children}{!ready && createPortal(<div className="route-ready-overlay" role="status" aria-live="polite" aria-busy={!slow}>
    <LaserLogoLoader size={180}/><span className="sr-only">جارٍ تجهيز الصفحة</span>
    {slow && <div className="route-ready-slow"><p>يستغرق تحميل الصفحة وقتًا أطول من المتوقع.</p><button type="button" onClick={gate.showPage}>عرض الصفحة والتحقق من حالة التحميل</button></div>}
  </div>, document.body)}</Context.Provider>;
}
