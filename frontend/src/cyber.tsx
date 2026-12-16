/* طبقة إعدادات RayatSecure: العربية، المظهر وتقليل الحركة.
   المشاهد والأصول المرئية المعتمدة في Presentation.tsx وBrand.tsx؛
   تبقى قواعد الوصول والنقاط والتوقيتات في منطق المشروع الأصلي. */
import {
  createContext,
  useContext,
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from "react";
import { Moon, Sun, Activity, Accessibility } from "lucide-react";

export type Lang = "ar" | "en";
export type Theme = "dark" | "light";
export type MotionPref = "full" | "reduced";

type CyberCtx = {
  lang: Lang;
  theme: Theme;
  motion: MotionPref;
  glow: boolean;
  toggleGlow: () => void;
  setTheme: (t: Theme) => void;
  setMotion: (m: MotionPref) => void;
  toggleTheme: () => void;
  toggleMotion: () => void;
  /** واجهة عربية فقط: تُعيد النص العربي دائمًا. */
  t: (ar: string, en?: string) => string;
  /** مفردات الحالات والأدوار المشتركة من ui.tsx. */
  label: (value: string) => string;
};

const CyberContext = createContext<CyberCtx | null>(null);

const LABELS_AR: Record<string, string> = {
  Student: "طالب", Doctor: "دكتور", Admin: "مشرف", SuperAdmin: "مالك المنصة",
  Pending: "بانتظار الموافقة", Approved: "معتمد", Rejected: "مرفوض",
  Draft: "مسودة", Active: "نشطة", Closed: "مغلقة", Expired: "منتهية",
  Mixed: "لاب تعليمي", Exam: "اختبار", Explanation: "شرح",
  SectionTest: "اختبار", Practical: "تقييم عملي", Simulation: "محاكاة", Task: "تحدي CTF", SingleChoice: "اختيار واحد",
  MultipleChoice: "اختيارات متعددة", TrueFalse: "صح / خطأ",
  Text: "نص", Image: "صورة", Video: "فيديو", Beginner:"مبتدئ", Intermediate:"متوسط", Advanced:"متقدم",
};

function readStored<T extends string>(key: string, fallback: T, valid: readonly string[]): T {
  try {
    const v = localStorage.getItem(key);
    return (v && valid.includes(v) ? v : fallback) as T;
  } catch { return fallback; }
}

export function CyberProvider({ children }: { children: ReactNode }) {
  const lang: Lang = "ar";
  const [theme, setThemeState] = useState<Theme>(() => {
    const stored = readStored<Theme>("rayat_theme", "dark", ["dark", "light"]);
    const legacy = (() => { try { return localStorage.getItem("cyberlabs_theme"); } catch { return null; } })();
    return legacy === "light" ? "light" : stored;
  });
  const [motion, setMotionState] = useState<MotionPref>(() => {
    const stored = readStored<MotionPref>("rayat_motion", "full", ["full", "reduced"]);
    const prefers = typeof window !== "undefined" && window.matchMedia?.("(prefers-reduced-motion: reduce)").matches;
    return prefers ? "reduced" : stored;
  });

  const [glow, setGlow] = useState(() => readStored<"on" | "off">("rayat_glow", "off", ["on", "off"]) === "on");

  useEffect(() => {
    const root = document.documentElement;
    root.lang = "ar";
    root.dir = "rtl";
    root.dataset.lang = "ar";
    root.dataset.theme = theme;          /* مصدر الحقيقة — تعتمد عليه 47 ورقة أنماط + Playwright */
    root.dataset.motion = motion;
    root.dataset.glow = glow ? "on" : "off";
    /* مرآة الأصناف للمواصفة: تعمل وحدها إن غاب السمت، وتُبقي التوافق حيًّا.
       تُضاف على html وbody معًا حتى تعمل القواعد المكتوبة بأي منهما. */
    root.classList.toggle("light-theme", theme === "light");
    root.classList.toggle("dark-theme", theme === "dark");
    document.body.classList.toggle("light-theme", theme === "light");
    document.body.classList.toggle("dark-theme", theme === "dark");
    const meta = document.querySelector('meta[name="theme-color"]');
    if (meta) {
      /* قيمة الشريط في نظام التشغيل تُقرأ من رموز الثيم نفسها — لا تكرار hex */
      const cs = getComputedStyle(document.documentElement);
      const bg = cs.getPropertyValue("--vg-bg").trim();
      if (bg) meta.setAttribute("content", bg);
    }
    try {
      localStorage.setItem("rayat_theme", theme);
      localStorage.setItem("cyberlabs_theme", theme);
      localStorage.setItem("rayat_motion", motion);
      localStorage.setItem("rayat_glow", glow ? "on" : "off");
    } catch { /* التخزين معطّل: الإعدادات تعمل لهذه الجلسة */ }
  }, [theme, motion, glow]);

  const value = useMemo<CyberCtx>(() => ({
    lang, theme, motion, glow,
    toggleGlow: () => setGlow(g => !g),
    setTheme: setThemeState,
    setMotion: setMotionState,
    toggleTheme: () => setThemeState((t) => (t === "dark" ? "light" : "dark")),
    toggleMotion: () => setMotionState((m) => (m === "full" ? "reduced" : "full")),
    t: (ar) => ar,
    label: (v) => LABELS_AR[v] || v,
  }), [theme, motion, glow]);

  return <CyberContext.Provider value={value}>{children}</CyberContext.Provider>;
}

export function useCyber(): CyberCtx {
  const c = useContext(CyberContext);
  if (!c) throw new Error("useCyber must be used inside CyberProvider");
  return c;
}

/** أدوات الشريط العلوي: المظهر وتقليل الحركة. لا مبدّل لغة في الواجهة. */
export function CyberControls() {
  const { theme, motion, glow, toggleTheme, toggleMotion, toggleGlow, t } = useCyber();
  return (
    <div className="cyber-controls" role="group" aria-label={t("إعدادات العرض", "Display settings")}>
      <button className="header-btn" type="button" onClick={toggleTheme}
        title={t("تبديل المظهر", "Toggle theme")} aria-label={t("تبديل المظهر", "Toggle theme")}
        aria-pressed={theme === "light"}>
        {theme === "dark" ? <Sun size={15} /> : <Moon size={15} />}
      </button>
      <button className="header-btn vg-glow-toggle" type="button" onClick={toggleGlow}
        title={glow ? "إيقاف توهج العناصر" : "تفعيل توهج العناصر"} aria-label="توهج العناصر" aria-pressed={glow}>
        <Activity size={15} />
      </button>
      <button className="header-btn vg-motion-toggle" type="button" onClick={toggleMotion}
        title="تقليل المؤثرات المتحركة" aria-label={t("تقليل الحركة", "Reduce motion")}
        aria-pressed={motion === "reduced"}>
        <Accessibility size={15} />
      </button>
    </div>
  );
}

/** شبكة نقاط خفيفة مرسومة على canvas واحد، 30 إطارًا/ثانية كحد أقصى.
   aria-hidden، تُوقف تمامًا عند تقليل الحركة، وليست شرطًا لعرض أي شاشة. */
export function CyberBackdrop({ density = 26, className = "" }: { density?: number; className?: string }) {
  const ref = useRef<HTMLCanvasElement | null>(null);
  const { motion } = useCyber();
  useEffect(() => {
    if (motion === "reduced") return;
    const canvas = ref.current;
    if (!canvas) return;
    const ctx = canvas.getContext("2d", { alpha: true });
    if (!ctx) return;
    if (window.matchMedia?.("(prefers-reduced-motion: reduce)").matches) return;
    let raf = 0, alive = true, last = 0;
    const dots: { x: number; y: number; vx: number; vy: number; r: number }[] = [];
    const resize = () => {
      const dpr = Math.min(window.devicePixelRatio || 1, 1.5);
      const w = canvas.clientWidth || 600, h = canvas.clientHeight || 400;
      canvas.width = Math.round(w * dpr); canvas.height = Math.round(h * dpr);
      ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
      if (!dots.length) {
        for (let i = 0; i < density; i++) dots.push({
          x: Math.random() * w, y: Math.random() * h,
          vx: (Math.random() - .5) * .16, vy: (Math.random() - .5) * .16,
          r: Math.random() * 1.4 + .6,
        });
      }
    };
    resize();
    const ro = new ResizeObserver(resize); ro.observe(canvas);
    const draw = (ts: number) => {
      if (!alive) return;
      raf = requestAnimationFrame(draw);
      if (ts - last < 33) return;
      last = ts;
      const w = canvas.clientWidth, h = canvas.clientHeight;
      ctx.clearRect(0, 0, w, h);
      for (let i = 0; i < dots.length; i++) {
        const d = dots[i];
        d.x += d.vx; d.y += d.vy;
        if (d.x < 0 || d.x > w) d.vx *= -1;
        if (d.y < 0 || d.y > h) d.vy *= -1;
        ctx.beginPath(); ctx.arc(d.x, d.y, d.r, 0, Math.PI * 2);
        ctx.fillStyle = "rgba(90,225,220,.5)"; ctx.fill();
        for (let j = i + 1; j < dots.length; j++) {
          const e = dots[j], dx = d.x - e.x, dy = d.y - e.y;
          const dist2 = dx * dx + dy * dy;
          if (dist2 < 9000) {
            ctx.beginPath(); ctx.moveTo(d.x, d.y); ctx.lineTo(e.x, e.y);
            ctx.strokeStyle = `rgba(34,230,210,${(1 - dist2 / 9000) * .12})`;
            ctx.lineWidth = .7; ctx.stroke();
          }
        }
      }
    };
    raf = requestAnimationFrame(draw);
    return () => { alive = false; cancelAnimationFrame(raf); ro.disconnect(); };
  }, [density, motion]);
  return (
    <div className={"cyber-backdrop " + className} aria-hidden="true">
      <canvas ref={ref} />
    </div>
  );
}

/** محجوز للتوافق مع الاستيرادات القديمة؛ هالة المؤشر أُلغيت في 0.9c. */
export function CyberCursorHalo() { return null; }

/** شريط تقدّم بنقطة ضوء في نهايته. */
export function CyberProgress({ value, label }: { value: number; label?: string }) {
  const pct = Math.max(0, Math.min(100, Math.round(value)));
  return (
    <div>
      <div className="cyber-progress" role="progressbar" aria-label={label || "تقدّم العملية"} aria-valuemin={0} aria-valuemax={100} aria-valuenow={pct}>
        <i style={{ width: pct + "%" }} />
      </div>
      <small className="cyber-progress-label">{label ?? `${pct}%`}</small>
    </div>
  );
}

/** أوسمة هندسية مرسومة يدويًا (SVG) بدل الصور المولّدة في 0.9. */
const ACHIEVEMENTS: [string, string, number][] = [
  ["أول لاب", "FIRST", 0], ["مستكشف الشبكات", "NET", 1], ["مدافع الويب", "WEB", 2],
  ["محقق رقمي", "FORENSIC", 3], ["محلل محترف", "ANALYST", 4], ["حارس سيبراني", "GUARDIAN", 5],
];
function BadgeArt({ kind }: { kind: number }) {
  const pts = Array.from({ length: 6 }, (_, k) => {
    const a = (Math.PI / 3) * k;
    return `${(50 + 34 * Math.cos(a)).toFixed(1)},${(50 + 34 * Math.sin(a)).toFixed(1)}`;
  }).join(" ");
  return (
    <svg viewBox="0 0 100 100" aria-hidden="true">
      <polygon points={pts} fill="var(--badge-bg)" stroke="var(--badge-line)" strokeOpacity=".55" strokeWidth="1.2" />
      <polygon points={pts} fill="none" stroke="var(--badge-line-2)" strokeOpacity=".35" strokeWidth="3" transform="scale(.82) translate(11 11)" />
      <circle cx="50" cy="50" r={13 + kind * 1.5} fill="none" stroke="var(--badge-line-3)" strokeOpacity=".6" strokeWidth="1.2" />
      <path d={kind % 2 === 0 ? "M38 50 L46 58 L63 40" : "M50 34 V66 M34 50 H66"} fill="none"
        stroke="var(--badge-mark)" strokeWidth="2.4" strokeLinecap="round" strokeLinejoin="round" />
    </svg>
  );
}
export function CyberBadges() {
  return (
    <div className="cyber-badges">
      {ACHIEVEMENTS.map(([ar, , kind]) => (
        <div className="cyber-badge" key={ar}>
          <BadgeArt kind={kind} /><small>{ar}</small>
        </div>
      ))}
    </div>
  );
}

/** رسوم المجالات: SVG هندسي داخلي، بلا ملفات صور. */
export const DOMAIN_ART: Record<string, string> = {
  "Network Security": "network", "Web Security": "shield", "Digital Forensics": "lens",
  "Malware Analysis": "chip", "Cryptography": "lock", "Penetration Testing": "terminal",
  "أمن الشبكات": "network", "أمن الويب": "shield", "التحليل الرقمي": "lens",
  "تحليل البرمجيات الخبيثة": "chip", "التشفير": "lock", "اختبار الاختراق": "terminal",
};
export function domainArt(name?: string): string {
  return "vg-art-" + ((name && DOMAIN_ART[name]) || "network");
}
