import { useEffect, useMemo, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { ArrowLeft, ShieldCheck, FlaskConical, ChevronDown } from 'lucide-react';
import { useAuth, useData } from './ui';

/* ============================================================
   CyberLanding — الشاشة الافتتاحية الاحترافية
   React + CSS فقط. لا مكتبات ولا Canvas خارجي: كل الرسوم SVG/CSS
   (البنية شبكة، رادار، عقد، خط زمني) وتُحترم prefers-reduced-motion.
   ============================================================ */

/* ── 0a · جسر ألوان SVG: يقرأ المتغيرات (لا hex في المكوّن) ──
   SVG يحتاج قيمًا فعلية لـstroke/fill/gradient-stop، فنقرأ الـCSS variables
   نفسها التي يعرّفها tokens.css — فتبديل الثيم يغيّر الرسوم أيضًا. */
const PAL = {
  accent: 'var(--art-accent)',
  glow: 'var(--art-glow-a)',
  coreA: 'var(--art-core-a)',
  coreB: 'var(--art-core-b)',
  packet: 'var(--art-packet)',
  vignA: 'var(--art-vign-a)',
  vignB: 'var(--art-vign-b)',
} as const;

/* ── 0 · مقياس الكمون الحي (يتبدّل كل ثانيتين) ──────────── */
const LATENCY_STEPS = [12, 14, 9, 11, 16, 10, 13, 8, 15, 12];
function useLiveLatency(intervalMs = 2000) {
  const [i, setI] = useState(0);
  const [flash, setFlash] = useState(false);
  useEffect(() => {
    const reduce = window.matchMedia?.('(prefers-reduced-motion: reduce)').matches;
    if (reduce) return;
    const t = setInterval(() => {
      setI((v) => (v + 1) % LATENCY_STEPS.length);
      setFlash(true);
      setTimeout(() => setFlash(false), 420);
    }, intervalMs);
    return () => clearInterval(t);
  }, [intervalMs]);
  return { ms: LATENCY_STEPS[i], flash };
}

/* ── 1 · ساعة سيبرانية حيّة ─────────────────────────────── */
function CyberClock() {
  const live = useLiveLatency(2000);
  const [now, setNow] = useState(() => new Date());
  useEffect(() => {
    const t = setInterval(() => setNow(new Date()), 1000);
    return () => clearInterval(t);
  }, []);
  const hh = String(now.getHours()).padStart(2, '0');
  const mm = String(now.getMinutes()).padStart(2, '0');
  const ss = String(now.getSeconds()).padStart(2, '0');
  const sec = now.getSeconds();
  return (
    <div className="clk-widget" role="group" aria-label="ساعة النظام وحالة الأمان">
      <div className="clk-dial" aria-hidden="true">
        <span className="clk-ring r1" />
        <span className="clk-ring r2" />
        <span className="clk-ring r3" />
        <span className="clk-radar" aria-hidden="true" />
        <span className="clk-sweep" style={{ transform: `rotate(${sec * 6}deg)` }} />
        <span className="clk-tick t12" /><span className="clk-tick t3" />
        <span className="clk-tick t6" /><span className="clk-tick t9" />
        <span className="clk-core">
          <b dir="ltr">{hh}:{mm}</b>
          <small dir="ltr">{ss}</small>
        </span>
      </div>
      <div className="clk-status">
        <span className="clk-secure"><i className="clk-dot" /> النظام آمن</span>
        <span className="clk-meta" dir="ltr">SYSTEM STATUS: ENCRYPTED</span>
        <span className="clk-meta" dir="ltr">LATENCY: <b className={live.flash ? 'lat lat-flash' : 'lat'}>{live.ms}ms</b></span>
      </div>
    </div>
  );
}

/* ── 2 · الآلة الكاتبة للعنوان ───────────────────────────── */
function useTypewriter(lines: string[], speed = 42, startDelay = 350) {
  const [done, setDone] = useState(false);
  const [text, setText] = useState('');
  const reduce = useRef(typeof window !== 'undefined' &&
    window.matchMedia?.('(prefers-reduced-motion: reduce)').matches);
  const joined = useMemo(() => lines.join('\n'), [lines]);
  useEffect(() => {
    if (reduce.current) { setText(joined); setDone(true); return; }
    let i = 0, timer: ReturnType<typeof setTimeout>;
    const tick = () => {
      i += 1;
      setText(joined.slice(0, i));
      if (i >= joined.length) { setDone(true); return; }
      const ch = joined[i - 1];
      timer = setTimeout(tick, ch === '\n' ? 260 : ch === ' ' ? 26 : speed);
    };
    timer = setTimeout(tick, startDelay);
    return () => clearTimeout(timer);
  }, [joined, speed, startDelay]);
  return { text, done };
}

/* ── 3 · خلفية البنية الشبكية (Isometric grid + radar) ──── */
function CyberBackdrop() {
  return (
    <div className="cb" aria-hidden="true">
      <svg className="cb-grid" viewBox="0 0 1440 760" preserveAspectRatio="xMidYMid slice">
        <defs>
          <linearGradient id="cbfade" x1="0" y1="1" x2="0" y2="0">
            <stop offset="0" stopColor={PAL.accent} stopOpacity=".30" />
            <stop offset=".55" stopColor={PAL.accent} stopOpacity=".10" />
            <stop offset="1" stopColor={PAL.accent} stopOpacity="0" />
          </linearGradient>
          <linearGradient id="cbvign" x1="0" y1="0" x2="1" y2="1">
            <stop offset="0" stopColor={PAL.vignA} stopOpacity="0" />
            <stop offset="1" stopColor={PAL.vignB} stopOpacity=".75" />
          </linearGradient>
        </defs>
        {/* شبكة أفقية متساوية القياس */}
        <g className="cb-iso" stroke="url(#cbfade)" strokeWidth="1" fill="none">
          {Array.from({ length: 16 }, (_, i) => i).map(i => (
            <line key={'h' + i} x1={-200 + i * 120} y1={760} x2={520 + i * 120} y2={60} />
          ))}
          {Array.from({ length: 10 }, (_, i) => i).map(i => (
            <line key={'v' + i} x1={-200 + i * 120} y1={60} x2={520 + i * 120} y2={760} opacity=".55" />
          ))}
        </g>
        {/* رادار يدور */}
        <g className="cb-radar" transform="translate(1120 210)">
          <circle r="190" fill="none" stroke={PAL.accent} strokeOpacity=".10" />
          <circle r="130" fill="none" stroke={PAL.accent} strokeOpacity=".13" />
          <circle r="70" fill="none" stroke={PAL.accent} strokeOpacity=".16" />
          <g className="cb-radar-sweep">
            <path d="M0 0 L190 0 A190 190 0 0 0 95 -164 Z" fill={PAL.accent} opacity=".10" />
            <line x1="0" y1="0" x2="190" y2="0" stroke={PAL.accent} strokeOpacity=".45" />
          </g>
          {[[60, -120], [-90, 70], [120, 90], [-40, -150]].map(([x, y], i) => (
            <circle key={i} cx={x} cy={y} r="3" fill={PAL.accent} className="cb-node-dot" style={{ animationDelay: i * 1.1 + 's' }} />
          ))}
        </g>
        <rect width="1440" height="760" fill="url(#cbvign)" />
      </svg>
      {/* تدفق بتات في الزوايا البعيدة عن النص */}
      <div className="cb-bits cb-bits-r">{Array.from({ length: 14 }, (_, i) => (
        <span key={i} style={{ animationDelay: i * 0.7 + 's', left: (i * 11) + '%' }}>{i % 2 ? '101101' : '010011'}</span>
      ))}</div>
      <div className="cb-bits cb-bits-l">{Array.from({ length: 10 }, (_, i) => (
        <span key={i} style={{ animationDelay: i * 1.3 + 's', right: (i * 13) + '%' }}>{i % 3 ? '110' : '001'}</span>
      ))}</div>
      {/* غبار رقمي: نقاط صغيرة تطفو ببطء */}
      <div className="cb-dust">{Array.from({ length: 26 }, (_, i) => (
        <span key={i} style={{
          left: (i * 3.83 + (i % 5) * 4.1).toFixed(2) + '%',
          top: ((i * 7.31) % 100).toFixed(2) + '%',
          animationDelay: (i * 0.63).toFixed(2) + 's',
          animationDuration: (9 + (i % 7) * 1.6).toFixed(1) + 's',
        }} />
      ))}</div>
      <div className="cb-scan" />
    </div>
  );
}

/* ── 3b · اختلاف المنظر: العنصر يتبع الماوس ببطء ────────── */
function useParallax(strength = 12) {
  const ref = useRef<HTMLDivElement | null>(null);
  useEffect(() => {
    const el = ref.current;
    if (!el) return;
    if (window.matchMedia?.('(prefers-reduced-motion: reduce)').matches) return;
    if (window.matchMedia?.('(hover: none)').matches) return;
    let raf = 0;
    const onMove = (e: MouseEvent) => {
      cancelAnimationFrame(raf);
      raf = requestAnimationFrame(() => {
        const nx = (e.clientX / window.innerWidth - 0.5) * 2;
        const ny = (e.clientY / window.innerHeight - 0.5) * 2;
        el.style.transform = `translate3d(${(-nx * strength).toFixed(2)}px, ${(-ny * strength * 0.6).toFixed(2)}px, 0)`;
      });
    };
    window.addEventListener('mousemove', onMove, { passive: true });
    return () => { window.removeEventListener('mousemove', onMove); cancelAnimationFrame(raf); };
  }, [strength]);
  return ref;
}

/* ── 4 · طوبولوجيا الشبكة الحيّة (الوسط الفارغ) ─────────── */
function LiveTopology() {
  const nodes = useMemo(() => ([
    { id: 'core', x: 300, y: 150, r: 17, core: true },
    { id: 'a', x: 120, y: 62, r: 9 }, { id: 'b', x: 468, y: 66, r: 8 },
    { id: 'c', x: 90, y: 232, r: 8 }, { id: 'd', x: 500, y: 238, r: 9 },
    { id: 'e', x: 210, y: 268, r: 7 }, { id: 'f', x: 392, y: 282, r: 7 },
    { id: 'g', x: 300, y: 40, r: 6 }, { id: 'h', x: 300, y: 268, r: 6 },
  ]), []);
  const edges = [['core', 'a'], ['core', 'b'], ['core', 'c'], ['core', 'd'], ['core', 'e'], ['core', 'f'], ['core', 'g'], ['core', 'h'], ['a', 'g'], ['b', 'd'], ['c', 'e'], ['e', 'h']];
  const byId: Record<string, { x: number; y: number }> = Object.fromEntries(nodes.map(n => [n.id, n]));
  const topoRef = useParallax(14);
  return (
    <div className="topo-wrap" aria-hidden="true" ref={topoRef}>
      <div className="topo-head"><i className="clk-dot" /> LIVE NETWORK TOPOLOGY <b>TLS 1.3</b></div>
      <svg className="topo" viewBox="0 0 600 320">
        <defs>
          <radialGradient id="topoCore"><stop offset="0" stopColor={PAL.coreA} /><stop offset="1" stopColor={PAL.coreB} /></radialGradient>
          <filter id="topoGlow" x="-60%" y="-60%" width="220%" height="220%">
            <feGaussianBlur stdDeviation="4" result="b" /><feMerge><feMergeNode in="b" /><feMergeNode in="SourceGraphic" /></feMerge>
          </filter>
        </defs>
        {edges.map(([a, b], i) => {
          const p = byId[a], q = byId[b];
          if (!p || !q) return null;
          return <line key={i} x1={p.x} y1={p.y} x2={q.x} y2={q.y} className="topo-edge" style={{ animationDelay: i * 0.35 + 's' }} />;
        })}
        {nodes.map((n, i) => (
          <g key={n.id} className={n.core ? 'topo-node core' : 'topo-node'} style={{ animationDelay: i * 0.25 + 's' }}>
            {n.core && <circle cx={n.x} cy={n.y} r="34" className="topo-pulse" />}
            <circle cx={n.x} cy={n.y} r={n.r} fill={n.core ? 'url(#topoCore)' : 'none'}
              stroke={PAL.accent} strokeWidth={n.core ? 0 : 1.6} filter={n.core ? 'url(#topoGlow)' : undefined} />
          </g>
        ))}
        {/* حزم بيانات تتحرك على المحاور */}
        {[['core', 'a'], ['core', 'd'], ['core', 'c'], ['core', 'b']].map(([a, b], i) => {
          const p = byId[a], q = byId[b];
          return <circle key={'p' + i} r="2.6" fill={PAL.packet} className="topo-packet"
            style={{ animationDelay: i * 1.4 + 's' }}>
            <animateMotion dur="2.6s" repeatCount="indefinite" path={`M${p.x},${p.y} L${q.x},${q.y}`} />
          </circle>;
        })}
      </svg>
      <div className="topo-foot"><span dir="ltr">NODES 9 · LINKS 12</span><span dir="ltr">THROUGHPUT 1.2 Gb/s</span></div>
    </div>
  );
}

/* ── 5b · أيقونات هندسية HUD (خطوط ليزر داخل سداسي) ────────
   مرسومة يدويًا بـSVG: زوايا حادة، خطوط مستقيمة، بلا منحنيات.
   كل رمز داخل viewBox 32×32 بخط 1.5 — تُلوَّن بـcurrentColor. */
function IcoGrid() {           /* 01 · شبكة/رقاقة دقيقة */
  return (
    <svg viewBox="0 0 32 32" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinejoin="miter" strokeLinecap="square" aria-hidden="true">
      <rect x="6.5" y="6.5" width="19" height="19" />
      <path d="M6.5 12.8h19M6.5 19.2h19M12.8 6.5v19M19.2 6.5v19" />
      <path d="M2.8 10.4h3.7M2.8 16h3.7M2.8 21.6h3.7M25.5 10.4h3.7M25.5 16h3.7M25.5 21.6h3.7" />
      <path d="M10.4 2.8v3.7M16 2.8v3.7M21.6 2.8v3.7M10.4 25.5v3.7M16 25.5v3.7M21.6 25.5v3.7" />
      <path d="M13.4 13.4h5.2v5.2h-5.2z" />
    </svg>
  );
}
function IcoCrosshair() {      /* 02 · هدف/شبكة تصويب حادة */
  return (
    <svg viewBox="0 0 32 32" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinejoin="miter" strokeLinecap="square" aria-hidden="true">
      <rect x="5.5" y="5.5" width="21" height="21" />
      <rect x="11" y="11" width="10" height="10" />
      <path d="M16 2v6.5M16 23.5V30M2 16h6.5M23.5 16H30" />
      <path d="M5.5 5.5l3.2 3.2M26.5 5.5l-3.2 3.2M5.5 26.5l3.2-3.2M26.5 26.5l-3.2-3.2" />
      <path d="M15 16h2v2h-2z" fill="currentColor" stroke="none" />
    </svg>
  );
}
function IcoNetNodes() {       /* 03 · عقد شبكة/تفريع مربّع */
  return (
    <svg viewBox="0 0 32 32" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinejoin="miter" strokeLinecap="square" aria-hidden="true">
      <rect x="2.8" y="13.2" width="5.6" height="5.6" />
      <rect x="23.6" y="2.8" width="5.6" height="5.6" />
      <rect x="23.6" y="13.2" width="5.6" height="5.6" />
      <rect x="23.6" y="23.6" width="5.6" height="5.6" />
      <path d="M8.4 16h5.2M13.6 16V5.6h10M13.6 16h10M13.6 16v10.4h10" />
    </svg>
  );
}
function IcoDataStack() {      /* 04 · رصّ خوادم/طبقات بيانات */
  return (
    <svg viewBox="0 0 32 32" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinejoin="miter" strokeLinecap="square" aria-hidden="true">
      <rect x="4.5" y="4.5" width="23" height="6.4" />
      <rect x="4.5" y="12.8" width="23" height="6.4" />
      <rect x="4.5" y="21.1" width="23" height="6.4" />
      <path d="M8.4 7.7h2.6M8.4 16h2.6M8.4 24.3h2.6" />
      <path d="M22.4 7.7h1.8M22.4 16h1.8M22.4 24.3h1.8" />
    </svg>
  );
}

/* ── 5c · الإطار السداسي (زوايا حادة، خط ليزر) ────────────── */
function HexFrame({ children }: { children: React.ReactNode }) {
  return (
    <span className="cl-hex" aria-hidden="true">
      <svg className="cl-hex-line" viewBox="0 0 100 100" preserveAspectRatio="none">
        <polygon points="50,3 92.4,27 92.4,73 50,97 7.6,73 7.6,27" />
        <polygon className="cl-hex-inner" points="50,15 80.6,32.5 80.6,67.5 50,85 19.4,67.5 19.4,32.5" />
      </svg>
      <span className="cl-hex-ico">{children}</span>
    </span>
  );
}

/* ── 5aa · إحصاءات الهيرو — تُحمّل خلفيًا فلا تُعلّق اللودر ──── */
function HeroMetrics({ total }: { total: number }) {
  const specialties = useData('/collections/Specialization');
  return (
    <div className="vg-hero-metrics">
      <span className="vg-metric-chip"><b dir="ltr">{total}</b> مختبر منشور</span>
      <span className="vg-metric-chip"><b dir="ltr">{specialties.error ? '—' : specialties.data?.length ?? '—'}</b> تخصص تعليمي</span>
      <span className="vg-stat-safe"><ShieldCheck size={15} /> تعلّم مسؤول</span>
    </div>
  );
}

/* ── 5 · الشاشة الكاملة ─────────────────────────────────── */
export function CyberLanding({ total }: { total: number }) {
  const { user } = useAuth();
  const navigate = useNavigate();
  const live = useLiveLatency(2000);
  const { text, done } = useTypewriter(['معرفة تُعمّق فهمك.', 'وتجربة تصنع مهارتك.']);
  const [hh, mm] = [text.split('\n')[0], text.split('\n')[1] ?? ''];

  const cards = [
    { Icon: IcoGrid, title: 'التعلّم الجامعي', text: 'معرفة منظّمة تتصل بما تدرسه.' },
    { Icon: IcoCrosshair, title: 'تجربة عملية', text: 'طبّق المهارة في مختبرات تعليمية.' },
    { Icon: IcoNetNodes, title: 'مسارات مترابطة', text: 'اختر خطوتك التالية بثقة.' },
    { Icon: IcoDataStack, title: 'مكتبة المعرفة', text: 'موارد معتمدة تدعم تعلّمك.' },
  ];

  return (
    <section className="cl cl-home" aria-labelledby="cl-title">
      <CyberBackdrop />

      {/* شريط الحالة العلوي */}
      <div className="cl-topbar">
        <span className="cl-tag cl-tag-live" dir="ltr">[ <i className="cl-tag-dot" /> SYSTEM STATUS: ENCRYPTED ]</span>
        <span className="cl-tag" dir="ltr">[ LATENCY: <b className={live.flash ? 'lat lat-flash' : 'lat'}>{live.ms}ms</b> ]</span>
        <span className="cl-tag cl-tag-soft" dir="ltr">SESSION · TLS 1.3 · AES-256 · v{__APP_VERSION__}</span>
      </div>

      <div className="cl-grid">
        {/* العمود الأيمن: النص */}
        <div className="cl-copy">
          <span className="eyebrow vg-eyebrow-live"><i className="status-dot" /> مساحتك للتعلّم والتحدّي</span>
          <h1 id="cl-title" className="cl-title" aria-label="معرفة تُعمّق فهمك. وتجربة تصنع مهارتك.">
            <span className={done ? 'typed' : 'typing'}>{hh}<span className="caret" aria-hidden="true">_</span></span>
            <br />
            <em className={done ? 'typed' : 'typing'}>{mm}</em>
          </h1>
          <p className="cl-sub">
            من التعلّم الجامعي إلى المختبر العملي؛ اجمع المعرفة والتطبيق في مساحة واحدة، وواصل رحلتك من حيث أنت.
            <span className="cl-cursor" aria-hidden="true" />
          </p>
          <div className="actions">
            <button className="button primary cl-cta" onClick={() => navigate(user?.role === 'Student' ? '/student' : user ? '/paths' : '/register')}>
              ابدأ خطوتك التالية <ArrowLeft size={17} />
            </button>
            <button className="button secondary" onClick={() => navigate('/labs')}>
              ادخل المختبرات <FlaskConical size={16} />
            </button>
          </div>
          <HeroMetrics total={total} />

        </div>

        {/* العمود الأيسر: الساعة + الطوبولوجيا */}
        <div className="cl-side">
          <CyberClock />
          <LiveTopology />
        </div>
      </div>

      {/* الخط الزمني + البطاقات الأربع */}
      <div className="cl-journey">
        <span className="cl-rail" aria-hidden="true"><i className="cl-rail-fill" /></span>
        <div className="formal-feature-row cl-row">
          {cards.map((card, i) => {
            const I = card.Icon;
            return (
              <article className="formal-feature vg-feature-r17 cl-card" key={i}>
                <i className="cl-bracket tl" aria-hidden="true" /><i className="cl-bracket tr" aria-hidden="true" />
                <i className="cl-bracket bl" aria-hidden="true" /><i className="cl-bracket br" aria-hidden="true" />
                <HexFrame><I /></HexFrame>
                <div><h3>{card.title}</h3><p>{card.text}</p></div>
                <span className="cl-step-dot" aria-hidden="true" />
                <small className="vg-feature-index">0{i + 1}</small>
              </article>
            );
          })}
        </div>
      </div>

      <div className="cl-trust cl-trust-band">
        <span><i>01</i> بيئة معزولة للتدريب</span>
        <span><i>02</i> تقييم فوري للمهارات</span>
        <span><i>03</i> شهادات موثّقة</span>
        <span className="cl-trust-more"><ChevronDown size={14} /> باقي الأقسام تحت الهيرو</span>
      </div>
    </section>
  );
}
