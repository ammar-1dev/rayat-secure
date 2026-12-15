import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { toDataURL } from "qrcode";
import { api } from "./api";
import { Heading, Loading, ErrorBox, Empty, useData } from "./ui";
import { AssetImage } from "./AssetPicker";
import "./studio.css";

function Bar({ value }: { value: number }) {
  return (
    <div className="skill-bar" role="img" aria-label={value + "%"}>
      <span style={{ width: Math.max(0, Math.min(100, value)) + "%" }} />
    </div>
  );
}

/** Suggestion #2 — Skill Matrix instead of grades only. */
export function SkillMatrixPage() {
  const q = useData<any>("/skills/matrix");
  return (
    <div className="studio-page">
      <Heading eyebrow="D05 / مصفوفة المهارات" title="مصفوفة تقدّم مهاراتك" text="مؤشرات مشتقة من لابات المهارة ومحاولاتك داخل المنصة: نسبة الإكمال ومتوسط الاختبارات. ليست اعتمادًا مهنيًا أو قياسًا شاملًا لكل قدراتك." />
      {q.loading && <Loading />}
      {q.error && <ErrorBox text={q.error} retry={q.reload} />}
      {q.data && (
        <>
          <div className="studio-kpis">
            <div><b>{q.data.overall}%</b><span>المستوى الكلي</span></div>
            <div><b>{(Array.isArray(q.data.skills)?q.data.skills:[]).length}</b><span>مهارة مُقاسة</span></div>
          </div>
          {(Array.isArray(q.data.skills)?q.data.skills:[]).length === 0 ? <Empty title="لا توجد مهارات بعد" /> : (
            <div className="skill-table" role="table" aria-label="قياسات مهاراتك حسب السجل">
              <div className="skill-row head" role="row"><span role="columnheader">المهارة</span><span role="columnheader">المستوى</span><span role="columnheader">التقدم</span><span role="columnheader">المختبرات</span><span role="columnheader">متوسط الاختبار</span></div>
              {q.data.skills.map((s: any) => (
                <div className="skill-row" role="row" key={s.name}>
                  <span role="cell"><b>{s.name}</b></span>
                  <span role="cell" className="studio-pill">{s.level}</span>
                  <span role="cell"><Bar value={s.progress} /><small>{s.progress}%</small></span>
                  <span role="cell">{s.completedLabs}/{s.totalLabs}</span>
                  <span role="cell">{s.averageExam}%</span>
                </div>
              ))}
            </div>
          )}
          <div className="studio-quick">
            <Link to="/skills/review">مراجعة الأخطاء والخطوات المقترحة</Link>
            <Link to="/skills/recommend">المسار المقترح لك</Link>
            <Link to="/certificates">شهاداتي</Link>
          </div>
        </>
      )}
    </div>
  );
}

/** Suggestion #5 — learn from mistakes without ever revealing the answer key. */
export function ErrorReviewPage() {
  const q = useData<any>("/skills/review");
  return (
    <div className="studio-page">
      <Heading eyebrow="مراجعة الأخطاء" title="تعلّم من الأخطاء بدل معرفة النتيجة فقط" text="تُجمّع الأخطاء حسب المهارة وتقترح خمس خطوات تدريجية. لا تُعرض الإجابة الصحيحة ولا مفتاح العلم، احترامًا لسرية الاختبارات." />
      {q.loading && <Loading />}
      {q.error && <ErrorBox text={q.error} retry={q.reload} />}
      {q.data && ((Array.isArray(q.data.items)?q.data.items:[]).length === 0
        ? <Empty title="لا توجد أخطاء مسجلة — أحسنت!" />
        : <div className="review-grid">
            {q.data.items.map((x: any, i: number) => (
              <article className="studio-card" key={i}>
                <div className="studio-card-head"><h3>{x.skill}</h3><span className="studio-pill danger">{x.wrongCount} خطأ</span></div>
                <p className="muted">{x.labName}</p>
                <p>{x.question}</p>
                {x.guidance && <p className="studio-note">إرشاد: {x.guidance}</p>}
                <ol className="review-steps">{x.steps.map((s: string) => <li key={s}>{s}</li>)}</ol>
                <div className="studio-chips">{x.suggestedLabs.map((l: any) => <Link key={l.id} to={l.url}>{l.name}</Link>)}</div>
              </article>
            ))}
          </div>)}
    </div>
  );
}

/** Suggestion #1 — smart, gradually unlocked learning paths. */
export function LearningPathsPage() {
  const q = useData<any>("/skills/recommend");
  return (
    <div className="studio-page">
      <Heading eyebrow="مسارات التعلّم الذكية" title="الخطوة التالية المناسبة لمستواك" text="يُحدّد المستوى من أدائك الفعلي، وتُفتح المختبرات تدريجيًا بعد استيفاء المتطلبات السابقة، مع إظهار المهارة والصورة والمستوى." />
      {q.loading && <Loading />}
      {q.error && <ErrorBox text={q.error} retry={q.reload} />}
      {q.data && (
        <>
          <div className="studio-kpis">
            <div><b>{q.data.level}</b><span>مستواك الحالي</span></div>
            <div><b>{q.data.averageExam}%</b><span>متوسط الاختبارات</span></div>
            <div><b>{q.data.completed}</b><span>لاب مكتمل</span></div>
          </div>
          <div className="path-grid">
            {(Array.isArray(q.data?.next)?q.data.next:[]).map((x: any, i: number) => (
              <article className={"path-card" + (x.prerequisitesMet ? "" : " locked")} key={x.labId}>
                <AssetImage id={x.coverUrl ? x.coverUrl.split("/")[3] : null} className="path-cover" />
                <div className="path-body">
                  <span className="studio-pill">{i + 1} · {x.difficulty}</span>
                  <h3>{x.name}</h3>
                  <p>{x.reason}</p>
                  <div className="studio-chips">{(Array.isArray(x.skills)?x.skills:[]).map((s: string) => <span key={s}>{s}</span>)}</div>
                  {!x.prerequisitesMet && <small>متطلبات ناقصة: {(Array.isArray(x.missing)?x.missing:[]).length}</small>}
                  <Link className="button" to={x.url}>{x.prerequisitesMet ? "ابدأ الآن" : "عرض المتطلبات"}</Link>
                </div>
              </article>
            ))}
          </div>
          {(Array.isArray(q.data.next)?q.data.next:[]).length === 0 && <Empty title="أكملت كل المسارات المتاحة" />}
        </>
      )}
    </div>
  );
}

