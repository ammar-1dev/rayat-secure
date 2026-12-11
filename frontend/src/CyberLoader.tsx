/* ============================================================================
   CyberLoader · مُحمِّل سيبراني: مسح رادار + تجمّع سداسي + نواة نابضة
   ----------------------------------------------------------------------------
   · رادار بمسار متلاشٍ يدور 360° بخط ريادة متوهج + مذنّب في المقدمة
   · سداسيان متعاكسان (خارجي متقطع / داخلي منقّط) + عقد HUD على الرؤوس
   · نواة نابضة (نيون أخضر في الداكن / تركواز في الفاتح) بهالة تمدد
   · جسيمات تُسحب نحو المركز وتُبتلع قبل الوصول
   · أقواس زاوية HUD + أقمار صناعية تدور على حلقة القياس
   كل شيء CSS + SVG داخلي — بلا مكتبات، ويُحجَّم بمتغير --cl-size.
   ============================================================================ */
import { useId } from 'react';
import './cyberloader.css';

type Props = { size?: number; label?: string | null; variant?: 'inline' | 'overlay' };

export function CyberLoader({ size, label = 'جارٍ التحقق من الاتصال الآمن…', variant = 'inline' }: Props) {
  const gid = `vgcl-${useId().replace(/:/g, '')}`;
  return (
    <div
      className={`vg-cyberloader vg-cyberloader-${variant}`}
      style={size ? ({ ['--cl-size' as string]: `${size}px` }) : undefined}
      role="status"
      aria-live="polite"
      aria-busy="true"
    >
      <div className="vg-cl-stage" aria-hidden="true">
        <i className="vg-cl-aura" />

        {/* أقواس زاوية HUD */}
        <i className="vg-cl-corner tl" /><i className="vg-cl-corner tr" />
        <i className="vg-cl-corner bl" /><i className="vg-cl-corner br" />

        {/* حلقة القياس + أقمار صناعية */}
        <svg className="vg-cl-ruler" viewBox="0 0 200 200">
          <circle cx="100" cy="100" r="92" className="vg-cl-ruler-ring" />
          {Array.from({ length: 60 }).map((_, i) => {
            const a = (i * 6 * Math.PI) / 180;
            const r1 = i % 5 === 0 ? 84 : 88;
            return (
              <line key={i}
                x1={100 + r1 * Math.cos(a)} y1={100 + r1 * Math.sin(a)}
                x2={100 + 92 * Math.cos(a)} y2={100 + 92 * Math.sin(a)}
                className={i % 5 === 0 ? 'vg-cl-tick major' : 'vg-cl-tick'} />
            );
          })}
        </svg>
        <div className="vg-cl-orbit"><i className="vg-cl-sat s1" /><i className="vg-cl-sat s2" /><i className="vg-cl-sat s3" /></div>

        {/* السداسي الخارجي الدوّار */}
        <svg className="vg-cl-hex" viewBox="0 0 200 200">
          <polygon points="100,14 174,57 174,143 100,186 26,143 26,57" className="vg-cl-hex-line" />
          <polygon points="100,30 159,64 159,136 100,170 41,136 41,64" className="vg-cl-hex-inner" />
          {['100,14', '174,57', '174,143', '100,186', '26,143', '26,57'].map((p, i) => {
            const [x, y] = p.split(',').map(Number);
            return <circle key={i} cx={x} cy={y} r="3.2" className="vg-cl-hex-node" style={{ animationDelay: `${i * 0.22}s` }} />;
          })}
        </svg>

        {/* مسح الرادار */}
        <div className="vg-cl-sweep">
          <svg viewBox="0 0 200 200">
            <defs>
              <linearGradient id={gid} x1="100" y1="100" x2="196" y2="100" gradientUnits="userSpaceOnUse">
                <stop offset="0%" stopColor="var(--cl-sweep)" stopOpacity="0" />
                <stop offset="45%" stopColor="var(--cl-sweep)" stopOpacity=".16" />
                <stop offset="100%" stopColor="var(--cl-sweep)" stopOpacity=".62" />
              </linearGradient>
            </defs>
            <path d={`M100 100 L196 100 A96 96 0 0 0 168 41 Z`} fill={`url(#${gid})`} />
            <line x1="100" y1="100" x2="196" y2="100" className="vg-cl-sweep-edge" />
            <circle cx="196" cy="100" r="2.6" className="vg-cl-sweep-tip" />
          </svg>
        </div>

        {/* جسيمات تُسحب إلى المركز */}
        <div className="vg-cl-particles">
          {[0, 1, 2, 3, 4, 5, 6, 7].map(i => (
            <i key={i} style={{ ['--i' as string]: i }} />
          ))}
        </div>

        {/* النواة */}
        <div className="vg-cl-core">
          <i className="vg-cl-core-glow" />
          <i className="vg-cl-core-ring" />
          <i className="vg-cl-core-dot" />
        </div>
      </div>

      {label && (
        <p className="vg-cl-label vg-cl-term" dir="rtl">
          <span className="vg-cl-prompt" aria-hidden="true">›</span>
          <span className="vg-cl-label-text">{label}</span>
          <span className="vg-cl-caret" aria-hidden="true">_</span>
        </p>
      )}
    </div>
  );
}

/* نسخة مدمجة للأزرار والأشرطة الضيقة */
export function CyberLoaderMini({ size = 22 }: { size?: number }) {
  return (
    <span className="vg-cyberloader-mini" style={{ width: size, height: size }} aria-hidden="true">
      <i className="vg-clm-sweep" />
      <i className="vg-clm-core" />
    </span>
  );
}
