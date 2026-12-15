import {TargetPicker,SavedAudience} from './TargetPicker';
import {fromAudience,targetPayload,type TargetSelection} from './targeting';
import {useUnsaved} from './InterfaceSafety';
import { useEffect, useRef, useState } from "react";
import {VgProgress} from './VgControls';
import { Link, useNavigate, useParams } from "react-router-dom";
import {
  ClipboardList,
  FileArchive,
  ShieldCheck,
  Clock,
  Download,
  Plus,
} from "lucide-react";
import { api, request, refresh } from "./api";
import { useAuth, useData, useAction, Loading, ErrorBox, Field } from "./ui";
import { RichEditor, RichText } from "./RichText";
import { DownloadCard } from "./LinkCard";
const root = "/assignments",
  MAX = 250 * 1000 * 1000,
  CHUNK = 4 * 1024 * 1024;
const kinds: Record<string, string> = {
  Report: "تقرير",
  Project: "مشروع",
  Practical: "عملي",
  Research: "بحث",
  Other: "آخر",
};
const zone = "توقيت صنعاء / عدن — UTC+03:00";
const date = (s: string) =>
  new Date(s).toLocaleString("ar-YE", {
    timeZone: "Asia/Aden",
    dateStyle: "medium",
    timeStyle: "short",
  });
const local = (s: string) =>
  new Date(new Date(s).getTime() + 3 * 3600000).toISOString().slice(0, 16);
const utc = (s: string) => new Date(s + "+03:00").toISOString();
const size = (n: number) => (n / 1000000).toFixed(2) + " MB";
const name = (s: string) =>
  s
    .normalize("NFKC")
    .replace(/\p{Cf}/gu, "")
    .trim()
    .replace(/\s+/gu, " ");
const ext = (s: string) =>
  s.toLowerCase().endsWith(".tar.gz")
    ? ".tar.gz"
    : s.slice(s.lastIndexOf(".")).toLowerCase();
