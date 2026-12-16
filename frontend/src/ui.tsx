import {useInitialPending, useInRouteReadyBoundary} from "./RouteReady";
import type { CaptchaProof } from "./Captcha";
import { BrandLoader } from "./Waiting";
import { loadingStore } from "./waiting";
import { LaserLogoLoader } from "./LaserLogoLoader";
import React, {
  useState,
  useEffect,
  useCallback,
  useRef,
  useId,
  createContext,
  useContext,
} from "react";
import { api, refresh, setToken } from "./api";
import {
  AlertCircle,
  X,
  CheckCircle2,
  ShieldCheck,
  ArrowLeft,
  Search,
} from "lucide-react";
import { Link, Navigate } from "react-router-dom";
export type User = {
  id: string;
  username: string;
  fullName: string;
  universityId?: string;
  academicYear: number;
  studyProgram: string;
  academicIdentityNeedsReview?: boolean;
  role: string;
  approval: string;
  active: boolean;
  catalog: boolean;
  mustChangePassword: boolean;
  avatarAssetId?: string;
  backgroundId?: string;
};
const AuthContext = createContext<any>(null);
export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [user, setUser] = useState<User | null>(null),
    [loading, setLoading] = useState(true),
    [welcome, setWelcome] = useState<{ serial: number; name: string } | null>(null);
  const loginSerial = useRef(0);
  const dismissWelcome = useCallback(() => setWelcome(null), []);
  useEffect(() => {
    let live = true;
    refresh()
      .then((x) => {
        if (live) setUser(x.user);
      })
      .catch(() => {})
      .finally(() => {
        if (live) setLoading(false);
      });
    const expire = () => { setUser(null); setWelcome(null); };
    window.addEventListener("session-expired", expire);
    return () => {
      live = false;
      window.removeEventListener("session-expired", expire);
    };
  }, []);
  const login = async (
    username: string,
    password: string,
    captcha?: CaptchaProof,
  ) => {
    const x = await api("/auth/login", "POST", { username, password, captcha });
    setToken(x.accessToken);
    setUser(x.user);
    // Explicit successful logins only — no persistent “seen” flag, and never refresh().
    setWelcome({ serial: ++loginSerial.current, name: x.user.fullName || x.user.username });
    return x.user;
  };
  const logout = async () => {
    try {
      await api("/auth/logout", "POST");
    } finally {
      setToken("");
      setUser(null);
      setWelcome(null);
    }
  };
  return (
    <AuthContext.Provider value={{ user, loading, login, logout, setUser, welcome, dismissWelcome }}>
      {children}
    </AuthContext.Provider>
  );
}
export const useAuth = () =>
  useContext(AuthContext) as {
    user: User | null;
    loading: boolean;
    login: (u: string, p: string, captcha?: CaptchaProof) => Promise<User>;
    logout: () => Promise<void>;
    setUser: (x: User | null) => void;
    welcome: { serial: number; name: string } | null;
    dismissWelcome: () => void;
  };
