import { useEffect, useMemo, useState } from "react";
import { Link } from "react-router-dom";
import { api } from "./api";
import {
  Field,
  Heading,
  Loading,
  ErrorBox,
  Empty,
  useAction,
  useToast,
  useData,
  useAuth,
  labels,
} from "./ui";
import {useUnsaved} from "./InterfaceSafety";
import {useBranding} from "./Branding";
import { AssetPicker } from "./AssetPicker";
import "./studio.css";
import { WelcomeVideoManager } from "./WelcomeSettings";

const groups = ["المحتوى", "الواجهة", "الإدارة", "التشغيل"];

/** The one place an operator starts from: every editable entity in the platform. */
export function StudioHome() {
  const q = useData<any[]>("/studio/entities"), {user} = useAuth();
  const admin = ["Admin","SuperAdmin"].includes(user?.role||""), owner=user?.role==="SuperAdmin";
  const [tab, setTab] = useState("المحتوى");
  const rows:any[] = Array.isArray(q.data)?(q.data as any[]):((q.data as any)?.items||[]);
  const visible = rows.filter((x: any) => x.group === tab);
  const byGroup = (g: string) => rows.filter((x: any) => x.group === g).length;
  return (
    <div className="studio-page">
      <Heading
        eyebrow="استوديو محتوى RayatSecure"
        title="استوديو المحتوى — أدوات مناسبة لصلاحياتك"
        text="الأدوات المتاحة لدورك من مكان واحد: المختبرات وصورها وأسئلتها، التصنيفات، المكتبة، الإنجازات، الهوية، الحسابات، الحدود، النسخ والتدقيق. اختر ما تريد تعديله."
      >
        {admin ? <Link className="button primary" to="/admin/labs">إدارة المختبرات</Link> : <Link className="button primary" to="/rooms">غرفي واختباراتها</Link>}
        <Link className="button" to="/roadmap">خارطة التطوير</Link>
      </Heading>

      <div className="studio-kpis">
        <div><b>{rows.length}</b><span>كيان قابل للتحرير</span></div>
        <div><b>4</b><span>مجموعات</span></div>
        <div><b>R3</b><span>طبقة المحتوى</span></div>
        <div><b>{admin ? "JSON" : "غرفي"}</b><span>{admin ? "تحرير متقدم للمحتوى" : "تحرير اختبارات الغرف من قسم الغرف"}</span></div>
      </div>

      <div className="studio-tabs">
        {groups.map((g) => (
          <button key={g} type="button" className={tab === g ? "active" : ""} onClick={() => setTab(g)}>
            {g} <small>{byGroup(g)}</small>
          </button>
        ))}
      </div>

      {q.loading && <Loading />}
      {q.error && <ErrorBox text={q.error} retry={q.reload} />}
      {!q.loading && !q.error && visible.length === 0 && <Empty title="لا توجد عناصر" />}
      <div className="studio-grid">
        {visible.map((x: any) => (
          <article className="studio-card" key={x.key}>
            <div className="studio-card-head">
              <h3>{x.title}</h3>
              <span className="studio-pill">{x.group}</span>
            </div>
            <p className="muted mono" dir="ltr">{x.api}</p>
            <div className="studio-chips">
              {x.fields.slice(0, 9).map((f: string) => <span key={f}>{f}</span>)}
              {x.fields.length > 9 && <span>+{x.fields.length - 9}</span>}
            </div>
            <div className="studio-card-actions">
              <Link className="button primary" to={x.edit.includes(":id") ? "/admin/labs" : x.edit}>فتح المحرّر</Link>
            </div>
          </article>
        ))}
      </div>

      <section className="studio-panel">
        <h2>أدوات الاستوديو السريعة</h2>
        <div className="studio-quick">
          {owner && <Link to="/studio/settings">فيديو الترحيب والهوية والإشعارات</Link>}
          {owner && <Link to="/studio/maintenance">وضع الصيانة الآمن</Link>}
          {admin && <Link to="/studio/quality">فحص جاهزية المختبر قبل النشر</Link>}
          {admin && <Link to="/studio/versions">إصدارات المختبرات واستعادة نسخة</Link>}
          {admin && <Link to="/studio/editor">المحرّر المتقدم لكل حقول التعريف</Link>}
          <Link to="/analytics">لوحة تحليل الدكتور</Link>
          {owner && <Link to="/ops">مركز عمليات المنصة</Link>}
          <Link to="/notifications">مركز الإشعارات</Link>
        </div>
      </section>
    </div>
  );
}

