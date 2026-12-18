import { useState } from "react";
import { api } from "./api";
import {
  Heading,
  Field,
  Loading,
  ErrorBox,
  useData,
  useAction,
  Modal,
  date,
} from "./ui";
import "./security056.css";
export default function AccountSessions() {
  const q = useData("/auth/sessions"),
    { busy, run } = useAction(),
    [chosen, setChosen] = useState(""),
    [password, setPassword] = useState("");
  if (q.loading && !q.data) return <Loading />;
  if (q.error) return <ErrorBox text={q.error} retry={q.reload} />;
  return (
    <>
      <Heading
        eyebrow="أمان الحساب"
        title="جلسات حسابي"
        text="راجع جلسات المصادقة النشطة وأغلق جلسة أخرى عند الحاجة."
      />
      <div className="panel">
        <p>
          تُعرض حتى 100 جلسة نشطة حديثة مع الجلسة الحالية. هذه ليست قائمة أجهزة
          موثقة أو سجلًا لكل حركة. تعرض آخر تجديد لجلسة الدخول، وقد يجمع الجهاز
          تبويبات متعددة في جلسة واحدة. الحد الأقصى للجلسة 7 أيام من الدخول
          الأصلي، ولا يمتد بلا نهاية مع التجديد.
        </p>
        {Array.isArray(q.data) && q.data.length === 0 && <p role="status">لا توجد جلسات نشطة لعرضها حاليًا. يمكنك إعادة تحميل الصفحة للتحقق.</p>}
        <div className="session-list">
          {q.data?.map((s: any) => (
            <article className="session-item" key={s.family}>
              <div>
                <strong>
                  {s.current ? "هذه جلستك الحالية" : "جلسة أخرى للحساب"}
                </strong>
                <small>آخر إصدار / تجديد: {date(s.lastRenewedAt)}</small>
                <small>تنتهي: {date(s.expiresAt)}</small>
              </div>
              {s.current ? (
                <span className="badge approved">الحالية</span>
              ) : (
                <button
                  onClick={() => {
                    setPassword("");
                    setChosen(s.family);
                  }}
                >
                  إنهاء هذه الجلسة
                </button>
              )}
            </article>
          ))}
        </div>
      </div>
      {chosen && (
        <Modal
          title="إنهاء جلسة أخرى"
          onClose={() => {
            setChosen("");
            setPassword("");
          }}
        >
          <p>
            سيُرفض الوصول من تلك الجلسة عند الطلب التالي. لن تُحذف نتائج أو
            ملفات.
          </p>
          <form
            onSubmit={(e) => {
              e.preventDefault();
              run(async () => {
                try {
                  await api("/auth/sessions/" + chosen + "/revoke", "POST", {
                    currentPassword: password,
                    newPassword: "",
                  });
                  setChosen("");
                  q.reload();
                } finally {
                  setPassword("");
                }
              }, "أُبطلت الجلسة المحددة.");
            }}
          >
            <Field label="كلمة المرور الحالية">
              <input
                type="password"
                required
                autoComplete="current-password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
              />
            </Field>
            <button className="primary" disabled={busy}>
              تأكيد إنهاء الجلسة
            </button>
          </form>
        </Modal>
      )}
    </>
  );
}
