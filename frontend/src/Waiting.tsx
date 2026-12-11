import { useEffect, useRef, useState, useSyncExternalStore } from "react";
import { createPortal } from "react-dom";
import { waitingStore } from "./waiting";
import { BrandMark } from "./Brand";
import { LaserLogoLoader } from "./LaserLogoLoader";
import { CyberLoader } from "./CyberLoader";
export function BrandLoader({ label }: { label?: string } = {}) {
  return <LaserLogoLoader size={196} label={label ?? "جاري الانتظار"} />;
}
export function WaitingOverlay() {
  const items = useSyncExternalStore(
    waitingStore.subscribe,
    waitingStore.getSnapshot,
  );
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
  if (!active) return null;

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
        <CyberLoader label="جاري الاتصال الآمن…" size={170} variant="overlay" />
        <p id="vg-wait-help" className="sr-only" role="status">
          طلبك قيد المعالجة. يستمر الانتظار إذا احتاج الخادم وقتًا أطول؛ لا حاجة
          لتكرار الضغط.
        </p>
      </div>
    </div>,
    fullscreen || document.body,
  );
}