function useLabs() {
  const q = useData<any[]>("/manage/labs");
  return q;
}

function LabSelect({ value, onChange }: { value: string; onChange: (s: string) => void }) {
  const q = useLabs();
  return (
    <Field label="اختر المختبر">
      {q.error && <ErrorBox text={q.error} retry={q.reload}/>}
      <select disabled={q.loading || !!q.error} value={value} onChange={(e) => onChange(e.target.value)}>
        <option value="">— اختر لابًا —</option>
        {(q.data || []).map((l: any) => (
          <option key={l.id} value={l.id}>{l.name} {l.published ? "· منشور" : "· مسودة"}</option>
        ))}
      </select>
    </Field>
  );
}

/** Suggestion #7 — structured pre-publish readiness report. */
export function LabQualityPage() {
  const [id, setId] = useState("");
  const [report, setReport] = useState<any>(null);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const check = async () => {
    if (!id) return;
    setBusy(true); setError("");
    try { setReport(await api("/manage/labs/" + id + "/quality")); }
    catch (e: any) { setError(e.message); }
    finally { setBusy(false); }
  };
  return (
    <div className="studio-page">
      <Heading eyebrow="D07" title="فحص جاهزية المختبر قبل النشر" text="تقرير واحد يجمع النقاط، الوقت، بنك الأسئلة، الملفات والصور، التسلسل، المحاولات، الاكتمال، وبيانات الظهور. لا يغيّر أي بيانات." />
      <div className="studio-form-row">
        <LabSelect value={id} onChange={setId} />
        <button className="primary" disabled={!id || busy} onClick={check}>{busy ? "جارٍ الفحص…" : "تشغيل الفحص"}</button>
      </div>
      {error && <ErrorBox text={error} />}
      {report && (
        <>
          <div className={"quality-verdict " + (report.ready ? "ok" : "bad")}>
            <b>{report.ready ? "✅ جاهز للنشر" : "⛔ يوجد معوّقات نشر"}</b>
            <span>درجة الجاهزية {report.score}% · {report.errors} معوّق · {report.warnings} تنبيه</span>
            <Link className="button" to={"/builder/" + id}>افتح الباني وأصلح</Link>
          </div>
          <div className="quality-list">
            {report.checks.map((c: any) => (
              <div className={"quality-row " + c.status} key={c.key}>
                <span className="quality-status">{c.status === "ok" ? "سليم" : c.status === "warning" ? "تنبيه" : "ناقص"}</span>
                <div><b>{c.title}</b><p>{c.message}</p>{c.detail && <small>{c.detail}</small>}</div>
              </div>
            ))}
          </div>
        </>
      )}
    </div>
  );
}

/** Extra idea #4 — version history with diff-friendly restore. */
export function LabVersionsPage() {
  const [id, setId] = useState("");
  const [rows, setRows] = useState<any[]>([]);
  const [error, setError] = useState("");
  const { busy, run } = useAction();
  const toast = useToast();
  const load = async (labId: string) => {
    if (!labId) { setRows([]); return; }
    try { setRows(await api("/manage/labs/" + labId + "/versions")); setError(""); }
    catch (e: any) { setError(e.message); }
  };
  useEffect(() => { load(id); }, [id]);
  return (
    <div className="studio-page">
      <Heading eyebrow="إصدارات المحتوى" title="نسخ المختبر واستعادة إصدار سابق" text="تُحفظ نسخة تلقائيًا عند كل إنشاء أو حفظ. الاستعادة تتطلب أن تكون المسودة غير منشورة ولا تلمس نتائج الطلاب." />
      <div className="studio-form-row">
        <LabSelect value={id} onChange={setId} />
        <button disabled={!id || busy} onClick={() => run(async () => {
          await api("/manage/labs/" + id + "/versions", "POST", {});
          await load(id);
          toast("تم حفظ نسخة يدوية.");
        })}>احفظ نسخة الآن</button>
      </div>
      {error && <ErrorBox text={error} />}
      {id && rows.length === 0 && <Empty title="لا توجد إصدارات محفوظة بعد" />}
      <div className="version-list">
        {rows.map((v: any) => (
          <div className="version-row" key={v.revision}>
            <div><b>الإصدار {v.revision}</b><small>{new Date(v.savedAtUtc).toLocaleString("ar")} · {v.bytes} بايت</small></div>
            <button disabled={busy} onClick={() => run(async () => {
              if (!confirm("استعادة هذا الإصدار ستستبدل تعريف المسودة الحالي. متابعة؟")) return;
              await api("/manage/labs/" + id + "/versions/" + v.revision + "/restore", "POST", {});
              toast("تمت استعادة الإصدار.");
              await load(id);
            })}>استعادة</button>
          </div>
        ))}
      </div>
    </div>
  );
}

