/* RayatSecure 0.9c — مكوّنات إدخال احترافية بدل عناصر المتصفح الأصلية.
   لا يغيّر أي منطق رفع أو اسم حقل أو FormData: الإدخال الأصلي يبقى في DOM
   (مع name/required/accept) فوق المنطقة المرئية بشفافية كاملة. */
import { useEffect, useRef, useState, type DragEvent, type RefObject } from "react";

function fmtSize(n: number): string {
  if (!n) return "0 B";
  if (n < 1024) return n + " B";
  if (n < 1048576) return (n / 1024).toFixed(1) + " KiB";
  if (n < 1073741824) return (n / 1048576).toFixed(1) + " MiB";
  return (n / 1073741824).toFixed(2) + " GiB";
}

export function VgFileField({
  label, hint, accept, name, required, disabled, compact, resetKey,
  onChange, inputRef,
}: {
  label?: string;
  hint?: string;
  accept?: string;
  name?: string;
  required?: boolean;
  disabled?: boolean;
  compact?: boolean;
  resetKey?: string | number;
  onChange?: (file: File | null) => void;
  inputRef?: RefObject<HTMLInputElement | null>;
}) {
  const own = useRef<HTMLInputElement | null>(null);
  const ref = inputRef || own;
  const [chosen, setChosen] = useState<File | null>(null);
  const [drag, setDrag] = useState(false);
  useEffect(() => { setChosen(null); }, [resetKey]);

  const clear = () => {
    if (ref.current) ref.current.value = "";
    setChosen(null);
    onChange?.(null);
  };
  const acceptText = accept
    ? accept.split(",").slice(0, 4).map((x) => x.replace(/^\./, "").toUpperCase()).join(" · ") +
      (accept.split(",").length > 4 ? " …" : "")
    : "أي ملف";
  const onDrop = (e: DragEvent<HTMLDivElement>) => {
    e.preventDefault(); setDrag(false);
    if (disabled) return;
    const f = e.dataTransfer.files?.[0] || null;
    if (!f) return;
    try {
      const dt = new DataTransfer(); dt.items.add(f);
      if (ref.current) ref.current.files = dt.files;
    } catch { /* المتصفح قد يمنع تعيين files؛ onChange يكفي للعرض */ }
    setChosen(f); onChange?.(f);
  };

  return (
    <div className={"vg-file" + (compact ? " compact" : "")} dir="rtl">
      {label && <span className="vg-file-label">{label}</span>}
      <div
        className={"vg-file-zone" + (drag ? " drag" : "") + (disabled ? " disabled" : "")}
        onDragOver={(e) => { e.preventDefault(); if (!disabled) setDrag(true); }}
        onDragLeave={() => setDrag(false)}
        onDrop={onDrop}
      >
        <input
          ref={ref}
          className="vg-file-native"
          type="file"
          accept={accept}
          name={name}
          required={required}
          disabled={disabled}
          aria-label={label || "اختيار ملف"}
          tabIndex={disabled ? -1 : 0}
          onChange={(e) => {
            const f = e.target.files?.[0] || null;
            setChosen(f); onChange?.(f);
          }}
        />
        <span className="vg-file-art" aria-hidden="true">
          <svg viewBox="0 0 48 48">
            <path d="M24 3 L41 12 V36 L24 45 L7 36 V12 Z" fill="none" stroke="currentColor" strokeWidth="1.2" opacity=".55" />
            <path d="M24 10 L35 16 V31 L24 37 L13 31 V16 Z" fill="none" stroke="currentColor" strokeWidth=".8" opacity=".3" />
            <path d="M24 30 V17 M19 22 L24 17 L29 22" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" />
            <path d="M17 30 H31" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" />
          </svg>
        </span>
        <span className="vg-file-copy">
          <strong dir={chosen ? "ltr" : "rtl"}>{chosen ? chosen.name : "اسحب الملف هنا أو انقر للاختيار"}</strong>
          <small>{chosen ? `${fmtSize(chosen.size)} · جاهز للرفع` : (hint || `الصيغ المقبولة: ${acceptText}`)}</small>
        </span>
        <span className="vg-file-cta">{chosen ? "تغيير" : "اختيار ملف"}</span>
        {chosen && !disabled && (
          <button type="button" className="vg-file-clear" aria-label="إزالة الملف المختار"
            onClick={(e) => { e.preventDefault(); e.stopPropagation(); clear(); }}>إزالة</button>
        )}
        <i className="vg-file-bracket a" aria-hidden="true" /><i className="vg-file-bracket b" aria-hidden="true" />
      </div>
      <span className="vg-file-foot">RAYATSECURE · TRANSFER / {acceptText}</span>
    </div>
  );
}

/** شريط تقدّم تقني: شرائح، نقطة ضوء، وقراءة رقمية. يُقرأ من قيمة progress الأصلية. */
export function VgProgress({ value = 0, max = 100, label }: { value?: number; max?: number; label?: string }) {
  const pct = Math.max(0, Math.min(100, Math.round((value / (max || 1)) * 100)));
  return (
    <div className="vg-meter" role="group" aria-label={label || "نسبة الإنجاز"}>
      <div className="vg-meter-head"><span>{label || "تقدّم العملية"}</span><b dir="ltr">{pct}%</b></div>
      <div className="vg-meter-track" role="progressbar" aria-label={label || "تقدّم العملية"} aria-valuemin={0} aria-valuemax={100} aria-valuenow={pct}>
        <i style={{ width: pct + "%" }} />
        <span className="vg-meter-ticks" aria-hidden="true" />
      </div>
    </div>
  );
}