export function Guard({
  children,
  roles,
}: {
  children: React.ReactNode;
  roles?: string[];
}) {
  const { user, loading } = useAuth();
  if (loading) return <LoadingScreen />;
  if (!user) return <Navigate to="/login" replace />;
  if (
    user.mustChangePassword &&
    location.pathname != "/account/change-password"
  )
    return <Navigate to="/account/change-password" replace />;
  if (roles && !roles.includes(user.role))
    return (
      <Empty title="الوصول غير مسموح" text="هذا القسم غير متاح لدور حسابك." />
    );
  if (user.role === "Student" && user.approval !== "Approved")
    return (
      <Empty
        title="حسابك قيد المراجعة"
        text="يمكنك استخدام المنصة بعد موافقة إدارة الجامعة. إذا رُفض طلبك، راجع الإدارة."
      />
    );
  return <>{children}</>;
}
export function useData<T = any>(path: string | null, timeoutMs?: number) {
  const [data, setData] = useState<T | null>(null),
    [error, setError] = useState(""),
    [loading, setLoading] = useState(true),
    [version, setVersion] = useState(0);
  useInitialPending(!!path && loading);
  useEffect(() => {
    let live = true;
    const controller = new AbortController();
    if (!path) {
      setLoading(false);
      return;
    }
    setLoading(true);
    setError("");
    /* مسارات خلفية لا تُظهر overlay تحميل: إحصاءات الهيرو، عدّاد القائمة،
       إشعارات، أي polling. تظهر skeletons مكانها عند الحاجة فقط. */
    const ambient = /^\/(collections\/(Specialization|Difficulty)|labs\?|me$|auth\/page|notifications|tours)/.test(path);
    const done = ambient ? () => {} : loadingStore.begin("page");
    api<T>(path, "GET", undefined, {signal: controller.signal, timeoutMs})
      .then((d) => {
        if (live) setData(d);
      })
      .catch((e) => {
        if (live && !controller.signal.aborted) setError(e.message);
      })
      .finally(() => {
        done();
        if (live) setLoading(false);
      });
    return () => {
      live = false; controller.abort();
    };
  }, [path, version, timeoutMs]);
  const reload = useCallback(() => setVersion((v) => v + 1), []);
  return { data, error, loading, reload, setData };
}
/** قراءة عدة مسارات في نداء واحد وتحديثها معًا — بديل fetch اليدوي التعليمي:
   const {data:[labs, board], loading, error, reload} = useDataMany(['/labs','/leaderboard']);
   الفوائد: طلب واحد لكل بطاقة، skeleton واحد، وإعادة تحميل مشتركة. */
export function useDataMany<T = any>(paths: string[]) {
  const key = paths.join("|");
  const [data, setData] = useState<T[] | null>(null),
    [error, setError] = useState(""),
    [loading, setLoading] = useState(true),
    [version, setVersion] = useState(0);
  useInitialPending(loading && !!key);
  useEffect(() => {
    let live = true;
    const controller = new AbortController();
    const list = key.split("|");
    setLoading(true); setError("");
    const done = loadingStore.begin("page");
    Promise.all(
      list.map((p) =>
        p ? api<T>(p, "GET", undefined, { signal: controller.signal }) : Promise.resolve(null as unknown as T),
      ),
    )
      .then((rows) => { if (live) setData(rows); })
      .catch((e) => { if (live && !controller.signal.aborted) setError(e.message); })
      .finally(() => { done(); if (live) setLoading(false); });
    return () => { live = false; controller.abort(); };
  }, [key, version]);
  const reload = useCallback(() => setVersion((v) => v + 1), []);
  return { data, error, loading, reload, setData };
}
const ToastContext = createContext<(s: string, bad?: boolean) => void>(
  () => {},
);
/** 17.4.57 — تنبيه واحد لا يبقى عالقًا.
 *  - كل تنبيه (نجاح أو خطأ) يُخفى تلقائيًا بعد ms (افتراضي 3000) عبر setTimeout؛
 *    كان الخطأ بلا مؤقت إطلاقًا فيبقى على الشاشة للأبد (getBadToasts ثابتة).
 *  - المؤقتات تُحفظ في ref وتُنظَّف عند إلغاء التركيب (unmount) وعند الإغلاق اليدوي،
 *    فلا setState بعد التفكيك ولا تسريب مؤقتات عند التنقل.
 *  - العدّ التنازلي المعروض هو نفس المدّة الحقيقية للساعة (source of truth واحدة). */
