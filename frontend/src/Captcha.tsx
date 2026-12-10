import {CyberLoaderMini} from './CyberLoader';
import { useEffect, useState } from "react";
import { Check, RefreshCw, ShieldCheck, ZoomIn } from "lucide-react";
import { api } from "./api";
import { useData, Modal } from "./ui";
import "./security056.css";
export type CaptchaProof = { id: string; answer: string; assistanceCode?:string };
export function useCaptcha(purpose: "Login" | "Register") {
  const status = useData("/auth/captcha/status"),
    [challenge, setChallenge] = useState<any>(null),
    [answer, setAnswer] = useState(""),
    [busy, setBusy] = useState(false),
    [error, setError] = useState(""),
    [zoom, setZoom] = useState(false), [assisted,setAssisted]=useState(false),[assistanceCode,setAssistanceCode]=useState("");
  const reset = () => {
    setChallenge(null);
    setAnswer("");
    setAssistanceCode("");
    setZoom(false);
    status.reload();
  };
  useEffect(() => {
    if (!challenge) return;
    const timer = setTimeout(
      () => {
        setChallenge(null);
        setAnswer("");
        setZoom(false);
        setError("انتهت صلاحية الصورة؛ اضغط المربع لطلب صورة جديدة.");
      },
      Math.max(0, Date.parse(challenge.expiresAt) - Date.now()),
    );
    return () => clearTimeout(timer);
  }, [challenge]);
  const start = async () => {
    if (busy) return;
    setBusy(true);
    setError("");
    setChallenge(null);
    setAnswer("");
    try {
      setChallenge(await api("/auth/captcha/challenge", "POST", { purpose }));
    } catch (e) {
      setError((e as Error).message);
      status.reload();
    } finally {
      setBusy(false);
    }
  };
  const proof = (): CaptchaProof | undefined => {
    if (status.loading || status.error)
      throw Error("تعذر تأكيد حالة حماية الدخول؛ أعد التحقق من الاتصال.");
    if (!status.data?.enabled) return undefined;
    if(purpose==="Login"&&assisted){if(!/^[a-f0-9]{64}$/i.test(assistanceCode.trim()))throw Error("الصق رمز المساعدة الذي أصدرته الإدارة، وهو 64 خانة.");return {id:"00000000-0000-0000-0000-000000000000",answer:"",assistanceCode:assistanceCode.trim()};}
    if (!challenge || !answer.trim())
      throw Error("اضغط أنا لست روبوتًا ثم اكتب حل الصورة قبل المتابعة.");
    return { id: challenge.id, answer };
  };
  const view = status.error ? (
    <div className="captcha-status" role="alert">
      تعذر تحميل التحقق.{" "}
      <button type="button" onClick={status.reload}>
        إعادة المحاولة
      </button>
    </div>
  ) : status.loading && !status.data ? (
    <div className="captcha-status">جارٍ التحقق من إعدادات الأمان…</div>
  ) : !status.data?.enabled ? null : (
    <div className="captcha-box">
      {!assisted&&<div className="captcha-row">
        <button
          className="captcha-check"
          type="button"
          role="checkbox"
          aria-checked={!!challenge}
          aria-expanded={!!challenge}
          onClick={start}
          disabled={busy}
        >
          <span className={busy ? 'vg-captcha-wait' : ''}>
            {busy?<CyberLoaderMini size={16}/>:challenge&&<Check size={14}/>}
          </span>
          {busy
            ? <span className="sr-only">جارٍ تحميل التحقق…</span>
            : challenge
              ? "أكمل حل الصورة"
              : "أنا لست روبوتًا"}
        </button>
        {challenge && (
          <>
            <button
              type="button"
              className="captcha-picture"
              aria-label="تكبير صورة التحقق"
              onClick={() => setZoom(true)}
            >
              <img
                src={challenge.imageUrl}
                alt="صورة تحقق؛ اكتب ناتج المسألة أو الرمز الظاهر"
              />
              <ZoomIn size={12} />
            </button>
            <input
              className="captcha-answer"
              aria-label="حل صورة التحقق"
              value={answer}
              onChange={(e) => setAnswer(e.target.value)}
              maxLength={128}
              autoComplete="off"
              autoCapitalize="off"
              spellCheck={false}
              placeholder="الحل"
              dir="auto"
            />
            <button
              className="captcha-reload"
              type="button"
              aria-label="صورة تحقق أخرى"
              onClick={start}
              disabled={busy}
            >
              <RefreshCw size={15} />
            </button>
          </>
        )}
      </div>}
      {purpose==="Login"&&<div className="vg-accessible-auth"><label className="check"><input type="checkbox" checked={assisted} onChange={e=>{setAssisted(e.target.checked);setError("")}}/> لا أستطيع استخدام الصورة — أستخدم رمز مساعدة من الإدارة</label>{assisted&&<><p>اطلب من إدارة الجامعة رمزًا مؤقتًا لحسابك عبر وسيلة التواصل الرسمية. يمكنك نسخه ولصقه؛ لا يلزم حل لغز أو نسخ صورة. ستظل كلمة مرورك مطلوبة.</p><label>رمز المساعدة<input aria-label="رمز المساعدة المؤقت من الإدارة" value={assistanceCode} onChange={e=>setAssistanceCode(e.target.value)} maxLength={64} dir="ltr" autoComplete="one-time-code" spellCheck={false}/></label></>}</div>}
      {challenge && !assisted && (
        <small>
          <ShieldCheck size={12} /> يُفحص الحل مع الإرسال. كل صورة لمحاولة
          واحدة، وتنتهي خلال3 دقائق.
        </small>
      )}
      {error && (
        <div role="alert" className="captcha-error">
          {error}
        </div>
      )}
      {zoom && challenge && (
        <Modal title="صورة التحقق بحجم أوضح" onClose={() => setZoom(false)}>
          <img
            className="captcha-zoom"
            src={challenge.imageUrl}
            alt="صورة التحقق مكبّرة"
          />
          <p>
            أغلق هذه النافذة واكتب الحل بجانب الصورة. يمكنك طلب صورة أخرى إذا لم
            تتضح.
          </p>
        </Modal>
      )}
    </div>
  );
  return { view, proof, reset };
}