export async function downloadCoursework(path: string) {
  await refresh();
  const r = await request(root + "/files/" + path + "/content", {
    headers: { Range: "bytes=0-0" },
  });
  await r.body?.cancel();
  const a = document.createElement("a");
  a.href = "/api" + root + "/files/" + path + "/content";
  a.download = "";
  document.body.append(a);
  a.click();
  a.remove();
}
function DisabledNotice() {
  return (
    <p className="notice">
      نظام التكاليف غير مفعّل حاليًا. لا إنشاء أو انضمام أو تسليم جديد. السجلات
      والملفات السابقة محفوظة، ويمكن لصاحب التكليف استرجاعها.
    </p>
  );
}
function PageHeader({ title, children }: any) {
  return (
    <header className="coursework-header">
      <div>
        <span className="eyebrow">التكليفات الجامعية</span>
        <h1>
          <ClipboardList /> {title}
        </h1>
        <p>تكاليف مستقلة عن المختبرات والغرف التنافسية والمكتبة.</p>
      </div>
      {children}
    </header>
  );
}
export function CourseworkSettingsPage() {
  const q = useData(root + "/settings"),
    { busy, run } = useAction();
  return (
    <>
      <PageHeader title="إدارة نظام التكاليف" />
      {q.error ? (
        <ErrorBox text={q.error} retry={q.reload} />
      ) : !q.data ? (
        <Loading />
      ) : (
        <section className="panel">
          <h2>
            {q.data.enabled ? "نظام التكاليف مفعّل" : "نظام التكاليف متوقف"}
          </h2>
          <p>
            المالك وحده يتحكم بالتفعيل. إيقافه يمنع الإنشاء والانضمام والرفع
            والتسليم الجديد، ولا يحذف أي سجل أو ملف. يظل تنزيل التسليمات السابقة
            متاحًا للدكتور صاحب التكليف.
          </p>
          <p>
            ملف الطالب حتى 250MB (250,000,000 بايت). هذا الحد منفصل عن المكتبة.
          </p>
          <button
            className="primary"
            disabled={busy}
            onClick={() => {
              if (
                confirm(
                  q.data!.enabled
                    ? "إيقاف التسليمات الجديدة الآن مع حفظ كل البيانات؟"
                    : "تفعيل نظام التكاليف للطلاب والدكاترة؟",
                )
              )
                run(async () => {
                  await api(root + "/settings", "PUT", {
                    enabled: !q.data!.enabled,
                    version: q.data!.version,
                  });
                  q.reload();
                });
            }}
          >
            {q.data.enabled ? "إيقاف نظام التكاليف" : "تفعيل نظام التكاليف"}
          </button>
        </section>
      )}
    </>
  );
}
export function CourseworkPage() {
  const { user } = useAuth(),
    nav = useNavigate(),
    [code, setCode] = useState(""),
    [page, setPage] = useState(1),
    q = useData(root + "?page=" + page),
    settings = useData(root + "/settings"),
    { busy, run } = useAction();
  const doctor = user?.role === "Doctor";
  return (
    <>
      <PageHeader title="التكاليف الجامعية">
        {doctor && (
          <Link className="button" to="/assignments/new">
            <Plus size={16} /> إنشاء تكليف
          </Link>
        )}
      </PageHeader>
      {settings.error && (
        <ErrorBox text={settings.error} retry={settings.reload} />
      )}{" "}
      {settings.data && !settings.data.enabled && <DisabledNotice />}
      {!doctor && (
        <form
          className="panel coursework-join"
          onSubmit={(e) => {
            e.preventDefault();
            run(async () => {
              const a = await api(root + "/join", "POST", { code });
              nav("/assignments/" + a.id);
            });
          }}
        >
          <Field
            label="رمز التكليف — 10 أرقام"
            hint="في التكليف الجديد، يلزم أن تكون مستهدفًا أيضًا؛ امتلاك الرمز وحده لا يكفي. التكاليف القديمة تحتفظ بسلوكها."
          >
            <input
              aria-label="رمز التكليف"
              value={code}
              inputMode="numeric"
              pattern="[0-9]{10}"
              maxLength={10}
              required
              dir="ltr"
              onChange={(e) => setCode(e.target.value.replace(/[^0-9]/g, ""))}
            />
          </Field>
          <button
            className="primary"
            disabled={busy || !settings.data?.enabled}
          >
            فتح التكليف
          </button>
        </form>
      )}
      {q.error ? (
        <ErrorBox text={q.error} retry={q.reload} />
      ) : q.loading ? (
        <Loading />
      ) : (
        <>
          <div className="coursework-grid">
            {q.data?.items.map((a: any) => (
              <Link
                className="panel coursework-card"
                to={"/assignments/" + a.id}
                key={a.id}
              >
                <span className="eyebrow">
                  {a.subject} · {kinds[a.kind]}
                </span>
                <h2>{a.title}</h2>
                <p>{a.level} — وصف أكاديمي لا يقيّد الدخول</p>
                <p>
                  <Clock size={15} /> الإغلاق: {date(a.closesAt)}
                </p>
                <small>{zone}</small>
                <span className={"badge " + (a.submitted ? "approved" : "")}>
                  {a.status === "Draft"
                    ? "مسودة"
                    : a.submitted
                      ? "تم تسليمك النهائي"
                      : new Date(a.closesAt) < new Date(q.data!.serverTime)
                        ? "مغلق"
                        : new Date(a.opensAt) > new Date(q.data!.serverTime)
                          ? "لم يبدأ بعد"
                          : "مفتوح"}
                </span>
                {doctor && <span> · {a.submissions} تسليم نهائي</span>}
              </Link>
            ))}
          </div>
          {!q.data?.total && (
            <section className="panel">
              <p>
                {doctor
                  ? "لم تنشئ تكليفًا بعد."
                  : "لا توجد تكاليف في قائمتك؛ أدخل رمزًا يشاركك به الدكتور."}
              </p>
            </section>
          )}
          <div className="actions">
            <button disabled={page === 1} onClick={() => setPage((p) => p - 1)}>
              السابق
            </button>
            <span>صفحة {page}</span>
            <button
              disabled={page * 30 >= (q.data?.total || 0)}
              onClick={() => setPage((p) => p + 1)}
            >
              التالي
            </button>
          </div>
        </>
      )}
    </>
  );
}
function Editor({ initial, audience, onSaved }: any) {
  const [m, setM] = useState(() =>
      initial
        ? {
            ...initial,
            opensAt: local(initial.opensAt),
            closesAt: local(initial.closesAt),
            code: "",
          }
        : {
            subject: "",
            title: "",
            level: "",
            kind: "Report",
            instructions: "",
            opensAt: local(new Date().toISOString()),
            closesAt: local(new Date(Date.now() + 7 * 86400000).toISOString()),
            code: "",
            revision: 0,
          },
    ),
    { busy, run } = useAction(),
    [dirty, setDirty] = useState(false),
    [target,setTarget]=useState<TargetSelection>(()=>fromAudience(audience)),
    [restricted,setRestricted]=useState(!initial||!!initial.targeted);
  useUnsaved(dirty,'مسودة التكليف الجامعي');
  const set = (k: string, v: any) => {
    setM((m: any) => ({ ...m, [k]: v }));
    setDirty(true);
  };
  return (
    <form
      className="panel coursework-editor"
      onSubmit={(e) => {
        e.preventDefault();
        run(async () => {
          const x = await api(
            root + (initial ? "/" + initial.id : ""),
            initial ? "PUT" : "POST",
            { ...m, opensAt: utc(m.opensAt), closesAt: utc(m.closesAt), targeting:restricted?targetPayload(target):null },
          );
          setDirty(false);
          onSaved(initial ? { assignment: x } : x);
        });
      }}
    >
      <h2>{initial ? "تحرير المسودة" : "تكليف جامعي جديد"}</h2>
      <p>
        بعد النشر تُقفل التعليمات والمواعيد لحفظ شروط تسليم واحدة للجميع.
        السنة/المستوى وصف فقط. {restricted?"الدخول يتطلب أن يكون الطالب ضمن القائمة المحفوظة وأن يدخل الرمز.":"هذا تكليف قديم يحتفظ بالدخول بالرمز؛ لن يتغير دون اختيارك تقييده صراحةً."}
      </p>
      <div className="form-grid">
        {[
          ["subject", "اسم المادة"],
          ["title", "عنوان التكليف"],
          ["level", "السنة الدراسية / المستوى"],
        ].map(([k, l]) => (
          <Field key={k} label={l}>
            <input
              required
              maxLength={k === "level" ? 100 : 160}
              value={m[k]}
              onChange={(e) => set(k, e.target.value)}
            />
          </Field>
        ))}
        <Field label="نوع التكليف">
          <select value={m.kind} onChange={(e) => set("kind", e.target.value)}>
            {Object.entries(kinds).map(([k, v]) => (
              <option key={k} value={k}>
                {v}
              </option>
            ))}
          </select>
        </Field>
      </div>
      <Field label="تعليمات التكليف">
        <RichEditor
          value={m.instructions}
          label="تعليمات التكليف"
          onChange={(v) => set("instructions", v)}
          disabled={busy}
        />
      </Field>
      <p className="notice">
        {zone} — جميع المواعيد أدناه بهذا التوقيت، مهما كانت منطقة جهازك. بدء
        رفع الملف قبل الإغلاق لا يكفي؛ يجب أن تنتهي عملية التحقق والتسليم قبل
        الموعد.
      </p>
      <div className="form-row">
        <Field label="فتح التسليم">
          <input
            type="datetime-local"
            required
            value={m.opensAt}
            onChange={(e) => set("opensAt", e.target.value)}
          />
        </Field>
        <Field label="إغلاق التسليم">
          <input
            type="datetime-local"
            required
            value={m.closesAt}
            onChange={(e) => set("closesAt", e.target.value)}
          />
        </Field>
      </div>
      {restricted?<TargetPicker value={target} onChange={v=>{setTarget(v);setDirty(true)}} disabled={busy} context="التكليف"/>:<p className="notice">التكليف القديم بلا قائمة مستهدفين. <button type="button" className="secondary" onClick={()=>{setRestricted(true);setDirty(true)}}>تقييد هذه المسودة بمستهدفين صراحةً</button></p>}
      {!initial && (
        <Field
          label="رمز خاص — اختياري"
          hint="اتركه فارغًا لتوليد رمز عشوائي من عشرة أرقام. تجنب الرموز السهلة التخمين. يُعرض الرمز عند إنشائه فقط؛ يمكنك توليد بديل لاحقًا."
        >
          <input
            value={m.code}
            pattern="[0-9]{10}"
            maxLength={10}
            dir="ltr"
            inputMode="numeric"
            onChange={(e) => set("code", e.target.value.replace(/[^0-9]/g, ""))}
          />
        </Field>
      )}
      <button className="primary" disabled={busy}>
        حفظ المسودة
      </button>
    </form>
  );
}
export function CourseworkNew() {
  const q = useData(root + "/settings"),
    [created, setCreated] = useState<any>(null);
  return (
    <>
      <PageHeader title="إنشاء تكليف" />
      <Link to="/assignments">جميع التكاليف</Link>
      {q.error ? (
        <ErrorBox text={q.error} retry={q.reload} />
      ) : !q.data ? (
        <Loading />
      ) : !q.data.enabled ? (
        <DisabledNotice />
      ) : created ? (
        <section className="panel">
          <h2>تم إنشاء المسودة</h2>
          <p>احفظ الرمز قبل مغادرة الصفحة. لا يعمل للطلاب حتى نشر التكليف.</p>
          <code className="coursework-code">{created.code}</code>
          <Link className="button" to={"/assignments/" + created.assignment.id}>
            فتح المسودة ونشرها
          </Link>
        </section>
      ) : (
        <Editor onSaved={setCreated} />
      )}
    </>
  );
}
function Receipt({ s }: any) {
  const { busy, run } = useAction();
  return (
    <section
      className="panel coursework-receipt"
      data-testid="coursework-receipt"
    >
      <h2>
        <ShieldCheck /> إيصال تسليم نهائي
      </h2>
      <p>تسليم واحد مثبت — لا يمكن استبداله أو حذفه من حساب الطالب.</p>
      <dl>
        <dt>اسم الطالب المسجل عند التسليم</dt>
        <dd>{s.fullName}</dd>
        <dt>الرقم الأكاديمي</dt>
        <dd>{s.universityId}</dd>
        <dt>الملف</dt>
        <dd>
          {s.fileName} · {size(s.bytes)}
        </dd>
        <dt>وقت القبول</dt>
        <dd>
          {date(s.submittedAt)} · {zone}
          <small dir="ltr">{s.submittedAt} (UTC)</small>
        </dd>
        <dt>رقم الإيصال</dt>
        <dd dir="ltr">{s.id}</dd>
        <dt>SHA-256</dt>
        <dd>
          <code className="file-hash">{s.sha256}</code>
        </dd>
      </dl>
      <DownloadCard
        label="اضغط هنا — تنزيل ملفك المسلّم"
        disabled={busy}
        onClick={() => run(() => downloadCoursework(s.id))}
      />
      <button onClick={() => window.print()}>طباعة / حفظ الإيصال PDF</button>
    </section>
  );
}
function StudentUpload({ data, reload }: any) {
  const { user } = useAuth(),
    [file, setFile] = useState<File | null>(null),
    [v, setV] = useState<any>(data.upload),
    [error, setError] = useState(""),
    [busy, setBusy] = useState(false),
    [confirmName, setConfirmName] = useState(false),
    [confirmFinal, setConfirmFinal] = useState(false),
    lock = useRef(false),
    stop = useRef(false),
    live = useRef(true),
    receipt = useRef(false),
    [success, setSuccess] = useState<any>(null);
  const a = data.assignment,
    expected = name(user!.fullName);
  const active =
    data.enabled &&
    a.status === "Published" &&
    new Date(data.serverTime) >= new Date(a.opensAt) &&
    new Date(data.serverTime) < new Date(a.closesAt);
  useEffect(() => {
    live.current = true;
    return () => {
      live.current = false;
      stop.current = true;
    };
  }, []);
  useEffect(() => {
    if (data.receipt) receipt.current = true;
  }, [data.receipt]);
  useEffect(() => {
    const fn = (e: BeforeUnloadEvent) => {
      if (v && !receipt.current) {
        e.preventDefault();
        e.returnValue = "";
      }
    };
    window.addEventListener("beforeunload", fn);
    return () => window.removeEventListener("beforeunload", fn);
  }, [v]);
  const action = async (fn: () => Promise<void>) => {
    if (lock.current) return;
    lock.current = true;
    setBusy(true);
    setError("");
    try {
      await fn();
    } catch (e) {
      if (live.current) {
        setError((e as Error).message);
        reload();
      }
    } finally {
      lock.current = false;
      if (live.current) setBusy(false);
    }
  };
  async function upload() {
    if (!file) return;
    stop.current = false;
    await action(async () => {
      let row = v;
      if (row) {
        row = await api(root + "/uploads/" + row.id);
        if (row.state !== "Uploading")
          throw new Error("الرفع لم يعد مفتوحًا؛ أعد تحميل الصفحة.");
      } else {
        row = await api(root + "/" + a.id + "/uploads", "POST", {
          name: file!.name,
          bytes: file!.size,
        });
        if (live.current) setV(row);
      }
      while (row.received < file!.size && !stop.current) {
        const r = await request(
          root + "/uploads/" + row.id + "/chunk?offset=" + row.received,
          {
            method: "PUT",
            headers: { "Content-Type": "application/octet-stream" },
            body: file!.slice(row.received, row.received + CHUNK),
          },
        );
        row = { ...row, ...(await r.json()) };
        if (live.current) setV(row);
      }
    });
  }
  if (data.receipt || success) return <Receipt s={success || data.receipt} />;
  return (
    <section className="panel">
      <h2>
        <FileArchive /> ملف تسليمك
      </h2>
      <div className="coursework-identity">
        <strong>{user?.fullName}</strong>
        <span>الرقم الأكاديمي: {user?.universityId}</span>
        <span>مثال الاسم المطلوب لملف ZIP:</span>
        <code>{expected}.zip</code>
        <small>
          يطابق الاسم المسجل، بما فيه الأسماء المركبة. تأكد أن بيانات حسابك تمثل
          اسمك الرباعي الصحيح؛ لا يُحكم على ذلك بعدد الكلمات.
        </small>
        <Link to="/profile">مراجعة بيانات الحساب</Link>
      </div>
      <p>
        ZIP / RAR / 7Z / TAR / TAR.GZ / TGZ · حتى 250MB. فحص الصيغة والحجم
        والبصمة ليس فحصًا للبرمجيات الضارة.
      </p>
      {!active && (
        <p className="notice">
          التسليم غير متاح وفق آخر حالة من الخادم.{" "}
          <button disabled={busy} onClick={reload}>
            تحديث الحالة
          </button>
        </p>
      )}
      {error && <ErrorBox text={error} />}{" "}
      {!v ? (
        <>
          <label className="upload-label">
            اختيار ملف التكليف
            <input
              type="file"
              aria-label="ملف التكليف"
              disabled={busy || !active}
              accept=".zip,.rar,.7z,.tar,.tar.gz,.tgz"
              onChange={(e) => {
                const f = e.target.files?.[0] || null;
                e.target.value = "";
                setError("");
                setFile(null);
                if (!f) return;
                const ex = ext(f.name);
                if (f.size < 1 || f.size > MAX) {
                  setError("الحد الأقصى 250MB؛ لا يُقبل ملف فارغ.");
                  return;
                }
                if (
                  ![".zip", ".rar", ".7z", ".tar", ".tar.gz", ".tgz"].includes(
                    ex,
                  ) ||
                  name(f.name.slice(0, -ex.length)).toLocaleLowerCase() !==
                    expected.toLocaleLowerCase()
                ) {
                  setError(
                    "اسم الملف يجب أن يطابق: " +
                      expected +
                      ".zip أو الاسم نفسه بصيغة مضغوطة مدعومة.",
                  );
                  return;
                }
                setFile(f);
              }}
            />
          </label>
          {file && (
            <p>
              {file.name} · {size(file.size)}
            </p>
          )}
          <button disabled={!file || busy || !active} onClick={upload}>
            بدء الرفع المؤقت
          </button>
        </>
      ) : (
        <>
          <p>{v.fileName}</p>
          <VgProgress label="تقدم رفع التكليف" value={v.received} max={v.bytes} />
          <p>
            {size(v.received)} / {size(v.bytes)} —{" "}
            {Math.floor((v.received * 100) / v.bytes)}%
          </p>
          {v.received < v.bytes ? (
            <>
              {busy ? (
                <button
                  onClick={() => {
                    stop.current = true;
                  }}
                >
                  إيقاف بعد الجزء الجاري
                </button>
              ) : file ? (
                <button disabled={!active} onClick={upload}>
                  استئناف رفع الملف المحدد
                </button>
              ) : (
                <p className="notice">
                  الرفع غير مكتمل. بعد إعادة فتح الصفحة لا نطابق الملف بحجمه
                  واسمه فقط: ألغِ الجزء المؤقت ثم اختر الملف وأعد رفعه بأمان.
                </p>
              )}
            </>
          ) : (
            <>
              <p className="notice">
                <strong>اكتمل نقل الملف، لكنه لم يُسلّم بعد.</strong> يثبت
                الإيصال فقط بعد التحقق والقبول من الخادم قبل الإغلاق.
              </p>
              <label className="check">
                <input
                  type="checkbox"
                  disabled={busy}
                  checked={confirmName}
                  onChange={(e) => setConfirmName(e.target.checked)}
                />{" "}
                أؤكد أن الاسم المسجل أعلاه هو اسمي الرباعي الصحيح.
              </label>
              <label className="check">
                <input
                  type="checkbox"
                  disabled={busy}
                  checked={confirmFinal}
                  onChange={(e) => setConfirmFinal(e.target.checked)}
                />{" "}
                أؤكد أن هذا هو ملفي النهائي؛ لن أتمكن من استبداله بعد النجاح.
              </label>
              <button
                className="primary"
                disabled={busy || !active || !confirmName || !confirmFinal}
                onClick={() => {
                  if (
                    confirm(
                      "تثبيت هذا الملف تسليمًا نهائيًا واحدًا؟ لا يمكن استبداله بعد نجاح التحقق.",
                    )
                  )
                    action(async () => {
                      const s = await api(
                        root + "/uploads/" + v.id + "/submit",
                        "POST",
                        { confirmFinal, confirmName },
                      );
                      receipt.current = true;
                      setSuccess(s);
                      setFile(null);
                      reload();
                    });
                }}
              >
                تأكيد التسليم النهائي
              </button>
            </>
          )}
          <button
            disabled={busy}
            className="danger-text"
            onClick={() => {
              if (
                confirm(
                  "إلغاء الملف المؤقت فقط؟ يمكنك بدء رفع جديد قبل الإغلاق.",
                )
              )
                action(async () => {
                  await api(root + "/uploads/" + v.id, "DELETE");
                  setV(null);
                  setFile(null);
                  setConfirmFinal(false);
                  setConfirmName(false);
                  reload();
                });
            }}
          >
            إلغاء الرفع المؤقت
          </button>
        </>
      )}
      {busy && (
        <p role="status">
          جارٍ تنفيذ الطلب؛ لا تغادر الصفحة. لا يُعد الملف تسليمًا نهائيًا حتى
          يظهر الإيصال.
        </p>
      )}
    </section>
  );
}
function TeacherSubmissions({ id, closed }: any) {
  const [page, setPage] = useState(1),
    q = useData(root + "/" + id + "/submissions?page=" + page),
    [job, setJob] = useState<any>(null),
    [error, setError] = useState(""),
    [poll, setPoll] = useState(0),
    { busy, run } = useAction();
  useEffect(() => {
    let live = true;
    let timer: ReturnType<typeof setTimeout>;
    const load = async () => {
      try {
        const x = await api(root + "/" + id + "/export");
        if (live) {
          setJob(x);
          setError("");
          if (x && ["Queued", "Building"].includes(x.status))
            timer = setTimeout(load, 2000);
        }
      } catch (e) {
        if (live) setError((e as Error).message);
      }
    };
    load();
    return () => {
      live = false;
      clearTimeout(timer);
    };
  }, [id, poll]);
  return (
    <>
      <section className="panel">
        <h2>
          <Download /> الحزمة الجماعية
        </h2>
        <p>
          بعد الإغلاق: ملفات الطلاب الأصلية، داخل مجلدات بأرقامهم الأكاديمية
          ومعرفاتهم، وكشف CSV بالأسماء وأوقات القبول UTC والبصمات. لا تُفك ملفات
          الطلاب أو تُنفّذ.
        </p>
        {!closed && <p>يتاح التجهيز بعد إغلاق التكليف.</p>}
        {error && (
          <ErrorBox text={error} retry={() => setPoll((p) => p + 1)} />
        )}{" "}
        {job && ["Queued", "Building"].includes(job.status) ? (
          <>
            <p role="status">
              {job.status === "Queued"
                ? "بانتظار التجهيز"
                : job.phase === "Hashing"
                  ? "اكتمل النسخ؛ جارٍ حساب بصمة الحزمة"
                  : "جارٍ نسخ الملفات إلى الحزمة"}
            </p>
            <VgProgress label="تقدم تجهيز الحزمة" value={job.copiedBytes} max={job.totalBytes || 1} />
            <p>
              {job.completedFiles} / {job.totalFiles} ملف ·{" "}
              {size(job.copiedBytes)} / {size(job.totalBytes)}
            </p>
            <small>
              يمكنك مغادرة الصفحة والعودة؛ التجهيز يستمر على الخادم.
            </small>
          </>
        ) : job?.status === "Ready" ? (
          <>
            <DownloadCard
              label="اضغط هنا — تنزيل جميع التسليمات"
              disabled={busy}
              onClick={() => run(() => downloadCoursework("exports/" + job.id))}
            />
            <p>
              {size(job.bytes)} · {job.totalFiles} ملف
            </p>
            <code className="file-hash">{job.sha256}</code>
            <button
              disabled={busy}
              onClick={() => {
                if (
                  confirm(
                    "حذف الحزمة المولدة فقط لتوفير المساحة؟ تظل التسليمات الأصلية وإيصالاتها محفوظة.",
                  )
                )
                  run(async () => {
                    await api(root + "/" + id + "/export", "DELETE");
                    setPoll((p) => p + 1);
                  });
              }}
            >
              حذف الحزمة المولدة فقط
            </button>
          </>
        ) : (
          <>
            {job?.error && <ErrorBox text={job.error} />}
            <button
              disabled={!closed || busy}
              className="primary"
              onClick={() =>
                run(async () => {
                  const x = await api(root + "/" + id + "/export", "POST");
                  setJob(x);
                  setPoll((p) => p + 1);
                })
              }
            >
              تجهيز ZIP لجميع التسليمات
            </button>
          </>
        )}
      </section>
      <section className="panel">
        <div className="section-title">
          <h2>التسليمات النهائية ({q.data?.total || 0})</h2>
          <button disabled={q.loading} onClick={q.reload}>
            تحديث القائمة
          </button>
        </div>
        {q.error ? (
          <ErrorBox text={q.error} retry={q.reload} />
        ) : q.loading ? (
          <Loading />
        ) : (
          <>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>الطالب</th>
                    <th>الرقم الأكاديمي</th>
                    <th>وقت القبول — UTC+03</th>
                    <th>الملف</th>
                  </tr>
                </thead>
                <tbody>
                  {q.data?.items.map((s: any) => (
                    <tr key={s.id}>
                      <td>{s.fullName}</td>
                      <td>{s.universityId}</td>
                      <td>{date(s.submittedAt)}</td>
                      <td>
                        <DownloadCard
                          label="اضغط هنا — تنزيل التسليم"
                          disabled={busy}
                          onClick={() => run(() => downloadCoursework(s.id))}
                        />
                        <small>
                          {s.fileName} · {size(s.bytes)}
                        </small>
                        <details>
                          <summary>الإيصال والبصمة</summary>
                          <code>{s.id}</code>
                          <code className="file-hash">{s.sha256}</code>
                        </details>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <div className="actions">
              <button
                disabled={page === 1}
                onClick={() => setPage((p) => p - 1)}
              >
                السابق
              </button>
              <span>{page}</span>
              <button
                disabled={page * 50 >= (q.data?.total || 0)}
                onClick={() => setPage((p) => p + 1)}
              >
                التالي
              </button>
            </div>
          </>
        )}
      </section>
    </>
  );
}
export function CourseworkDetail() {
  const { id } = useParams(),
    { user } = useAuth(),
    q = useData(root + "/" + id),
    [edit, setEdit] = useState(false),
    [code, setCode] = useState(""),
    [chosenCode, setChosenCode] = useState(""),
    { busy, run } = useAction();
  useEffect(() => {
    setEdit(false);
    setCode("");
    setChosenCode("");
  }, [id]);
  useEffect(() => {
    if (edit) return;
    const timer = setInterval(q.reload, 30000);
    return () => clearInterval(timer);
  }, [id, edit, q.reload]);
  if (q.error) return <ErrorBox text={q.error} retry={q.reload} />;
  if (!q.data) return <Loading />;
  const data = q.data,
    a = data.assignment,
    doctor = user?.role === "Doctor",
    closed = new Date(data.serverTime) >= new Date(a.closesAt);
  return (
    <>
      <PageHeader title={a.title} />
      <Link to="/assignments">جميع التكاليف</Link>
      {!data.enabled && <DisabledNotice />}
      <section className="panel">
        <div className="section-title">
          <h2>{a.subject}</h2>
          <span className="badge">
            {a.status === "Draft" ? "مسودة" : closed ? "مغلق" : "منشور"}
          </span>
        </div>
        <p>
          {kinds[a.kind]} · {a.level} · الدكتور: {data.doctor}
        </p>
        <div className="coursework-dates">
          <div>
            <span>فتح التسليم</span>
            <strong>{date(a.opensAt)}</strong>
          </div>
          <div>
            <span>إغلاق التسليم</span>
            <strong>{date(a.closesAt)}</strong>
          </div>
        </div>
        <small>{zone} · شرط القبول: اكتمال الرفع والتحقق قبل الإغلاق.</small>
        <hr />
        <RichText value={a.instructions} />
      </section>
      {doctor ? (
        <>
          <SavedAudience audience={data.audience}/>
          {a.status === "Draft" && data.enabled && (
            <div className="panel">
              <button disabled={busy} onClick={() => setEdit((x) => !x)}>
                {edit ? "إغلاق المحرر" : "تحرير المسودة"}
              </button>
              <button
                disabled={busy || edit}
                className="primary"
                onClick={() => {
                  if (
                    confirm(
                      "نشر التكليف وقفل تعليماته ومواعيده؟ تأكد من حفظ المسودة ومراجعة المواعيد.",
                    )
                  )
                    run(async () => {
                      await api(root + "/" + id + "/publish", "POST");
                      q.reload();
                    });
                }}
              >
                نشر التكليف
              </button>
            </div>
          )}
          {edit && a.status === "Draft" && (
            <Editor
              key={a.id + ":" + a.revision}
              initial={a}
              audience={data.audience}
              onSaved={() => {
                setEdit(false);
                q.reload();
              }}
            />
          )}
          {data.enabled && !closed && (
            <section className="panel">
              <h3>رمز التكليف</h3>
              <p>
                يُعرض الرمز الجديد هنا فقط. تغيير الرمز يمنع الانضمام بالقديم،
                ولا يلغي وصول من انضم بالفعل.
              </p>
              <Field label="رمز بديل من عشرة أرقام — أو اتركه فارغًا لتوليده">
                <input
                  inputMode="numeric"
                  maxLength={10}
                  dir="ltr"
                  value={chosenCode}
                  onChange={(e) =>
                    setChosenCode(e.target.value.replace(/[^0-9]/g, ""))
                  }
                />
              </Field>
              <button
                disabled={busy}
                onClick={() => {
                  if (
                    confirm(
                      "إصدار رمز جديد وإبطال الرمز السابق للانضمامات الجديدة؟",
                    )
                  )
                    run(async () => {
                      const x = await api(root + "/" + id + "/code", "POST", {
                        code: chosenCode,
                      });
                      setCode(x.code);
                      setChosenCode("");
                    });
                }}
              >
                إصدار رمز جديد
              </button>
              {code && <code className="coursework-code">{code}</code>}
            </section>
          )}
          <TeacherSubmissions id={id} closed={closed} />
        </>
      ) : (
        <StudentUpload key={a.id} data={data} reload={q.reload} />
      )}
    </>
  );
}
