import {AccessibleLoginSettings} from './AccessibleLoginSettings';
import { useEffect, useState } from "react";
import {
  ShieldCheck,
  ImagePlus,
  CheckCircle2,
  LockKeyhole,
} from "lucide-react";
import { api, request } from "./api";
import {
  Heading,
  Field,
  useData,
  useAction,
  ErrorBox,
  Loading,
  Modal,
  useToast,
} from "./ui";
import "./security056.css";
import {VgFileField} from './VgControls';
function PrivatePicture({ id }: { id: string }) {
  const [url, setUrl] = useState(""),
    [error, setError] = useState(false);
  useEffect(() => {
    const controller = new AbortController();
    let live = true,
      object = "";
    request("/owner/security/images/" + id + "/image", {
      signal: controller.signal,
    })
      .then((r) => r.blob())
      .then((blob) => {
        if (live) {
          object = URL.createObjectURL(blob);
          setUrl(object);
        }
      })
      .catch(() => {
        if (live) setError(true);
      });
    return () => {
      live = false;
      controller.abort();
      if (object) URL.revokeObjectURL(object);
    };
  }, [id]);
  return url ? (
    <img src={url} alt="معاينة صورة بنك التحقق" />
  ) : (
    <span>{error ? "تعذر عرض الصورة" : "جارٍ التحميل…"}</span>
  );
}
function BankCard({ image: i, reload }: { image: any; reload: () => void }) {
  const { busy, run } = useAction(),
    toast = useToast(),
    [answer, setAnswer] = useState(""),
    [title, setTitle] = useState(i.title),
    [replacement, setReplacement] = useState("");
  return (
    <article className="captcha-bank-card">
      <div className="bank-picture">
        <PrivatePicture id={i.id} />
      </div>
      <div className="bank-title">
        <strong>{i.title}</strong>
        <span className={"badge " + (i.active ? "approved" : "")}>
          {i.active
            ? "جاهزة للعرض"
            : i.testedAt
              ? "مختبرة — غير مفعلة"
              : "تحتاج اختبار الحل"}
        </span>
      </div>
      <p>{Math.ceil(i.bytes / 1024)}KB · الحل محفوظ للتحقق ولا يعاد عرضه</p>
      <div className="bank-test">
        <input
          aria-label={"حل اختبار الصورة " + i.title}
          value={answer}
          onChange={(e) => setAnswer(e.target.value)}
          placeholder="جرّب الحل بنفسك"
          maxLength={128}
        />
        <button
          type="button"
          disabled={busy || !answer.trim()}
          onClick={() =>
            run(async () => {
              const x = await api(
                "/owner/security/images/" + i.id + "/test",
                "POST",
                { id: i.id, answer },
              );
              setAnswer("");
              toast(
                x.correct
                  ? "نجح اختبار الحل؛ يمكنك تفعيل الصورة."
                  : "الحل غير صحيح؛ راجع الصورة والإجابة المقبولة.",
                !x.correct,
              );
              reload();
            })
          }
        >
          اختبار
        </button>
      </div>
      <div className="actions">
        <button
          type="button"
          disabled={busy || (!i.active && !i.testedAt)}
          onClick={() =>
            run(async () => {
              await api("/owner/security/images/" + i.id, "PUT", {
                title: i.title,
                active: !i.active,
              });
              reload();
            })
          }
        >
          {i.active ? "تعطيل الصورة" : "تفعيل الصورة"}
        </button>
      </div>
      <details>
        <summary>تعديل الاسم أو استبدال الحلول</summary>
        <Field label="اسم داخلي للصورة">
          <input
            value={title}
            onChange={(e) => setTitle(e.target.value)}
            maxLength={120}
          />
        </Field>
        <Field label="حلول بديلة — اتركها فارغة للإبقاء على المحفوظ">
          <textarea
            rows={2}
            value={replacement}
            onChange={(e) => setReplacement(e.target.value)}
          />
        </Field>
        <p>
          استبدال الحلول يعطل الصورة ويطلب اختبارها من جديد. لا يمكن تعطيل آخر
          صورة جاهزة أثناء تشغيل الحماية.
        </p>
        <button
          type="button"
          disabled={busy}
          onClick={() =>
            run(async () => {
              await api("/owner/security/images/" + i.id, "PUT", {
                title,
                active: i.active,
                ...(replacement.trim()
                  ? { answers: replacement.split("\n").filter((s) => s.trim()) }
                  : {}),
              });
              setReplacement("");
              reload();
            })
          }
        >
          حفظ التعديل
        </button>
      </details>
    </article>
  );
}
export default function SecurityCenter() {
  const q = useData("/owner/security"),
    { busy, run } = useAction(),
    [dialog, setDialog] = useState(""),
    [password, setPassword] = useState(""),
    [page, setPage] = useState(0),
    [search, setSearch] = useState("");
  if (q.loading && !q.data) return <Loading />;
  if (q.error) return <ErrorBox text={q.error} retry={q.reload} />;
  if (!q.data) return null;
  const d = q.data,
    filtered = d.images.filter((i: any) => i.title.includes(search)),
    pages = Math.max(1, Math.ceil(filtered.length / 8)),
    ready = d.images.filter((i: any) => i.active).length;
  return (
    <>
      <AccessibleLoginSettings/>
      <Heading
        eyebrow="مركز الأمان"
        title="أمان الدخول وبنك الكابتشا"
        text="صورك وحلولك على خادم الجامعة، دون خدمة خارجية أو تحقق بخطوتين."
      />
      <div className="security-summary">
        <div>
          <ShieldCheck size={25} />
          <span>
            <small>حماية التسجيل وكل محاولة دخول</small>
            <strong>
              {d.enabled ? "الكابتشا مفعّلة" : "غير مفعّلة — جهّز البنك أولًا"}
            </strong>
          </span>
        </div>
        <div>
          <strong>{ready}</strong>
          <small>صور جاهزة / {d.images.length} صور</small>
        </div>
        <button
          className="primary"
          disabled={busy || (!d.enabled && !ready)}
          onClick={() => {
            setPassword("");
            setDialog("toggle");
          }}
        >
          {d.enabled ? "إيقاف الكابتشا" : "تفعيل الكابتشا"}
        </button>
      </div>
      <div className="notice vertical">
        <strong>التفعيل الآمن</strong>
        <span>
          ارفع الصورة ← جرّب حلها ← فعّلها ← فعّل حماية الدخول. بعد ذلك لا تكفي
          علامة المربع وحدها؛ يفحص الخادم الحل في كل محاولة.
        </span>
        <small>
          ابدأ بصور واضحة ومتنوعة، ويفضل20 صورة أو أكثر. بنك ثابت صغير ليس حماية
          كافية وحده. كل تعديل للبنك يبطل التحديات المفتوحة ويطلب صورًا جديدة.
        </small>
      </div>
      <div className="security-bank-layout">
        <form
          className="panel bank-upload"
          onSubmit={(e) => {
            e.preventDefault();
            const form = e.currentTarget,
              body = new FormData(form);
            run(async () => {
              await request("/owner/security/images", { method: "POST", body });
              form.reset();
              q.reload();
            }, "أضيفت الصورة؛ اختبر حلها ثم فعّلها.");
          }}
        >
          <ImagePlus size={26} />
          <h2>أضف صورة من إعدادك</h2>
          <Field label="اسم الصورة الداخلي">
            <input
              name="title"
              required
              maxLength={120}
              placeholder="مثال: جمع بسيط 01"
            />
          </Field>
          <VgFileField
            label="صورة الكابتشا"
            name="image"
            accept=".png,.jpg,.jpeg,.webp"
            required
            hint="PNG/JPEG/WebP، حتى 512KB وأبعاد 1024×512. العرض للمستخدم صغير نحو 120×45 مع تكبير اختياري."
          />
          <Field
            label="الإجابات المقبولة — كل إجابة في سطر"
            hint="مثال:2. تُقبل الأرقام العربية والإنجليزية، ولا يرسل الخادم الحل للمستخدم."
          >
            <textarea name="answers" required rows={3} maxLength={1290} />
          </Field>
          <button className="primary" disabled={busy}>
            حفظ الصورة والحلول
          </button>
        </form>
        <section className="bank-list">
          <div className="section-title">
            <h2>بنك الصور</h2>
            <input
              aria-label="بحث في بنك الصور"
              placeholder="ابحث بالاسم"
              value={search}
              onChange={(e) => {
                setSearch(e.target.value);
                setPage(0);
              }}
            />
          </div>
          {!filtered.length && (
            <div className="panel bank-empty">
              <LockKeyhole size={32} />
              <h3>ابدأ بصورة واضحة</h3>
              <p>
                لا توجد صور جاهزة تلقائيًا أو إجابات افتراضية مخفية. تظل الحماية
                متوقفة حتى تجهز بنكك.
              </p>
            </div>
          )}
          <div className="bank-grid">
            {filtered
              .slice(
                Math.min(page, pages - 1) * 8,
                Math.min(page, pages - 1) * 8 + 8,
              )
              .map((i: any) => (
                <BankCard key={i.id} image={i} reload={q.reload} />
              ))}
          </div>
          {pages > 1 && (
            <div className="actions bank-pages">
              <button
                disabled={page === 0}
                onClick={() => setPage((p) => p - 1)}
              >
                السابق
              </button>
              <span>
                {page + 1} / {pages}
              </span>
              <button
                disabled={page >= pages - 1}
                onClick={() => setPage((p) => p + 1)}
              >
                التالي
              </button>
            </div>
          )}
        </section>
      </div>
      <details className="panel security-maintenance">
        <summary>الصيانة والاسترداد المحلي</summary>
        <p>
          لا تحذف الصور أو سجلات الدراسة تلقائيًا. يمكن حذف تحديات الدخول
          المنتهية منذ أكثر من24 ساعة وعدادات الحماية القديمة فقط، بقرار منك.
        </p>
        <p>
          التحديات المؤهلة للتنظيف: {d.expiredChallenges}. إذا تعذر الدخول بسبب
          البنك، استخدم RECOVER-CAPTCHA.cmd محليًا من حساب Windows المخول؛ يسجل
          التعطيل ولا يغير كلمة المرور أو نتائج الطلاب.
        </p>
        <button
          disabled={busy}
          onClick={() => {
            setPassword("");
            setDialog("maintenance");
          }}
        >
          تنظيف الحالة الأمنية المنتهية
        </button>
      </details>
      {dialog && (
        <Modal
          title={
            dialog === "toggle"
              ? d.enabled
                ? "إيقاف التحقق بالصورة"
                : "تفعيل التحقق في كل محاولة"
              : "تنظيف تحديات الأمان المنتهية"
          }
          onClose={() => {
            setDialog("");
            setPassword("");
          }}
        >
          <p>
            {dialog === "toggle"
              ? "يؤثر هذا الإعداد على التسجيل وكل محاولة دخول للحسابات بما فيها المالك. الجلسات الحالية والنتائج لا تحذف."
              : "يحذف الحالة التقنية المنتهية فقط؛ لا يمس الحسابات أو الصور أو النتائج أو ملفات التكاليف."}
          </p>
          <form
            onSubmit={(e) => {
              e.preventDefault();
              run(async () => {
                try {
                  if (dialog === "toggle")
                    await api("/owner/security/captcha", "PUT", {
                      enabled: !d.enabled,
                      version: d.version,
                      password,
                    });
                  else
                    await api("/owner/security/maintenance", "POST", {
                      currentPassword: password,
                      newPassword: "",
                    });
                  setDialog("");
                  q.reload();
                } finally {
                  setPassword("");
                }
              }, "تم حفظ الإجراء الأمني.");
            }}
          >
            <Field label="كلمة مرور المالك الحالية">
              <input
                type="password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                required
                autoComplete="current-password"
              />
            </Field>
            <button className="primary" disabled={busy}>
              تأكيد الإجراء
            </button>
          </form>
        </Modal>
      )}
    </>
  );
}