const TOAST_MS = 3000;
export function ToastProvider({ children }: { children: React.ReactNode }) {
  const [toasts, setToasts] = useState<
    { id: number; text: string; bad: boolean; ms: number }[]
  >([]);
  const timers = useRef(new Map<number, ReturnType<typeof setTimeout>>());
  const clear = useCallback((id: number) => {
    const t = timers.current.get(id);
    if (t !== undefined) { clearTimeout(t); timers.current.delete(id); }
  }, []);
  const dismiss = useCallback((id: number) => {
    clear(id);
    setToasts((list) => list.filter((x) => x.id !== id));
  }, [clear]);
  const show = useCallback((text: string, bad = false, ms = TOAST_MS) => {
    const id = Date.now() + Math.random();
    setToasts((list) => {
      const previous = list.find((x) => x.text === text);
      if (previous) clear(previous.id);   // إعادة نفس النص: مؤقت واحد فقط
      return [...list.filter((x) => x.text !== text), { id, text, bad, ms }].slice(-3);
    });
    timers.current.set(id, setTimeout(() => dismiss(id), ms));
  }, [clear, dismiss]);
  /* عند إلغاء التركيب (تنقّل/تحديث): تُنظَّف المؤقتات كلها فلا setState بعد التفكيك.
     الحالة الابتدائية [] أصلًا، فالتنبيه لا «يعود» مع الرجوع للصفحة. */
  useEffect(() => {
    const map = timers.current;
    return () => { map.forEach((t) => clearTimeout(t)); map.clear(); };
  }, []);
  const context = useCallback((text: string, bad = false) => show(text, bad), [show]);
  return (
    <ToastContext.Provider value={context}>
      {children}
      <div className="toasts" role="region" aria-label="تنبيهات">
        {toasts.map((t) => (
          <div
            key={t.id}
            role={t.bad ? "alert" : "status"}
            aria-live={t.bad ? "assertive" : "polite"}
            className={"toast " + (t.bad ? "bad" : "") + ""}
          >
            {t.bad ? <AlertCircle size={19} /> : <CheckCircle2 size={19} />}
            <span>{t.text}</span>
            <button
              aria-label="إغلاق"
              className="icon"
              onClick={() => dismiss(t.id)}
            >
              <X size={16} />
            </button>
            <i className="toast-timer" style={{ animationDuration: t.ms + "ms" }} aria-hidden="true" />
          </div>
        ))}
      </div>
    </ToastContext.Provider>
  );
}
export const useToast = () => useContext(ToastContext);
export function useAction() {
  const [busy, setBusy] = useState(false),
    toast = useToast();
  const locked = useRef(false);
  const run = async (fn: () => Promise<unknown>, success?: string) => {
    if (locked.current) return;
    locked.current = true;
    setBusy(true);
    try {
      await fn();
      if (success) toast(success);
    } catch (e) {
      if((e as any).status!==429&&(e as any).code!=="COOLDOWN")toast((e as Error).message, true);
    } finally {
      locked.current = false;
      setBusy(false);
    }
  };
  return { busy, run };
}
/** محمّل الشاشة: غلاف زجاجي ثابت يغطي النافذة، الشعار في المنتصف تمامًا.
 *  للاستخدام على مستوى الصفحة/المسار فقط (Guard · Suspense · حماية الجلسة). */
export function LoadingScreen({ label }: { label?: string } = {}) {
  const inBoundary = useInRouteReadyBoundary();
  void label;
  return inBoundary ? <PageSkeleton /> : <div className="catalog-initial-loader" role="status" aria-label="جارٍ تجهيز الصفحة"><LaserLogoLoader size={180}/></div>;
}

/** هيكل صفحة كامل (Skeleton) — يُعرض في Suspense والتنقّل بدل الليزر،
   فلا يتراكب مع تحميل صفحة آخر. نقاط @keyframes موجودة في refinements.css
   (vgSkShimmer)؛ هذا الـwrapper يوحّد الشكل عبر الموقع. */
export function PageSkeleton() {
  useInitialPending(true);
  return (
    <div className="vg-page-skeleton" role="status" aria-live="polite" aria-busy="true">
      <div className="vgs-row vgs-head"><i className="vgs-avatar" /><span className="vgs-lines">
        <b className="vg-skb" /><b className="vg-skb" /></span></div>
      <div className="vgs-grid">{[0,1,2,3,4,5].map(k => (
        <div className="vgs-card" key={k}><i className="vg-skb" /><b className="vg-skb" /><b className="vg-skb" /><b className="vg-skb" /></div>
      ))}</div>
      <span className="sr-only">جارٍ تحميل الصفحة</span>
    </div>
  );
}

