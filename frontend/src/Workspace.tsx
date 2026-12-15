import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { api } from "./api";
import { Heading, Loading, ErrorBox, useAction, useToast, useData } from "./ui";
import { AssetImage } from "./AssetPicker";
import "./studio.css";
import { useUnsaved } from "./InterfaceSafety";
import { ResourceLink } from "./InPageResource";
import { labels } from "./ui";

/** Suggestion #12 — one professional workspace per lab instead of scattered pages. */
export function WorkspacePage() {
  const { labId } = useParams();
  const q = useData<any>(labId ? "/workspace/" + labId : null);
  const notes = useData<any>(labId ? "/workspace/" + labId + "/notes" : null);
  const [text, setText] = useState("");
  const { busy, run } = useAction();
  const toast = useToast();
  useEffect(() => { if (notes.data?.notes) setText(notes.data.notes.text || ""); }, [notes.data]);
  useUnsaved(text !== (notes.data?.notes?.text || ""), "ملاحظات مساحة العمل");
  if (q.loading) return <Loading />;
  if (q.error) return <ErrorBox text={q.error} retry={q.reload} />;
  if (!q.data) return null;
  const d = q.data;
  return (
    <div className="studio-page">
      <div className="workspace-hero">
        {d.lab.coverUrl && <AssetImage id={d.lab.coverUrl.split("/")[3]} className="workspace-cover" />}
        <div>
          <span className="eyebrow">مساحة عمل موحّدة · {labels[d.lab.difficulty] || d.lab.difficulty}</span>
          <Heading title={d.lab.name} text={d.lab.description} />
          <div className="studio-chips">{d.lab.skills.map((s: string) => <span key={s}>{s}</span>)}</div>
        </div>
      </div>

      <div className="studio-kpis">
        <div><b>{d.lab.totalPoints}</b><span>إجمالي النقاط</span></div>
        <div><b>{d.lab.minutes}</b><span>المدة بالدقائق</span></div>
        <div><b>{d.progress.completedTasks}/{d.progress.tasks}</b><span>أقسام مكتملة</span></div>
        <div><b>{d.progress.points}</b><span>نقاطك حتى الآن</span></div>
      </div>

      <div className="workspace-columns">
        <div>
          <section className="studio-panel"><h2>الأهداف المطلوبة</h2><p>{d.lab.objectives || "لم يحدّد المؤلف أهدافًا بعد."}</p></section>
          <section className="studio-panel"><h2>الأدوات والموارد</h2>
            <p>{d.lab.tools || "—"}</p>
            <div className="resource-list">
              {d.resources.length === 0 && <span className="muted">لا توجد ملفات مرفقة.</span>}
              {d.resources.map((r: any) => <ResourceLink key={r.id} url={r.url} name={r.name}/>)}
            </div>
          </section>
          <section className="studio-panel"><h2>قائمة المهام والأقسام</h2>
            <div className="task-list">
              {d.sections.map((s: any, i: number) => (
                <div className="task-row" key={s.id}>
                  <span className="task-index">{i + 1}</span>
                  {s.imageUrl && <AssetImage id={s.imageUrl.split("/")[3]} className="task-thumb" />}
                  <div><b>{s.title}</b><small>{labels[s.type] || s.type} · {s.points} نقطة · {s.expectedMinutes} دقيقة</small></div>
                  <span className="studio-pill">{{Completed:"مكتمل",InProgress:"قيد التنفيذ",NotStarted:"لم يبدأ",EndedIncomplete:"انتهت التجربة دون إكمال القسم"}[s.status as string] || "لم يبدأ"}</span>
                </div>
              ))}
            </div>
          </section>
        </div>
        <div>
          <section className="studio-panel"><h2>تقدمي</h2>
            <p>الحالة: {d.progress.finishedAt ? (d.progress.completionReason === "Completed" ? "مكتمل" : "منتهٍ") : d.progress.runId ? "قيد التنفيذ" : "لم يبدأ"}</p>
            {d.progress.lastSavedAt && <p className="muted">آخر حفظ تلقائي: {new Date(d.progress.lastSavedAt).toLocaleString("ar")}</p>}
            <p className="studio-note">استعادة التقدم: تُحفظ الإجابات تلقائيًا على الخادم؛ أغلق الصفحة أو انقطع الإنترنت وعد إليها وفق قواعد الجلسة الحالية.</p>
            <Link className="button primary" to={d.progress.runId ? (d.progress.finishedAt ? "/results/" : "/play/") + d.progress.runId : "/labs/" + labId}>{d.progress.finishedAt ? "عرض النتيجة" : "متابعة المختبر / التسليم النهائي"}</Link>
          </section>
          <section className="studio-panel"><h2>ملاحظاتي الشخصية</h2>
            <textarea className="workspace-notes" rows={8} maxLength={8000} value={text} onChange={(e) => setText(e.target.value)} aria-label="ملاحظاتي" placeholder="دوّن ملاحظاتك أثناء العمل…" />
            <button disabled={busy} onClick={() => run(async () => {
              const saved=await api("/workspace/" + labId + "/notes", "PUT", { text, updatedAtUtc: new Date().toISOString() });
              notes.setData({notes:saved});toast("تم حفظ ملاحظاتك.");
            })}>حفظ الملاحظات</button>
          </section>
          <section className="studio-panel"><h2>سجل المحاولات</h2>
            {d.attempts.length === 0 ? <span className="muted">لم تبدأ أي محاولة بعد.</span> :
              <div className="table-wrap" tabIndex={0} role="region" aria-label="سجل محاولات الاختبار"><table><caption className="sr-only">سجل محاولات الاختبار</caption><thead><tr><th scope="col">المحاولة</th><th scope="col">الحالة</th><th scope="col">النتيجة</th></tr></thead><tbody>{d.attempts.map((a:any)=><tr key={a.id}><th scope="row">{a.number}</th><td>{a.submittedAt?(a.passed?'ناجح':'غير ناجح'):'جارية'}</td><td>{a.percentage}%</td></tr>)}</tbody></table></div>}
          </section>
        </div>
      </div>
    </div>
  );
}
