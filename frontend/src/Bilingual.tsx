/* 0.9 — ثنائية اللغة لمحتوى شروح المختبرات فقط، لا لواجهة المنصة.
 * القاعدة: المنصة عربية بالكامل. محتوى الشرح يُكتب بالإنجليزية، والمؤلف يُدخل
 * النسخة العربية بنفسه وقت التحرير. الزر يبدّل بين النصّين الذين أدخلهما المؤلف،
 * وليس ترجمة آلية أو حرفية، ولا يُنشأ أي نص تلقائيًا.
 */
import { createContext, useContext, useState, type ReactNode } from "react";
import { Languages } from "lucide-react";
import { RichEditor, RichText } from "./RichText";
import { Field } from "./ui";

import { contentText, type ContentLang } from './lessonLayout';
export type { ContentLang } from './lessonLayout';
const LanguageScope = createContext<ContentLang | null>(null);
export function ContentLanguageScope({language, children}: {language: ContentLang; children: ReactNode}) {
  return <LanguageScope.Provider value={language}>{children}</LanguageScope.Provider>;
}
export function useContentLanguage(): ContentLang { return useContext(LanguageScope) || 'en'; }
export function ContentLanguageButton({language, onChange}: {language: ContentLang; onChange: (v: ContentLang) => void}) {
  return <button type="button" className="content-language-toggle secondary" aria-label={language === 'en' ? 'عرض شرح القسم كاملًا بالعربية' : 'عرض شرح القسم كاملًا بالإنجليزية'} title="تبديل النصوص التي أدخلها المؤلف للقسم كله" onClick={() => onChange(language === 'en' ? 'ar' : 'en')}><Languages size={18}/><span dir={language === 'en' ? 'rtl' : 'ltr'}>{language === 'en' ? 'العربية' : 'English'}</span></button>;
}

/** حقول التحرير: عربي + إنجليزي جنبًا إلى جنب، للمؤلف فقط. */
export function DualLanguageFields({
  ar, en, onAr, onEn, disabled, label = "نص الشرح",
  arTitle, enTitle, onArTitle, onEnTitle,
}: {
  ar: string; en: string;
  onAr: (v: string) => void; onEn: (v: string) => void;
  disabled?: boolean; label?: string;
  arTitle?: string; enTitle?: string;
  onArTitle?: (v: string) => void; onEnTitle?: (v: string) => void;
}) {
  return (
    <div className="dual-lang-fields">
      <div className="dual-lang-head">
        <Languages size={15} />
        <strong>{label}</strong>
        <small>أدخل النصّين بنفسك — لا ترجمة آلية، والزر في المشغّل يعرض ما كتبته فقط.</small>
      </div>
      {onArTitle && onEnTitle && (
        <div className="dual-lang-grid">
          <Field label="العنوان — العربية">
            <input value={arTitle || ""} disabled={disabled}
              onChange={(e) => onArTitle(e.target.value)} placeholder="عنوان القسم بالعربية" />
          </Field>
          <Field label="Title — English">
            <input value={enTitle || ""} disabled={disabled} dir="ltr"
              onChange={(e) => onEnTitle(e.target.value)} placeholder="Section title in English" />
          </Field>
        </div>
      )}
      <div className="dual-lang-grid">
        <Field label="النص — العربية">
          <RichEditor value={ar} disabled={disabled} onChange={onAr} />
        </Field>
        <Field label="Text — English">
          <div dir="ltr">
            <RichEditor value={en} disabled={disabled} onChange={onEn} />
          </div>
        </Field>
      </div>
      <p className="muted dual-lang-note">
        المحتوى الإنجليزي هو الافتراضي داخل المختبر؛ زر «العربية» يعرض النص العربي الذي أدخلته هنا.
        إن تركت الإنجليزي فارغًا يظهر النص العربي دون زر تبديل.
      </p>
    </div>
  );
}

/** عرض المحتوى في المشغّل/المعاينة: إنجليزي افتراضي + زر تبديل إلى العربية. */
export function BilingualText({
  ar, en, titleAr, titleEn, children,
}: {
  ar: string; en?: string; titleAr?: string; titleEn?: string; children?: ReactNode;
}) {
  const scoped = useContext(LanguageScope);
  const hasEn = !!en && en.trim().length > 0;
  const [localLang, setLang] = useState<ContentLang>(hasEn ? "en" : "ar");
  const chosen = scoped || localLang;
  const shown = contentText(ar, en, chosen);
  const shownTitle = contentText(titleAr, titleEn, chosen);
  return (
    <div className="bilingual-content">
      {shownTitle.text && <h3 dir={shownTitle.language === "en" ? "ltr" : "rtl"}>{shownTitle.text}</h3>}
      {hasEn && !scoped && (
        <div className="bilingual-switch" role="group" aria-label="لغة محتوى الشرح">
          <button type="button" className={localLang === "en" ? "active" : ""} onClick={() => setLang("en")}>
            English
          </button>
          <button type="button" className={localLang === "ar" ? "active" : ""} onClick={() => setLang("ar")}>
            العربية
          </button>
          <small>النصّان من إدخال المؤلف — ليست ترجمة حرفية</small>
        </div>
      )}
      <div dir={shown.language === "en" ? "ltr" : "rtl"} className="bilingual-body" lang={shown.language}>
        <RichText value={shown.text} />
      </div>
      {children}
    </div>
  );
}