/** محمّل مضمّن: نفس الشعار متمركزًا داخل مساحة القسم نفسه (لا يغطي الشاشة). */
export function Loading({ label }: { label?: string } = {}) {
  useInitialPending(true);
  void label; // لا نصوص إطلاقًا — الشعار وحده
  return (
    <div className="vg-inline-loading vg-cl-slot">
      <LaserLogoLoader size={132} />
    </div>
  );
}

/** أجسام هيكلية لعرض شكل المحتوى أثناء وصول بياناته — بدل محمّل ثانٍ. */
export function LoadingBlock({ lines = 4, height = 16 }: { lines?: number; height?: number }) {
  useInitialPending(true);
  return (
    <div className="vg-block-skeleton" aria-hidden="true">
      <div className="vg-sk">
        {Array.from({ length: lines }).map((_, i) => (
          <span key={i} className="vg-sk-row" style={{ height, width: i === lines - 1 && lines > 1 ? '62%' : '100%' }} />
        ))}
      </div>
    </div>
  );
}
export function ErrorBox({
  text,
  retry,
}: {
  text: string;
  retry?: () => void;
}) {
  return (
    <div className="error" role="alert">
      <AlertCircle size={20} />
      <span>{text}</span>
      {retry && <button onClick={retry}>إعادة المحاولة</button>}
    </div>
  );
}
export function Empty({
  title,
  text,
  children,
}: {
  title: string;
  text?: string;
  children?: React.ReactNode;
}) {
  return (
    <div className="empty">
      <ShieldCheck size={42} />
      <h3>{title}</h3>
      {text && <p>{text}</p>}
      {children}
    </div>
  );
}
export function Heading({
  eyebrow,
  title,
  text,
  children,
}: {
  eyebrow?: string;
  title: string;
  text?: string;
  children?: React.ReactNode;
}) {
  return (
    <div className="page-heading">
      <div>
        {eyebrow && <span className="eyebrow">{eyebrow}</span>}
        <h1>{title}</h1>
        {text && <p>{text}</p>}
      </div>
      <div className="actions">{children}</div>
    </div>
  );
}
export type FieldState = "" | "invalid" | "valid";

/** حالة نصية واحدة لحقل نموذج: القيمة + اللمس، ثم تُشتق الحالة للحد الأحمر/الأخضر.
   تُستخدم مع Field عبر state/message؛ القرار النهائي يظل للخادم. */
export function useFormField(validate: (value: string) => string) {
  const [value, setValue] = useState("");
  const [touched, setTouched] = useState(false);
  const error = touched ? validate(value) : "";
  const state: FieldState = !touched || !value ? "" : error ? "invalid" : "valid";
  return {
    value,
    state,
    message: error,
    inputProps: {
      value,
      onChange: (e: React.ChangeEvent<HTMLInputElement>) => { setValue(e.target.value); setTouched(true); },
      onBlur: () => setTouched(true),
    },
    reset: () => { setValue(""); setTouched(false); },
  };
}

