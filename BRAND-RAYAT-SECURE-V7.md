# RayatSecure — الاسم والشعار في RayatSecure 17.4.31

> **القاعدة المعتمدة (المراجعة الثالثة):**
> 1. **الاسم الجديد `RayatSecure`** في كل الواجهات والنصوص وصفحة العنوان
>    والشهادات — **الاستثناء الوحيد:** امتدادات ملفات الـLabs وحزم المحاكاة
>    والنسخ الاحتياطي (`.rayatlab`، `RayatSecure-Connect.exe`، `session.rayat.json`،
>    رؤوس `X-RayatSecure-Tab`، تنسيق `RayatSecure{...}`) — تبقى كما هي لعدم كسر الملفات
>    القائمة والمتوافقة.
> 2. **ألوان المنصة أصلية 100%** — لم تُمسّ.
> 3. **الشعار بلونين صريحين:** تركواز `#62e6d4 → #1eb3a2` (قوسا N/S)
>    وأزرق `#8ec4f2 → #3d7fc6` (قوسا E/W) — كل لون ظلّه فقط، لا خلط بينهما.

---

## 1 · ما تغيّر في الاسم

| الموضع | قبل | بعد |
|---|---|---|
| الترويسة والكلمة | RayatSecure | **RayatSecure** |
| عنوان التبويب | RayatSecure Academy \| … | **RayatSecure \| …** |
| meta description | RayatSecure — مسارات… | **RayatSecure — مسارات…** |
| مكتبة الموارد | مكتبة موارد RayatSecure | **مكتبة موارد RayatSecure** |
| سياسة الخصوصية | حقوقك… في RayatSecure | **حقوقك… في RayatSecure** |
| بوابة السياسة | أهلًا بك في RayatSecure | **أهلًا بك في RayatSecure** |
| شاشة الدخول | RayatSecure / YOUR LEARNING SPACE | **RAYATSECURE / LEARNING SPACE** |
| المسارات | RayatSecure / LEARNING PATHS | **RAYATSECURE / LEARNING PATHS** |
| مركز التقارير | ACADEMIC RECORDS / RayatSecure | **ACADEMIC RECORDS / RAYATSECURE** |
| ملف التقارير المنزّل | `RayatSecure-<dataset>-…` | **`RayatSecure-<dataset>-…`** |
| الخريطة/التطور | تطور RayatSecure | **تطور RayatSecure** |
| استوديو المحاكاة | RayatSecure · SIMULATION STUDIO | **RAYATSECURE · SIMULATION STUDIO** |
| محاكي الجلسة | RayatSecure SIMULATION / RayatSecure LAB SESSION | **RAYATSECURE …** |
| الشهادات | التحقق من شهادة RayatSecure | **التحقق من شهادة RayatSecure** |
| استوديو المحتوى | استوديو محتوى RayatSecure | **استوديو محتوى RayatSecure** |
| نقل الملفات | RayatSecure · TRANSFER | **RAYATSECURE · TRANSFER** |
| شاشة الترحيب | أهلًا … في RayatSecure | **أهلًا … في RayatSecure** |
| وصف المحاكاة | RayatSecure × Kali-style… | **RayatSecure × Kali-style…** |
| Branding الافتراضي | RayatSecure · RayatSecure • … | **RayatSecure · RayatSecure • …** |

## 2 · ما بقي `RayatSecure` (مقصود — عقود وامتدادات)

| العنصر | القيمة | السبب |
|---|---|---|
| حزمة اللاب | `.rayatlab` | صيغة ملفات قائمة على القرص |
| الموصل | `RayatSecure-Connect.exe` | ملف تنفيذي موقّع/موزّع مسبقًا |
| ملف الجلسة | `session.rayat.json` | يقرأه الموصل نفسه |
| رأس التبويب | `X-RayatSecure-Tab` | عقد أمني بين الواجهة والخادم |
| تنسيق فلاغ المحاكاة | `RayatSecure{32 hex}` | يتحقق منه محرك التقييم |
| فحص الصحة | `RayatSecure_READY` | يقرأه الخادم في الحاويات |
| محتوى غني | `RayatSecureRT1:` | بادئة تنسيق مخزّن في قاعدة البيانات |
| ثيم المتصفح | `rayat_theme` | مفتاح تخزين محلي (بلا أثر مرئي) |
| أسماء مشاريع .NET | `CyberLabs.*` | أسماء تجميعات/مسارات بناء |

## 3 · الشعار — اللونان

| القوسان | اللون (داكن) | اللون (فاتح) |
|---|---|---|
| N / S | `#62e6d4 → #1eb3a2` | `#12a294 → #0b6b63` |
| E / W | `#8ec4f2 → #3d7fc6` | `#3f86c4 → #1d5886` |

- كل قوس يستخدم **درجة واحدة من لونه + ظلّها** — لا خلط بين التركواز والأزرق
  داخل القوس الواحد، فيبقى التمييز واضحًا.
- الملفات: `frontend/src/Brand.tsx` (المسارات والألوان) ·
  `frontend/src/r18.css` (الحضور والهالة) ·
  `frontend/public/brand/favicon.svg` + `rayat-mark.svg`.
- اسم ملف الـfavicon بقي `favicon.svg` (يشار إليه في `index.html` بـ`/brand/favicon.svg`).
  ملف `rayat-mark.svg` بقي بنفس الاسم التقني أيضًا (لا يُستخدم بمسار ظاهر للمستخدم) — إن رغبت
  بإعادة تسميته لاحقًا فالتغيير يحتاج تعديل ثلاثة مراجع فقط.

## 4 · الفخامة (نفس المنطق السابق)

هالة دائرية 52px خلف الرمز وحده · توهّج عند المرور · `non-scaling-stroke` ·
أحجام: 38px ترويسة، 33px جوال، 104px ترحيب، 220px شاشة انتظار، 27px كابتشا.

## 5 · الخادم

`StudioStore.cs` → `PlatformName = "RayatSecure"` · `Footer = "RayatSecure • تعلّم. طبّق. تقدّم."`
· `Tagline = "تعلّمك يصنع مسارك"` · `Accent = "#147d75"` (اللون الأصلي محفوظ).

> الشهادات بالخادم ما زالت تُصدر بمصدر `RayatSecure / CyberLabs` وبادئة `RayatSecure-` لأن
> أرقام الشهادات الصادرة سابقًا تُتحقق بنفس الصيغة؛ تغييرها يُبطل الشهادات
> القديمة. الواجهة تعرض الاسم الجديد.

## 6 · الكلمة (Wordmark) — مطابقة النمط المرجعي

- `Rayat` بوزن **300** و`Secure` بوزن **700** بخط **Space Grotesk** نفسه،
  بدون مسافة بينهما، وبنفس اللون (`--vg-text`).
- لا سطر تاجلاين تحت الاسم داخل الترويسة (`tagline: ''`).
- الكلمة مقسومة في `Navigation.tsx` إلى `b.w-light` + `b.w-bold`، وتنسيقها
  في `r18.css` ضمن `.vg-wordmark-text`.
- التطبيق: 23px على سطح المكتب، 21px عند ≤1000px، 23px عند ≤640px.
