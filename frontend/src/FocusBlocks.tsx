import { useEffect, useId, useState } from "react";
import {VgProgress} from './VgControls';
import {
  Check,
  ChevronDown,
  ChevronLeft,
  ChevronRight,
  Lightbulb,
  AlertTriangle,
  BookOpen,
  Layers,
  ListChecks,
  Route,
  Eye,
  Plus,
  Trash2,
  ArrowUp,
  ArrowDown,
  LoaderCircle,
  ArrowUpRight,
} from "lucide-react";
import { RichEditor, RichText } from "./RichText";
import { Field } from "./ui";
import "./focus-blocks.css";
export const focusKinds: Record<
  string,
  { label: string; hint: string; icon: typeof Check }
> = {
  Checklist: {
    label: "قائمة مراجعة",
    hint: "نقاط يحدد الطالب ما راجعه منها",
    icon: ListChecks,
  },
  Steps: {
    label: "خطوات متتابعة",
    hint: "إجراء عملي، خطوة واضحة في كل مرة",
    icon: Route,
  },
  Reveal: {
    label: "بطاقات التفكير",
    hint: "سؤال للتأمل ثم إظهار التفسير",
    icon: Eye,
  },
  Accordion: {
    label: "تفاصيل قابلة للطي",
    hint: "عناوين مختصرة وتفاصيل عند الحاجة",
    icon: Layers,
  },
  Callout: {
    label: "مثال / تنبيه / خلاصة",
    hint: "إبراز فكرة مهمة داخل مسار الشرح",
    icon: Lightbulb,
  },
};
export const isFocus = (kind: string) => Object.hasOwn(focusKinds, kind);
export const makeFocusItem = (n = 1) => ({
  id: crypto.randomUUID(),
  title: "النقطة " + n,
  titleEn: "",
  text: "",
  textEn: "",
});
export function focusDefaults(kind: string) {
  return isFocus(kind)
    ? {
        title: focusKinds[kind].label,
        focusItems:
          kind === "Callout" ? [] : [makeFocusItem(1), makeFocusItem(2)],
        tone: "Note",
      }
    : {};
}
type State = { checked: string[]; opened: string[]; step: number };
// Self-review UI state only. No grade, answer or student name is stored here.
// A run/block-scoped session key survives refresh in this tab; previews/review have no key.
function readState(key: string | undefined, ids: string[]): State {
  let x: any = {};
  if (key)
    try {
      x = JSON.parse(sessionStorage.getItem("rayat-focus:" + key) || "{}");
    } catch {}
  return {
    checked: Array.isArray(x.checked)
      ? x.checked.filter((id: any) => ids.includes(id))
      : [],
    opened: Array.isArray(x.opened)
      ? x.opened.filter((id: any) => ids.includes(id))
      : [],
    step: Number.isInteger(x.step)
      ? Math.max(0, Math.min(ids.length - 1, x.step))
      : 0,
  };
}
export function FocusBlock({
  block: b,
  sessionKey,
  continuous = false,
  reviewedIds, onReviewItem, locked=false, pendingItemId, saveErrorItemId,
}: {
  block: any;
  sessionKey?: string;
  continuous?: boolean;
  reviewedIds?:string[];onReviewItem?:(id:string,active:boolean)=>void;locked?:boolean;
  /* 17.4.53 — حالة حفظ الخطوة الجارية: يُظهر دوّارًا داخل المربع بدل «التجمد» */
  pendingItemId?: string | null;
  saveErrorItemId?: string | null;
}) {
  const items = b.focusItems || [],
    ids = items.map((i: any) => i.id),
    uid = useId(),
    [state, setState] = useState<State>(() => readState(sessionKey, ids));
  useEffect(() => {
    if (sessionKey)
      try {
        sessionStorage.setItem(
          "rayat-focus:" + sessionKey,
          JSON.stringify(state),
        );
      } catch {}
  }, [sessionKey, state]);
  const checked = (reviewedIds||state.checked).filter((id) => ids.includes(id)),
    current = Math.max(0, Math.min(state.step, items.length - 1));
  const toggle = (field: "checked" | "opened", id: string) =>
    setState((s) => ({
      ...s,
      [field]: s[field].includes(id)
        ? s[field].filter((v) => v !== id)
        : [...s[field], id],
    }));
  const meta = focusKinds[b.kind];
  if (!meta) return null;
  const Icon = meta.icon;
  const tone = (
    {
      Note: { name: "فكرة مهمة", icon: Lightbulb },
      Example: { name: "مثال تطبيقي", icon: BookOpen },
      Warning: { name: "انتبه", icon: AlertTriangle },
      Summary: { name: "الخلاصة", icon: ListChecks },
    } as any
  )[b.tone] || { name: "فكرة مهمة", icon: Lightbulb };
  const ToneIcon = tone.icon;
  return (
    <section
      className={
        "focus-widget focus-" +
        b.kind.toLowerCase() +
        " tone-" +
        (b.tone || "Note")
      }
      dir="rtl"
      aria-label={b.title || meta.label}
    >
      <header className="focus-heading">
        <span className="focus-symbol">
          <Icon size={21} />
        </span>
        <div>
          <span className="focus-eyebrow">
            {b.kind === "Callout" ? tone.name : "تفاعل مع الشرح"}
          </span>
          <h4>{b.title || meta.label}</h4>
        </div>
        {b.kind === "Checklist" && (
          <span className="focus-count" aria-live="polite">
            {checked.length} من {items.length}
          </span>
        )}
      </header>
      {b.text && b.kind !== "Callout" && (
        <div className="focus-intro">
          <RichText value={b.text} />
        </div>
      )}
      {b.kind === "Checklist" && (
        <>
          <VgProgress label="نقاط المراجعة الذاتية" value={checked.length} max={Math.max(items.length, 1)} />
          <ul className="focus-check-list">
            {items.map((item: any) => {
              const done = checked.includes(item.id);
              return (
                <li key={item.id} className={done ? "is-checked" : ""} data-review-item-id={item.id} tabIndex={-1}>
                  <label>
                    <input
                      type="checkbox"
                      checked={done}
                      disabled={locked}
                      onChange={() => onReviewItem ? onReviewItem(item.id,!checked.includes(item.id)) : toggle("checked", item.id)}
                    />
                    <span className="focus-check-icon" aria-hidden="true">
                      {done && <Check size={14} />}
                    </span>
                    <span className="focus-label">{item.title}</span>
                  </label>
                  {item.text && (
                    <div className="focus-item-note">
                      <RichText value={item.text} />
                    </div>
                  )}
                </li>
              );
            })}
          </ul>
          <footer>
            علامات مراجعة ذاتية، وليست إثبات فهم أو نقاطًا.{" "}
            {onReviewItem?"تُحفظ إقرارات المراجعة على الخادم. يتطلب إكمال الجزء حفظ قراءة القسم أيضًا.":sessionKey?"تُحفظ حالة العرض في علامة التبويب الحالية فقط.":"معاينة مؤقتة لا تغيّر نتائج الطالب."}
          </footer>
        </>
      )}
      {b.kind === "Steps" && continuous && (
        <div className="cyber-steps">
          <div className="cyber-steps-head">
            <span className="cyber-steps-title"><Route size={15} aria-hidden="true"/> خطوات التنفيذ</span>
            <span className="cyber-steps-count" aria-live="polite">
              <bdi dir="ltr">{checked.length} / {items.length}</bdi>
            </span>
          </div>
          <VgProgress label="تقدّم الخطوات" value={checked.length} max={Math.max(items.length, 1)}/>
          <ol className="cyber-steps-list focus-continuous-steps" data-steps-layout="cyber">
            {items.map((item: any, i: number) => {
              const done = checked.includes(item.id);
              const pending = pendingItemId === item.id;
              const failed = saveErrorItemId === item.id;
              return (
                <li
                  key={item.id}
                  data-review-item-id={item.id}
                  tabIndex={-1}
                  className={'cyber-step' + (done ? ' is-done' : '') + (pending ? ' is-pending' : '') + (failed ? ' has-error' : '')}
                >
                  {/* العمود الأيمن: الشارة الدائرية + الخط النازل */}
                  <div className="cyber-step-rail" aria-hidden="true">
                    <span className="cyber-step-num focus-step-number">{done ? <Check size={15} strokeWidth={3}/> : i + 1}</span>
                    {i < items.length - 1 && <i className={'cyber-step-line' + (done ? ' is-filled' : '')}/>}
                  </div>
                  <div className="cyber-step-body">
                    <div className="cyber-step-top">
                      <h4 className="cyber-step-title">{item.title}</h4>
                      <label className={'cyber-check step-read-confirm' + (pending ? ' is-pending' : '') + (done ? ' is-done' : '')} title={done ? 'إلغاء الإقرار' : 'إقرار الاطلاع'}>
                        <input type="checkbox" checked={done} disabled={locked || pending}
                          onChange={e => onReviewItem ? onReviewItem(item.id, e.target.checked) : toggle('checked', item.id)}/>
                        <span className="cyber-check-box">
                          {pending ? <LoaderCircle className="cyber-spin" size={14} aria-hidden="true"/>
                            : done ? <Check size={13} strokeWidth={3.2} aria-hidden="true"/> : null}
                        </span>
                        <span className="cyber-check-text">{pending ? 'جارٍ الحفظ…' : 'اطلعت على هذه الخطوة'}</span>
                      </label>
                    </div>
                    <div className="cyber-step-text"><RichText value={item.text || 'لم يُضف وصف لهذه الخطوة.'}/></div>
                    <div className="cyber-step-foot">
                      <button type="button" className="cyber-step-link"
                        aria-label={'الانتقال إلى موضع الخطوة ' + (i + 1)}
                        onClick={() => document.getElementById('lx-block-' + item.id)?.scrollIntoView({block: 'center', behavior: 'smooth'})}>
                        اطلع على هذه الخطوة <ArrowUpRight size={13} aria-hidden="true"/>
                      </button>
                      {failed && <span className="cyber-step-fail" role="alert">تعذر الحفظ — أعد المحاولة</span>}
                    </div>
                  </div>
                </li>
              );
            })}
          </ol>
        </div>
      )}
      {b.kind === "Steps" && !continuous && (
        <>
          <div className="focus-steps-nav" aria-label="خطوات الشرح">
            {items.map((item: any, i: number) => (
              <button
                type="button"
                key={item.id}
                aria-current={current === i ? "step" : undefined}
                aria-label={"الخطوة " + (i + 1) + ": " + item.title}
                onClick={() => setState((s) => ({ ...s, step: i }))}
              >
                <span>{i + 1}</span>
                <b>{item.title}</b>
              </button>
            ))}
          </div>
          {items[current] && (
            <div className="focus-step-body" key={items[current].id}>
              <span className="focus-eyebrow">
                الخطوة {current + 1} / {items.length}
              </span>
              <h4>{items[current].title}</h4>
              <RichText
                value={items[current].text || "لم يُضف وصف لهذه الخطوة."}
              />
            </div>
          )}
          <div className="focus-step-actions">
            <button
              type="button"
              disabled={current === 0}
              onClick={() => setState((s) => ({ ...s, step: current - 1 }))}
            >
              <ChevronRight size={16} /> الخطوة السابقة
            </button>
            <button
              type="button"
              disabled={current >= items.length - 1}
              onClick={() => setState((s) => ({ ...s, step: current + 1 }))}
            >
              الخطوة التالية <ChevronLeft size={16} />
            </button>
          </div>
        </>
      )}
      {(b.kind === "Reveal" || b.kind === "Accordion") && (
        <div
          className={
            b.kind === "Reveal" ? "focus-reveal-grid" : "focus-accordion-list"
          }
        >
          {items.map((item: any, i: number) => {
            const open = state.opened.includes(item.id);
            return (
              <article
                className={"focus-disclosure " + (open ? "is-open" : "")}
                data-review-item-id={item.id}
                tabIndex={-1}
                key={item.id}
              >
                <button
                  type="button"
                  aria-expanded={open}
                  aria-controls={uid + "-" + i}
                  disabled={locked}
                  onClick={() => {toggle("opened", item.id);if(!open&&!reviewedIds?.includes(item.id))onReviewItem?.(item.id,true)}}
                >
                  <span className="focus-item-number">
                    {String(i + 1).padStart(2, "0")}
                  </span>
                  <span>
                    <strong>{item.title}</strong>
                    {b.kind === "Reveal" && (
                      <small>
                        {open ? "إخفاء التفسير" : reviewedIds?.includes(item.id) ? "تم الاطلاع · أظهر التفسير" : "فكّر أولًا، ثم أظهر التفسير"}
                      </small>
                    )}
                  </span>
                  <ChevronDown size={18} />
                </button>
                <div
                  id={uid + "-" + i}
                  hidden={!open}
                  className="focus-disclosure-body"
                >
                  <RichText value={item.text || "أضف التفسير من المحرر."} />
                </div>
              </article>
            );
          })}
        </div>
      )}
      {b.kind === "Callout" && (
        <div className="focus-callout-body">
          <ToneIcon size={23} />
          <RichText value={b.text || "أضف المثال أو التنبيه أو الخلاصة هنا."} />
        </div>
      )}
    </section>
  );
}
export function FocusEditor({ block: b, edit, disabled = false }: any) {
  const items = b.focusItems || [];
  const move = (i: number, d: number) =>
    edit((x: any) => {
      if (i + d >= 0 && i + d < x.focusItems.length)
        [x.focusItems[i], x.focusItems[i + d]] = [
          x.focusItems[i + d],
          x.focusItems[i],
        ];
    });
  return (
    <div className="focus-editor">
      <p className="focus-editor-help">
        {focusKinds[b.kind]?.hint}. أداة شرح دون نقاط. في عرض الطالب، يلزم تحديد نقاط المراجعة والخطوات وفتح التفسيرات، ثم حفظ إقرار قراءة القسم.
      </p>
      {b.kind === "Callout" && (
        <Field label="طابع الصندوق">
          <select
            disabled={disabled}
            value={b.tone || "Note"}
            onChange={(e) => edit((x: any) => (x.tone = e.target.value))}
          >
            <option value="Note">فكرة مهمة</option>
            <option value="Example">مثال تطبيقي</option>
            <option value="Warning">تنبيه / خطأ شائع</option>
            <option value="Summary">خلاصة</option>
          </select>
        </Field>
      )}
      <Field
        label={
          b.kind === "Callout" ? "محتوى الصندوق" : "مقدمة قصيرة — اختيارية"
        }
      >
        <RichEditor
          disabled={disabled}
          label="نص عنصر التركيز"
          value={b.text || ""}
          onChange={(v) => edit((x: any) => (x.text = v))}
        />
      </Field>
      {b.kind !== "Callout" && (
        <>
          <div className="section-title">
            <h4>النقاط والتفاصيل ({items.length}/20)</h4>
            <button
              type="button"
              disabled={disabled || items.length >= 20}
              onClick={() =>
                edit((x: any) =>
                  (x.focusItems ??= []).push(makeFocusItem(items.length + 1)),
                )
              }
            >
              <Plus size={15} /> إضافة نقطة
            </button>
          </div>
          {items.map((item: any, i: number) => (
            <div className="focus-item-editor" key={item.id}>
              <div className="focus-item-tools">
                <b>النقطة {i + 1}</b>
                <button
                  type="button"
                  aria-label={"رفع النقطة " + (i + 1)}
                  disabled={disabled || i === 0}
                  onClick={() => move(i, -1)}
                >
                  <ArrowUp size={14} />
                </button>
                <button
                  type="button"
                  aria-label={"خفض النقطة " + (i + 1)}
                  disabled={disabled || i === items.length - 1}
                  onClick={() => move(i, 1)}
                >
                  <ArrowDown size={14} />
                </button>
                <button
                  type="button"
                  className="danger-text"
                  aria-label={"حذف النقطة " + (i + 1)}
                  disabled={disabled}
                  onClick={() => {
                    if (confirm("حذف هذه النقطة وتفاصيلها من المسودة؟"))
                      edit((x: any) => x.focusItems.splice(i, 1));
                  }}
                >
                  <Trash2 size={14} />
                </button>
              </div>
              <Field label={"عنوان النقطة " + (i + 1)}>
                <input
                  disabled={disabled}
                  maxLength={400}
                  value={item.title}
                  onChange={(e) =>
                    edit((x: any) => {
                      const n = x.focusItems.find((v: any) => v.id === item.id);
                      if (n) n.title = e.target.value;
                    })
                  }
                />
              </Field>
              <details open={b.kind !== "Checklist"}>
                <summary>
                  {b.kind === "Checklist"
                    ? "تفصيل اختياري للنقطة"
                    : "التفسير / محتوى الخطوة"}
                </summary>
                <RichEditor
                  disabled={disabled}
                  label={"تفصيل النقطة " + (i + 1)}
                  value={item.text || ""}
                  onChange={(v) =>
                    edit((x: any) => {
                      const n = x.focusItems.find((n: any) => n.id === item.id);
                      if (n) n.text = v;
                    })
                  }
                />
              </details>
              <details className="focus-item-translation">
                <summary>النص الإنجليزي الاختياري لهذه النقطة — يتبدّل مع القسم كله</summary>
                <Field label={"English title — point " + (i + 1)}><input dir="ltr" disabled={disabled} maxLength={400} value={item.titleEn||''} onChange={e=>edit((x:any)=>{const n=x.focusItems.find((v:any)=>v.id===item.id);if(n)n.titleEn=e.target.value})}/></Field>
                <div dir="ltr"><RichEditor disabled={disabled} label={"English detail — point " + (i + 1)} value={item.textEn||''} onChange={value=>edit((x:any)=>{const n=x.focusItems.find((v:any)=>v.id===item.id);if(n)n.textEn=value})}/></div>
              </details>
            </div>
          ))}
        </>
      )}
    </div>
  );
}