export function StudioSettingsPage() {
  const q = useData<any>("/manage/studio/settings");
  const [form, setForm] = useState<any>(null);
  const { busy, run } = useAction();
  const toast = useToast();
  useEffect(() => { if (q.data) setForm(structuredClone(q.data)); }, [q.data]);
  useUnsaved(!!form && !!q.data && JSON.stringify(form)!==JSON.stringify(q.data), "إعدادات المنصة");
  if (q.loading && !form) return <Loading />;
  if (q.error) return <ErrorBox text={q.error} retry={q.reload} />;
  if (!form) return null;
  const set = (k: string, v: any) => setForm((x: any) => ({ ...x, [k]: v }));
  return (
    <div className="studio-page">
      <Heading eyebrow="إعدادات المنصة" title="الترحيب والهوية والنصوص" text="اختر فيديو الترحيب للجميع، وأضف فيديوهاتك، وعدّل هوية المنصة من مكان واحد. التغييرات محفوظة على الخادم." />
      <WelcomeVideoManager/>
      <h2>اسم المنصة وهويتها</h2>
      <form className="studio-form" onSubmit={(e) => { e.preventDefault(); run(async () => {
        const saved = await api("/manage/studio/settings", "PUT", form);
        setForm(saved); q.setData(saved); window.dispatchEvent(new Event("rayat-branding-changed")); toast("تم حفظ إعدادات الهوية.");
      }); }}>
        <Field label="اسم المنصة"><input maxLength={80} value={form.platformName} onChange={(e) => set("platformName", e.target.value)} /></Field>
        <Field label="الشعار النصي"><input maxLength={200} value={form.tagline} onChange={(e) => set("tagline", e.target.value)} /></Field>
        <Field label="لون الهوية"><input maxLength={16} dir="ltr" value={form.accent} onChange={(e) => set("accent", e.target.value)} /></Field>
        <Field label="نص التذييل"><input maxLength={300} value={form.footer} onChange={(e) => set("footer", e.target.value)} /></Field>
        <Field label="خارطة التطوير (نص حر)"><textarea rows={5} value={form.roadmap || ""} onChange={(e) => set("roadmap", e.target.value)} /></Field>
        <label className="studio-check"><input type="checkbox" checked={form.notificationsEnabled} onChange={(e) => set("notificationsEnabled", e.target.checked)} /> تفعيل مركز الإشعارات</label>
        <h3>أنواع الإشعارات</h3>
        <div className="studio-checks">
          {Object.entries(form.notificationTypes || {}).map(([k, v]: any) => (
            <label key={k} className="studio-check"><input type="checkbox" checked={!!v} onChange={(e) => setForm((x: any) => ({ ...x, notificationTypes: { ...x.notificationTypes, [k]: e.target.checked } }))} /> {labels[k] || k}</label>
          ))}
        </div>
        <button className="primary" disabled={busy}>{busy ? "جارٍ الحفظ…" : "حفظ الإعدادات"}</button>
      </form>
    </div>
  );
}

