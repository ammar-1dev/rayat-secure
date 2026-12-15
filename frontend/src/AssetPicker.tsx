import { useEffect, useRef, useState } from "react";
import { api, uploadAsset } from "./api";
import "./studio.css";

export const assetUrl = (id?: string | null) =>
  id ? "/api/assets/" + id + "/content" : "";

export function AssetImage({
  id,
  alt = "",
  className = "studio-thumb",
}: {
  id?: string | null;
  alt?: string;
  className?: string;
}) {
  const [broken, setBroken] = useState(false);
  if (!id || broken) return null;
  return (
    <img
      src={assetUrl(id)}
      alt={alt}
      className={className}
      loading="lazy"
      onError={() => setBroken(true)}
    />
  );
}

/**
 * The single image control used everywhere in the Content Studio: lab cover, section
 * image, question image and option image. Uploads go through the existing validated
 * /api/assets/upload (WebP conversion, size/format checks, outside wwwroot).
 */
export function AssetPicker({
  value,
  onChange,
  labId,
  label = "الصورة",
  hint = "PNG / JPG / WebP — تُحوّل تلقائيًا إلى WebP وتُحفظ خارج المجلد العام.",
  disabled = false,
  compact = false,
}: {
  value?: string | null;
  onChange: (id: string | null) => void;
  labId?: string;
  label?: string;
  hint?: string;
  disabled?: boolean;
  compact?: boolean;
}) {
  const [items, setItems] = useState<any[]>([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [open, setOpen] = useState(false);
  const file = useRef<HTMLInputElement>(null);

  const load = () => {
    if (!labId) return;
    api("/assets?labId=" + labId + "&purpose=Image")
      .then((x: any) => setItems(x?.items || []))
      .catch(() => {});
  };
  useEffect(load, [labId]);

  const pick = async (f: File) => {
    if (!labId) {
      setError("أنشئ المسودة أولًا ثم ارفع الصورة من محرّر المختبر.");
      return;
    }
    setBusy(true);
    setError("");
    try {
      const a: any = await uploadAsset(f, "Image", labId);
      onChange(a.id);
      setItems((old) => [a, ...old]);
      setOpen(false);
    } catch (e: any) {
      setError(e?.message || "تعذر رفع الصورة.");
    } finally {
      setBusy(false);
      if (file.current) file.current.value = "";
    }
  };

  return (
    <div className={"asset-picker" + (compact ? " compact" : "")}>
      <div className="asset-picker-head">
        <span className="asset-picker-label">{label}</span>
        {value && !disabled && (
          <button type="button" className="link-button" onClick={() => onChange(null)}>
            إزالة الصورة
          </button>
        )}
      </div>
      <div className="asset-picker-body">
        <div className="asset-preview">
          {value ? (
            <AssetImage id={value} alt={label} className="asset-preview-img" />
          ) : (
            <span className="asset-empty">لا توجد صورة</span>
          )}
        </div>
        <div className="asset-actions">
          <input
            ref={file}
            type="file"
            accept="image/png,image/jpeg,image/webp,image/gif,image/bmp"
            hidden
            onChange={(e) => e.target.files?.[0] && pick(e.target.files[0])}
          />
          <button
            type="button"
            disabled={disabled || busy}
            onClick={() => file.current?.click()}
          >
            {busy ? "جارٍ الرفع…" : "رفع صورة من الجهاز"}
          </button>
          <button type="button" disabled={disabled || !labId} onClick={() => setOpen((x) => !x)}>
            اختر من صور المختبر
          </button>
        </div>
      </div>
      {hint && <small className="asset-hint">{hint}</small>}
      {error && <p className="asset-error" role="alert">{error}</p>}
      {open && (
        <div className="asset-gallery">
          {items.length === 0 && <p className="muted">لا توجد صور مرفوعة لهذا المختبر بعد.</p>}
          {items.map((a: any) => (
            <button
              type="button"
              key={a.id}
              className={"asset-gallery-item" + (value === a.id ? " selected" : "")}
              onClick={() => {
                onChange(a.id);
                setOpen(false);
              }}
              title={a.name}
            >
              <img src={assetUrl(a.id)} alt={a.name} loading="lazy" />
              <span>{a.name}</span>
            </button>
          ))}
        </div>
      )}
    </div>
  );
}
