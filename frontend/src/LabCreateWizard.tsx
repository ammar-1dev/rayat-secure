import { useState } from "react";
import { Field, Modal, useAction } from "./ui";
import { api, uploadAsset } from "./api";
import { useNavigate } from "react-router-dom";
import "./authoring.css";
import "./studio.css";
import {VgFileField} from './VgControls';

/**
 * Creating a lab now also sets its cover image, level, skills, objectives and tools —
 * all inside the same creation form. The image is uploaded AFTER the draft exists,
 * because assets must belong to an existing lab (file-vault authorization).
 */
export function LabCreateWizard({ onClose, makeSection }: any) {
  const [step, setStep] = useState(0),
    [data, setData] = useState<any>({
      name: "",
      description: "",
      kind: "Mixed",
      totalPoints: 100,
      minutes: 30,
      module: "الوحدة الأولى",
      section: "مدخل الدرس",
      type: "Explanation",
      difficulty: "Beginner",
      skills: "",
      objectives: "",
      tools: "",
    }),
    [cover, setCover] = useState<File | null>(null),
    [coverPreview, setCoverPreview] = useState<string>(""),
    { busy, run } = useAction(),
    nav = useNavigate();
  const field = (key: string, value: any) =>
    setData((d: any) => ({ ...d, [key]: value }));
  const chooseCover = (f: File | null) => {
    setCover(f);
    setCoverPreview(f ? URL.createObjectURL(f) : "");
  };
  return (
    <Modal title="إنشاء لاب جديد" onClose={onClose}>
      <div className="create-intro">
        <span className="eyebrow">مساحة جديدة للتعلّم</span>
        <p>ابدأ بالهدف والهيكل والصورة، ثم اكتب المحتوى كما سيراه الطالب.</p>
      </div>
      <nav className="create-stages" aria-label="مراحل الإنشاء">
        {["البيانات والصورة", "الهيكل", "المحتوى", "المراجعة"].map((s, i) => (
          <span key={s} aria-current={i === step ? "step" : undefined}>
            <b>{i + 1}</b>
            {s}
          </span>
        ))}
      </nav>
      <form
        onSubmit={(e) => {
          e.preventDefault();
          if (step === 0) {
            setStep(1);
            return;
          }
          run(async () => {
            const section = makeSection(
              data.kind === "Exam" ? "SectionTest" : data.type,
              data.totalPoints,
            );
            section.title = data.section;
            const skills = String(data.skills || "")
              .split(/[،,\n]/)
              .map((s: string) => s.trim())
              .filter(Boolean)
              .slice(0, 20);
            const definition: any =
              data.kind === "Exam"
                ? { modules: [], finalTest: section }
                : {
                    modules: [
                      {
                        id: crypto.randomUUID(),
                        name: data.module,
                        points: data.totalPoints,
                        sections: [section],
                      },
                    ],
                  };
            definition.difficulty = data.difficulty;
            definition.skills = skills;
            definition.prerequisites = [];
            definition.objectives = data.objectives || "";
            definition.tools = data.tools || "";
            definition.notes = "";
            definition.coverAssetId = null;

            const l: any = await api("/manage/labs", "POST", {
              name: data.name,
              description: data.description,
              kind: data.kind,
              totalPoints: data.totalPoints,
              minutes: data.minutes,
              definition,
              revision: 0,
            });
            if (cover) {
              const asset: any = await uploadAsset(cover, "Image", l.id);
              definition.coverAssetId = asset.id;
              await api("/manage/labs/" + l.id, "PUT", {
                name: data.name,
                description: data.description,
                kind: data.kind,
                totalPoints: data.totalPoints,
                minutes: data.minutes,
                definition,
                revision: 0,
              });
            }
            nav("/builder/" + l.id + "?section=" + section.id);
          });
        }}
      >
        {step === 0 ? (
          <>
            <Field label="اسم المختبر">
              <input
                required
                minLength={3}
                maxLength={160}
                value={data.name}
                onChange={(e) => field("name", e.target.value)}
                placeholder="مثال: مدخل إلى تحليل الأدلة الرقمية"
              />
            </Field>
            <Field label="الوصف والهدف">
              <textarea
                rows={3}
                value={data.description}
                onChange={(e) => field("description", e.target.value)}
                placeholder="ما الذي سيتمكن الطالب من فهمه أو تطبيقه؟"
              />
            </Field>
            <Field
              label="صورة غلاف المختبر"
              hint="تظهر في بطاقة المختبر والمسارات ومساحة العمل. اختيارية ويمكن تغييرها لاحقًا من الباني."
            >
              <div className="wizard-cover">
                <div className="wizard-cover-preview">
                  {coverPreview ? (
                    <img src={coverPreview} alt="معاينة غلاف المختبر" />
                  ) : (
                    <span>معاينة الصورة</span>
                  )}
                </div>
                <div className="wizard-cover-actions">
                  <VgFileField compact label="صورة غلاف المختبر" accept="image/png,image/jpeg,image/webp,image/gif,image/bmp" hint="PNG / JPG / WebP — تُحوّل إلى WebP وتُحفظ خارج المجلد العام" onChange={(f) => chooseCover(f)} />
                  {cover && (
                    <button type="button" className="link-button" onClick={() => chooseCover(null)}>
                      إزالة
                    </button>
                  )}
                  <small>PNG / JPG / WebP — تُحوّل إلى WebP وتُحفظ خارج المجلد العام.</small>
                </div>
              </div>
            </Field>
            <Field label="نوع المختبر — ثابت بعد الإنشاء">
              <select value={data.kind} onChange={(e) => field("kind", e.target.value)}>
                <option value="Mixed">تعليمي — شرح وتدريب وتقييم</option>
                <option value="Exam">اختبار فقط</option>
              </select>
            </Field>
            <div className="form-row">
              <Field label="إجمالي النقاط">
                <input
                  type="number"
                  min={1}
                  max={100000}
                  step="0.01"
                  required
                  value={data.totalPoints}
                  onChange={(e) => field("totalPoints", Number(e.target.value))}
                />
              </Field>
              <Field label="المدة التقديرية بالدقائق">
                <input
                  type="number"
                  min={1}
                  max={1440}
                  required
                  value={data.minutes}
                  onChange={(e) => field("minutes", Number(e.target.value))}
                />
              </Field>
            </div>
            <div className="form-row">
              <Field label="مستوى المختبر" hint="يستخدم لترتيب مسار التعلّم الذكي.">
                <select value={data.difficulty} onChange={(e) => field("difficulty", e.target.value)}>
                  <option value="Beginner">مبتدئ</option>
                  <option value="Intermediate">متوسط</option>
                  <option value="Advanced">متقدم</option>
                </select>
              </Field>
              <Field label="المهارات" hint="افصل بفاصلة: Network Security، Linux …">
                <input
                  value={data.skills}
                  maxLength={400}
                  onChange={(e) => field("skills", e.target.value)}
                  placeholder="Network Security, Linux"
                />
              </Field>
            </div>
            <Field label="الأهداف التعليمية" hint="ما الذي سيتمكن الطالب من تنفيذه فعلًا؟">
              <textarea rows={2} maxLength={4000} value={data.objectives} onChange={(e) => field("objectives", e.target.value)} />
            </Field>
            <Field label="الأدوات والموارد">
              <input maxLength={4000} value={data.tools} onChange={(e) => field("tools", e.target.value)} placeholder="Wireshark, Kali, …" />
            </Field>
          </>
        ) : (
          <>
            <h3>هيكل بسيط قابل للتوسّع</h3>
            <p className="muted">
              سننشئ مسودة غير منشورة. يمكنك إضافة الوحدات والأقسام والصور وإعادة
              توزيع النقاط داخل الباني، ثم فحص جاهزية المختبر قبل النشر.
            </p>
            {data.kind === "Mixed" && (
              <Field label="اسم الوحدة الأولى">
                <input required maxLength={160} value={data.module} onChange={(e) => field("module", e.target.value)} />
              </Field>
            )}
            <Field label={data.kind === "Exam" ? "عنوان الاختبار" : "عنوان القسم الأول"}>
              <input required maxLength={160} value={data.section} onChange={(e) => field("section", e.target.value)} />
            </Field>
            {data.kind === "Mixed" && (
              <Field label="نوع القسم الأول">
                <select value={data.type} onChange={(e) => field("type", e.target.value)}>
                  <option value="Explanation">شرح تفاعلي</option>
                  <option value="Task">مهمة تحليل ملف / رابط</option>
                  <option value="SectionTest">اختبار قسم</option>
                </select>
              </Field>
            )}
            <div className="create-summary">
              <strong>{data.name}</strong>
              <span>{data.totalPoints} نقطة · {data.minutes} دقيقة · {data.difficulty === "Beginner" ? "مبتدئ" : data.difficulty === "Intermediate" ? "متوسط" : "متقدم"}</span>
              {coverPreview && <img className="create-summary-cover" src={coverPreview} alt="غلاف المختبر" />}
              <small>الميزانية مخصصة مبدئيًا للقسم الأول، وليست نقاطًا تمنح للطالب بمجرد فتحه.</small>
            </div>
          </>
        )}
        <div className="wizard-actions">
          {step === 1 && (
            <button type="button" disabled={busy} onClick={() => setStep(0)}>
              الرجوع إلى البيانات
            </button>
          )}
          <button className="primary" disabled={busy}>
            {busy ? "جارٍ إنشاء المسودة…" : step === 0 ? "متابعة إلى الهيكل ←" : "إنشاء المسودة وكتابة المحتوى ←"}
          </button>
        </div>
      </form>
    </Modal>
  );
}
