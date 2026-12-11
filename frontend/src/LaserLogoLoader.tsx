/* ============================================================================
   LaserLogoLoader · رسم شعار RayatSecure بالليزر
   ----------------------------------------------------------------------------
   تسلسل الحركة (دورة 3.6s):
     1) 0 → 1.7s   الليزر يرسم مسارات الشعار الأربعة (stroke-dashoffset)
     2) 1.7 → 2.2s وميض كامل (neon) + توهج
     3) 2.2 → 3.6s تلاشٍ ناعم ثم إعادة من البداية
   الشعار: أربعة أقواس chevron حول مركز — من مسارات BrandMark الأصلية.
   ============================================================================ */
import { useId } from 'react';
import './laserloader.css';

/* المسارات الأصلية (viewBox 0 0 608 608) — من Brand.tsx */
const CHEVRON_A = [
  'M 188.5061 272.5061 L 376.0000 85.0122 L 563.4939 272.5061 L 604.5061 231.4939 L 376.0000 2.9878 L 147.4939 231.4939 Z',
  'M 3.4939 376.5061 L 232.0000 605.0122 L 460.5061 376.5061 L 419.4939 335.4939 L 232.0000 522.9878 L 44.5061 335.4939 Z',
];
const CHEVRON_B = [
  'M 335.4939 188.5061 L 522.9878 376.0000 L 335.4939 563.4939 L 376.5061 604.5061 L 605.0122 376.0000 L 376.5061 147.4939 Z',
  'M 231.4939 3.4939 L 2.9878 232.0000 L 231.4939 460.5061 L 272.5061 419.4939 L 85.0122 232.0000 L 272.5061 44.5061 Z',
];
const ALL = [...CHEVRON_A, ...CHEVRON_B];

type Props = {
  size?: number;
  label?: string;
  /* يظهر الشعار النهائي بعد اكتمال الرسم (بدل التلاشي الكامل) */
  hold?: boolean;
};

export function LaserLogoLoader({ size = 200, label = 'جاري الانتظار', hold = false }: Props) {
  const uid = useId().replace(/:/g, '');
  return (
    <div
      className={`vg-laser vg-laser-${hold ? 'hold' : 'cycle'}`}
      style={{ ['--ll-size' as string]: `${size}px` }}
      role="status"
      aria-live="polite" aria-busy="true"
    >
      <div className="vg-laser-stage" aria-hidden="true">
        {/* هالة خلفية ناعمة */}
        <i className="vg-laser-aura" />

        {/* حلقات HUD خفيفة */}
        <i className="vg-laser-ring r1" />
        <i className="vg-laser-ring r2" />
        {/* علامة الانتظار المتقطعة — تدور دورة كاملة في ثانية */}
        <i className="vg-laser-spinner" />

        {/* الشعار يُرسم */}
        <svg className="vg-laser-mark" viewBox="0 0 608 608" fill="none">
          <defs>
            <linearGradient id={`${uid}fill`} gradientUnits="userSpaceOnUse" x1="0" y1="0" x2="0" y2="608">
              <stop offset="0" stopColor="var(--ll-fill-a)" />
              <stop offset="1" stopColor="var(--ll-fill-b)" />
            </linearGradient>
            <filter id={`${uid}glow`} x="-60%" y="-60%" width="220%" height="220%">
              <feGaussianBlur stdDeviation="7" result="b" />
              <feMerge><feMergeNode in="b" /><feMergeNode in="SourceGraphic" /></feMerge>
            </filter>
          </defs>

          {/* تعبئة نهائية تظهر عند اكتمال الرسم */}
          <g className="vg-laser-fill" fill={`url(#${uid}fill)`}>
            {ALL.map((d, i) => <path key={'f' + i} d={d} />)}
          </g>

          {/* خطوط الليزر */}
          <g className="vg-laser-strokes" filter={`url(#${uid}glow)`}>
            {ALL.map((d, i) => (
              <path
                key={'s' + i}
                d={d}
                className="vg-laser-stroke"
                style={{ animationDelay: `${i * 0.28}s`, ['--len' as string]: '2400' }}
                pathLength={1}
              />
            ))}
          </g>

          {/* نقطة الليزر الرأسية */}
          <circle className="vg-laser-head" r="7" />
        </svg>

        {/* جسيمات تطفو للخارج */}
        <div className="vg-laser-particles">
          {Array.from({ length: 10 }).map((_, i) => (
            <i key={i} style={{ ['--i' as string]: i }} />
          ))}
        </div>
      </div>

      <p className="vg-laser-label" dir="rtl">
        {label}
        <span className="vg-laser-cursor" aria-hidden="true">_</span>
      </p>
    </div>
  );
}