export function MaintenancePage() {
  const q = useData<any>("/manage/studio/maintenance");
  const [form, setForm] = useState<any>(null);
  const { busy, run } = useAction();
  const toast = useToast();
  useEffect(() => { if (q.data) setForm(structuredClone(q.data)); }, [q.data]);
  useUnsaved(!!form && !!q.data && JSON.stringify(form)!==JSON.stringify(q.data), "إعدادات المنصة");
  if (q.loading && !form) return <Loading />;
  if (q.error) return <ErrorBox text={q.error} retry={q.reload} />;
  if (!form) return null;
  const set = (k: string, v: any) => setForm((x: any) => ({ ...x, [k]: v }));
  return (
    <div className="studio-page">
      <Heading eyebrow="وضع الصيانة الآمن" title="أوقف التسجيل أو النشر دون تعطيل الطلاب" text="القراءة والتعلّم والتسليم تبقى متاحة؛ يُمنع فقط تسجيل حسابات جديدة ونشر/إنشاء لابات أثناء الصيانة." />
      <form className="studio-form" onSubmit={(e) => { e.preventDefault(); run(async () => {
        const saved = await api("/manage/studio/maintenance", "PUT", form);
        setForm(saved); q.setData(saved); toast(form.enabled ? "تم تفعيل وضع الصيانة." : "تم إيقاف وضع الصيانة.");
      }); }}>
        <label className="studio-check"><input type="checkbox" checked={form.enabled} onChange={(e) => set("enabled", e.target.checked)} /> تفعيل وضع الصيانة</label>
        <label className="studio-check"><input type="checkbox" checked={form.blockRegistration} onChange={(e) => set("blockRegistration", e.target.checked)} /> منع تسجيل حسابات جديدة</label>
        <label className="studio-check"><input type="checkbox" checked={form.blockPublishing} onChange={(e) => set("blockPublishing", e.target.checked)} /> منع نشر وإنشاء المختبرات</label>
        <Field label="الرسالة الظاهرة للمستخدم"><textarea rows={2} maxLength={300} value={form.message} onChange={(e) => set("message", e.target.value)} /></Field>
        <button className="primary" disabled={busy}>{busy ? "جارٍ الحفظ…" : "حفظ الحالة"}</button>
      </form>
    </div>
  );
}

/** Advanced editor: literally every field of the lab definition is editable. */
export function StudioJsonEditor() {
  const [id, setId] = useState("");
  const [text, setText] = useState("");
  const [error, setError] = useState("");
  const { busy, run } = useAction();
  const toast = useToast();
  const load = async (labId: string) => {
    if (!labId) { setText(""); return; }
    try {
      const full: any = await api("/manage/labs/" + labId);
      setText(JSON.stringify({ lab: full.lab, definition: full.definition }, null, 2));
      setError("");
    } catch (e: any) { setError(e.message); }
  };
  useEffect(() => { load(id); }, [id]);
  const parsed = useMemo(() => { try { return JSON.parse(text); } catch { return null; } }, [text]);
  return (
    <div className="studio-page">
      <Heading eyebrow="متقدم" title="المحرّر الكامل لتعريف المختبر" text="عدّل أي حقل في JSON التعريف: الصور، الأسئلة، الخيارات، الأوزان، الوقت، المهارات، المتطلبات، الكتل. يُتحقق من الصحة على الخادم قبل الحفظ." />
      <div className="studio-form-row"><LabSelect value={id} onChange={setId} /><button disabled={!id} onClick={() => load(id)}>إعادة التحميل</button></div>
      {error && <ErrorBox text={error} />}
      {id && (
        <>
          <textarea className="studio-json" dir="ltr" spellCheck={false} value={text} onChange={(e) => setText(e.target.value)} aria-label="تعريف المختبر JSON" />
          <p className={parsed ? "studio-ok" : "studio-error"}>{parsed ? "صيغة JSON صحيحة" : "صيغة JSON غير صحيحة"}</p>
          <button className="primary" disabled={!parsed || busy} onClick={() => run(async () => {
            await api("/manage/labs/" + id, "PUT", {
              name: parsed.lab.name, description: parsed.lab.description,
              kind: parsed.lab.kind, totalPoints: parsed.lab.totalPoints,
              minutes: parsed.lab.minutes, revision: parsed.lab.revision,
              definition: parsed.definition,
            });
            toast("تم حفظ التعريف الكامل.");
            await load(id);
          })}>حفظ التعريف</button>
        </>
      )}
    </div>
  );
}
