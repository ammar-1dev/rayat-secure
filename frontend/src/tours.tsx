import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState } from "react";
import { createPortal } from "react-dom";
import { X, ChevronLeft, ChevronRight, Sparkles, Check } from "lucide-react";
import "./tours.css";

/* ════════════════════════════════════════════════════════════
   محرك الجولات الإرشادية — RayatSecure
   • يعرض مرة واحدة لكل مستخدم (يُخزَّن في localStorage)
   • يبرز العنصر الفعلي في الواجهة (data-tour="key")
   • يعمل في الوضعين الليلي والنهاري
   • يعيد الظهور من: زر «؟» أو القائمة
   ════════════════════════════════════════════════════════════ */

export type TourStep = {
  key: string;              // قيمة data-tour
  title: string;
  body: string;
  why?: string;             // «لماذا هذا العنصر موجود»
  placement?: "top" | "bottom" | "left" | "right" | "center";
};

export type Tour = {
  id: string;
  title: string;
  intro?: string;
  steps: TourStep[];
};

type TourCtx = {
  register: (tour: Tour) => void;
  start: (id: string, force?: boolean) => boolean;
  has: (id: string) => boolean;
  seen: (id: string) => boolean;
  reset: (id?: string) => void;
  list: () => Tour[];
};

const Ctx = createContext<TourCtx | null>(null);
const STORE = "rayat_tours_seen_v1";
const registry = new Map<string, Tour>();

function readSeen(): Record<string, string> {
  try {
    return JSON.parse(localStorage.getItem(STORE) || "{}");
  } catch {
    return {};
  }
}

function writeSeen(v: Record<string, string>) {
  try {
    localStorage.setItem(STORE, JSON.stringify(v));
  } catch {
    /* التخزين معطّل — تعمل الجولة لهذه الجلسة */
  }
}