export function Field({
  label,
  children,
  hint,
  tour,
  state = "",
  message,
}: {
  label: string;
  children: React.ReactNode;
  hint?: string;
  tour?: string;
  /** "" | "invalid" | "valid" — تتحكم في الحدود الحمراء/الخضراء من حالة React. */
  state?: FieldState;
  /** رسالة التحقق الظاهرة تحت الحقل (تُربط بـaria-describedby). */
  message?: string;
}) {
  const hintId = useId(), msgId = useId();
  return (
    <div
      className={"field" + (state ? " is-" + state : "")}
      data-tour={tour}
    >
      <label>
        <span>{label}</span>
        {React.Children.map(children, (child) =>
          React.isValidElement(child) &&
          typeof child.type === "string" &&
          ["input", "textarea", "select"].includes(child.type)
            ? React.cloneElement(child as React.ReactElement<any>, {
                "aria-label": (child.props as any)["aria-label"] || label,
                "aria-invalid": state === "invalid" ? true : (child.props as any)["aria-invalid"],
                "aria-describedby": [(child.props as any)["aria-describedby"], hint ? hintId : "", message ? msgId : ""].filter(Boolean).join(" ") || undefined,
              })
            : child,
        )}
      </label>
      {message && <small id={msgId} className="field-msg" role={state === "invalid" ? "alert" : undefined}>{message}</small>}
      {hint && !message && <small id={hintId}>{hint}</small>}
    </div>
  );
}
export function Modal({
  title,
  children,
  onClose,
  trackChanges = true,
  resetChangesKey = 0,
}: {
  title: string;
  children: React.ReactNode;
  onClose: () => void;
  trackChanges?: boolean;
  resetChangesKey?: number;
}) {
  const ref = useRef<HTMLElement | null>(null),
    close = useRef(onClose);
  const [changed,setChanged]=useState(false),[discard,setDiscard]=useState(false);
  useEffect(()=>{setChanged(false);setDiscard(false)},[resetChangesKey]);
  const askClose=()=>{if(discard)setDiscard(false);else if(changed)setDiscard(true);else onClose()};
  close.current = askClose;
  useEffect(()=>{if(discard)ref.current?.querySelector<HTMLButtonElement>('[data-discard] button')?.focus()},[discard]);
  useEffect(() => {
    const previous = document.activeElement as HTMLElement | null;
    const overflow = document.body.style.overflow;
    document.body.style.overflow = "hidden";
    const elements = () =>
      Array.from(
        ref.current?.querySelectorAll<HTMLElement>(
          'a[href],button:not([disabled]),input:not([disabled]),select:not([disabled]),textarea:not([disabled]),[tabindex="0"]',
        ) || [],
      ).filter(
        (e) => e.offsetParent !== null && getComputedStyle(e).opacity !== "0",
      );
    elements()[0]?.focus();
    const fn = (e: KeyboardEvent) => {
      if (e.key === "Escape") {
        e.preventDefault();
        close.current();
      }
      if (e.key === "Tab") {
        const items = elements(),
          first = items[0],
          last = items.at(-1);
        if (e.shiftKey && document.activeElement === first) {
          e.preventDefault();
          last?.focus();
        } else if (!e.shiftKey && document.activeElement === last) {
          e.preventDefault();
          first?.focus();
        }
      }
    };
    document.addEventListener("keydown", fn);
    return () => {
      document.removeEventListener("keydown", fn);
      document.body.style.overflow = overflow;
      previous?.focus();
    };
  }, []);
  return (
    <div className="modal-bg" onClick={askClose}>
      <section
        ref={ref}
        className="modal"
        role="dialog"
        aria-modal="true"
        aria-label={title}
        onClick={(e) => e.stopPropagation()}
      >
        <div className="modal-head">
          <h2>{title}</h2>
          <button className="icon" aria-label="إغلاق" onClick={askClose}>
            <X />
          </button>
        </div>
        {discard&&<div data-discard role="alert"><h3>تجاهل التعديلات وإغلاق النموذج؟</h3><p>البيانات التي لم تحفظها ستُفقد. لا نخزنها أو كلمات مرورك في المتصفح.</p><div className="actions"><button type="button" className="primary" onClick={()=>setDiscard(false)}>متابعة التعديل</button><button type="button" className="danger" onClick={onClose}>تجاهل وإغلاق</button></div></div>}
        <div hidden={discard} onChangeCapture={()=>{if(trackChanges)setChanged(true)}}>{children}</div>
      </section>
    </div>
  );
}
export const labels: Record<string, string> = {
  Beginner: "مبتدئ", Intermediate: "متوسط", Advanced: "متقدم", Deadline:"موعد تسليم", Grade:"نتيجة تقييم", Achievement:"إنجاز", Library:"المكتبة", Lab:"لاب جديد", Security:"الأمان",
  Student: "طالب",
  Doctor: "دكتور",
  Admin: "مشرف",
  SuperAdmin: "مالك المنصة",
  Pending: "بانتظار الموافقة",
  Approved: "معتمد",
  Rejected: "مرفوض",
  Draft: "مسودة",
  Active: "نشطة",
  Closed: "مغلقة",
  Expired: "منتهية",
  Mixed: "لاب تعليمي",
  Exam: "اختبار",
  Explanation: "شرح",
  SectionTest: "اختبار",
  Practical: "تقييم عملي",
  Simulation: "محاكاة",
  Task: "تحدي CTF",
  SingleChoice: "اختيار واحد",
  MultipleChoice: "اختيارات متعددة",
  TrueFalse: "صح / خطأ",
  Text: "نص",
  Image: "صورة",
  Video: "فيديو",
};
export function Badge({ value }: { value: string }) {
  return (
    <span className={"badge " + value.toLowerCase()}>
      {labels[value] || value}
    </span>
  );
}
export const date = (x: string | null) =>
  x
    ? new Date(x).toLocaleString("ar-YE", {
        dateStyle: "medium",
        timeStyle: "short",
      })
    : "—";
