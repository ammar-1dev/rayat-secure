# Railway Build Fixlog — RayatSecure

سجل أخطاء البناء الفعلية وحلولها (يوضع داخل الريبو كي لا تتكرر).

---

## خطأ 1 — فشل `tsc` في مرحلة الواجهة (Node)

**الظهور:** `Build failed` عند `npm run build` داخل Dockerfile، رغم نجاحه على جهاز المطور.

**السبب:** خمسة أخطاء TypeScript لا تظهر إلا في بناء نظيف (`tsc -b` صارم):

| الملف | الخطأ |
|---|---|
| `src/App.tsx` | استيراد `Home` من `./PublicPages` وهو غير مُصدَّر (وغير مستخدم) |
| `src/PublicPages.tsx` | صفوف المصفوفة `[string, string, JSX]` استُنبطت `string \| Element` فرفضت `key` و`setKind` |
| `src/Studio.tsx` | `Array.isArray(q.data)` مع `T = any[]` يعطي `never` في الفرع البديل |
| `src/demoLabs.ts` | `x.skills.join()` و`skills` قد تكون `string` حسب الاستدلال |

**الحل:** commit `d930551` — إصلاح الأنواع الخمسة.
**التحقق:** `npm ci && npm run build` في بيئة نظيفة على Node 24.11.1 → `✓ built in 922ms`.

---

## خطأ 2 — `CS1566: Error reading resource 'CyberLabs.PdfFonts.Arabic-Regular.ttf'`

**الظهور:** مرحلة `dotnet publish` تفشل بعد `Restored` لكل المشاريع.

**السبب الجذري:** `backend/src/CyberLabs.Api/CyberLabs.Api.csproj` يضمّن موارد مدمجة من **خارج** مجلد المشروع:

```xml
<EmbeddedResource Include="../../../frontend/src/fonts/ibm-arabic-0.ttf"
                  LogicalName="CyberLabs.PdfFonts.Arabic-Regular.ttf" />
```

لكن مرحلة التجميع في Dockerfile كانت تنسخ فقط:

```dockerfile
COPY Directory.Build.props global.json ./
COPY backend/ ./backend/          # ← لا يوجد frontend/ داخل الحاوية
```

فعلى Windows الملفات موجودة بجانب المشروع، أما داخل Docker فلا شيء في `../../../frontend/src/fonts/` → المورد مفقود عند `csc`.

**الحل:** commit `3d30a6f` — إضافة سطر واحد:

```dockerfile
COPY frontend/src/fonts/ ./frontend/src/fonts/
```

**التحقق:** الخطوط الأربعة متتبعة في git (219KB–229KB لكل ملف) فستصل مع نسخ الريبو.

---

## ملاحظات بيئية

- **apt في خطوة تثبيت أدوات التشغيل:** يظهر أحيانًا انقطاع `archive.ubuntu.com`. أصبحت الخطوة `apt-get update -o Acquire::Retries=5` + `DEBIAN_FRONTEND=noninteractive`. إن تكرر الفشل: أعد النشر (Railway Build Cache).
- **الفرق بين Windows وLinux:** أخطاء الحالة (case-sensitivity) ومسارات الموارد لا تظهر على جهاز التطوير إطلاقًا — لذلك يجب أن يكون اختبار البناء داخل Docker أو نسخ مطابق.
