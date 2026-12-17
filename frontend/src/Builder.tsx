import { useAutoTour } from "./tours";
import { TOUR_BUILDER } from "./tour-data";
import {PracticalSectionEditor} from "./SimulationEditor";
import {defaultSimulation} from "./simulation";
import "./authoring.css";
import { AssetPicker } from "./AssetPicker";
import "./studio.css";
import { VisualSectionEditor } from "./VisualBuilder";
import { RichEditor } from "./RichText";
import { DualLanguageFields } from "./Bilingual";
import { BudgetOverview } from "./PointBudget";
import { useEffect, useState } from "react";
import { useParams, Link } from "react-router-dom";
import {
  Plus,
  Save,
  CheckCircle2,
  Trash2,
  ChevronUp,
  ChevronDown,
  Eye,
  LockKeyhole,
  FileText,
  HelpCircle,
  Flag,
  Layers3,
} from "lucide-react";
import { api } from "./api";
import {
  useData,
  useAction,
  useToast,
  Heading,
  Field,
  Loading,
  ErrorBox,
  Empty,
  Modal,
  Badge,
} from "./ui";
import { newSection } from "./AdminPages";
import { useLabDraft } from "./useLabDraft";
import { AssessmentModeToggle } from "./AssessmentModeToggle";
import { RichSectionEditor, PreviewPlayer } from "./RichBuilder";
import { FormalGuide } from "./Formal";
import { LocalAssistantEditor,RubricSectionEditor } from "./LocalLearning";
export function Builder() {
  useAutoTour(TOUR_BUILDER);
  const { id } = useParams(),
    q = useData("/manage/labs/" + id),
    [selected, setSelected] = useState(
      new URLSearchParams(location.search).get("section") || "",
    ),
    [stage, setStage] = useState(
      new URLSearchParams(location.search).has("section") ? "content" : "basic",
    ),
    [mobile, setMobile] = useState("canvas"),
    [preview, setPreview] = useState(false),
    [visual, setVisual] = useState(true),
    [issues, setIssues] = useState<string[] | null>(null),
    [reviewPolicies,setReviewPolicies]=useState<Record<string,boolean>>({}),
    [flag, setFlag] = useState(""),
    { busy, run } = useAction(),
    toast = useToast(),
    labsQ = useData<any[]>("/manage/labs");
  const {
    model,
    dirty,
    change: update,
    save,
    saveState,
    saveError,
    conflict,
  } = useLabDraft(id, q.data);
  useEffect(() => {
    const fn = (e: BeforeUnloadEvent) => {
      if (dirty) {
        e.preventDefault();
        e.returnValue = "";
      }
    };
    window.addEventListener("beforeunload", fn);
    return () => window.removeEventListener("beforeunload", fn);
  }, [dirty]);
  if (q.loading && !model) return <Loading />;
  if (q.error) return <ErrorBox text={q.error} retry={q.reload} />;
  if (!model) return null;
  const { lab, definition: d } = model,
    locked = !!lab.firstPublishedAt;
  const sections = [
      ...d.modules.flatMap((m: any) => m.sections),
      ...(d.finalTest ? [d.finalTest] : []),
    ],
    s = sections.find((s: any) => s.id === selected);
  const change = (fn: (m: any) => void) => {
    update(fn);
    setIssues(null);
  };
  const section = (fn: (s: any) => void) =>
    change((n) => {
      const a = [
        ...n.definition.modules.flatMap((m: any) => m.sections),
        ...(n.definition.finalTest ? [n.definition.finalTest] : []),
      ];
      const target = a.find((s: any) => s.id === selected);
      if (target) fn(target);
    });
  const selectSection = (value: string) => {
    setSelected(value);
    setStage(value ? "content" : "basic");
    setMobile("canvas");
  };
  const move = (arr: any[], idx: number, delta: number) => {
    if (idx + delta >= 0 && idx + delta < arr.length)
      [arr[idx], arr[idx + delta]] = [arr[idx + delta], arr[idx]];
  };
  return (
    <>
      <Heading
        eyebrow="باني المختبر"
        title={lab.name}
        text={
          locked
            ? "المحتوى مقفل بعد أول نشر. يمكنك المعاينة دون تسجيل نتائج."
            : "حفظ تلقائي بعد 1.5 ثانية من التعديل، مع حماية من تعارض النسخ."
        }
      >
        <span className={"save-status " + (dirty ? "dirty" : "")}>
          {saveState === "saving"
            ? "جارٍ الحفظ…"
            : saveState === "retrying"
              ? "إعادة محاولة الحفظ…"
              : dirty
                ? "● تعديلات غير محفوظة"
                : "✓ محفوظ"}
        </span>
        <button
          disabled={busy}
          onClick={() =>
            run(async () => {
              if (!locked) await save();
              setPreview(true);
            })
          }
        >
          <Eye size={17} />
          معاينة
        </button>
        <button
          disabled={busy || locked}
          title={locked ? "مقفل بعد أول نشر" : "حفظ كل التعديلات"}
          className="primary"
          onClick={() =>
            run(save, "أكد الخادم حفظ المسودة؛ افحص ميزانية النقاط قبل النشر.")
          }
        >
          <Save size={17} />
          حفظ
        </button>
        <button
          disabled={busy || dirty}
          title={dirty ? "احفظ التعديلات أولًا" : "فحص قواعد النشر"}
          onClick={() =>
            run(async () => {
              const r = await api("/manage/labs/" + id + "/validate", "POST");
              setIssues(r.errors);
              setStage("review");
              if (r.warnings?.length) toast(r.warnings.join("\n"));
            })
          }
        >
          <CheckCircle2 size={17} />
          فحص النشر
        </button>
        <details className="r15-author-tools"><summary>أدوات إضافية</summary><div><Link className="button" to="/studio/quality">فحص الجاهزية</Link><Link className="button" to="/studio/versions">الإصدارات</Link></div></details>
      </Heading>
      <details className="r15-author-guide"><summary>دليل المؤلف — عند الحاجة</summary><FormalGuide /></details>
      <nav className="author-stages" aria-label="مراحل بناء المختبر">
        {[
          ["basic", "البيانات الأساسية", "اسم المختبر وهدفه"],
          ["structure", "هيكل الدرس", "الوحدات وتوزيع النقاط"],
          ["content", "كتابة المحتوى", "حرّر كما يراه الطالب"],
          ["review", "المراجعة", "افحص قبل النشر"],
        ].map(([value, title, hint], i) => (
          <button
            type="button"
            key={value}
            aria-current={stage === value ? "step" : undefined}
            onClick={() => {
              setStage(value);
              setMobile("canvas");
            }}
          >
            <span>{i + 1}</span>
            <div>
              <strong>{title}</strong>
              <small>{hint}</small>
            </div>
          </button>
        ))}
      </nav>
      {(stage === "structure" || stage === "review") && (
        <BudgetOverview lab={lab} definition={d} onSelect={selectSection} />
      )}
      {stage === "review" && (
        <section className="panel author-review">
          <span className="eyebrow">قبل أن يصل المحتوى إلى الطالب</span>
          <h2>مسودة واضحة، ثم نشر مطمئن</h2>
          <div className="review-grid">
            <article>
              <strong>01 · المحتوى</strong>
              <p>
                {d.modules.length} وحدات · {sections.length} أقسام. افتح
                المعاينة الآمنة لتجربة الترتيب والتفاصيل؛ لا تسجّل أي درجات.
              </p>
              <button
                onClick={() =>
                  run(async () => {
                    if (!locked) await save();
                    setPreview(true);
                  })
                }
                disabled={busy}
              >
                معاينة كطالب
              </button>
            </article>
            <article>
              <strong>02 · النقاط والإكمال</strong>
              <p>
                عناصر التركيز بلا نقاط. التدريبات التي تضيفها جزء من إكمال
                القسم، ونقاطها من ميزانيته. راجع الأرصدة أعلاه.
              </p>
              <button onClick={() => setStage("structure")}>
                مراجعة الهيكل
              </button>
            </article>
            <article>
              <strong>03 · جاهزية النشر</strong>
              <p>
                افحص القواعد من زر «فحص النشر». النشر يتم من إدارة المختبرات؛ بعد
                أول نشر يقفل المحتوى حمايةً للنتائج.
              </p>
              <Link to={lab.roomId ? "/rooms/" + lab.roomId : "/admin/labs"}>
                {lab.roomId ? "العودة إلى الغرفة ←" : "إدارة المختبرات ←"}
              </Link>
            </article>
          </div>
        </section>
      )}
      {saveError && (
        <ErrorBox
          text={saveError}
          retry={() => {
            if (conflict) {
              if (
                confirm("إعادة التحميل ستلغي التعديلات غير المحفوظة. متابعة؟")
              )
                window.location.reload();
            } else run(save);
          }}
        />
      )}
      {locked && (
        <div className="notice">
          <LockKeyhole size={18} />
          هذا المحتوى ثابت نهائيًا؛ لإنشاء إصدار مختلف، أنشئ لابًا جديدًا.
        </div>
      )}
      {issues && (
        <div className={issues.length ? "error vertical" : "notice success"}>
          {issues.length ? (
            <>
              <strong>موانع النشر ({issues.length})</strong>
              <ul>
                {issues.map((x) => (
                  <li key={x}>{x}</li>
                ))}
              </ul>
            </>
          ) : (
            <>✓ المختبر اجتاز قواعد النشر. يمكنك نشره من إدارة المختبرات.</>
          )}
        </div>
      )}
      {stage === "basic" && <LocalAssistantEditor labId={id} definition={d} onChange={(fn:any)=>change(n=>fn(n.definition))} disabled={locked||busy}/>}
      <div className={"author-workspace stage-" + stage + " mobile-" + mobile}>
        {stage === "content" && (
          <div className="author-mobile-tabs">
            <button
              aria-pressed={mobile === "tree"}
              onClick={() => setMobile("tree")}
            >
              هيكل الدرس
            </button>
            <button
              aria-pressed={mobile === "canvas"}
              onClick={() => setMobile("canvas")}
            >
              مساحة الكتابة
            </button>
          </div>
        )}
        <div className="builder-layout">
          <aside className="builder-tree">
            <div className="tree-header">
              <Layers3 size={19} />
              <strong>هيكل المختبر</strong>
              <Badge value={lab.kind} />
            </div>
            <button
              className={!selected ? "tree-item selected" : "tree-item"}
              onClick={() => selectSection("")}
            >
              إعدادات المختبر والميزانية{" "}
              <small className="budget-chip">
                مخصص {lab.totalPoints} | متبقٍ{" "}
                {
                  +(
                    lab.totalPoints -
                    d.modules.reduce((n: number, m: any) => n + m.points, 0) -
                    (d.finalTest?.points || 0)
                  ).toFixed(2)
                }
              </small>
            </button>
            {d.modules.map((m: any, mi: number) => (
              <details className="tree-module" key={m.id} open>
                <summary className="module-title">
                  <span>
                    {mi + 1}. {m.name}
                  </span>
                  <small className="budget-chip">
                    {m.points} | متبقٍ{" "}
                    {
                      +(
                        m.points -
                        m.sections.reduce(
                          (n: number, s: any) => n + s.points,
                          0,
                        )
                      ).toFixed(2)
                    }
                  </small>
                </summary>
                {m.sections.map((x: any, i: number) => (
                  <button
                    key={x.id}
                    className={
                      "tree-item " + (selected === x.id ? "selected" : "")
                    }
                    onClick={() => {
                      selectSection(x.id);
                      setFlag("");
                    }}
                  >
                    {x.type === "Explanation" ? (
                      <FileText size={16} />
                    ) : x.type === "Task" ? (
                      <Flag size={16} />
                    ) : (
                      <HelpCircle size={16} />
                    )}
                    <span>
                      {x.title}
                      <small className="budget-chip">
                        مخصص {x.points} | متبقٍ{" "}
                        {
                          +(
                            x.type === "Explanation" && x.blocks?.length
                              ? x.points -
                                x.blocks.reduce(
                                  (n: number, b: any) =>
                                    n +
                                    b.points +
                                    (b.checkpoints || []).reduce(
                                      (v: number, c: any) => v + c.points,
                                      0,
                                    ),
                                  0,
                                ) -
                                (x.practice || []).reduce(
                                  (n: number, p: any) => n + p.points,
                                  0,
                                )
                              : 0
                          ).toFixed(2)
                        }
                      </small>
                    </span>
                  </button>
                ))}
                {!locked && (
                  <button
                    className="add-section"
                    onClick={() =>
                      change((n) => {
                        const x = newSection();
                        n.definition.modules[mi].sections.push(x);
                        selectSection(x.id);
                      })
                    }
                  >
                    <Plus size={15} />
                    إضافة قسم
                  </button>
                )}
              </details>
            ))}
            {d.finalTest && (
              <button
                className={
                  "tree-item final " +
                  (selected === d.finalTest.id ? "selected" : "")
                }
                onClick={() => selectSection(d.finalTest.id)}
              >
                <HelpCircle size={16} />
                الاختبار النهائي{" "}
                <small className="budget-chip">
                  مخصص {d.finalTest.points} | متبقٍ{" "}
                  {Math.min(
                    0,
                    d.finalTest.points -
                      (d.finalTest.practice || []).reduce(
                        (n: number, p: any) => n + p.points,
                        0,
                      ),
                  )}
                </small>
              </button>
            )}
            {!locked && lab.kind === "Mixed" && (
              <div className="tree-actions">
                <button
                  onClick={() => {
                    setStage("structure");
                    change((n) =>
                      n.definition.modules.push({
                        id: crypto.randomUUID(),
                        name: "وحدة جديدة",
                        points: 0,
                        sections: [],
                      }),
                    );
                  }}
                >
                  <Plus size={16} />
                  وحدة جديدة
                </button>
                {!d.finalTest && (
                  <button
                    onClick={() =>
                      change((n) => {
                        n.definition.finalTest = newSection("SectionTest", 0);
                        selectSection(n.definition.finalTest.id);
                      })
                    }
                  >
                    إضافة اختبار نهائي
                  </button>
                )}
              </div>
            )}
            <div className="budget-meter">
              <small>النقاط الموزعة / الإجمالي</small>
              <strong>
                {d.modules.reduce((n: number, m: any) => n + m.points, 0) +
                  (d.finalTest?.points || 0)}{" "}
                / {lab.totalPoints}
              </strong>
            </div>
          </aside>
          <section className="panel editor">
            {stage === "content" && s && (
              <div className="canvas-mode">
                <button type="button" onClick={() => setVisual((v) => !v)}>
                  {visual
                    ? "فتح الإعدادات التفصيلية"
                    : "العودة إلى التحرير داخل صفحة الطالب"}
                </button>
                <small>
                  {visual
                    ? "النص والوسائط في موضعها الفعلي"
                    : "وضع متقدم؛ التحرير البصري متاح بالزر أعلاه"}
                </small>
              </div>
            )}
            {stage === "content" && locked && s?.type === "SectionTest" && <div className="panel" aria-label="إعداد مراجعة الاختبار">
              <label className="check"><input type="checkbox" checked={reviewPolicies[s.id] ?? (s.test.allowAnswerReview!==false)} disabled={busy} onChange={e=>{const allowed=e.target.checked;if(!locked){section(x=>{x.test.allowAnswerReview=allowed});return;}if(!confirm('تغيير سياسة المراجعة يطبّق فورًا على هذا الاختبار، بما في ذلك المحاولات السابقة. لن تتغير الأسئلة أو الدرجات. متابعة؟'))return;run(async()=>{await api('/manage/labs/'+id+'/sections/'+s.id+'/answer-review','PUT',{allowAnswerReview:allowed});setReviewPolicies(old=>({...old,[s.id]:allowed}));},'تم تحديث سياسة مراجعة الإجابات.');}}/> السماح للطالب بمراجعة إجاباته بعد التسليم</label>
              <p className="muted">عند الإيقاف تظهر النتيجة والنقاط فقط، دون تفاصيل الإجابات أو مراجعة الأخطاء. عند التفعيل تبقى المراجعة لمرة واحدة. {locked?'تغيير الإعداد يطبّق فورًا على المحاولات السابقة والجديدة دون تعديل المحتوى.':'يُحفظ هذا الاختيار مع مسودة الاختبار.'}</p>
            </div>}
            <fieldset disabled={locked || busy}>
              {stage === "basic" || stage === "structure" ? (
                <>
                  {stage === "basic" && (
                    <>
                      <span className="eyebrow">01 · نقطة البداية</span>
                      <h2>عن هذا المختبر</h2>
                      <p className="muted">
                        عرّف الطالب بما سيتعلمه، ثم رتّب الوحدات في مرحلة
                        الهيكل.
                      </p>
                      <Field tour="b-title" label="اسم المختبر">
                        <input
                          value={lab.name}
                          onChange={(e) =>
                            change((n) => (n.lab.name = e.target.value))
                          }
                        />
                      </Field>
                      <Field label="الوصف">
                        <textarea
                          rows={3}
                          value={lab.description}
                          onChange={(e) =>
                            change((n) => (n.lab.description = e.target.value))
                          }
                        />
                      </Field>
                      <AssetPicker
                        value={d.coverAssetId}
                        onChange={(v) => change((n) => { n.definition.coverAssetId = v; })}
                        labId={id}
                        label="صورة غلاف المختبر"
                      />
                      <div className="form-row">
                        <Field tour="b-category" label="مستوى الصعوبة">
                          <select value={d.difficulty || "Beginner"} onChange={(e) =>
                            change((n) => { n.definition.difficulty = e.target.value; })}>
                            <option value="Beginner">مبتدئ</option>
                            <option value="Intermediate">متوسط</option>
                            <option value="Advanced">متقدم</option>
                          </select>
                        </Field>
                        <Field label="المهارات" hint="افصل بفاصلة">
                          <input value={(d.skills || []).join("، ")} onChange={(e) =>
                            change((n) => { n.definition.skills = e.target.value.split(/[،,\n]/).map((x) => x.trim()).filter(Boolean).slice(0, 20); })} />
                        </Field>
                      </div>
                      <Field label="الأهداف التعليمية">
                        <textarea rows={2} value={d.objectives || ""} onChange={(e) =>
                          change((n) => { n.definition.objectives = e.target.value; })} />
                      </Field>
                      <Field label="الأدوات والموارد">
                        <input value={d.tools || ""} onChange={(e) =>
                          change((n) => { n.definition.tools = e.target.value; })} />
                      </Field>
                      <Field label="متطلبات سابقة" hint="لابات تُفتح تدريجيًا في المسار الذكي">
                        <div className="studio-checks">
                          {(labsQ.data || []).filter((l: any) => l.id !== id).length === 0 && <small>لا توجد لابات أخرى.</small>}
                          {(labsQ.data || []).filter((l: any) => l.id !== id).map((l: any) => (
                            <label className="studio-check" key={l.id}>
                              <input type="checkbox" checked={(d.prerequisites || []).includes(l.id)}
                                onChange={(e) => change((n) => {
                                  const list = new Set(n.definition.prerequisites || []);
                                  if (e.target.checked) list.add(l.id); else list.delete(l.id);
                                  n.definition.prerequisites = [...list];
                                })} /> {l.name}
                            </label>
                          ))}
                        </div>
                      </Field>
                      <div className="form-row">
                        <Field tour="b-points" label="إجمالي النقاط">
                          <input
                            type="number"
                            min={1}
                            value={lab.totalPoints}
                            onChange={(e) =>
                              change(
                                (n) =>
                                  (n.lab.totalPoints = Number(e.target.value)),
                              )
                            }
                          />
                        </Field>
                        <Field label="المدة التقديرية بالدقائق">
                          <input
                            type="number"
                            min={1}
                            value={lab.minutes}
                            onChange={(e) =>
                              change(
                                (n) => (n.lab.minutes = Number(e.target.value)),
                              )
                            }
                          />
                        </Field>
                      </div>
                      <button
                        type="button"
                        className="primary"
                        onClick={() => setStage("structure")}
                      >
                        متابعة إلى هيكل الدرس ←
                      </button>
                    </>
                  )}
                  {stage === "structure" && (
                    <>
                      <span className="eyebrow">02 · خريطة الدرس</span>
                      <h2>الوحدات وتوزيع النقاط</h2>
                      <p className="muted">
                        أضف الوحدات والأقسام من الشجرة. افتح وحدة واحدة
                        لتعديلها؛ اختر قسمًا للكتابة.
                      </p>
                    </>
                  )}
                  {stage === "structure" &&
                    d.modules.map((m: any, i: number) => (
                      <details
                        className="module-settings"
                        key={m.id}
                        open={d.modules.length === 1}
                      >
                        <summary>
                          <strong>
                            {i + 1}. {m.name}
                          </strong>
                          <span>
                            {m.sections.length} أقسام · {m.points} نقطة
                          </span>
                        </summary>
                        <div className="form-row">
                          <Field label={"الوحدة " + (i + 1)}>
                            <input
                              value={m.name}
                              onChange={(e) =>
                                change(
                                  (n) =>
                                    (n.definition.modules[i].name =
                                      e.target.value),
                                )
                              }
                            />
                          </Field>
                          <Field label="ميزانية الوحدة">
                            <input
                              type="number"
                              min={0}
                              value={m.points}
                              onChange={(e) =>
                                change(
                                  (n) =>
                                    (n.definition.modules[i].points = Number(
                                      e.target.value,
                                    )),
                                )
                              }
                            />
                          </Field>
                        </div>
                        <div className="actions">
                          <span className="muted">
                            مجموع الأقسام:{" "}
                            {m.sections.reduce(
                              (a: number, s: any) => a + s.points,
                              0,
                            )}
                          </span>
                          <button
                            title="تحريك لأعلى"
                            disabled={i === 0}
                            onClick={() =>
                              change((n) => move(n.definition.modules, i, -1))
                            }
                          >
                            <ChevronUp size={16} />
                          </button>
                          <button
                            title="تحريك لأسفل"
                            disabled={i === d.modules.length - 1}
                            onClick={() =>
                              change((n) => move(n.definition.modules, i, 1))
                            }
                          >
                            <ChevronDown size={16} />
                          </button>
                          <button
                            className="danger-text"
                            onClick={() => {
                              if (confirm("حذف الوحدة وجميع أقسامها؟"))
                                change((n) =>
                                  n.definition.modules.splice(i, 1),
                                );
                            }}
                          >
                            <Trash2 size={16} />
                            حذف الوحدة
                          </button>
                        </div>
                      </details>
                    ))}
                  {stage === "structure" && (
                    <button
                      type="button"
                      className="primary"
                      onClick={() => {
                        if (!selected && sections[0])
                          selectSection(sections[0].id);
                        else setStage("content");
                      }}
                    >
                      متابعة إلى كتابة المحتوى ←
                    </button>
                  )}
                </>
              ) : s ? (
                visual ? (
                  <VisualSectionEditor
                    key={id + ":" + s.id}
                    labId={id!}
                    s={s}
                    edit={section}
                    exam={lab.kind === "Exam"}
                    disabled={locked || busy}
                    isFinal={s.id === d.finalTest?.id}
                    onAdvanced={() => setVisual(false)}
                    onMove={(delta: number) =>
                      change((n) => {
                        for (const m of n.definition.modules) {
                          const i = m.sections.findIndex(
                            (x: any) => x.id === s.id,
                          );
                          if (i >= 0) move(m.sections, i, delta);
                        }
                      })
                    }
                    onDelete={() => {
                      if (confirm("حذف هذا القسم؟")) {
                        change((n) => {
                          if (n.definition.finalTest?.id === s.id)
                            n.definition.finalTest = null;
                          else
                            for (const m of n.definition.modules)
                              m.sections = m.sections.filter(
                                (x: any) => x.id !== s.id,
                              );
                        });
                        selectSection("");
                      }
                    }}
                  />
                ) : (
                  <>
                    <div className="section-title">
                      <h2>{s.title}</h2>
                      <div className="actions">
                        <Badge value={s.type} />
                        <button
                          title="حذف القسم"
                          className="icon danger-text"
                          onClick={() => {
                            if (confirm("حذف هذا القسم؟")) {
                              change((n) => {
                                if (n.definition.finalTest?.id === selected)
                                  n.definition.finalTest = null;
                                else
                                  for (const m of n.definition.modules)
                                    m.sections = m.sections.filter(
                                      (x: any) => x.id !== selected,
                                    );
                              });
                              selectSection("");
                            }
                          }}
                        >
                          <Trash2 size={18} />
                        </button>
                      </div>
                    </div>
                    <div className="form-row">
                      <Field label="عنوان القسم">
                        <input
                          value={s.title}
                          onChange={(e) =>
                            section((x) => (x.title = e.target.value))
                          }
                        />
                      </Field>
                      <Field label="النقاط">
                        <input
                          type="number"
                          min={0}
                          value={s.points}
                          onChange={(e) =>
                            section((x) => (x.points = Number(e.target.value)))
                          }
                        />
                      </Field>
                    </div>
                    <AssetPicker
                      value={s.imageAssetId}
                      onChange={(v) => section((x) => { x.imageAssetId = v; })}
                      labId={id}
                      label="صورة توضيحية للقسم"
                      compact
                    />
                    {s.id===d.finalTest?.id&&<Field label="نوع الاختبار النهائي"><select value={s.type} disabled={locked} onChange={e=>section(x=>{if(!confirm('تغيير نوع التقييم يمسح أسئلته/تطبيقه. متابعة؟'))return;x.type=e.target.value;x.questions=[];x.practice=[];x.blocks=[];x.clarifications=[];x.simulation=x.type==='Practical'?defaultSimulation():null;})}><option value="SectionTest">اختبار أسئلة</option><option value="Practical">تقييم عملي بالمحاكاة</option></select></Field>}
                    {s.id !== d.finalTest?.id && (
                      <>
                        <Field label="نوع القسم">
                          <select
                            value={s.type}
                            onChange={(e) =>
                              section((x) => {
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
                            <option value="Task">مهمة تحليل ملف ZIP</option>
                          </select>
                        </Field>
                        <div className="actions">
                          <button
                            onClick={() =>
                              change((n) => {
                                for (const m of n.definition.modules) {
                                  const i = m.sections.findIndex(
                                    (x: any) => x.id === selected,
                                  );
                                  if (i >= 0) move(m.sections, i, -1);
                                }
                              })
                            }
                          >
                            تحريك لأعلى
                          </button>
                          <button
                            onClick={() =>
                              change((n) => {
                                for (const m of n.definition.modules) {
                                  const i = m.sections.findIndex(
                                    (x: any) => x.id === selected,
                                  );
                                  if (i >= 0) move(m.sections, i, 1);
                                }
                              })
                            }
                          >
                            تحريك لأسفل
                          </button>
                        </div>
                      </>
                    )}
                    <RichSectionEditor
                      labId={id!}
                      s={s}
                      edit={section}
                      exam={lab.kind === "Exam"}
                      disabled={locked || busy}
                    />
                    {s.type === "Explanation" ? (
                      <DualLanguageFields
                        disabled={locked || busy}
                        label="محتوى الشرح"
                        ar={s.content || ""}
                        en={s.contentEn || ""}
                        arTitle={s.title || ""}
                        enTitle={s.titleEn || ""}
                        onAr={(v) => section((x) => (x.content = v))}
                        onEn={(v) => section((x) => (x.contentEn = v))}
                        onArTitle={(v) => section((x) => (x.title = v))}
                        onEnTitle={(v) => section((x) => (x.titleEn = v))}
                      />
                    ) : (
                      <Field label="تعليمات القسم" hint="تنسيق آمن؛ لا تُنفذ شيفرات HTML أو سكربتات.">
                        <RichEditor
                          disabled={locked || busy}
                          value={s.content}
                          onChange={(v) => section((x) => (x.content = v))}
                        />
                      </Field>
                    )}
                    {s.type === "Task" &&
                      !["Personalized", "ZipPool", "ManagedEnvironment"].includes(s.taskMode) && !s.flags?.length && !s.taskVariants?.some((v:any)=>v.flags?.length) && (
                        <div className="panel subtle">
                          <h3>العلم المقبول</h3>
                          <p>
                            يحفظ الخادم بصمة HMAC فقط. احفظ المختبر أولًا، ثم عيّن
                            العلم.
                          </p>
                          <Field label="قالب تلميح الفلاغ" hint="مثل flag{***.***.*.*}. لا يُستخرج من البصمة القديمة. الفلاغ الجديد يولد قالبه تلقائيًا عند الحفظ."><input dir="ltr" value={s.flagHint||''} maxLength={560} onChange={e=>section((x:any)=>x.flagHint=e.target.value)}/></Field>
                          <Field label="علم المهمة">
                            <input
                              dir="ltr"
                              type="password"
                              value={flag}
                              onChange={(e) => setFlag(e.target.value)}
                              placeholder={
                                s.flagHash
                                  ? "تم تعيين علم؛ أدخل جديدًا لتغييره"
                                  : "CYBER{...}"
                              }
                            />
                          </Field>
                          <button
                            disabled={dirty || !flag}
                            title={dirty ? "احفظ المحتوى أولًا" : "تعيين العلم"}
                            onClick={() =>
                              run(async () => {
                                await api(
                                  "/manage/labs/" +
                                    id +
                                    "/sections/" +
                                    s.id +
                                    "/flag",
                                  "POST",
                                  { flag },
                                );
                                setFlag("");
                                window.location.reload();
                              }, "تم حفظ بصمة العلم.")
                            }
                          >
                            تعيين العلم
                          </button>
                        </div>
                      )}
                    {s.type === "Practical" && <PracticalSectionEditor section={s} edit={section} disabled={locked}/>}
                    {s.type === "SectionTest" && (
                      <>
                        <h3>إعدادات التقييم</h3>
                        <AssessmentModeToggle
                          test={s.test}
                          disabled={locked}
                          showMinutesHint
                          onChange={(patch)=>section(x=>{Object.assign(x.test,patch)})}
                        />
                        <label className="check"><input type="checkbox" checked={!!s.test.bindBrowser} disabled={locked} onChange={e=>section(x=>{if(x.test.timed==null)x.test.timed=!!(x.test.restricted||x.test.bindBrowser);x.test.bindBrowser=e.target.checked})}/> ربط المحاولة بالمتصفح الذي يبدأها</label>
                        {!locked && <><label className="check"><input type="checkbox" checked={s.test.allowAnswerReview!==false} onChange={e=>section(x=>{x.test.allowAnswerReview=e.target.checked})}/> السماح للطالب بمراجعة إجاباته بعد التسليم</label><p className="muted">عند إيقاف المراجعة تظهر النتيجة والنقاط فقط دون تفاصيل الإجابات.</p></>}
                        {s.test.restricted && <div className="notice">عند تفعيل رصد المغادرة يلزم اعتماد المتصفح، وتسجل المغادرة إنذارًا وانتظارًا حتى موافقة المراقب أو 5 دقائق؛ الوقت لا يتوقف.</div>}
                        <div className="form-grid">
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
                                  section((x) => {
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
                        </div>
                        <Field
                          label="خصم كل محاولة (%)"
                          hint="أول محاولة صفر، ثم قيم غير تناقصية حتى 90%."
                        >
                          <div className="penalties">
                            {s.test.penalties.map((p: number, i: number) => (
                              <label key={i}>
                                <span>{i + 1}</span>
                                <input
                                  type="number"
                                  min={0}
                                  max={90}
                                  value={p}
                                  onChange={(e) =>
                                    section(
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
                        <div className="section-title">
                          <h3>بنك الأسئلة ({s.questions.length})</h3>
                          <button
                            onClick={() =>
                              section((x) =>
                                x.questions.push({
                                  id: crypto.randomUUID(),
                                  text: "سؤال جديد",
                                  type: "SingleChoice",
                                  weight: 1,
                                  guidance: "",
                                  options: [
                                    {
                                      id: crypto.randomUUID(),
                                      text: "خيار أول",
                                      correct: true,
                                    },
                                    {
                                      id: crypto.randomUUID(),
                                      text: "خيار ثانٍ",
                                      correct: false,
                                    },
                                  ],
                                }),
                              )
                            }
                          >
                            <Plus size={16} />
                            سؤال
                          </button>
                        </div>
                        {s.questions.map((question: any, i: number) => (
                          <div className="question-editor" key={question.id}>
                            <div className="section-title">
                              <strong>السؤال {i + 1}</strong>
                              <button
                                className="icon danger-text"
                                title="حذف السؤال"
                                onClick={() =>
                                  section((x) => x.questions.splice(i, 1))
                                }
                              >
                                <Trash2 size={16} />
                              </button>
                            </div>
                            <Field label="نص السؤال">
                              <textarea
                                value={question.text}
                                onChange={(e) =>
                                  section(
                                    (x) =>
                                      (x.questions[i].text = e.target.value),
                                  )
                                }
                              />
                            </Field>
                            <AssetPicker
                              value={question.imageAssetId}
                              onChange={(v) => section((x) => { x.questions[i].imageAssetId = v; })}
                              labId={id}
                              label="صورة السؤال"
                              compact
                            />
                            <div className="form-row">
                              <Field label="النوع">
                                <select
                                  value={question.type}
                                  onChange={(e) =>
                                    section(
                                      (x) =>
                                        (x.questions[i].type = e.target.value),
                                    )
                                  }
                                >
                                  <option value="SingleChoice">
                                    اختيار واحد
                                  </option>
                                  <option value="MultipleChoice">
                                    اختيارات متعددة
                                  </option>
                                  <option value="TrueFalse">صح / خطأ</option>
                                </select>
                              </Field>
                              <Field
                                label="وزن السؤال في النسبة"
                                hint="اجعل جميع الأوزان 1 للأسئلة المتساوية. الوزن 2 له ضعف أثر الوزن 1، وليس نقطتين من ميزانية المختبر."
                              >
                                <input
                                  type="number"
                                  min={1}
                                  value={question.weight}
                                  onChange={(e) =>
                                    section(
                                      (x) =>
                                        (x.questions[i].weight = Number(
                                          e.target.value,
                                        )),
                                    )
                                  }
                                />
                              </Field>
                            </div>
                            <Field label="عدد الخيارات المعروضة (0 = الجميع)">
                              <input
                                type="number"
                                min={0}
                                max={question.options.length}
                                value={question.optionsToShow || 0}
                                onChange={(e) =>
                                  section(
                                    (x) =>
                                      (x.questions[i].optionsToShow = Number(
                                        e.target.value,
                                      )),
                                  )
                                }
                              />
                            </Field>
                            <small>
                              حدّد الخيار الصحيح بالتأشير على المربع.
                            </small>
                            {question.options.map((o: any, j: number) => (
                              <div className="option-editor" key={o.id}>
                                <input
                                  type="checkbox"
                                  aria-label={"الخيار الصحيح " + (j + 1)}
                                  checked={o.correct}
                                  onChange={(e) =>
                                    section((x) => {
                                      const q = x.questions[i];
                                      if (q.type !== "MultipleChoice")
                                        q.options.forEach(
                                          (v: any) => (v.correct = false),
                                        );
                                      q.options[j].correct = e.target.checked;
                                    })
                                  }
                                />
                                <input
                                  aria-label={"نص الخيار " + (j + 1)}
                                  value={o.text}
                                  onChange={(e) =>
                                    section(
                                      (x) =>
                                        (x.questions[i].options[j].text =
                                          e.target.value),
                                    )
                                  }
                                />
                                <button
                                  className="icon"
                                  title="حذف الخيار"
                                  onClick={() =>
                                    section((x) =>
                                      x.questions[i].options.splice(j, 1),
                                    )
                                  }
                                >
                                  <Trash2 size={15} />
                                </button>
                                <AssetPicker
                                  value={o.imageAssetId}
                                  onChange={(v) => section((x) => { x.questions[i].options[j].imageAssetId = v; })}
                                  labId={id}
                                  label={"صورة الخيار " + (j + 1)}
                                  compact
                                  hint=""
                                />
                              </div>
                            ))}
                            <button
                              onClick={() =>
                                section((x) =>
                                  x.questions[i].options.push({
                                    id: crypto.randomUUID(),
                                    text: "خيار جديد",
                                    correct: false,
                                  }),
                                )
                              }
                            >
                              + خيار
                            </button>
                            <Field label="إرشاد بعد التسليم">
                              <input
                                value={question.guidance}
                                onChange={(e) =>
                                  section(
                                    (x) =>
                                      (x.questions[i].guidance =
                                        e.target.value),
                                  )
                                }
                              />
                            </Field>
                          </div>
                        ))}
                      </>
                    )}
                  </>
                )
              ) : (
                <Empty title="اختر قسمًا من هيكل الدرس لتبدأ الكتابة" />
              )}
            </fieldset>
          </section>
        </div>
      </div>
      {stage === "content" && s && !["SectionTest","Practical"].includes(s.type) && lab.kind!=="Exam" && <RubricSectionEditor labId={id} section={s} edit={section} references={d.assistant?.references||[]} disabled={locked||busy}/>}
      {preview && (
        <PreviewPlayer labId={id!} onClose={() => setPreview(false)} />
      )}
    </>
  );
}
