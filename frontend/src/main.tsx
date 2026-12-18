import { createRoot } from "react-dom/client";
import App from "./App";
import { ToursProvider } from "./tours";
import { WaitingOverlay } from "./Waiting";
import "./styles.css";
import "./formal.css";
import "./refinements.css";
import "./learner-r5.css";
import "./experience-r6.css";
import "./refinements-r7.css";
import "./polish-r8.css";
import "./compact-r9.css";
import "./experience-r10.css";
import "./reporting-r14.css";
import "./professional-r15.css";
import "./r17.css";
import "./tours.css";
import "./cyberlanding.css";
import "./r18.css";
import "./labx.css";
import "./lxp.css";
import "./lxp2.css";
import "./lxp3.css";
import "./exam-arabic.css";
import "./unify-v20.css";
import "./loader-parts.css";
import "./tokens.css";  /* المصدر القانوني — آخر استيراد دائمًا */
import "./theme-parity.css";  /* 17.4.50 — تكافؤ الثيم: يفوز على كل ما سبق */
import "./assessment-ux.css";  /* 17.4.52 — UX التقييم: إنهاء مشروح · حظر · وضع التقييم */
import "./official-palette-bridge.css";  /* 17.4.63 — جسر رموز الهوية فوق ألوان المكونات القديمة */
import "./fame-board.css";
import "./assessment-layout.css";  /* تخطيط موحّد للاختبار والهيدر المتجاوب */
import "./layout-overlap.css";  /* مسافات عناوين كتالوج المختبرات */
import "./catalog-daylight.css";  /* ألوان كتالوج المختبرات في الوضع النهاري فقط */
import "./element-glow.css";  /* توهج اختياري مستقل عن إعداد الحركة */
import "./typography-parity.css";  /* خط نهاري مطابق لخط الوضع الليلي */
import "./exam-focus.css";
import "./library-cards.css";  /* بطاقات ملفات المكتبة */
import "./captcha-redesign.css";  /* بطاقة التحقق */
import "./profile-avatar.css";
/* PART 1 · إقلاع فوري للثيم: يمنع وميض الوضع الداكن لحظة تحميل الوضع الفاتح.
   يقرأ نفس مفتاح CyberProvider (rayat_theme) ويكتب السمت + الصنف قبل أول رسم. */
(function () {
  try {
    const t = localStorage.getItem("rayat_theme") === "light" ? "light" : "dark";
    const r = document.documentElement;
    r.dataset.theme = t;
    r.dataset.glow = localStorage.getItem("rayat_glow") === "on" ? "on" : "off";
    r.classList.toggle("light-theme", t === "light");
    r.classList.toggle("dark-theme", t === "dark");
    document.body && document.body.classList.toggle("light-theme", t === "light");
  } catch { /* التخزين معطّل: الافتراضي الداكن */ }
})();
createRoot(document.getElementById("root")!).render(<ToursProvider><App /><WaitingOverlay /></ToursProvider>);

