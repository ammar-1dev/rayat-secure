/* ============================================================
   RayatSecure R17 — Cinematic Scenes (Canvas 2D, zero dependencies)
   شبكات ثلاثية الأبعاد بدوران ذاتي: مجسم الدرع (شعار المنصة)
   وكرة شبكة الكوكب — مستوحاة من مشاهد الفيديوهات المرجعية
   (Voyage globe / dot-field hero / shader light streaks).
   - لا تطلب أي مورد شبكي، ولا تغيّر أي منطق.
   - تتوقف فورًا عند prefers-reduced-motion أو data-motion=reduced.
   - تحترم الثيم الفاتح/الداكن من متغيّرات CSS.
   ============================================================ */
import { useEffect, useRef } from 'react';

type RGB = [number, number, number];

/* سداسي → RGB */
const hex = (h: string): RGB => {
  const m = h.replace('#', '');
  return [parseInt(m.slice(0, 2), 16), parseInt(m.slice(2, 4), 16), parseInt(m.slice(4, 6), 16)];
};

/* قراءة لون المتغيّر من :root مع قيمة احتياطية */
/* قراءة القيمة الفعلية لمتغير آخر (بدل hex احتياطي مضمّن).
   إن لم يوجد أي منهما يعود أسود آمنًا — لا قرار لوني في المكوّن. */
