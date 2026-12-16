type WaitItem = {
  id: number;
  label: string;
  received: boolean;
  restoreFocus: HTMLElement | null;
};
let nextId = 0;
let snapshot: WaitItem[] = [];
const listeners = new Set<() => void>();
export const waitingStore = {
  subscribe(fn: () => void) {
    listeners.add(fn);
    return () => {
      listeners.delete(fn);
    };
  },
  getSnapshot() {
    return snapshot;
  },
};
function emit() {
  listeners.forEach((fn) => fn());
}
export function needsWaiting(path: string, method: string) {
  return (
    !path.startsWith("/reporting/") && !path.endsWith("/assistant") && !path.includes("/local-learning/") && !/^\/simulations\/sessions\//.test(path) && !path.startsWith("/student-guide") && !path.startsWith("/auth/page/") && !path.endsWith("/observe") && !path.startsWith("/lab-transfer/uploads") &&
    !(path.startsWith("/assignments/uploads") && !path.endsWith("/submit")) &&
    !/^\/assignments\/[^/]+\/uploads$/.test(path) &&
    !path.startsWith("/library/uploads") &&
    !/^\/play\/runs\/[^/]+\/sections\/[^/]+\/videos\/[^/]+\/checkpoints\/[^/]+$/.test(path) &&
    method !== "GET" &&
    method !== "HEAD" &&
    !(method === "PUT" && /^\/manage\/labs\/[^/]+$/.test(path)) &&
    !path.endsWith("/heartbeat") && !path.endsWith("/review-items") &&
    !path.endsWith("/answers") &&
    !(path.includes("/videos/") && path.endsWith("/start"))
  );
}
export function waitingLabel(path: string) {
  if (path.endsWith("/submit") || path.endsWith("/finish"))
    return "جارٍ تسليم إجاباتك";
  if (path.endsWith("/task-file")) return "جارٍ تخصيص ملف مهمتك";
  if (path.endsWith("/attempts")) return "جارٍ بدء الاختبار";
  if (path.endsWith("/start")) return "جارٍ فتح اللاب";
  if (path.endsWith("/review")) return "جارٍ تحميل مراجعة إجابتك";
  return "جارٍ إكمال طلبك";
}
// Show only for genuinely perceptible latency. No artificial delay after settlement.
export async function withWaiting<T>(label: string, operation: () => Promise<T>): Promise<T> {
  const id = ++nextId;
  const restoreFocus = document.activeElement instanceof HTMLElement ? document.activeElement : null;
  const timer = setTimeout(() => {
    snapshot = [...snapshot, { id, label, received: false, restoreFocus }]; emit();
  }, 180);
  try { return await operation(); }
  finally { clearTimeout(timer); snapshot = snapshot.filter(x => x.id !== id); emit(); }
}

/* ── حالة التحميل الواحدة (Part 2 · §5) ────────────────────────────────
   عدّاد مرجعي واحد لكل «سائل»: طلبات useData، والعمليات الطويلة.
   يوجد دومًا overlay واحد كحد أقصى: WaitingOverlay يحوّل نفسه إلى حزمة
   skeleton (shake-free) عندما يكون الحمل كله «بيانات صفحة»، ويبقى ليزر
   الشعار للحالات غير المعروفة. لا تراكب لودرين — أبدًا. */
type LoadingKind = "page" | "action";
let pageLoads = 0;
const actionLoads = new Map<number, string>();
let gid = 0;
let loadSnapshot: { active: boolean; kind: LoadingKind; label: string } = { active: false, kind: "page", label: "" };
const loadListeners = new Set<() => void>();
function emitLoad() {
  const active = pageLoads + actionLoads.size > 0;
  const kind: LoadingKind = actionLoads.size > 0 ? "action" : "page";
  const label = kind === "action" ? [...actionLoads.values()][0] || "" : "";
  loadSnapshot = { active, kind, label };
  loadListeners.forEach((fn) => fn());
}
export const loadingStore = {
  subscribe(fn: () => void) {
    loadListeners.add(fn);
    return () => { loadListeners.delete(fn); };
  },
  getSnapshot() {
    return loadSnapshot;
  },
  begin(kind: LoadingKind = "page", label = "") {
    const id = ++gid;
    if (kind === "page") pageLoads += 1;
    else actionLoads.set(id, label);
    emitLoad();
    return () => {
      if (kind === "page") pageLoads = Math.max(0, pageLoads - 1);
      else actionLoads.delete(id);
      emitLoad();
    };
  },
};
