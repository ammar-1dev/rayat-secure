/* ============================================================================
   LaserLogoLoader · الشعار وحده في منتصف الشاشة — بلا دوائر وبلا نصوص
   ----------------------------------------------------------------------------
   طبقتان فقط داخل SVG واحد:
     1) .vg-laser-base    الشعار كاملًا، خافت وثابت (خلفية مرجعية).
     2) .vg-laser-strokes ضوء يجري فوق المسارات عبر
        stroke-dasharray / stroke-dashoffset (@keyframes ll-beam) — حلقة لا نهائية.

   قرارات تصميم مثبتة (لا تُكسر):
     • لا دوران للشعار: الدوران يلفّ المربع فتخرج زواياه عن الحاوية ويظهر «مقصوصًا».
       الحركة كلها داخل المسار نفسه، فلا يتغيّر حجم العنصر ولا موضعه أبدًا.
     • viewBox مبطن (-16 -16 640 640) حتى لا يُقصّ توهّج الحدود الخارجية.
     • لا مرشحات SVG بمعرّفات useId (الرمز «:» غير صالح داخل url(#…) في SVG
       ويُسقط الرسم في بعض المتصفحات) — التوهّج عبر drop-shadow في CSS فقط.
     • variant="fullscreen" يُثبّت غلافًا زجاجيًا يغطي الشاشة عبر portal إلى
       <body>، فلا يتأثر بأي حاوية أب (margin/overflow/transform) مهما كانت.
   ============================================================================ */
import { createPortal } from "react-dom";
import "./laserloader.css";

/* المسارات الأصلية للشعار — من Brand.tsx (viewBox 0 0 608 608) */
const CHEVRON_A = [
  "M 188.5061 272.5061 L 376.0000 85.0122 L 563.4939 272.5061 L 604.5061 231.4939 L 376.0000 2.9878 L 147.4939 231.4939 Z",
  "M 3.4939 376.5061 L 232.0000 605.0122 L 460.5061 376.5061 L 419.4939 335.4939 L 232.0000 522.9878 L 44.5061 335.4939 Z",
];
const CHEVRON_B = [
  "M 335.4939 188.5061 L 522.9878 376.0000 L 335.4939 563.4939 L 376.5061 604.5061 L 605.0122 376.0000 L 376.5061 147.4939 Z",
  "M 231.4939 3.4939 L 2.9878 232.0000 L 231.4939 460.5061 L 272.5061 419.4939 L 85.0122 232.0000 L 272.5061 44.5061 Z",
];
const ALL = [...CHEVRON_A, ...CHEVRON_B];

type Props = {
  size?: number;
  /** للتوافق مع نداءات قائمة فقط — لا يُعرض أي نص إطلاقًا */
  label?: string;
  /** inline: متمركز داخل مساحته · fullscreen: غلاف زجاجي يغطي الشاشة */
  variant?: "inline" | "fullscreen";
};

function Mark({ size }: { size: number }) {
  return (
    <svg
      className="vg-laser-mark"
      viewBox="-16 -16 640 640"
      width={size}
      height={size}
      fill="none"
      preserveAspectRatio="xMidYMid meet"
      overflow="visible"
      aria-hidden="true"
      focusable="false"
    >
      {/* الطبقة 1 — الشعار الخافت الثابت في الخلفية */}
      <g className="vg-laser-base">
        {ALL.map((d, i) => (
          <path key={"b" + i} d={d} />
        ))}
      </g>

      {/* الطبقة 2 — الضوء المتجول (مقطع مضيء يجري على كل مسار) */}
      <g className="vg-laser-strokes">
        {ALL.map((d, i) => (
          <path key={"s" + i} d={d} pathLength={1} className="vg-laser-stroke" />
        ))}
      </g>
    </svg>
  );
}

export function LaserLogoLoader({ size = 160, variant = "inline" }: Props) {
  const vars = { ["--ll-size" as string]: `${size}px` };

  /* غلاف ملء الشاشة: portal إلى body حتى لا يحبسه أي أب بـ margin/overflow */
  if (variant === "fullscreen") {
    return createPortal(
      <div
        className="vg-loader-overlay"
        style={vars}
        role="status"
        aria-live="polite"
        aria-busy="true"
        aria-label="جارٍ التحميل"
      >
        <div className="vg-loader-center">
          <Mark size={size} />
        </div>
      </div>,
      document.body,
    );
  }

  /* داخل الصفحة: متمركز تمامًا داخل مساحته */
  return (
    <div
      className="vg-laser"
      style={vars}
      role="status"
      aria-live="polite"
      aria-busy="true"
      aria-label="جارٍ التحميل"
    >
      <Mark size={size} />
    </div>
  );
}
