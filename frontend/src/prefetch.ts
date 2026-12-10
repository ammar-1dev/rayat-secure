/**
 * التحميل المسبق الذكي — RayatSecure
 *
 * الهدف: لا ينتظر المستخدم شيئاً. تُسحب المكوّنات والمحتوى والفيديوهات القادمة
 * في الخلفية *بعد* أن تصبح الصفحة الحالية جاهزة، وبأدنى أولوية ممكنة.
 *
 * حمايات إلزامية (لا تُعطَّل):
 *  1) Save-Data: إذا فعّل المستخدم «توفير البيانات» لا نُحمّل شيئاً مسبقاً.
 *  2) الشبكة البطيئة: 2G / 3G / effectiveType بطيء ⇒ نكتفي بما هو معروض على الشاشة.
 *  3) لا تزاحم الصفحة الحالية: requestIdleCallback + حدّ أقصى للتوازي + فاصل زمني.
 *  4) احترام الخصوصية: نفس الجلسة فقط؛ لا تُحفظ أي بيانات استخدم في التخزين الدائم.
 *  5) لا تُرسل طلبات لما لا يحتاجه المستخدم دوره — يتولّى الحارس ذلك خارج هذا الملف.
 */

type Conn = { effectiveType?: string; saveData?: boolean; downlink?: number };

let cached: { slow: boolean; none: boolean } | null = null;

function connection(): Conn {
  const nav = navigator as any;
  return (nav.connection || nav.mozConnection || nav.webkitConnection || {}) as Conn;
}

/** هل يجب أن نتوقف عن أي تحميل مسبق؟ */
export function prefetchAllowed(): boolean {
  if (cached) return !cached.none;
  const c = connection();
  const saveData = !!c.saveData;
  const type = String(c.effectiveType || '');
  const slow = type === 'slow-2g' || type === '2g' || type === '3g';
  const down = typeof c.downlink === 'number' && c.downlink > 0 ? c.downlink : 99;
  const tiny = down < 1.5; // أقل من 1.5 ميجابت/ث — لا نُثقلها
  cached = { slow, none: saveData || slow || tiny };
  return !cached.none;
}

/** هل الشبكة بطيئة؟ (لا نُحمّل الفيديو حتى لو سمح بالجافاسكربت) */
export function networkIsSlow(): boolean {
  const c = connection();
  const type = String(c.effectiveType || '');
  return type === 'slow-2g' || type === '2g' || (typeof c.downlink === 'number' && c.downlink > 0 && c.downlink < 1.5);
}

const idle = (fn: () => void, timeout = 2000) => {
  const ric = (window as any).requestIdleCallback as ((cb: () => void, o?: { timeout: number }) => number) | undefined;
  if (ric) return ric(fn, { timeout });
  return window.setTimeout(fn, 350);
};

const seen = new Set<string>();
let inflight = 0;
const MAX_PARALLEL = 2;
const queue: Array<() => Promise<void>> = [];

function pump() {
  while (inflight < MAX_PARALLEL && queue.length) {
    const job = queue.shift()!;
    inflight++;
    job().finally(() => {
      inflight--;
      // فاصل قصير حتى لا تتزاحم المهام
      window.setTimeout(pump, 200);
    });
  }
}

function enqueue(key: string, job: () => Promise<void>) {
  if (seen.has(key)) return;
  seen.add(key);
  queue.push(job);
  idle(pump);
}

/** تحميل ملف مرئي (فيديو) في ذاكرة المتصفح دون تشغيله. */
export function prefetchMedia(url: string) {
  if (!url || !prefetchAllowed() || networkIsSlow()) return;
  enqueue('media:' + url, async () => {
    try {
      // range صغير يكفي لبدء التشغيل الفوري لاحقاً دون سحب الفيديو كاملاً
      await fetch(url, { method: 'GET', headers: { Range: 'bytes=0-1048575' }, cache: 'force-cache', credentials: 'same-origin' });
    } catch {
      /* صامت — التحميل المسبق ليس حرجاً */
    }
  });
}

/** تحميل صورة في ذاكرة المتصفح (للأغلفة والأصول الكبيرة). */
export function prefetchImage(url: string) {
  if (!url || !prefetchAllowed()) return;
  enqueue('img:' + url, async () => {
    try {
      await new Promise<void>((resolve) => {
        const img = new Image();
        img.decoding = 'async';
        img.onload = img.onerror = () => resolve();
        img.src = url;
      });
    } catch {
      /* صامت */
    }
  });
}

/** تحميل بيانات (JSON) في ذاكرة المتصفح ليقرأها useData فوراً عند الحاجة. */
export function prefetchData(path: string) {
  if (!path || !prefetchAllowed()) return;
  enqueue('data:' + path, async () => {
    try {
      await fetch(path.startsWith('/api') ? path : '/api' + path, {
        method: 'GET',
        credentials: 'same-origin',
        cache: 'force-cache',
        headers: { 'X-Prefetch': '1' },
      });
    } catch {
      /* صامت */
    }
  });
}

/** تحميل مكوّن مسار مسبقاً (نفس حزمة Vite، لذا يُخزَّن ويُستعمل فوراً). */
export function prefetchRoute(loader: () => Promise<unknown>) {
  if (!prefetchAllowed()) return;
  enqueue('route:' + loader.toString().slice(0, 60), async () => {
    try {
      await loader();
    } catch {
      /* صامت */
    }
  });
}
