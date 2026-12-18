import { createContext, useContext, useEffect, useState, type ReactNode } from 'react';
import { api } from './api';
import { useLocation } from 'react-router-dom';
import { contrastText } from './geometry';
import {vividBrandAccent} from './vividAccent';
export type Branding = { platformName: string; tagline: string; accent: string; footer: string; notificationsEnabled: boolean };
const defaults: Branding = { platformName: 'RayatSecure', tagline: '', accent: '#147d75', footer: 'RayatSecure • تعلّم. طبّق. تقدّم.', notificationsEnabled: true };
const Context = createContext(defaults);
export function useBranding() { return useContext(Context); }
const routeTitles: [RegExp, string][] = [
  [/^\/$/,'مساحة التعلّم'], [/^\/login/,'تسجيل الدخول'], [/^\/register/,'إنشاء حساب'],
  [/^\/student/,'ملخص تقدّمك'], [/^\/admin\/users/,'الحسابات والموافقات'], [/^\/admin\/backgrounds/,'الخلفيات المعتمدة'],
  [/^\/admin\/labs/,'إدارة المختبرات'], [/^\/builder/,'باني المختبر'], [/^\/play/,'مختبر التعلّم'],
  [/^\/review/,'مراجعة الشرح'], [/^\/results/,'نتيجة المختبر'], [/^\/labs\/?$/,'المختبرات'], [/^\/labs\//,'تفاصيل المختبر'],
  [/^\/workspace/,'مساحة عمل المختبر'], [/^\/studio\/settings/,'إعدادات الترحيب والهوية'],
  [/^\/studio\/quality/,'فحص الجاهزية'], [/^\/studio\/versions/,'إصدارات المختبرات'], [/^\/studio\/editor/,'المحرّر المتقدم'],
  [/^\/studio\/maintenance/,'وضع الصيانة'], [/^\/studio/,'استوديو المحتوى'], [/^\/analytics/,'تحليل التعلّم'],
  [/^\/ops/,'مركز العمليات'], [/^\/library/,'المكتبة'], [/^\/paths/,'مسارات التعلّم'],
  [/^\/notifications/,'مركز الإشعارات'], [/^\/profile/,'ملفي الشخصي'], [/^\/account\/change-password/,'تغيير كلمة المرور'],
  [/^\/account\/sessions/,'جلسات حسابي'], [/^\/rooms/,'الغرف التنافسية'], [/^\/assignments/,'التكاليف الجامعية'],
  [/^\/skills\/matrix/,'مصفوفة المهارات'], [/^\/skills\/review/,'مراجعة الأخطاء'], [/^\/skills\/recommend/,'الخطوة التالية'],
  [/^\/achievements/,'إنجازاتي'], [/^\/certificates/,'شهاداتي'], [/^\/verify/,'التحقق من الشهادة'],
  [/^\/owner\/security/,'أمان الدخول'], [/^\/owner\/backups/,'النسخ الاحتياطي'], [/^\/owner\/resources/,'التحكم بالموارد'],
  [/^\/owner\/policy/,'إدارة السياسات'], [/^\/owner\/audit/,'سجل التدقيق'], [/^\/owner\/assignments/,'إعدادات التكاليف'],
  [/^\/policy/,'الحقوق والخصوصية والمساعدة'], [/^\/roadmap/,'تطور المنصة'], [/^\/admin/,'إدارة المنصة'],
];
export function BrandingProvider({ children }: { children: ReactNode }) {
  const [value, setValue] = useState(defaults);
  const { pathname } = useLocation();
  useEffect(() => {
    let live = true;
    const update = () => api<Branding>('/studio/settings').then(x => {
      if (live && x && /^#[a-f0-9]{6}$/i.test(x.accent)) setValue({ ...defaults, ...x });
    }).catch(() => {});
    update(); window.addEventListener('rayat-branding-changed', update);
    return () => { live = false; window.removeEventListener('rayat-branding-changed', update); };
  }, []);
  useEffect(() => {
    const root = document.documentElement;
    const apply = () => {
      const accent = vividBrandAccent(value.accent, root.dataset.theme === 'light');
      root.style.setProperty('--vg-accent', accent);
      root.style.setProperty('--vg-accent-on-pale',vividBrandAccent(value.accent,true));
      root.style.setProperty('--vg-on-accent', contrastText(accent));
    };
    apply(); const observer = new MutationObserver(apply);
    observer.observe(root, { attributes: true, attributeFilter: ['data-theme'] });
    return () => observer.disconnect();
  }, [value.accent]);
  useEffect(() => {
    document.title = (routeTitles.find(([re]) => re.test(pathname))?.[1] || 'الصفحة غير موجودة') + ' — ' + value.platformName;
  }, [pathname, value.platformName]);
  return <Context.Provider value={value}>{children}</Context.Provider>;
}
