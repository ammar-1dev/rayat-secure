import {useStudentGuide} from './StudentGuide';
import {ShapeBackdrop} from './Brand';
import { FocusBlock, isFocus } from "./FocusBlocks";
import { RichText } from "./RichText";
import { useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import {
  ArrowLeft,
  BookOpen,
  CheckCircle2,
  CircleX,
  Clock3,
  Layers3,
  ShieldCheck,
  Trophy,
} from "lucide-react";
import { api } from "./api";
import {
  useAuth,
  useData,
  useAction,
  Heading,
  Loading,
  ErrorBox,
  Empty,
  Badge,
  date,
} from "./ui";
export function elapsed(seconds: number) {
  const n = Math.max(0, Math.floor(seconds || 0)),
    h = Math.floor(n / 3600),
    m = Math.floor((n % 3600) / 60);
  return `${h ? h + " س و " : ""}${m} د و ${n % 60} ث`;
}
export function LabOverview() {
  const guide=useStudentGuide();
  const { id } = useParams(),
    { user } = useAuth(),
    q = useData("/labs/" + id + "/overview"),
    enrollment = useData(
      user?.role === "Student" ? "/play/labs/" + id + "/enrollment" : null,
    ),
    { busy, run } = useAction(),
    navigate = useNavigate();
  if (q.loading && !q.data) return <Loading />;
  if (q.error) return <ErrorBox text={q.error} retry={q.reload} />;
  if (!q.data) return null;
  const { lab, modules, finalTest, sectionCount } = q.data,
    e = enrollment.data;
  return (
    <div className="r10-overview lab-x">
      <Heading
        eyebrow="قبل أن تبدأ"
        title={lab.name}
        text="تعرّف على مسار التعلم قبل التسجيل والبدء."
      >
        <Link to="/" className="button secondary">
          كل المختبرات
        </Link>
      </Heading>

      {/* ══ الحاوية الزجاجية الموحّدة ══ */}
      <section className="labx-shell" aria-label="لوحة المختبر">
        <i className="labx-hud tl" aria-hidden="true" />
        <i className="labx-hud tr" aria-hidden="true" />
        <i className="labx-hud bl" aria-hidden="true" />
        <i className="labx-hud br" aria-hidden="true" />
        <div className="labx-grid">
          {/* ─── اليسار: الخط الزمني ─── */}
          <div className="labx-map" tabIndex={0} role="region" aria-label="خريطة المحتوى">
            <header className="labx-map-head">
              <span className="labx-eyebrow"><Layers3 size={15}/> خريطة المحتوى</span>
              <span className="labx-chips">
                <span className="labx-chip">{modules.length} وحدات</span>
                <span className="labx-chip">{sectionCount} أقسام</span>
                {finalTest && <span className="labx-chip is-final">اختبار نهائي</span>}
              </span>
            </header>
            <ol className="labx-timeline">
              {modules.map((m: any, i: number) => (
                <li className={"labx-node" + (i === 0 ? " is-active" : "") + (i < 2 ? " is-done" : "")} key={m.id}>
                  <span className="labx-bullet" aria-hidden="true">{i < 2 ? "✓" : i + 1}</span>
                  <div className="labx-node-body">
                    <div className="labx-node-title">
                      <span className="labx-unit">الوحدة {i + 1}</span>
                      <strong>{String(m.name).replace(/^الوحدة\s*[\u0660-\u0669\d]+\s*[—–-]\s*/, "")}</strong>
                    </div>
                    <ul className="labx-sections">
                      {m.sections.map((sec: any) => (
                        <li key={sec.id}>
                          <span>{sec.title}</span>
                          <Badge value={sec.type} />
                        </li>
                      ))}
                    </ul>
                  </div>
                </li>
              ))}
              {finalTest && (
                <li className="labx-node is-final" key="final">
                  <span className="labx-bullet" aria-hidden="true"><Trophy size={13}/></span>
                  <div className="labx-node-body">
                    <div className="labx-node-title">
                      <span className="labx-unit">الحصاد</span>
                      <strong>{finalTest.title || "الاختبار النهائي"}</strong>
                    </div>
                    <ul className="labx-sections">
                      <li>
                        <span>
                          {finalTest.type === "Practical"
                            ? `${finalTest.count} أهداف داخل محاكاة عملية`
                            : `${finalTest.count} سؤالًا · محاولة واحدة كاملة`}
                        </span>
                        <Badge value={finalTest.type || "Exam"} />
                      </li>
                    </ul>
                  </div>
                </li>
              )}
            </ol>
          </div>

          {/* ─── اليمين: البطاقة التعريفية + CTA ─── */}
          <aside className="labx-hero">
            <span className="labx-eyebrow labx-eyebrow-gold"><ShieldCheck size={14}/> لاب تعليمي · {lab.difficulty || "متوسط"}</span>
            <h2 className="labx-title">{lab.name}</h2>
            <p className="labx-desc">{lab.description || "تعرّف على الموضوعات والأنشطة التالية، ثم سجل لتبدأ رحلتك."}</p>

            <div className="labx-stats">
              <div className="labx-stat">
                <Clock3 size={19}/>
                <bdi>{lab.minutes}</bdi><span>دقيقة تقديرية</span>
              </div>
              <div className="labx-stat">
                <Trophy size={19}/>
                <bdi>{lab.totalPoints}</bdi><span>نقطة متاحة</span>
              </div>
              <div className="labx-stat">
                <Layers3 size={19}/>
                <bdi>{sectionCount}</bdi><span>قسمًا تفاعليًا</span>
              </div>
            </div>

            <ol className="labx-steps" aria-label="خطوات الالتحاق">
              <li className="is-done"><span>١</span>استكشف المحتوى</li>
              <li className={e?.enrolled ? "is-done" : ""}><span>٢</span>سجّل في المختبر</li>
              <li className={e?.runId ? "is-done" : ""}><span>٣</span>ابدأ التدريب</li>
            </ol>

            <div className="labx-cta">
              {!user ? (
                <Link className="button primary labx-cta-btn" to="/login">سجّل الدخول للتسجيل</Link>
              ) : user.role !== "Student" ? (
                <span className="labx-cta-note">هذه رحلة الطالب؛ المعاينة للمؤلف من الباني.</span>
              ) : enrollment.loading ? (
                <Loading />
              ) : enrollment.error ? (
                <ErrorBox text={enrollment.error} retry={enrollment.reload} />
              ) : e?.finishedAt ? (
                <Link className="button primary labx-cta-btn" to={"/results/" + e.runId}>عرض ملخص النتيجة</Link>
              ) : e?.enrolled ? (
                <button
                  className="labx-cta-btn"
                  disabled={busy}
                  onClick={() =>
                    run(async () => {
                      if (e.runId) { navigate("/play/" + e.runId); return; }
                      const start = async () => { const r = await api('/play/labs/' + id + '/start', 'POST', {}); navigate('/play/' + r.id); };
                      if (lab.kind === 'Exam') await guide.beforeExam(start); else await start();
                    })
                  }
                >
                  {e.runId ? "متابعة المختبر" : "ابدأ التدريب"} <ArrowLeft size={18} />
                </button>
              ) : (
                <button
                  className="labx-cta-btn"
                  disabled={busy}
                  onClick={() =>
                    run(async () => {
                      const result = await api("/play/labs/" + id + "/enroll", "POST", {});
                      enrollment.setData(result);
                    }, "تم التسجيل في المختبر. يمكنك البدء الآن.")
                  }
                >
                  ابدأ التدريب <ArrowLeft size={18} />
                </button>
              )}
              <small className="labx-cta-hint">
                التسجيل لا يبدأ أي مؤقت · المؤقت يبدأ بعد زر «بدء الاختبار» فقط
              </small>
            </div>
          </aside>
        </div>

        {/* ─── الشريط السفلي: المتطلبات + خريطة التقدم ─── */}
        <div className="labx-bar">
          <div className="labx-bar-block">
            <span className="labx-bar-label"><ShieldCheck size={15}/> متطلبات الإنجاز</span>
            <div className="labx-reqs">
              <span className="labx-req"><i className="is-on"/>استكمال كل الأقسام</span>
              <span className="labx-req"><i className="is-on"/>مشاهدة الفيديو كاملًا</span>
              <span className="labx-req"><i className="is-on"/>اجتياز الاختبار النهائي</span>
            </div>
          </div>
          <div className="labx-bar-sep" aria-hidden="true"/>
          <div className="labx-bar-block labx-bar-progress">
            <span className="labx-bar-label"><Layers3 size={15}/> خريطة التقدم</span>
            <div className="labx-track" aria-label="مخطط الوحدات">
              {modules.map((m: any, i: number) => (
                <span key={m.id} className={"labx-tick" + (i === 0 ? " is-now" : i < 2 ? " is-done" : "")} title={m.name}/>
              ))}
            </div>
            <small className="labx-bar-note">
              {e?.runId ? "متابعة من حيث توقفت" : "لم يبدأ بعد"} · تُحفظ كل خطوة تلقائيًا
            </small>
          </div>
        </div>
      </section>
    </div>
  );
}
function ExamResults({ exams }: any) {
  const list:any[] = Array.isArray(exams)?exams:[];
  return (
    <section className="exam-results">
      <h3>نتائج الاختبارات</h3>
      {list.length ? (
        list.map((e: any) => (
          <div className="exam-result" key={e.id}>
            <div>
              <strong>{e.title}</strong>
              <small>ميزانية الاختبار الأساسية: {e.maximumPoints} نقطة</small>
            </div>
            {(Array.isArray(e.attempts)?e.attempts:[]).length ? (
              <ul>
                {e.attempts.map((a: any) => (
                  <li key={a.number} className={a.submittedAt?(a.passed?'result-pass-row':'result-fail-row'):''}>
                    <span>المحاولة {a.number}</span>
                    <span className="result-row-status">
                      {a.submittedAt&&(a.passed?<CheckCircle2 size={16}/>:<CircleX size={16}/>)}{a.submittedAt
                        ? a.passed
                          ? "ناجح"
                          : "لم تنجح"
                        : "لم تُسلّم"}
                    </span>
                    <b>{a.percentage}%</b>
                    <span>
                      {a.awardedPoints} / {e.maximumPoints} نقطة {a.warningCount>0&&<small> · إنذارات للمراجعة: {a.warningCount}</small>}
                    </span>
                  </li>
                ))}
              </ul>
            ) : (
              <span>لم يبدأ هذا الاختبار.</span>
            )}
          </div>
        ))
      ) : (
        <p>هذا المختبر لا يحتوي اختبارات.</p>
      )}
    </section>
  );
}
export function RunResults() {
  const { id } = useParams(),
    q = useData("/play/runs/" + id + "/summary");
  if (q.loading && !q.data) return <Loading />;
  if (q.error) return <ErrorBox text={q.error} retry={q.reload} />;
  if (!q.data) return null;
  const r = q.data;
  return (
    <>
      <Heading
        eyebrow="نتائجك"
        title={r.name}
        text={
          r.finishedAt
            ? "النتيجة مثبتة. لا إعادة للاختبارات أو تسجيل نقاط جديدة."
            : "ملخص تقدمك الحالي؛ لم ينته المختبر بعد."
        }
      >
        <Link to="/student" className="button secondary">
          نظرة عامة
        </Link>
      </Heading>
      <section className="panel results-panel">
        <div className="result-emblem">
          <Trophy size={40} />
          <h2>{r.finishedAt ? "ملخص المختبر المنتهي" : "ملخص التقدم"}</h2>
        </div>
        <div className="result-metrics">
          <div>
            <small>النقاط المحصلة / الإجمالي</small>
            <strong>
              {r.points} / {r.totalPoints}
            </strong>
          </div>
          <div>
            <small>من البداية حتى {r.finishedAt ? "الإنهاء" : "الآن"}</small>
            <strong>{elapsed(r.elapsedSeconds)}</strong>
          </div>
        </div>
        <p className="muted">
          الزمن يشمل فترات الخروج والاستراحة، وليس قياسًا للانتباه. البداية:{" "}
          {date(r.startedAt)}
          {r.finishedAt && " · النهاية: " + date(r.finishedAt)}
        </p>
        {r.roomId && (
          <div className="notice">نتيجة غرفة؛ لا تضاف إلى النقاط العامة.</div>
        )}
        <ExamResults exams={r.exams} />
        {r.finishedAt && (
          <div className="notice result-saved-note">
            <h3>انتهى المختبر وحُفظ ملخص النتيجة</h3>
            <p>
              يمكنك الاطلاع على الشرح دون إعادة اختبارات أو منح نقاط إضافية.
            </p>
            <Link className="button primary" to="/">
              إنهاء المختبر والعودة للشاشة الرئيسية
            </Link>
          </div>
        )}
        <div className="actions">
          {r.finishedAt ? (
            <Link className="button primary" to={"/review/" + id}>
              <BookOpen size={18} />
              مراجعة الشرح — اطلاع فقط
            </Link>
          ) : (
            <Link className="button primary" to={"/play/" + id}>
              متابعة الدراسة
            </Link>
          )}
        </div>
      </section>
    </>
  );
}
export function LessonReview() {
  const { id } = useParams(),
    q = useData("/play/runs/" + id + "/review");
  if (q.loading && !q.data) return <Loading />;
  if (q.error) return <ErrorBox text={q.error} retry={q.reload} />;
  if (!q.data) return null;
  return (
    <>
      <Heading
        eyebrow="للعرض فقط"
        title={q.data.name}
        text="اطلاع على الشرح فقط — دون اختبارات أو إجابات أو احتساب نشاط."
      >
        <Link className="button secondary" to={"/results/" + id}>
          ملخص النتيجة
        </Link>
      </Heading>
      <div className="notice">
        <BookOpen />
        هذه مساحة مراجعة منفصلة؛ لا تعيد فتح المحاولة ولا تمنح نقاطًا.
      </div>
      {(Array.isArray(q.data?.content?.sections)?q.data.content.sections:[]).length ? (
        q.data.content.sections.map((s: any) => (
          <section className="panel review-lesson" key={s.id}>
            <h2>{s.title}</h2>
            <RichText value={s.content} />
            {s.blocks.map((b: any) => (
              <section key={b.id}>
                {!isFocus(b.kind) && <h3>{b.title}</h3>}
                {isFocus(b.kind) ? (
                  <FocusBlock block={b} />
                ) : b.kind === "Text" ? (
                  <RichText value={b.text} />
                ) : b.kind === "Image" ? (
                  <img
                    className="lesson-image"
                    src={b.url}
                    alt={b.title || "شرح مصور"}
                  />
                ) : (
                  <video controls preload="metadata" src={b.url} />
                )}
              </section>
            ))}
          </section>
        ))
      ) : (
        <Empty
          title="لا يوجد شرح مستقل للمراجعة"
          text="أسئلة الاختبارات لا تُعرض في وضع الاطلاع."
        />
      )}
    </>
  );
}
function ProgressEntry({ r }: any) {
  const [open, setOpen] = useState(false),
    q = useData(open ? "/play/runs/" + r.id + "/summary" : null);
  return (
    <>
      <tr>
        <td>
          <strong>{r.name}</strong>
        </td>
        <td>{r.roomId ? "غرفة" : "تعلّم عام"}</td>
        <td>
          {r.points} / {r.totalPoints}
        </td>
        <td>
          {r.finishedAt
            ? elapsed(
                (new Date(r.finishedAt).getTime() -
                  new Date(r.createdAt).getTime()) /
                  1000,
              )
            : "جارٍ التعلم"}
        </td>
        <td>
          {r.finishedAt ? (
            <>
              <button
                className="secondary"
                aria-expanded={open}
                onClick={() => setOpen(!open)}
              >
                {open ? "إخفاء التفاصيل" : "نتائج الاختبارات"}
              </button>{" "}
              <Link to={"/results/" + r.id}>ملخص المختبر</Link>
            </>
          ) : (
            <Link className="button small" to={"/play/" + r.id}>
              متابعة
            </Link>
          )}
        </td>
      </tr>
      {open && (
        <tr>
          <td colSpan={5}>
            {q.loading && !q.data ? (
              <Loading />
            ) : q.error ? (
              <ErrorBox text={q.error} retry={q.reload} />
            ) : q.data ? (
              <ExamResults exams={q.data.exams} />
            ) : null}
          </td>
        </tr>
      )}
    </>
  );
}
export function ProgressOverview({ q }: any) {
  return q.loading ? (
    <Loading />
  ) : q.error ? (
    <ErrorBox text={q.error} retry={q.reload} />
  ) : !(Array.isArray(q.data)?q.data:[]).length ? (
    <Empty title="ابدأ أول تجربة لك">
      <Link to="/" className="button">
        استكشف المختبرات
      </Link>
    </Empty>
  ) : (
    <>
      <p className="muted">
        المختبر المنتهي يفتح الملخص لا المشغل. الزمن أدناه يشمل الاستراحات.
      </p>
      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              <th>المختبر</th>
              <th>السياق</th>
              <th>المحصل / الإجمالي</th>
              <th>الوقت حتى الإنهاء</th>
              <th>التفاصيل</th>
            </tr>
          </thead>
          <tbody>
            {(Array.isArray(q.data)?q.data:(q.data?.rows||q.data?.items||[])).map((r: any) => (
              <ProgressEntry key={r.id} r={r} />
            ))}
          </tbody>
        </table>
      </div>
    </>
  );
}