function cssVarFallback(name: string): string {
  try {
    const v = getComputedStyle(document.documentElement).getPropertyValue(name).trim();
    return /^#[0-9a-fA-F]{6}$/.test(v) ? v : 'transparent';
  } catch { return 'transparent'; }
}
function cssVar(name: string, fallback: string): RGB {
  try {
    const v = getComputedStyle(document.documentElement).getPropertyValue(name).trim();
    return hex(/^#[0-9a-fA-F]{6}$/.test(v) ? v : 'transparent');
  } catch { return hex('transparent'); }
}

const reduced = () =>
  document.documentElement.dataset.motion === 'reduced' ||
  (typeof window !== 'undefined' && window.matchMedia?.('(prefers-reduced-motion: reduce)').matches);

/* إطار مشترك: إدارة Canvas + DPR + دورة رسم + تنظيف */
function useLoop(
  draw: (ctx: CanvasRenderingContext2D, w: number, h: number, t: number, moving: boolean) => void,
  opts: { maxFps?: number } = {}
) {
  const ref = useRef<HTMLCanvasElement>(null);
  useEffect(() => {
    const canvas = ref.current;
    if (!canvas) return;
    const ctx = canvas.getContext('2d');
    if (!ctx) return;
    let raf = 0, start = performance.now(), w = 0, h = 0, dpr = 1, last = 0;
    const maxFps = opts.maxFps ?? 60;
    const gap = 1000 / maxFps;
    const resize = () => {
      const rect = canvas.getBoundingClientRect();
      dpr = Math.min(2, window.devicePixelRatio || 1);
      w = Math.max(1, rect.width); h = Math.max(1, rect.height);
      canvas.width = Math.round(w * dpr); canvas.height = Math.round(h * dpr);
    };
    resize();
    const ro = new ResizeObserver(resize); ro.observe(canvas);
    const motionQuery = window.matchMedia?.('(prefers-reduced-motion: reduce)');
    const frame = (now: number) => {
      raf = requestAnimationFrame(frame);
      if (now - last < gap) return;
      last = now;
      if (document.hidden) return;
      const still = reduced();
      ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
      ctx.clearRect(0, 0, w, h);
      draw(ctx, w, h, still ? 2.4 : (now - start) / 1000, !still);
    };
    raf = requestAnimationFrame(frame);
    return () => { cancelAnimationFrame(raf); ro.disconnect(); motionQuery?.removeEventListener?.('change', resize); };
  }, [draw, opts.maxFps]);
  return ref;
}

/* ---------- أدوات رياضي 3D ---------- */
type V3 = [number, number, number];
const rot = (p: V3, ax: number, ay: number): V3 => {
  // دوران حول Y ثم X
  const [x, y, z] = p;
  const cy = Math.cos(ay), sy = Math.sin(ay), cx = Math.cos(ax), sx = Math.sin(ax);
  const x1 = x * cy + z * sy, z1 = -x * sy + z * cy;
  const y1 = y * cx - z1 * sx, z2 = y * sx + z1 * cx;
  return [x1, y1, z2];
};
const proj = (p: V3, w: number, h: number, fov = 4.2): [number, number, number] => {
  const s = (fov * Math.min(w, h) * 0.62) / (p[2] + 7.2);
  return [w / 2 + p[0] * s, h / 2 + p[1] * s, p[2]];
};

/* غلاف شفاف للون */
const rgba = (c: RGB, a: number) => `rgba(${c[0]},${c[1]},${c[2]},${a})`;

/* ============================================================
   ShieldField — مجسّم درع شعار RayatSecure بنقاط وسطح شبكي، دوران ذاتي
   ============================================================ */
export function ShieldField({ className = '', height = 340 }: { className?: string; height?: number }) {
  const draw = useRef((ctx: CanvasRenderingContext2D, w: number, h: number, t: number, moving: boolean) => {
    const acc = cssVar('--vg-accent', cssVarFallback('--art-accent'));
    const vio = cssVar('--vg-violet', cssVarFallback('--tone-3'));
    const blue = cssVar('--vg-blue', cssVarFallback('--tone-2'));
    const light = document.documentElement.dataset.theme === 'light';
    const ax = 0.16 + Math.sin(t * 0.4) * 0.05;
    const ay = (moving ? Math.sin(t * 0.24) * 0.38 : 0.32);

    /* سطح درع ثلاثي الأبعاد: (u∈[-1,1] عرض، v∈[-1,1] ارتفاع) + قبة أمامية */
    const SH = (u: number, v: number): V3 => {
      const taper = v < 0 ? 1 - 0.07 * v * v : Math.max(0.07, 1 - Math.pow(v, 1.65) * 0.93);
      const x = u * taper * 1.62;
      const y = v * 1.5;
      const dome = 0.52 * (1 - u * u) * (1 - v * v * 0.62);
      return [x, y, dome * 1.35 - 0.35];
    };

    /* جسيمات خلفية بعيدة */
    for (let k = 0; k < 22; k++) {
      const a = (k / 22) * Math.PI * 2 + t * (moving ? 0.1 : 0);
      const r = 2.05 + (k % 4) * 0.45;
      const p = rot([Math.cos(a) * r, Math.sin(a) * r * 0.55, Math.sin(a * 2) * 1.3 - 0.6], ax * 0.4, ay * 0.5);
      const [px, py, pz] = proj(p, w, h, 3.4);
      ctx.fillStyle = rgba(k % 3 === 0 ? vio : blue, Math.max(0.03, 0.13 - pz * 0.03));
      ctx.beginPath(); ctx.arc(px, py, k % 3 === 0 ? 1.5 : 1, 0, Math.PI * 2); ctx.fill();
    }

    /* شبكة السطح: خطوط أفقية + رأسية خافتة */
    const path = (pts: V3[], color: RGB, alpha: number, width = 1) => {
      ctx.beginPath();
      pts.forEach((p0, i) => {
        const [px, py] = proj(rot(p0, ax, ay), w, h, 3.4);
        i === 0 ? ctx.moveTo(px, py) : ctx.lineTo(px, py);
      });
      ctx.strokeStyle = rgba(color, alpha); ctx.lineWidth = width; ctx.stroke();
    };
    for (let j = 1; j < 12; j++) {
      const v = (j / 12) * 2 - 1;
      const row: V3[] = [];
      for (let i = 0; i <= 40; i++) row.push(SH((i / 40) * 2 - 1, v));
      path(row, acc, 0.09 + (1 - Math.abs(v)) * 0.06);
    }
    for (let i = 1; i < 12; i++) {
      const u = (i / 12) * 2 - 1;
      const col: V3[] = [];
      for (let j = 0; j <= 40; j++) col.push(SH(u, (j / 40) * 2 - 1));
      path(col, blue, 0.07);
    }

    /* الحد الخارجي للدرع — خط متوهج سميك */
    const rim: V3[] = [];
    for (let i = 0; i <= 30; i++) rim.push(SH(-1 + (i / 30) * 2, -1));
    for (let j = 0; j <= 40; j++) rim.push(SH(1, -1 + (j / 40) * 2));
    for (let i = 1; i <= 30; i++) rim.push(SH(1 - (i / 30) * 2, 1));
    for (let j = 0; j <= 40; j++) rim.push(SH(-1, 1 - (j / 40) * 2));
    rim.push(SH(-1, -1));
    ctx.save();
    ctx.shadowColor = rgba(acc, 0.55); ctx.shadowBlur = 14;
    path(rim, acc, 0.75, 1.6);
    ctx.restore();

    /* نقاط على السطح */
    for (let j = 0; j <= 15; j++) {
      const v = (j / 15) * 2 - 1;
      for (let i = 0; i <= 13; i++) {
        const u = (i / 13) * 2 - 1;
        if (Math.abs(u) > 0.985) continue;
        const p = rot(SH(u, v), ax, ay);
        const [px, py, pz] = proj(p, w, h, 3.4);
        const glow = Math.max(0, 0.72 - pz * 0.16);
        const c = ((i + j) % 7 === 0) ? vio : ((i + j) % 3 === 0 ? blue : acc);
        ctx.fillStyle = rgba(c, Math.min(0.9, glow + 0.14));
        ctx.beginPath(); ctx.arc(px, py, 0.9 + glow * 1.6, 0, Math.PI * 2); ctx.fill();
      }
    }

    /* حرف V المتوهج في قلب الدرع */
    const vLines: V3[][] = [
      [SH(-0.52, -0.42), SH(0, 0.34)],
      [SH(0.52, -0.52), SH(0, 0.34)],
    ];
    ctx.save();
    ctx.shadowColor = rgba(acc, 0.85); ctx.shadowBlur = 18;
    for (const line of vLines) {
      const a = rot(line[0], ax, ay), b = rot(line[1], ax, ay);
      const [ax1, ay1] = proj(a, w, h, 3.4), [bx1, by1] = proj(b, w, h, 3.4);
      const grad = ctx.createLinearGradient(ax1, ay1, bx1, by1);
      grad.addColorStop(0, rgba(acc, 0.95)); grad.addColorStop(1, rgba(vio, 0.9));
      ctx.strokeStyle = grad; ctx.lineWidth = 2.4; ctx.lineCap = 'round';
      ctx.beginPath(); ctx.moveTo(ax1, ay1); ctx.lineTo(bx1, by1); ctx.stroke();
    }
    ctx.restore();

    /* هالة خلف الدرع */
    const gradHalo = ctx.createRadialGradient(w / 2, h / 2, 8, w / 2, h / 2, Math.min(w, h) * 0.5);
    gradHalo.addColorStop(0, rgba(acc, light ? 0.05 : 0.085));
    gradHalo.addColorStop(1, 'rgba(0,0,0,0)');
    ctx.fillStyle = gradHalo; ctx.fillRect(0, 0, w, h);
  }).current;

  const ref = useLoop(draw, { maxFps: 40 });
  return <canvas ref={ref} className={'vg-scene ' + className} aria-hidden="true" style={{ height, width: '100%', display: 'block' }} />;
}

/* ============================================================
   GlobeField — كرة شبكة كوكبية دوّارة بخطوط أقواس وإضاءة حافة
   ============================================================ */
export function GlobeField({ className = '', height = 360 }: { className?: string; height?: number }) {
  const draw = useRef((ctx: CanvasRenderingContext2D, w: number, h: number, t: number, moving: boolean) => {
    const acc = cssVar('--vg-accent', cssVarFallback('--art-accent'));
    const blue = cssVar('--vg-blue', cssVarFallback('--tone-2'));
    const vio = cssVar('--vg-violet', cssVarFallback('--tone-3'));
    const light = document.documentElement.dataset.theme === 'light';
    const R = Math.min(w, h) * 0.36;
    const cx = w * 0.5, cy = h * 0.5;
    const ay = moving ? t * 0.16 : 0.7, ax = 0.36;

    const project = (p: V3): [number, number, number, number] => {
      const q = rot(p, ax, ay);
      const persp = 1 + q[2] / (R * 6);
      return [cx + q[0] * persp, cy + q[1] * persp, q[2], persp];
    };

    /* هالة خارجية */
    const halo = ctx.createRadialGradient(cx, cy, R * 0.1, cx, cy, R * 1.45);
    halo.addColorStop(0, rgba(acc, light ? 0.035 : 0.06));
    halo.addColorStop(0.62, rgba(blue, light ? 0.02 : 0.035));
    halo.addColorStop(1, 'rgba(0,0,0,0)');
    ctx.fillStyle = halo; ctx.fillRect(0, 0, w, h);

    /* خطوط العرض */
    for (let lat = -60; lat <= 60; lat += 30) {
      const rr = Math.cos((lat * Math.PI) / 180) * R;
      const yy = Math.sin((lat * Math.PI) / 180) * R;
      ctx.beginPath();
      for (let i = 0; i <= 64; i++) {
        const a = (i / 64) * Math.PI * 2;
        const [x, y, z] = project([Math.cos(a) * rr, yy, Math.sin(a) * rr]);
        ctx.strokeStyle = rgba(acc, Math.max(0.025, 0.13 + z / (R * 6)));
        if (i === 0) ctx.moveTo(x, y); else ctx.lineTo(x, y);
      }
      ctx.strokeStyle = rgba(acc, 0.12); ctx.stroke();
    }
    /* خطوط الطول */
    for (let lon = 0; lon < 180; lon += 30) {
      ctx.beginPath();
      for (let i = 0; i <= 64; i++) {
        const a = (i / 64) * Math.PI * 2 - Math.PI / 2;
        const [x, y] = project([Math.cos(a) * Math.cos((lon * Math.PI) / 180) * R, Math.sin(a) * R, Math.cos(a) * Math.sin((lon * Math.PI) / 180) * R]);
        if (i === 0) ctx.moveTo(x, y); else ctx.lineTo(x, y);
      }
      ctx.strokeStyle = rgba(blue, 0.09); ctx.stroke();
    }
    /* نقاط عقد */
    const pts = 110;
    for (let k = 0; k < pts; k++) {
      // توزيع فيبوناتشي على الكرة
      const phi = Math.acos(1 - (2 * (k + 0.5)) / pts);
      const theta = Math.PI * (1 + Math.sqrt(5)) * k;
      const p: V3 = [Math.sin(phi) * Math.cos(theta) * R, Math.cos(phi) * R, Math.sin(phi) * Math.sin(theta) * R];
      const [x, y, z] = project(p);
      const front = z > 0;
      const a = front ? 0.5 : 0.1;
      ctx.fillStyle = rgba(k % 9 === 0 ? vio : acc, a);
      ctx.beginPath(); ctx.arc(x, y, front ? 1.5 : 0.9, 0, Math.PI * 2); ctx.fill();
    }
    /* أقواس رحلة عبر السطح */
    const arcs = 7;
    for (let k = 0; k < arcs; k++) {
      const a0 = (k / arcs) * Math.PI * 2 + t * 0.1;
      const a1 = a0 + 0.9 + (k % 3) * 0.22;
      const lat = ((k % 3) - 1) * 0.5;
      const p0: V3 = [Math.cos(a0) * Math.cos(lat) * R, Math.sin(lat) * R, Math.sin(a0) * Math.cos(lat) * R];
      const p1: V3 = [Math.cos(a1) * Math.cos(lat) * R, Math.sin(lat) * R, Math.sin(a1) * Math.cos(lat) * R];
      const mid: V3 = [(p0[0] + p1[0]) * 0.7, (p0[1] + p1[1]) * 0.7 + R * 0.14, (p0[2] + p1[2]) * 0.7];
      const s0 = project(p0), s1 = project(p1), sm = project(mid);
      const visible = (s0[2] + s1[2]) / 2 > -R * 0.3;
      if (!visible) continue;
      ctx.beginPath(); ctx.moveTo(s0[0], s0[1]);
      ctx.quadraticCurveTo(sm[0], sm[1], s1[0], s1[1]);
      ctx.strokeStyle = rgba(k % 2 ? vio : acc, 0.42); ctx.lineWidth = 1.1; ctx.stroke();
      /* نقطة متحركة على القوس */
      const u = (Math.sin(t * 0.9 + k) + 1) / 2;
      const qx = s0[0] + (sm[0] - s0[0]) * u * 2 * (1 - u) + (s1[0] - s0[0]) * u * u * 0 + (sm[0] - s0[0]) * 2 * u * (1 - u) - (sm[0] - s0[0]) * u * u;
      const qy = s0[1] + (sm[1] - s0[1]) * 2 * u * (1 - u) + (s1[1] - s0[1]) * u * u;
      ctx.fillStyle = rgba(acc, 0.9);
      ctx.beginPath(); ctx.arc(qx, qy, 1.8, 0, Math.PI * 2); ctx.fill();
    }
    /* حلقة مدارية مائلة */
    ctx.beginPath();
    for (let i = 0; i <= 96; i++) {
      const a = (i / 96) * Math.PI * 2;
      const [x, y] = project([Math.cos(a) * R * 1.22, Math.sin(a) * R * 0.22, Math.sin(a) * R * 1.22]);
      if (i === 0) ctx.moveTo(x, y); else ctx.lineTo(x, y);
    }
    ctx.strokeStyle = rgba(vio, 0.2); ctx.lineWidth = 1; ctx.stroke();
    ctx.lineWidth = 1;
  }).current;

  const ref = useLoop(draw, { maxFps: 40 });
  return <canvas ref={ref} className={'vg-scene ' + className} aria-hidden="true" style={{ height, width: '100%', display: 'block' }} />;
}

/* ============================================================
   ShaderStreaks — أشرطة ضوء قوس قزح قطرية (من 21st.dev)
   ============================================================ */
export function ShaderStreaks({ className = '', height = 220 }: { className?: string; height?: number }) {
  const draw = useRef((ctx: CanvasRenderingContext2D, w: number, h: number, t: number, moving: boolean) => {
    const acc = cssVar('--vg-accent', cssVarFallback('--art-accent'));
    const blue = cssVar('--vg-blue', cssVarFallback('--tone-2'));
    const vio = cssVar('--vg-violet', cssVarFallback('--tone-3'));
    const light = document.documentElement.dataset.theme === 'light';
    /* أشرطة قطرية متدرجة */
    const bands = 9;
    for (let b = 0; b < bands; b++) {
      const phase = t * 0.25 + b * 0.5;
      const yBase = h * 0.5 + Math.sin(phase * 0.6 + b) * h * 0.16;
      const grad = ctx.createLinearGradient(0, 0, w, h * 0.4);
      const mix = (a: RGB, c: RGB, k: number): RGB => [a[0] + (c[0] - a[0]) * k, a[1] + (c[1] - a[1]) * k, a[2] + (c[2] - a[2]) * k];
      const c1 = mix(acc, blue, b / bands), c2 = mix(blue, vio, b / bands);
      grad.addColorStop(0, rgba(c1, 0));
      grad.addColorStop(0.35 + 0.1 * Math.sin(phase), rgba(c1, light ? 0.10 : 0.16));
      grad.addColorStop(0.7, rgba(c2, light ? 0.08 : 0.12));
      grad.addColorStop(1, rgba(c2, 0));
      ctx.strokeStyle = grad;
      ctx.lineWidth = 1.4 + (b % 3);
      ctx.beginPath();
      for (let i = 0; i <= 60; i++) {
        const x = (i / 60) * w;
        const y = yBase + Math.sin(i * 0.09 + phase) * h * 0.05 + (i / 60 - 0.5) * h * 0.18;
        if (i === 0) ctx.moveTo(x, y); else ctx.lineTo(x, y);
      }
      ctx.stroke();
    }
    /* جسيمات */
    for (let k = 0; k < 34; k++) {
      const a = (k * 37 + t * 14) % (w + 60);
      const y = (Math.sin(k * 12.9898) * 43758.5453) % 1;
      const yy = Math.abs(y) * h;
      ctx.fillStyle = rgba(k % 3 === 0 ? vio : acc, 0.25);
      ctx.beginPath(); ctx.arc(a - 30, yy, 1.1, 0, Math.PI * 2); ctx.fill();
    }
  }).current;
  const ref = useLoop(draw, { maxFps: 30 });
  return <canvas ref={ref} className={'vg-scene ' + className} aria-hidden="true" style={{ height, width: '100%', display: 'block' }} />;
}

/* ============================================================
   ParticleNet — شبكة نقاط متحركة بحواف متقاربة (ساحة دخول)
   ============================================================ */
export function ParticleNet({ className = '', height = 420 }: { className?: string; height?: number }) {
  const draw = useRef((ctx: CanvasRenderingContext2D, w: number, h: number, t: number, moving: boolean) => {
    const acc = cssVar('--vg-accent', cssVarFallback('--art-accent'));
    const vio = cssVar('--vg-violet', cssVarFallback('--tone-3'));
    const N = Math.min(64, Math.max(26, Math.round((w * h) / 24000)));
    const pts: [number, number, number, number][] = [];
    for (let i = 0; i < N; i++) {
      const seed = i * 127.1;
      const x = ((Math.sin(seed) * 43758.5453) % 1 + 1) % 1 * w;
      const y = ((Math.sin(seed * 1.37) * 23421.631) % 1 + 1) % 1 * h;
      const drift = 0.2 + ((i * 7) % 5) * 0.1;
      pts.push([x, y, drift, i]);
    }
    /* حركة سمتية */
    const moved = pts.map(([x, y, d, i]) => {
      const nx = x + Math.sin(t * d * 0.5 + i) * 16;
      const ny = y + Math.cos(t * d * 0.4 + i * 1.7) * 14;
      return [nx, ny, d, i] as [number, number, number, number];
    });
    for (let i = 0; i < moved.length; i++) {
      for (let j = i + 1; j < moved.length; j++) {
        const dx = moved[i][0] - moved[j][0], dy = moved[i][1] - moved[j][1];
        const dist = Math.hypot(dx, dy);
        if (dist < 130) {
          ctx.strokeStyle = rgba(acc, (1 - dist / 130) * 0.16);
          ctx.lineWidth = 0.7;
          ctx.beginPath(); ctx.moveTo(moved[i][0], moved[i][1]); ctx.lineTo(moved[j][0], moved[j][1]); ctx.stroke();
        }
      }
    }
    moved.forEach(([x, y, , i]) => {
      const pulse = 0.5 + Math.sin(t * 1.4 + i * 2) * 0.5;
      ctx.fillStyle = rgba(i % 4 === 0 ? vio : acc, 0.28 + pulse * 0.35);
      ctx.beginPath(); ctx.arc(x, y, 1.2 + pulse * 1.3, 0, Math.PI * 2); ctx.fill();
    });
  }).current;
  const ref = useLoop(draw, { maxFps: 30 });
  return <canvas ref={ref} className={'vg-scene ' + className} aria-hidden="true" style={{ height, width: '100%', display: 'block' }} />;
}

/* ============================================================
   RingMeter — عدّاد دائري صغير (للإحصاءات)
   ============================================================ */
export function RingMeter({ value, size = 92, stroke = 7 }: { value: number; size?: number; stroke?: number }) {
  const r = (size - stroke) / 2;
  const c = 2 * Math.PI * r;
  const v = Math.max(0, Math.min(100, Number.isFinite(value) ? value : 0));
  const draw = useRef((ctx: CanvasRenderingContext2D, w: number, h: number, t: number, moving: boolean) => {
    const acc = cssVar('--vg-accent', cssVarFallback('--art-accent'));
    const vio = cssVar('--vg-violet', cssVarFallback('--tone-3'));
    const cx = w / 2, cy = h / 2;
    ctx.lineWidth = stroke; ctx.lineCap = 'round';
    ctx.strokeStyle = rgba(acc, 0.12);
    ctx.beginPath(); ctx.arc(cx, cy, r, 0, Math.PI * 2); ctx.stroke();
    const sweep = (v / 100) * c;
    const grad = ctx.createLinearGradient(0, 0, w, h);
    grad.addColorStop(0, rgba(acc, 1)); grad.addColorStop(1, rgba(vio, 1));
    ctx.strokeStyle = grad;
    ctx.beginPath(); ctx.arc(cx, cy, r, -Math.PI / 2, -Math.PI / 2 + sweep); ctx.stroke();
    /* نبض خفيف */
    const p = 0.5 + Math.sin(t * 1.6) * 0.5;
    ctx.fillStyle = rgba(acc, 0.1 + p * 0.05);
    ctx.beginPath(); ctx.arc(cx, cy, r * 0.62, 0, Math.PI * 2); ctx.fill();
  }).current;
  const ref = useLoop(draw, { maxFps: 30 });
  return <canvas ref={ref} aria-hidden="true" style={{ width: size, height: size, display: 'block' }} />;
}