export function ToursProvider({ children }: { children: React.ReactNode }) {
  const [active, setActive] = useState<Tour | null>(null);
  const [step, setStep] = useState(0);
  const [rect, setRect] = useState<DOMRect | null>(null);
  const [tick, setTick] = useState(0);
  const tipRef = useRef<HTMLDivElement>(null);

  const register = useCallback((tour: Tour) => {
    registry.set(tour.id, tour);
    setTick((t) => t + 1);
  }, []);

  const start = useCallback((id: string, force = false) => {
    const tour = registry.get(id);
    if (!tour) return false;
    const seen = readSeen();
    if (!force && seen[id]) return false;
    setActive(tour);
    setStep(0);
    return true;
  }, []);

  const has = useCallback((id: string) => registry.has(id), []);
  const seen = useCallback((id: string) => Boolean(readSeen()[id]), []);
  const list = useCallback(() => Array.from(registry.values()), []);

  const reset = useCallback((id?: string) => {
    if (id) {
      const s = readSeen();
      delete s[id];
      writeSeen(s);
    } else {
      writeSeen({});
    }
    setTick((t) => t + 1);
  }, []);

  /* ── تحديد العنصر الحالي ── */
  const cur = active?.steps[step];

  const locate = useCallback(() => {
    if (!cur) return;
    if (cur.placement === "center" || !cur.key) {
      setRect(null);
      return;
    }
    const el = document.querySelector<HTMLElement>(`[data-tour="${cur.key}"]`);
    if (!el) {
      setRect(null);
      return;
    }
    const r = el.getBoundingClientRect();
    setRect(r);
    if (r.top < 70 || r.bottom > window.innerHeight - 70) {
      el.scrollIntoView({ behavior: "smooth", block: "center" });
      setTimeout(() => setRect(el.getBoundingClientRect()), 380);
    }
  }, [cur]);

  useEffect(() => {
    locate();
    const onResize = () => locate();
    window.addEventListener("resize", onResize);
    window.addEventListener("scroll", onResize, true);
    return () => {
      window.removeEventListener("resize", onResize);
      window.removeEventListener("scroll", onResize, true);
    };
  }, [locate, tick]);

  const finish = useCallback(() => {
    if (active) {
      const s = readSeen();
      s[active.id] = new Date().toISOString();
      writeSeen(s);
    }
    setActive(null);
    setRect(null);
  }, [active]);

  const next = useCallback(() => {
    if (!active) return;
    if (step + 1 >= active.steps.length) finish();
    else setStep((s) => s + 1);
  }, [active, step, finish]);

  const prev = useCallback(() => setStep((s) => Math.max(0, s - 1)), []);

  /* ── لوحة المفاتيح ── */
  useEffect(() => {
    if (!active) return;
    const onKey = (e: KeyboardEvent) => {
      if (e.key === "Escape") finish();
      if (e.key === "ArrowLeft") next();
      if (e.key === "ArrowRight") prev();
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [active, next, prev, finish]);

  /* ── موضع التلميح ── */
  const tipStyle = useMemo<React.CSSProperties>(() => {
    if (!active) return {};
    if (!rect) {
      return { top: "50%", left: "50%", transform: "translate(-50%,-50%)" };
    }
    const gap = 16;
    const w = 380;
    const h = 210;
    const vw = window.innerWidth;
    const vh = window.innerHeight;
    let top = rect.bottom + gap;
    let left = rect.left + rect.width / 2 - w / 2;
    const place = cur?.placement || "bottom";
    if (place === "top" || (place === "bottom" && rect.bottom + h + gap > vh)) {
      top = rect.top - h - gap;
    }
    if (place === "left") {
      top = rect.top + rect.height / 2 - h / 2;
      left = rect.left - w - gap;
    }
    if (place === "right") {
      top = rect.top + rect.height / 2 - h / 2;
      left = rect.right + gap;
    }
    left = Math.max(14, Math.min(left, vw - w - 14));
    top = Math.max(14, Math.min(top, vh - h - 14));
    return { top, left, width: w };
  }, [rect, cur, active]);

  const value = useMemo<TourCtx>(
    () => ({ register, start, has, seen, reset, list }),
    [register, start, has, seen, reset, list]
  );

  const progress = active ? ((step + 1) / active.steps.length) * 100 : 0;

  return (
    <Ctx.Provider value={value}>
      {children}
      {active &&
        createPortal(
          <div className="tour-layer" role="dialog" aria-modal="false" aria-label={active.title}>
            {/* طبقة التعتيم بفجوة حول العنصر */}
            {rect ? (
              <div
                className="tour-hole"
                style={{
                  top: rect.top - 8,
                  left: rect.left - 8,
                  width: rect.width + 16,
                  height: rect.height + 16,
                }}
              />
            ) : (
              <div className="tour-veil" />
            )}
            <div className="tour-ring" style={rect ? {
              top: rect.top - 8, left: rect.left - 8,
              width: rect.width + 16, height: rect.height + 16,
            } : { display: "none" }} />

            <div className="tour-tip" style={tipStyle} ref={tipRef}>
              <div className="tour-head">
                <span className="tour-badge">
                  <Sparkles size={13} /> <bdi dir="ltr">{step + 1} / {active.steps.length}</bdi>
                </span>
                <button className="tour-x" onClick={finish} aria-label="إغلاق">
                  <X size={17} />
                </button>
              </div>
              <h4 className="tour-title">{cur?.title}</h4>
              <div className="tour-divider" aria-hidden="true" />
              <p className="tour-body">{cur?.body}</p>
              {cur?.why && (
                <p className="tour-why">
                  <strong>لماذا؟</strong> {cur.why}
                </p>
              )}
              <div className="tour-bar">
                <div className="tour-bar-fill" style={{ width: `${progress}%` }} />
              </div>
              <div className="tour-actions">
                <button className="tour-btn ghost" onClick={finish}>
                  إلغاء
                </button>
                <div className="tour-nav">
                  <button
                    className="tour-btn icon"
                    onClick={prev}
                    disabled={step === 0}
                    aria-label="السابق"
                  >
                    <ChevronRight size={17} />
                  </button>
                  <button className="tour-btn primary" onClick={next}>
                    {step + 1 === active.steps.length ? <><Check size={16}/>تأكيد</> : <>التالي<ChevronLeft size={16} /></>}
                  </button>
                </div>
              </div>
            </div>
          </div>,
          document.body
        )}
    </Ctx.Provider>
  );
}

export function useTour() {
  const ctx = useContext(Ctx);
  if (!ctx) throw new Error("useTour outside ToursProvider");
  return ctx;
}

/** يسجّل جولة ويشغّلها تلقائياً أول مرة فقط. */
export function useAutoTour(tour: Tour, delay = 700) {
  const { register, start } = useTour();
  const done = useRef(false);
  const timer = useRef<ReturnType<typeof setTimeout> | null>(null);
  const live = useRef({ register, start });
  live.current = { register, start };          // اقرأ أحدث مراجع دون إعادة تشغيل الأثر
  const tourRef = useRef(tour);
  tourRef.current = tour;

  useEffect(() => {
    if (done.current) return;
    done.current = true;
    live.current.register(tourRef.current);
    // لا تُطلق الجولة قبل أن يكون العنصر المستهدف (أو الصفحة) جاهزاً في الـDOM.
    // الصفحات التي تجلب بياناتها تُرسم أولاً فارغة؛ فبدل الإطلاق المبكر نعيد المحاولة.
    let tries = 0;
    const arm = () => {
      const T = tourRef.current;
      const first = T.steps.find((s) => s.key && s.placement !== "center");
      const node = first ? document.querySelector(`[data-tour="${first.key}"]`) : null;
      if (first && !node && tries < 24) {          // 24 × 250ms = 6s كحد أقصى
        tries++;
        timer.current = setTimeout(arm, 250);
        return;
      }
      timer.current = setTimeout(() => {
        timer.current = null;
      live.current.start(T.id);
      }, delay);
    };
    arm();
    return () => {
      // لا نُلغي المؤقت عند إعادة الرسم — فقط عند تفكيك الصفحة فعلياً
      if (timer.current) { clearTimeout(timer.current); timer.current = null; }
    };
  }, [delay]);   // لا تعتمد على هوية كائن الجولة (يتغير كل رسم)
}
