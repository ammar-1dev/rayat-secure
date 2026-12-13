import { useEffect, useRef, useState, useSyncExternalStore } from "react";
import { createPortal } from "react-dom";
import { waitingStore, loadingStore } from "./waiting";
import { BrandMark } from "./Brand";
import { LaserLogoLoader } from "./LaserLogoLoader";
export function BrandLoader({ label }: { label?: string } = {}) {
  return <LaserLogoLoader size={132} label={label} />;
}
export function WaitingOverlay() {
  const items = useSyncExternalStore(
    waitingStore.subscribe,
    waitingStore.getSnapshot,
  );
  /* حالة التحميل الواحدة: تحميل بيانات الصفحة ≡ skeletons؛ العمليات ≡ الليزر.
     يوجد overlay واحد فقط — لا تراكب بين ليزر وskeleton أبدًا. */
  const load = useSyncExternalStore(loadingStore.subscribe, loadingStore.getSnapshot);
  const [fullscreen, setFullscreen] = useState<Element | null>(
    document.fullscreenElement,
  );
  useEffect(() => {
    const changed = () => setFullscreen(document.fullscreenElement);
    document.addEventListener("fullscreenchange", changed);
    return () => document.removeEventListener("fullscreenchange", changed);
  }, []);
  const panel = useRef<HTMLDivElement>(null),
    active = items.length > 0;
  useEffect(() => {
    if (!active) return;
    const app = document.querySelector<HTMLElement>(".app");
    const wasInert = app?.inert ?? false,
      previous =
        items[0]?.restoreFocus ||
        (document.activeElement as HTMLElement | null);
    const overflow = document.body.style.overflow;
    if (app && !fullscreen) app.inert = true;
    document.body.style.overflow = "hidden";
    panel.current?.focus();
    const keepFocus = (e: KeyboardEvent) => {
      if (e.key === "Tab") {
        e.preventDefault();
        panel.current?.focus();
      }
    };
    document.addEventListener("keydown", keepFocus);
    return () => {
      if (app) app.inert = wasInert;
      document.body.style.overflow = overflow;
      document.removeEventListener("keydown", keepFocus);
      requestAnimationFrame(() => {
        if (!waitingStore.getSnapshot().length && previous?.isConnected)
          previous.focus({ preventScroll: true });
      });
    };
  }, [active, fullscreen]);
  /* شريط تقدّم علوي رفيع لجلب بيانات الصفحات — لا يغطي شيئًا ولا يتراكب مع
     الليزر (يُخفى إذا ظهر overlay انتظار) ولا يُومض للطلبات السريعة (<220ms). */
  const showBar = load.active && load.kind === "page" && !active;

  const bar = <TopLoadBar visible={showBar} />;
  if (!active) return bar;

  return createPortal(
    <div
      className="vg-wait-overlay"
      data-theme={document.documentElement.dataset.theme || "dark"}
      dir="rtl"
    >
      <div
        className="vg-wait-card"
        role="dialog"
        aria-modal="true"
        aria-labelledby="vg-wait-title"
        aria-describedby="vg-wait-help"
        tabIndex={-1}
        ref={panel}
      >
        <h2 id="vg-wait-title" className="sr-only">جارٍ الانتظار</h2>
        <LaserLogoLoader size={180} />
        <p id="vg-wait-help" className="sr-only" role="status">
          طلبك قيد المعالجة. يستمر الانتظار إذا احتاج الخادم وقتًا أطول؛ لا حاجة
          لتكرار الضغط.
        </p>
      </div>
    </div>,
    fullscreen || document.body,
  );
}

/** شريط التحميل العلوي الموحّد (2px) — بديل أي spinner لطلبات البيانات. */
export function TopLoadBar({ visible }: { visible: boolean }) {
  const [show, setShow] = useState(false);
  useEffect(() => {
    if (!visible) { setShow(false); return; }
    const t = setTimeout(() => setShow(true), 220);
    return () => clearTimeout(t);
  }, [visible]);
  if (!show) return null;
  return createPortal(
    <div className="vg-topload" role="progressbar" aria-label="جارٍ تحميل البيانات" aria-valuetext="جارٍ التحميل">
      <i />
    </div>,
    document.body,
  );
}