export function SearchInput({
  value,
  onChange,
  placeholder = "ابحث…",
}: {
  value: string;
  onChange: (x: string) => void;
  placeholder?: string;
}) {
  return (
    <div className="search">
      <Search size={18} />
      <input
        type="text"
        aria-label={placeholder}
        value={value}
        placeholder={placeholder}
        onChange={(e) => onChange(e.target.value)}
      />
    </div>
  );
}
export function Pager({
  page,
  total,
  size = 12,
  onChange,
}: {
  page: number;
  total: number;
  size?: number;
  onChange: (p: number) => void;
}) {
  return (
    <div className="pager">
      <button disabled={page <= 1} onClick={() => onChange(page - 1)}>
        السابق
      </button>
      <span>
        صفحة {page} من {Math.max(1, Math.ceil(total / size))}
      </span>
      <button
        disabled={page * size >= total}
        onClick={() => onChange(page + 1)}
      >
        التالي
      </button>
    </div>
  );
}
export function Back({ to = "/" }: { to?: string }) {
  return (
    <Link className="back" to={to}>
      العودة <ArrowLeft size={16} />
    </Link>
  );
}

export function useCatalog(collection?: string) {
  const [data, setData] = useState<any[] | null>(null),
    [error, setError] = useState(""),
    [loading, setLoading] = useState(true),
    [version, setVersion] = useState(0);
  const reload = useCallback(() => setVersion((v) => v + 1), []);
  useInitialPending(loading);
  useEffect(() => {
    let live = true; const controller=new AbortController();
    setLoading(true); setError("");
    (async () => {
      let items: any[] = [];
      let page = 1;
      while (true) {
        const x = await api(
          "/labs?page=" +
            page +
            (collection ? "&collection=" + collection : ""), "GET", undefined,{signal:controller.signal},
        );
        items.push(...x.items);
        if (!live || items.length >= x.total || x.items.length === 0) break;
        page++;
      }
      if (live) { setData(items); setLoading(false); }
    })().catch((e) => {
      if (live && !controller.signal.aborted) { setError(e.message); setLoading(false); }
    });
    return () => {
      live = false; controller.abort();
    };
  }, [collection, version]);
  return { data, error, loading, reload };
}

export function usePagedList(path: string) {
  const [page, setPage] = useState(1);
  useEffect(() => setPage(1), [path]);
  const q = useData(path + (path.includes("?") ? "&" : "?") + "page=" + page);
  return {
    ...q,
    data: q.data?.items || null,
    total: q.data?.total || 0,
    page,
    setPage,
  };
}
