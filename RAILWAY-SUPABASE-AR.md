# Railway + Supabase — خطوة بخطوة (RayatSecure 17.4.50)

> مكتوب من قراءة كود المشروع نفسه: `DeploymentSettings.cs` و`CloudDeployment.cs`. كل تحذير هنا مقصود، لأن الكود **يرفض الإقلاع** إن خالفته.

---

## ✋ قبل البدء — قراران يوفّران ساعات

| القرار | التوصية | السبب |
|---|---|---|
| **منطقة Railway** | `eu-west` (Amsterdam) أو `us-east` | لتقليل زمن الوصول لقاعدة البيانات |
| **منطقة Supabase** | نفس القارة: `eu-central-1` (Frankfurt) مع eu-west، أو `us-east-1` مع us-east | كل ميلي ثانية بين التطبيق وقاعدته تُضرب في كل استعلام |

⚠️ **قاعدة بيانات Railway:** لا `.` تضف PostgreSQL من Railway — قاعدة البيانات ستكون في Supabase فقط.

---

## المرحلة 1 — مشروع Supabase (5 دقائق)

1. افتح **[supabase.com](https://supabase.com)** ← Sign in (بحساب GitHub).
2. **New project**:
   - **Organization**: الافتراضية
   - **Project name**: `rayatsecure`
   - **Database Password**: كلمة قوية — **انسخها فورًا**، لن تُعرض مرة أخرى
   - **Region**: حسب الجدول أعلاه
   - **Plan**: Free
3. **Create new project** ← انتظر 2–3 دقائق حتى ينتهي Provisioning.

---

## المرحلة 2 — سلسلة الاتصال الصحيحة (أهم خطوة — هنا يفشل معظم الناس)

من لوحة Supabase: **Project Settings** ← **Database** ← **Connection string** ← تبويب **URI**

### اختر **Session pooler** حصريًا

| الخيار | يستخدمه كودك؟ | لماذا |
|---|---|---|
| **Direct connection** (`db.<ref>.supabase.co:5432`) | ❌ **لا** | عنوان IPv6 فقط — حاويات Railway لا تصل إليه (إلا بخيار IPv4 المدفوع في Supabase) |
| **Transaction pooler** (`…pooler.supabase.com:6543`) | ❌ **لا — مرفوض صريحًا** | الكود يرمي: `Use Direct connection or Session pooler, not Transaction pooler (6543/6432)` |
| **Session pooler** (`…pooler.supabase.com:5432`) | ✅ **نعم** | IPv4 + يدعم `Search Path` و`CREATE SCHEMA` الذي يحتاجه الترحيل |

الصيغة النهائية التي ستحصل عليها:

```
postgresql://postgres.<project-ref>:<PASSWORD>@aws-0-<region>.pooler.supabase.com:5432/postgres
```

### ⚠️ كلمة المرور داخل الرابط
إن كانت كلمة المرور تحتوي `@ : / ? # % &` فيجب ترميزها. **أسهل حل:** اكتب كلمة المرور في خانة الاتصال داخل Supabase نفسها وانسخ الرابط النهائي — سيكون مرمّزًا جاهزًا.

### ما سيفعله كودك تلقائيًا (لا تفعله أنت)
- يتعرّف على `*.supabase.com` ← **ينشئ سكيمة معزولة `cyberlabs`** تلقائيًا (لا يلمس `public` ولا `auth` ولا `storage`).
- يسحب كل صلاحيات `anon` / `authenticated` / `service_role` عن سكيمة `cyberlabs` ويمنع أي وصول عبر PostgREST.
- يفرض `SSL` و`MaxPoolSize=20`.

---

## المرحلة 3 — Railway: المشروع والخدمة

1. **[railway.app](https://railway.app)** ← **Login with GitHub** ← صلاحية الوصول إلى `ammar-1dev/rayat-secure`.
2. **New Project** ← **Deploy from GitHub repo** ← اختر **`rayat-secure`**.
3. افتح خدمة التطبيق ← **Settings**:
   - **Volumes** ← **+ New Volume** ← **Mount path: `/var/data`** ← ⛔ بدونها: `CLOUD_VOLUME_MISSING` وخروج فوري
   - **Networking** ← **Generate Domain** ← ⛔ **قبل أول نشر**، لأن الكود يحدد الأصل العام من نطاق Railway ويرفض الإقلاع بدونه

---

## المرحلة 4 — متغيرات البيئة (Variables)

على **خدمة التطبيق** (وليس على أي خدمة أخرى) أضف:

| المتغير | القيمة |
|---|---|
| `Cloud__Enabled` | `true` |
| `Cloud__Initialize` | `EMPTY_ONLY` |
| `DATABASE_URL` | رابط **Session pooler** من المرحلة 2 |
| `Database__Provider` | `Supabase` |
| `Jwt__Key` | مفتاح عشوائي ≥ 48 حرفًا (الملف المحلي بجانب هذا الدليل يحتوي مفاتيح مولّدة) |
| `Security__FlagKey` | مفتاح عشوائي |
| `Bootstrap__Username` | `owner` |
| `Bootstrap__Password` | كلمة مرور قوية 12+ حرفًا |

**لا تضبط `PORT`** — Railway يمرّره، والسكربت يبني `ASPNETCORE_URLS` منه.

> 🔑 `Jwt__Key` و`Security__FlagKey`: **لا تولّدهما من جديد** إن كان لديك تركيب سابق — تغييرهما يُبطل الجلسات وفك التشفير. للتركيب الجديد هذا، استخدم القيم المولّدة التي سلّمتها لك.

---

## المرحلة 5 — أول نشر (First Boot)

اضغط **Deploy** إن لم يبدأ تلقائيًا، ثم راقب **Deploy Logs**. ما يجب أن تراه:

```
CYBERLABS_RELEASE=17.4.x; CLOUD_SCHEMA=cyberlabs
Now listening on: http://0.0.0.0:XXXX
```

ما يحدث بالترتيب:
1. التحقق أن `/var/data` وحدة تخزين حقيقية ← تجهيز `control/storage/work/backups`
2. التحقق أن **سكيمة `cyberlabs`** فارغة (مشروع Supabase جديد = فارغة ✓)
3. إنشاء السكيمة ← **69 جدولًا** ← إنشاء حساب `owner`
4. `/api/health` يبدأ برد `ok` ← Railway يعتبر الخدمة حيّة

### ✅ بعد نجاح أول إقلاع مباشرة
1. في **Variables**: **احذف `Cloud__Initialize`** (لا يُقرأ بعد العلامة، وحذفه يمنع أي تهيئة عرضية).
2. افتح `https://<نطاقك>/api/health` ← يجب أن يعيد:
   `{"status":"ok","database":"ok"}`
3. سجّل الدخول `owner` + كلمة المرور ← ثم **غيّر كلمة المرور** من داخل المنصة.
4. تحقق في Supabase: **Table Editor** ← Schema: **`cyberlabs`** ← ستجد الجداول هناك (ليس في `public`).

---

## المرحلة 6 — ماذا يُخزَّن أين؟

| البيانات | المكان |
|---|---|
| الجداول والمستخدمون والدروس | **Supabase** — سكيمة `cyberlabs` |
| الملفات المرفوعة (صور/فيديو/عينات) والنسخ الاحتياطية | **Volume في Railway** (`/var/data`) |
| مفتاح فك تشفير النسخ | جهازك فقط — **لا يُرفع** لأي مكان |

> ملاحظة: لا نستخدم Supabase Storage إطلاقًا.

---

## النسخ الاحتياطي (مدمج)

من Railway ← الخدمة ← Terminal (أو SSH):
```bash
/app/cloud-command.sh maintenance-on   # إيقاف الكتابة مؤقتًا
/app/cloud-command.sh export           # تصدير مشفّر (age) إلى /var/data/backups
/app/cloud-command.sh maintenance-off  # استئناف
```
**احتفظ بـ `transfer-key.txt` خارج الخادم** — بفقده لا يمكن فك أي تصدير.

---

## 🔧 أعطال شائعة — والرسالة التي تراها حرفيًا

| الرسالة / الأعراض | السبب | الحل |
|---|---|---|
| `Use Direct connection or Session pooler, not Transaction pooler (6543/6432)` | اخترت Transaction pooler | أعد نسخ رابط **Session pooler** (منفذ 5432) |
| `password authentication failed for user "postgres.<ref>"` | رموز خاصة غير مرمّزة في كلمة المرور | انسخ الرابط النهائي من لوحة Supabase بعد إدخال كلمة المرور |
| `CLOUD_VOLUME_MISSING` | لا Volume أو مساره ليس `/var/data` | أضف Volume على **هذه الخدمة** بهذا المسار |
| `CLOUD_DATABASE_NOT_EMPTY` | سكيمة `cyberlabs` غير فارغة والعلامة مفقودة | لا تمسح شيئًا — اربط نفس القاعدة القديمة، أو استخدم مشروع Supabase جديدًا |
| `CLOUD_STORAGE_NOT_EMPTY` | مجلد `storage` فيه ملفات | لا تحذفه — أعد نفس القاعدة نفسها |
| `CLOUD_SCHEMA_EXPOSED` | دور API في Supabase يملك USAGE على `cyberlabs` | لا يحدث على مشروع جديد فارغ؛ إن ظهر فراجع الأدوار المخصصة |
| `Set Cloud__PublicOrigin to the HTTPS origin` | لم تولّد Domain قبل النشر | Settings ← Networking ← Generate Domain ثم Redeploy |
| `Connection refused` / timeout عند الاتصال | استخدمت Direct connection (IPv6) | استخدم Session pooler |
| Healthcheck يفشل رغم نجاح السجل | الترحيل ما زال يعمل | ارفع `healthcheckTimeout` في `railway.json` (حاليًا 180 ث) |
| الموقع يعمل ثم يتوقف بعد أيام على الخطة المجانية | Supabase يوقف المشاريع الخاملة (Free) | استيقظه من لوحة Supabase؛ للإنتاج جدّد الاشتراك |

---

## ملاحظات إنتاجية

- **نسخة واحدة فقط** (`numReplicas: 1` في `railway.json`) — لا ترفعها: المنصة تفترض سيطرة واحدة على القاعدة والقرص.
- **حدود Supabase المجانية**: ~500MB قاعدة بيانات وعدد اتصالات محدود — `MaxPoolSize=20` مضبوط مسبقًا في الكود فلا ترفعه.
- **التحديثات**: ادفع إلى `main` ← Railway يعيد البناء تلقائيًا.
- **الدومين المخصص**: Settings ← Networking ← Custom Domain، ثم أضف `Cloud__PublicOrigin=https://your-domain` إذا كان سيختلف عن نطاق Railway.

---

*الدليل المرجعي الثاني (نشر عام بدون Supabase): `RAILWAY-DEPLOY-AR.md`*
