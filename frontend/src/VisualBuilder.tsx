import {SimulationActivityEditor,PracticalSectionEditor} from "./SimulationEditor";
import {SimulationLauncher} from "./SimulationWorkspace";
import {defaultSimulation,defaultTrainingSimulation} from "./simulation";
import {
  FocusBlock,
  FocusEditor,
  focusKinds,
  isFocus,
  focusDefaults,
} from "./FocusBlocks";
import "./visual-builder.css";
import { useState } from "react";
import {
  GripVertical,
  Plus,
  ChevronUp,
  ChevronDown,
  Settings,
  Trash2,
} from "lucide-react";
import { RichText, RichEditor } from "./RichText";
import { AssetPicker, RichSectionEditor } from "./RichBuilder";
import { CheckpointEditor } from "./CheckpointEditor";
import { ClarificationEditor } from "./Experience";
import { SectionBudget } from "./PointBudget";
import { Field } from "./ui";
const kinds: Record<string, string> = {
  Text: "نص",
  Image: "صورة",
  Video: "فيديو",
  Simulation: "محاكاة / تطبيق",
  ...Object.fromEntries(
    Object.entries(focusKinds).map(([k, v]) => [k, v.label]),
  ),
};
const newQuestion = () => ({
  id: crypto.randomUUID(),
  text: "سؤال جديد",
  type: "SingleChoice",
  weight: 1,
  guidance: "",
  options: [
    { id: crypto.randomUUID(), text: "الخيار الأول", correct: true },
    { id: crypto.randomUUID(), text: "الخيار الثاني", correct: false },
  ],
});
function InlineText({ value, onChange, label, disabled }: any) {
  const [editing, setEditing] = useState(!value);
  return (
    <div className="canvas-inline-text">
      {editing && !disabled ? (
        <>
          <RichEditor value={value} onChange={onChange} label={label} />
          <button type="button" onClick={() => setEditing(false)}>
            عرض النص بتنسيق الطالب
          </button>
        </>
      ) : (
        <>
          <div
            className="canvas-reading"
            onClickCapture={(e) => {
              if ((e.target as HTMLElement).closest("a")) {
                e.preventDefault();
                e.stopPropagation();
              }
            }}
            onDoubleClick={() => !disabled && setEditing(true)}
          >
            <RichText value={value || "أضف النص هنا؛ سيظهر في هذا الموضع."} />
          </div>
          <button
            type="button"
            className="canvas-edit"
            disabled={disabled}
            onClick={() => setEditing(true)}
          >
            تحرير {label}
          </button>
        </>
      )}
    </div>
  );
}
export function VisualSectionEditor({
  labId,
  s,
  edit,
  exam,
  disabled,
  isFinal,
  onAdvanced,
  onMove,
  onDelete,
}: any) {
  const [active, setActive] = useState(s.blocks?.[0]?.id || ""),
    [all, setAll] = useState(false),
    [palette, setPalette] = useState(false),
    [editingFocus, setEditingFocus] = useState(""),
    [showInspector, setShowInspector] = useState(false),
    [inspector, setInspector] = useState("section"),
    [drag, setDrag] = useState<{ id?: string; kind?: string } | null>(null);
  const blocks = s.blocks || [],
    chosen = blocks.find((b: any) => b.id === active) || blocks[0],
    index = blocks.findIndex((b: any) => b.id === chosen?.id);
  const change = (fn: (s: any) => void) => {
    if (!disabled) edit(fn);
  };
  function add(kind: string, at = blocks.length) {
    if (disabled) return;
    const id = crypto.randomUUID();
    change((x: any) =>
      (x.blocks ??= []).splice(at, 0, {
        id,
        kind,
        title: "",
        text: "",
        points: 0,
        checkpoints: [],
        durationSeconds: 0,
        ...focusDefaults(kind),
        ...(kind==='Simulation'?{simulation:defaultTrainingSimulation()}:{}),
      }),
    );
    setActive(id);
    setInspector(id);
    setPalette(false);
    if (isFocus(kind)) setEditingFocus(id);
  }
  function move(id: string, at: number) {
    if (disabled) return;
    change((x: any) => {
      const from = x.blocks.findIndex((b: any) => b.id === id);
      if (from < 0) return;
      const [b] = x.blocks.splice(from, 1);
      x.blocks.splice(Math.max(0, Math.min(at, x.blocks.length)), 0, b);
    });
    setActive(id);
  }
  const drop = (at: number) => {
    if (drag?.kind) add(drag.kind, at);
    else if (drag?.id) move(drag.id, at);
    setDrag(null);
  };
  const blockEdit = (id: string, fn: (b: any) => void) =>
    change((x: any) => {
      const b = x.blocks.find((b: any) => b.id === id);
      if (b) fn(b);
    });
  const selectedBlock = blocks.find((b: any) => b.id === inspector);
  return (
    <div
      className={
        "visual-authoring " +
        (showInspector ? "inspector-open" : "inspector-closed")
      }
    >
      <div className="visual-toolbar">
        <button
          type="button"
          onClick={() => setShowInspector((v) => !v)}
          aria-expanded={showInspector}
        >
          <Settings size={16} />
          {showInspector ? "إغلاق لوحة الإعدادات" : "إعدادات القسم والعناصر"}
        </button>
        <span className="eyebrow">التحرير داخل صفحة الدرس</span>
        <small>مواضع حقيقية للنص والوسائط · لا تُسجّل نقاط أو تقدم هنا</small>
      </div>
      <div className="visual-layout">
        <div className="visual-canvas">
          <div className="section-title">
            <input
              className="canvas-title"
              aria-label="عنوان القسم"
              value={s.title}
              onChange={(e) => change((x) => (x.title = e.target.value))}
            />
            <span className="badge">{s.points} نقطة</span>
          </div>
          <div className="canvas-location">
            أولًا: مقدمة القسم / تعليماته — تظهر قبل كتل المحتوى
          </div>
          <InlineText
            key={s.id + "intro"}
            value={s.content}
            label="مقدمة القسم"
            disabled={disabled}
            onChange={(v: string) => change((x) => (x.content = v))}
          />
          {s.type === "Explanation" && (
            <div className="rich-lesson">
              <div className="canvas-location">
                يعرض الطالب الشرح كاملًا تحت بعضه بهذا الترتيب. يمكنك هنا التركيز على عنصر للتحرير، أو فتح التسلسل كاملًا.
              </div>
              <div
                className="canvas-step-list"
                aria-label="ترتيب عناصر المحتوى"
              >
                {blocks.map((b: any, i: number) => (
                  <button
                    type="button"
                    className={chosen?.id === b.id ? "selected" : ""}
                    key={b.id}
                    draggable={!disabled}
                    onDragStart={(e) => {
                      e.dataTransfer.effectAllowed = "move";
                      e.dataTransfer.setData("text/plain", b.id);
                      setDrag({ id: b.id });
                    }}
                    onDragEnd={() => setDrag(null)}
                    onDragOver={(e) => {
                      if (drag) e.preventDefault();
                    }}
                    onDrop={(e) => {
                      if (drag) {
                        e.preventDefault();
                        drop(i);
                      }
                    }}
                    onClick={() => {
                      setActive(b.id);
                      setInspector(b.id);
                      setShowInspector(true);
                    }}
                  >
                    <GripVertical size={13} />
                    {i + 1}. {b.title || kinds[b.kind]}
                  </button>
                ))}
              </div>
              <div className="content-stepper">
                <span>
                  {blocks.length
                    ? `المحتوى ${index + 1} من ${blocks.length}`
                    : "أضف أول عنصر للمحتوى"}
                </span>
                <button type="button" onClick={() => setAll((x) => !x)}>
                  {all ? "التركيز على عنصر للتحرير" : "عرض التسلسل كاملًا للتحرير"}
                </button>
              </div>
              {(all ? blocks : chosen ? [chosen] : []).map((b: any) => {
                const i = blocks.findIndex((x: any) => x.id === b.id);
                return (
                  <section
                    className={
                      "learning-block canvas-block " +
                      (inspector === b.id ? "is-selected" : "")
                    }
                    key={b.id}
                    data-block-id={b.id}
                    onDragOver={(e) => {
                      if (drag) e.preventDefault();
                    }}
                    onDrop={(e) => {
                      if (drag) {
                        e.preventDefault();
                        drop(i);
                      }
                    }}
                  >
                    <div className="canvas-block-tools">
                      <span>
                        {i + 1} · {kinds[b.kind]}
                      </span>
                      <button
                        type="button"
                        className="icon"
                        aria-label={"سحب العنصر " + (i + 1)}
                        draggable={!disabled}
                        onDragStart={(e) => {
                          e.dataTransfer.effectAllowed = "move";
                          e.dataTransfer.setData("text/plain", b.id);
                          setDrag({ id: b.id });
                        }}
                        onDragEnd={() => setDrag(null)}
                      >
                        <GripVertical size={16} />
                      </button>
                      <button
                        type="button"
                        aria-label={"رفع العنصر " + (i + 1)}
                        disabled={disabled || i === 0}
                        onClick={() => move(b.id, i - 1)}
                      >
                        <ChevronUp size={15} />
                      </button>
                      <button
                        type="button"
                        aria-label={"خفض العنصر " + (i + 1)}
                        disabled={disabled || i === blocks.length - 1}
                        onClick={() => move(b.id, i + 1)}
                      >
                        <ChevronDown size={15} />
                      </button>
                      <button
                        type="button"
                        onClick={() => {
                          setInspector(b.id);
                          setShowInspector(true);
                          setActive(b.id);
                        }}
                      >
                        <Settings size={14} /> إعدادات العنصر
                      </button>
                      <button
                        type="button"
                        className="icon danger-text"
                        aria-label={"حذف العنصر " + (i + 1)}
                        onClick={() => {
                          if (confirm("حذف هذا العنصر وأسئلته؟"))
                            change((x) => x.blocks.splice(i, 1));
                        }}
                      >
                        <Trash2 size={15} />
                      </button>
                    </div>
                    <div className="section-title">
                      <input
                        className="canvas-block-title"
                        aria-label={"عنوان العنصر " + (i + 1)}
                        placeholder={kinds[b.kind]}
                        value={b.title}
                        onChange={(e) =>
                          blockEdit(b.id, (x) => (x.title = e.target.value))
                        }
                      />
                      <span className="badge">
                        {isFocus(b.kind) ? "دون نقاط" : b.points + " نقطة"}
                      </span>
                    </div>
                    {b.kind === "Simulation" ? <SimulationActivityEditor value={b.simulation} labId={labId} disabled={disabled} onChange={(v:any)=>blockEdit(b.id,x=>x.simulation=v)}/> : isFocus(b.kind) ? (
                      <>
                        <FocusBlock
                          key={b.id + JSON.stringify(b.focusItems)}
                          block={b}
                          continuous
                        />
                        <button
                          type="button"
                          className="focus-edit-toggle"
                          disabled={disabled}
                          aria-expanded={editingFocus === b.id}
                          onClick={() =>
                            setEditingFocus((v) => (v === b.id ? "" : b.id))
                          }
                        >
                          {editingFocus === b.id
                            ? "إغلاق تحرير العنصر"
                            : "تحرير نقاط العنصر وتفاصيله"}
                        </button>
                        {editingFocus === b.id && (
                          <FocusEditor
                            block={b}
                            disabled={disabled}
                            edit={(fn: any) => blockEdit(b.id, fn)}
                          />
                        )}
                      </>
                    ) : b.kind === "Text" ? (
                      <InlineText
                        value={b.text}
                        label={"نص العنصر " + (i + 1)}
                        disabled={disabled}
                        onChange={(v: string) =>
                          blockEdit(b.id, (x) => (x.text = v))
                        }
                      />
                    ) : b.assetId ? (
                      <>
                        {b.kind === "Image" ? (
                          <img
                            className="lesson-image"
                            alt={b.title || "صورة تعليمية"}
                            src={"/api/assets/" + b.assetId + "/content"}
                          />
                        ) : (
                          <video
                            className="asset-preview"
                            controls
                            preload="metadata"
                            src={"/api/assets/" + b.assetId + "/content"}
                          />
                        )}
                        <button
                          type="button"
                          onClick={() => {
                            setInspector(b.id);
                            setShowInspector(true);
                          }}
                        >
                          تغيير {kinds[b.kind]} / إعدادها
                        </button>
                      </>
                    ) : (
                      <div className="canvas-media-placeholder">
                        <strong>{kinds[b.kind]} في هذا الموضع</strong>
                        <AssetPicker
                          purpose={b.kind}
                          labId={labId}
                          onSelect={(a) =>
                            blockEdit(b.id, (x) => {
                              x.assetId = a.id;
                              x.durationSeconds = a.durationSeconds;
                            })
                          }
                        />
                      </div>
                    )}
                    {b.kind === "Video" && <>
                      <Field label="نسبة المشاهدة المطلوبة للفيديو" hint="من1إلى100%. لا يمكن نشر سؤال إلزامي بعد هذا الحد؛ انقل السؤال أو ارفع النسبة."><input type="number" min={1} max={100} step={1} required disabled={disabled} value={b.requiredWatchPercent??100} onChange={e=>blockEdit(b.id,x=>x.requiredWatchPercent=Number(e.target.value))}/></Field>
                      {(b.checkpoints||[]).some((cp:any)=>cp.seconds>(b.durationSeconds||0)*(b.requiredWatchPercent??100)/100)&&<p className="error" role="alert">يوجد سؤال بعد نسبة المشاهدة المحددة. يُمنع نشر المختبر قبل نقل السؤال أو رفع النسبة.</p>}
                      <p className="notice">معاينة وسائط بلا تسجيل مشاهدة. أسئلة الفيديو: {b.checkpoints?.length||0} · المطلوب {b.requiredWatchPercent??100}%. تُضبط الأسئلة من إعدادات العنصر. اختبر التوقف والتحقق الزمني بتشغيل طالب اصطناعي معتمد؛ معاينة المؤلف لا تسجل مشاهدة.</p>
                    </>}
                    <div className="canvas-student-control">
                      <span>
                        موضع زر الطالب:{" "}
                        {b.kind === "Video"
                          ? "إكمال المشاهدة"
                          : b.kind === "Simulation" ? "فتح التطبيق والتحقق من إنجازه خادميًا" : "حفظ قراءة القسم بعد استيفاء جميع العناصر"}
                      </span>
                      <small>غير منفذ في المحرر؛ لا تُحتسب أي نقاط.</small>
                    </div>
                  </section>
                );
              })}
              <div
                className="canvas-add"
                onDragOver={(e) => {
                  if (drag) e.preventDefault();
                }}
                onDrop={(e) => {
                  if (drag) {
                    e.preventDefault();
                    drop(blocks.length);
                  }
                }}
              >
                <button
                  type="button"
                  className="palette-trigger"
                  aria-expanded={palette}
                  onClick={() => setPalette((v) => !v)}
                >
                  <Plus size={18} /> إضافة عنصر إلى الشرح{" "}
                  <small>بعد العنصر المحدد</small>
                </button>
                {palette && (
                  <>
                    <div className="actions">
                      {Object.entries(kinds).map(([kind, label]) => (
                        <button
                          type="button"
                          key={kind}
                          draggable={!disabled}
                          onDragStart={(e) => {
                            e.dataTransfer.setData("text/plain", kind);
                            setDrag({ kind });
                          }}
                          onDragEnd={() => setDrag(null)}
                          onClick={() => add(kind, index < 0 ? 0 : index + 1)}
                        >
                          <Plus size={15} />
                          <span>
                            <b>{label}</b>
                            <small>
                              {focusKinds[kind]?.hint ||
                                (
                                  {
                                    Text: "شرح منسق وروابط",
                                    Image: "صورة في موضعها",
                                    Video: "فيديو وأسئلة توقف",
                                    Simulation: "بيئة وتطبيق مستقلان داخل الدرس",
                                  } as any
                                )[kind]}
                            </small>
                          </span>
                        </button>
                      ))}
                    </div>
                    <small>
                      اسحب ترتيب العناصر من الشريط أو المقبض. أزرار أعلى/أسفل
                      متاحة للوحة المفاتيح واللمس.
                    </small>
                  </>
                )}
              </div>
              {!all && blocks.length > 1 && (
                <div className="actions">
                  <button
                    type="button"
                    disabled={index <= 0}
                    onClick={() => setActive(blocks[index - 1].id)}
                  >
                    المحتوى السابق
                  </button>
                  <button
                    type="button"
                    disabled={index >= blocks.length - 1}
                    onClick={() => setActive(blocks[index + 1].id)}
                  >
                    المحتوى التالي
                  </button>
                </div>
              )}
            </div>
          )}
          {s.type === "Task" && (
            <section className="canvas-task">
              <div className="task-zip-card">
                <h3>{s.taskMode === "ManagedEnvironment" ? "موضع البيئة وأسئلة التمرين المخصص" : "موضع بطاقة المهمة للطالب"}</h3>
                <span className="link-card">
                  <strong>{s.taskMode === "ManagedEnvironment" ? "الهدف المخصص للطالب" : s.taskMode === "Static" ? "تعليمات المهمة" : "اضغط هنا"}</strong>
                  <small>
                    {s.taskMode === "ManagedEnvironment"
                      ? "تظهر البيئة المخصصة وأسئلتها بعد بدء جلسة الطالب؛ هذه ليست مهمة تنزيل ملف"
                      : s.taskMode === "Static"
                        ? "تعليمات وفلاغات عادية؛ الملفات المرفقة اختيارية"
                        : s.taskMode === "LinkPool"
                          ? "فتح رابط المهمة المخصص"
                          : "تنزيل ملف المهمة المخصص"}
                  </small>
                </span>
                <p>
                  نموذج موضع فقط؛ لا نخصص هدفًا أو ملفًا ولا نعرض قيمة فلاغ من المحرر.
                </p>
              </div>
              <RichSectionEditor
                showSummary={false}
                labId={labId}
                s={s}
                edit={change}
                exam={exam}
                disabled={disabled}
              />
              {s.taskMode==='Static'&&<Field label="قالب تلميح الفلاغ" hint="مثل flag{***.***.*.*}. يُعرض للطالب، ولا يمكن استخراجه من البصمة القديمة. إدخال فلاغ جديد يولد قالبه تلقائيًا."><input dir="ltr" disabled={disabled} maxLength={560} value={s.flagHint||''} onChange={e=>change(x=>x.flagHint=e.target.value)}/></Field>}
              {!["ZipPool", "LinkPool", "Personalized", "ManagedEnvironment"].includes(
                s.taskMode,
              ) && (
                <button type="button" onClick={onAdvanced}>
                  تعيين أو تغيير علم المهمة من الإعدادات التفصيلية
                </button>
              )}
            </section>
          )}
          {s.type === "Practical" && <PracticalSectionEditor section={s} edit={change} labId={labId} disabled={disabled}/>}
          {s.type === "SectionTest" && (
            <>
              <p className="notice">
                هذه معاينة تحرير بنك الأسئلة، وليست ترتيب اختبار فعلي: قد تُختار
                أسئلة وخيارات عشوائيًا بحسب إعداداتك. علامات الحل هنا للمؤلف
                فقط.
              </p>
              {(s.questions || []).map((q: any, i: number) => (
                <article className="question canvas-question" key={q.id}>
                  <div className="section-title">
                    <strong>السؤال {i + 1}</strong>
                    <button
                      type="button"
                      className="danger-text"
                      onClick={() => {
                        if (confirm("حذف السؤال؟"))
                          change((x) => x.questions.splice(i, 1));
                      }}
                    >
                      حذف السؤال
                    </button>
                  </div>
                  <textarea
                    aria-label={"نص السؤال " + (i + 1)}
                    value={q.text}
                    onChange={(e) =>
                      change((x) => (x.questions[i].text = e.target.value))
                    }
                  />
                  {q.options.map((o: any, j: number) => (
                    <div className="option-editor" key={o.id}>
                      <input
                        type="checkbox"
                        aria-label={
                          "الحل الصحيح للسؤال " + (i + 1) + " الخيار " + (j + 1)
                        }
                        checked={o.correct}
                        onChange={(e) =>
                          change((x) => {
                            const n = x.questions[i];
                            if (n.type !== "MultipleChoice")
                              n.options.forEach(
                                (v: any) => (v.correct = false),
                              );
                            n.options[j].correct = e.target.checked;
                          })
                        }
                      />
                      <input
                        aria-label={"السؤال " + (i + 1) + " الخيار " + (j + 1)}
                        value={o.text}
                        onChange={(e) =>
                          change(
                            (x) =>
                              (x.questions[i].options[j].text = e.target.value),
                          )
                        }
                      />
                      <button
                        type="button"
                        aria-label={
                          "حذف الخيار " + (j + 1) + " للسؤال " + (i + 1)
                        }
                        onClick={() =>
                          change((x) => x.questions[i].options.splice(j, 1))
                        }
                      >
                        ×
                      </button>
                    </div>
                  ))}
                  <button
                    type="button"
                    onClick={() =>
                      change((x) =>
                        x.questions[i].options.push({
                          id: crypto.randomUUID(),
                          text: "خيار جديد",
                          correct: false,
                        }),
                      )
                    }
                  >
                    إضافة خيار
                  </button>
                  <details>
                    <summary>نوع السؤال ووزنه وإرشاده</summary>
                    <Field label="نوع السؤال">
                      <select
                        value={q.type}
                        onChange={(e) =>
                          change((x) => (x.questions[i].type = e.target.value))
                        }
                      >
                        <option value="SingleChoice">اختيار واحد</option>
                        <option value="MultipleChoice">اختيارات متعددة</option>
                        <option value="TrueFalse">صح / خطأ — خياران</option>
                      </select>
                    </Field>
                    <Field label="وزن السؤال">
                      <input
                        type="number"
                        min={1}
                        value={q.weight}
                        onChange={(e) =>
                          change(
                            (x) =>
                              (x.questions[i].weight = Number(e.target.value)),
                          )
                        }
                      />
                    </Field>
                    <Field label="عدد الخيارات المعروضة (0 = الجميع)">
                      <input
                        type="number"
                        min={0}
                        max={q.options.length}
                        value={q.optionsToShow || 0}
                        onChange={(e) =>
                          change(
                            (x) =>
                              (x.questions[i].optionsToShow = Number(
                                e.target.value,
                              )),
                          )
                        }
                      />
                    </Field>
                    <Field label="إرشاد يظهر عند الخطأ بعد التسليم">
                      <textarea
                        value={q.guidance}
                        onChange={(e) =>
                          change(
                            (x) => (x.questions[i].guidance = e.target.value),
                          )
                        }
                      />
                    </Field>
                  </details>
                </article>
              ))}
              <button
                type="button"
                onClick={() => change((x) => x.questions.push(newQuestion()))}
              >
                <Plus size={15} /> إضافة سؤال
              </button>
            </>
          )}
          {s.type === "Explanation" && (
            <section className="practice-panel">
              <div className="section-title">
                <div>
                  <span className="eyebrow">من الشرح إلى التطبيق</span>
                  <h3>أسئلة التدريب</h3>
                </div>
                <button
                  type="button"
                  onClick={() =>
                    change((x) =>
                      (x.practice ??= []).push({
                        id: crypto.randomUUID(),
                        text: "تدريب جديد",
                        hint: "",
                        points: 0,
                        answerHashes: [],
                      }),
                    )
                  }
                >
                  + تدريب
                </button>
              </div>
              <p className="practice-lead">
                تساعد الطالب على استرجاع المعلومة. إضافتها اختيارية للدكتور؛ إذا
                أُضيفت، تلزم إجابتها لإكمال القسم حتى لو كانت نقاطها صفرًا.
                نقاطها جزء من ميزانية القسم.
              </p>
              {!(s.practice || []).length && (
                <div className="practice-empty">
                  لا توجد تدريبات بعد. أضف سؤالًا قصيرًا عندما يحتاج هذا الشرح
                  إلى تطبيق.
                </div>
              )}
              {(s.practice || []).map((p: any, i: number) => (
                <div className="question practice-author-card" key={p.id}>
                  <div className="practice-card-title">
                    <span>تدريب {i + 1}</span>
                    <b>{p.points} نقطة</b>
                  </div>
                  <Field label={"نص التدريب " + (i + 1)}>
                    <input
                      value={p.text}
                      onChange={(e) =>
                        change((x) => (x.practice[i].text = e.target.value))
                      }
                    />
                  </Field>
                  <input
                    disabled
                    placeholder="موضع إجابة الطالب — لا تُرسل في المحرر"
                  />
                  <details>
                    <summary>إجابة التدريب ونقاطه وتلميحه — للمؤلف</summary>
                    <Field label="نقاط التدريب">
                      <input
                        type="number"
                        min={0}
                        step="0.01"
                        value={p.points}
                        onChange={(e) =>
                          change(
                            (x) =>
                              (x.practice[i].points = Number(e.target.value)),
                          )
                        }
                      />
                    </Field>
                    <Field label="تلميح">
                      <input
                        value={p.hint}
                        onChange={(e) =>
                          change((x) => (x.practice[i].hint = e.target.value))
                        }
                      />
                    </Field>
                    <Field
                      label="الإجابات المقبولة: إجابة في كل سطر"
                      hint={
                        (p.answerHashes?.length
                          ? "إجابات محفوظة كبصمات؛ الكتابة هنا تستبدلها. "
                          : "أدخل إجابة قبل النشر. ") +
                        "تُتجاهل حالة الأحرف والمسافات الزائدة؛ لا يوجد تصحيح ذكي للإجابات الحرة."
                      }
                    >
                      <textarea
                        value={p.acceptedAnswers?.join("\n") || ""}
                        onChange={(e) =>
                          change(
                            (x) =>
                              (x.practice[i].acceptedAnswers =
                                e.target.value.split("\n")),
                          )
                        }
                      />
                    </Field>
                    <button
                      type="button"
                      className="danger-text"
                      onClick={() => {
                        if (
                          confirm(
                            "حذف التدريب من المسودة؟ سيُزال توزيع " +
                              p.points +
                              " نقطة منه؛ راجع ميزانية القسم بعد الحذف.",
                          )
                        )
                          change((x) => x.practice.splice(i, 1));
                      }}
                    >
                      حذف التدريب
                    </button>
                  </details>
                </div>
              ))}
            </section>
          )}
        </div>
        <aside
          className="visual-inspector"
          aria-label="لوحة إعدادات العنصر والقسم"
        >
          <div className="inspector-heading">
            <strong>لوحة الإعدادات</strong>
            <button
              type="button"
              onClick={() => setShowInspector(false)}
              aria-label="إغلاق لوحة الإعدادات"
            >
              ×
            </button>
          </div>
          <div className="inspector-tabs">
            <button
              type="button"
              className={inspector === "section" ? "active" : ""}
              onClick={() => setInspector("section")}
            >
              <Settings size={15} /> القسم
            </button>
            {chosen && (
              <button
                type="button"
                className={selectedBlock ? "active" : ""}
                onClick={() => setInspector(chosen.id)}
              >
                العنصر المحدد
              </button>
            )}
          </div>
          {selectedBlock ? (
            <>
              <h3>إعداد {kinds[selectedBlock.kind]}</h3>
              {!isFocus(selectedBlock.kind) && (
                <Field label="نقاط إكمال العنصر">
                  <input
                    type="number"
                    min={0}
                    step="0.01"
                    value={selectedBlock.points}
                    onChange={(e) =>
                      blockEdit(
                        selectedBlock.id,
                        (b) => (b.points = Number(e.target.value)),
                      )
                    }
                  />
                </Field>
              )}
              {isFocus(selectedBlock.kind) && (
                <p className="focus-editor-help">
                  أداة تركيز دون نقاط. حرّر محتواها في مساحة الدرس.
                </p>
              )}
              {["Image", "Video"].includes(selectedBlock.kind) && !disabled && (
                <AssetPicker
                  key={selectedBlock.id}
                  purpose={selectedBlock.kind}
                  labId={labId}
                  value={selectedBlock.assetId}
                  onSelect={(a) =>
                    blockEdit(selectedBlock.id, (b) => {
                      b.assetId = a.id;
                      b.durationSeconds = a.durationSeconds;
                    })
                  }
                />
              )}{" "}
              {selectedBlock.kind === "Video" && (
                <>
                  <p>
                    مدة الملف: {Math.round(selectedBlock.durationSeconds || 0)}{" "}
                    ثانية
                  </p>
                  <button
                    type="button"
                    disabled={!selectedBlock.assetId || disabled}
                    onClick={() =>
                      blockEdit(selectedBlock.id, (b) =>
                        (b.checkpoints ??= []).push({
                          id: crypto.randomUUID(),
                          seconds: Math.min(
                            5,
                            Math.max(0.5, (b.durationSeconds || 10) / 2),
                          ),
                          points: 0,
                          question: newQuestion(),
                        }),
                      )
                    }
                  >
                    إضافة سؤال فيديو
                  </button>
                  {(selectedBlock.checkpoints || []).map((cp: any) => (
                    <CheckpointEditor
                      key={cp.id}
                      cp={cp}
                      duration={selectedBlock.durationSeconds}
                      edit={(fn: any) =>
                        blockEdit(selectedBlock.id, (b) => {
                          const cp1 = b.checkpoints.find(
                            (v: any) => v.id === cp.id,
                          );
                          if (cp1) fn(cp1);
                        })
                      }
                      onDelete={() =>
                        blockEdit(
                          selectedBlock.id,
                          (b) =>
                            (b.checkpoints = b.checkpoints.filter(
                              (v: any) => v.id !== cp.id,
                            )),
                        )
                      }
                    />
                  ))}
                </>
              )}
            </>
          ) : (
            <>
              <h3>إعدادات القسم</h3>
              <Field label="ميزانية نقاط القسم">
                <input
                  type="number"
                  min={0}
                  step="0.01"
                  value={s.points}
                  onChange={(e) =>
                    change((x) => (x.points = Number(e.target.value)))
                  }
                />
              </Field>
              <Field label="وقت إضافي تقديري بالدقائق">
                <input
                  type="number"
                  min={0}
                  max={1440}
                  value={s.expectedMinutes || 0}
                  onChange={(e) =>
                    change((x) => (x.expectedMinutes = Number(e.target.value)))
                  }
                />
              </Field>
              {isFinal&&<Field label="نوع الاختبار النهائي"><select value={s.type} disabled={disabled} onChange={e=>change(x=>{if(!confirm('تغيير نوع التقييم يمسح أسئلته/تطبيقه الحالي. متابعة؟'))return;x.type=e.target.value;x.questions=[];x.practice=[];x.blocks=[];x.clarifications=[];x.simulation=x.type==='Practical'?defaultSimulation():null;})}><option value="SectionTest">اختبار أسئلة</option><option value="Practical">تقييم عملي بالمحاكاة</option></select></Field>}
              {!isFinal && (
                <>
                  <Field label="نوع القسم">
                    <select
                      value={s.type}
                      onChange={(e) =>
                        change((x) => {
                          x.type = e.target.value;
                          if(x.type==='Practical'){x.questions=[];x.practice=[];x.blocks=[];x.clarifications=[];x.simulation=defaultSimulation();}else x.simulation=null;
                          if (x.type === "Task") {
                            x.taskMode ||= "ZipPool";
                            x.taskVariants ||= [];
                          }
                        })
                      }
                    >
                      <option value="Explanation">شرح</option>
                      <option value="SectionTest">اختبار قسم</option>
                      <option value="Practical">تقييم عملي بالمحاكاة</option>
                      <option value="Task">مهمة — ملف أو تعليمات أو بيئة تدريب</option>
                    </select>
                  </Field>
                  <div className="actions">
                    <button type="button" onClick={() => onMove(-1)}>
                      رفع القسم
                    </button>
                    <button type="button" onClick={() => onMove(1)}>
                      خفض القسم
                    </button>
                  </div>
                </>
              )}
              {s.type === "SectionTest" && (
                <>
                  {[
                    ["minutes", "مدة الاختبار بالدقائق"],
                    ["count", "عدد الأسئلة المعروضة"],
                    ["attempts", "عدد المحاولات"],
                    ["cooldownMinutes", "الانتظار بين المحاولات"],
                    ["passPercentage", "نسبة النجاح"],
                  ].map(([k, l]) => (
                    <Field key={k} label={l}>
                      <input
                        type="number"
                        min={k === "cooldownMinutes" ? 0 : 1}
                        value={s.test[k]}
                        onChange={(e) =>
                          change((x) => {
                            x.test[k] = Number(e.target.value);
                            if (k === "attempts")
                              x.test.penalties = Array.from(
                                {
                                  length: Math.min(
                                    10,
                                    Math.max(1, Number(e.target.value)),
                                  ),
                                },
                                (_, i) => Math.min(90, i * 10),
                              );
                          })
                        }
                      />
                    </Field>
                  ))}
                  <Field label="خصم كل محاولة (%)">
                    <div className="penalties">
                      {s.test.penalties.map((p: number, i: number) => (
                        <label key={i}>
                          المحاولة {i + 1}
                          <input
                            type="number"
                            min={0}
                            max={90}
                            value={p}
                            onChange={(e) =>
                              change(
                                (x) =>
                                  (x.test.penalties[i] = Number(
                                    e.target.value,
                                  )),
                              )
                            }
                          />
                        </label>
                      ))}
                    </div>
                  </Field>
                </>
              )}
              <button type="button" onClick={onAdvanced}>
                الإعدادات التفصيلية / التوافق القديم
              </button>
              <button type="button" className="danger-text" onClick={onDelete}>
                حذف القسم
              </button>
            </>
          )}
          <div id="selected-section-budget">
            <SectionBudget section={s} />
          </div>
          {!exam && s.type === "Explanation" && (
            <details className="canvas-clarifications">
              <summary>مساحة التوضيح — تظهر بجانب الدرس للطالب</summary>
              <ClarificationEditor
                section={s}
                edit={change}
                disabled={disabled}
              />
            </details>
          )}
        </aside>
      </div>
    </div>
  );
}