/** Suggestion #4 — certificate with unique number, QR and public verification. */
export function CertificatesPage() {
  const q = useData<any>("/certificates/me");
  const [qr, setQr] = useState<Record<string, string>>({});
  useEffect(() => {
    const certs = q.data?.certificates || [];
    let live = true;
    (async () => {
      const next: Record<string, string> = {};
      for (const c of certs) {
        try {
          next[c.number] = await toDataURL(window.location.origin + c.verifyUrl, {
            width: 180, margin: 1, errorCorrectionLevel: "M",
          });
        } catch { /* QR is a convenience; the number still verifies */ }
      }
      if (live) setQr(next);
    })();
    return () => { live = false; };
  }, [q.data]);
  return (
    <div className="studio-page">
      <Heading eyebrow="الإنجازات والشهادات" title="شهادات مرتبطة بمهارات حقيقية" text="تُمنح عند إكمال مسار كامل، برقم فريد موقّع رقمياً، رمز QR وصفحة تحقق عامة، وتاريخ إصدار والمهارات التي استندت إليها." />
      {q.loading && <Loading />}
      {q.error && <ErrorBox text={q.error} retry={q.reload} />}
      {q.data && ((Array.isArray(q.data.certificates)?q.data.certificates:[]).length === 0
        ? <Empty title="أكمل مسارًا كاملًا للحصول على أول شهادة"><Link to="/skills/recommend">اعرض المسار المقترح</Link></Empty>
        : <div className="cert-grid">
            {q.data.certificates.map((c: any) => (
              <article className="cert-card" key={c.number}>
                <div className="cert-head"><span className="eyebrow">{c.issuer}</span><h3>{c.pathName}</h3></div>
                <p>ممنوحة إلى <b>{c.holder}</b></p>
                <p className="muted">تاريخ الإصدار: {new Date(c.issuedAtUtc).toLocaleDateString("ar")} · {c.labCount} لاب</p>
                <div className="studio-chips">{c.skills.map((s: string) => <span key={s}>{s}</span>)}</div>
                <div className="cert-bottom">
                  {qr[c.number] ? <img src={qr[c.number]} alt="رمز التحقق QR" width={120} /> : <span className="muted">QR…</span>}
                  <div><small className="mono" dir="ltr">{c.number}</small><Link to={c.verifyUrl}>صفحة التحقق العامة</Link></div>
                </div>
              </article>
            ))}
          </div>)}
    </div>
  );
}

export function CertificateVerifyPage() {
  const { number } = useParams();
  const q = useData<any>(number ? "/certificates/verify/" + encodeURIComponent(number) : null);
  const [qr, setQr] = useState("");
  useEffect(() => {
    if (!q.data?.valid || !number) return;
    toDataURL(window.location.origin + "/verify/" + number, { width: 160, margin: 1 })
      .then(setQr).catch(() => {});
  }, [q.data, number]);
  return (
    <div className="studio-page">
      <Heading eyebrow="تحقق عام" title="التحقق من شهادة RayatSecure" text="أدخل رقم الشهادة أو امسح رمز QR. لا تتطلب هذه الصفحة تسجيل دخول، ولا تعرض أسرارًا أو مفاتيح أو إجابات." />
      {q.loading && <Loading />}
      {q.error && <div className="quality-verdict bad"><b>⛔ شهادة غير صالحة</b><span>{q.error}</span></div>}
      {q.data?.valid && (
        <div className="quality-verdict ok">
          <b>✅ الشهادة صالحة ومكتملة</b>
          <span>تحقّقنا من توقيع الرقم ومن إكمال كل لابات المسار في سجل المنصة.</span>
        </div>
      )}
      {q.data?.valid && (
        <div className="cert-verify">
          {qr && <img src={qr} alt="QR" width={160} />}
          <div>
            <p>الاسم: <b>{q.data.holder}</b></p>
            <p>المسار: <b>{q.data.pathName}</b></p>
            <p>تاريخ الإصدار: {new Date(q.data.issuedAtUtc).toLocaleDateString("ar")}</p>
            <p>جهة الإصدار: {q.data.issuer} · عدد المختبرات: {q.data.labCount}</p>
            <div className="studio-chips">{q.data.skills.map((s: string) => <span key={s}>{s}</span>)}</div>
            <small className="mono" dir="ltr">{q.data.number}</small>
          </div>
        </div>
      )}
      <div className="studio-quick"><Link to="/">العودة للرئيسية</Link></div>
    </div>
  );
}
