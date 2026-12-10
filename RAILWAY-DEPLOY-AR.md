# نشر RayatSecure 17.4.50 على Railway — دليل خطوة بخطوة

> هذا الدليل مكتوب لواقع هذا المستودع تحديدًا: فيه `Dockerfile` و`railway.json` جاهزان، وسكربت التشغيل **يرفض الإقلاع** بدونهما بالطريقة الصحيحة. اتبع الترتيب ولا تتخطَّ خطوة.

---

## 0) قبل أن تبدأ

| تحتاجه | لماذا |
|---|---|
| حساب GitHub | المستودع أولًا (خاص/Private) |
| حساب Railway (railway.app) | الاستضافة — قد تحتاج خطة صغيرة مدفوعة بعد انتهاء الرصيد التجريبي |
| مخرجات `PREPARE-RAILWAY.cmd` **أو** قيم جديدة | مفاتيح `Jwt__Key` و`Security__FlagKey` — لا تُولَّد مرة ثانية لمشروع قائم |
| كلمة مرور مالك قوية | للحساب الأول `owner` |

**قاعدة ذهبية:** `Jwt__Key` و`Security__FlagKey` تُنسخ من `النسخة المحلية (`.local\cloud-setup`)` إن كانت موجودة. تغييرهما على قاعدة قائمة يُبطل الجلسات والبيانات المشفرة.

---

## 1) ارفع الكود إلى GitHub

### الطريقة (أ) — بأمر واحد من جهازك
```bash
cd RayatSecure
git init && git add -A && git commit -m "RayatSecure 17.4.50"
# أنشئ الريبو الفارغ على GitHub ثم:
git remote add origin https://github.com/<اسمك>/rayat-secure.git
git push -u origin main
```

> ملف `.gitignore` جاهز: يستثني `runtime/` و`node_modules/` و`.local/` و`.vault/` والأسرار والنسخ. المستودع ≈ 36MB فقط.
> ملف `Dockerfile` يبني الواجهة (npm ci + vite build) ثم الـ API — لا حاجة لرفع أي مخرجات بناء.

---

## 2) أنشئ المشروع على Railway

1. افتح [railway.app](https://railway.app) → **New Project** → **Deploy from GitHub repo** → اختر `rayat-secure`.
2. أضف قاعدة البيانات: داخل نفس المشروع **+ New** → **Database** → **PostgreSQL**.
   - اسم الخدمة الافتراضي: `Postgres`.
3. أضف التخزين الدائم للخدمة الرئيسية: افتح خدمة التطبيق → **Settings → Volumes → + New Volume**
   - **Mount path: `/var/data`** ← إلزامي؛ بدونه سيطبع `CLOUD_VOLUME_MISSING` ويخرج فورًا.
4. **Settings → Networking → Generate Domain** (المنفذ يُلتقط تلقائيًا من متغيّر `PORT`).

> `railway.json` الموجود يضبط: builder = Dockerfile، healthcheck = `/api/health` (مهلة 180 ثانية)، إعادة تشغيل عند الفشل ×3.

---

## 3) متغيرات البيئة (Variables) — خدمة التطبيق

| المتغير | القيمة | ملاحظات |
|---|---|---|
| `Cloud__Enabled` | `true` | يفعّل مسار السحابة |
| `Cloud__Initialize` | `EMPTY_ONLY` | **لأول إقلاع فقط** — احذفه بعد نجاح أول تشغيل |
| `DATABASE_URL` | `` `${{Postgres.DATABASE_URL}}` `` | Reference من قائمة Variables ← Add Reference |
| `Jwt__Key` | سر عشوائي ≥ 48 حرفًا | `openssl rand -base64 48` |
| `Security__FlagKey` | سر عشوائي | `openssl rand -base64 32` |
| `Bootstrap__Username` | `owner` | |
| `Bootstrap__Password` | كلمة مرور قوية | 12+ حرفًا، كبير/صغير/رقم/رمز — مثل `RayatAdmin2026!` |
| `Cloud__PublicOrigin` | اتركه فارغًا | يُستنتج تلقائيًا من `RAILWAY_PUBLIC_DOMAIN` |
| `ASPNETCORE_ENVIRONMENT` | `Production` | مضبوط في الـ Dockerfile أصلًا |

**لا تضبط `PORT`** — Railway يمرّره تلقائيًا والسكربت يفتح `0.0.0.0:$PORT`.

---

## 4) أول إقلاع — ماذا يحدث بالضبط

1. `render-entrypoint.sh` يتحقق أن `/var/data` وحدة تخزين حقيقية (mountpoint) ويجهّز `control/storage/work/backups` بصلاحيات `app`.
2. `CloudDeployment.Initialize` يتحقق أن قاعدة البيانات **فارغة تمامًا** (وإلا يرفض: `CLOUD_DATABASE_NOT_FREE` / `CLOUD_STORAGE_NOT_EMPTY` حمايةً من الكتابة فوق بيانات).
3. يكتب علامة التركيب `cloud-installation.json` ← ثم يرحّل 69 جدولًا ← ينشئ مالك `owner`.
4. `/api/health` يرد `ok` بعد اكتمال الترحيل ← Railway يعتبر الخدمة حيّة.

راقب **Deploy Logs**. تريد أن ترى:
```
CYBERLABS_RELEASE=17.4.x; CLOUD_SCHEMA=<schema>
Now listening on: http://0.0.0.0:XXXX
```

### بعد النجاح (مهم)
- من Variables: **احذف `Cloud__Initialize`**. (لا يُقرأ بعد وجود العلامة؛ حذفه يمنع أي محاولة تهيئة عرضية إن فُقد القرص.)
- سجّل دخولك أول مرة: `owner` + كلمة المرور، ثم غيّرها من داخل المنصة.

---

## 5) النسخ الاحتياطي والاستعادة (مدمج في المشروع)

عبر Railway CLI أو SSH إلى الخدمة:
```bash
/app/cloud-command.sh maintenance-on   # وضع الصيانة (يمنع الكتابة)
/app/cloud-command.sh export           # تصدير مشفّر بمفتاح age
/app/cloud-command.sh maintenance-off  # إعادة التشغيل
```
> مفتاح فك التشفير `transfer-key.txt` **لا يُرفع** إلى GitHub/Railway — احتفظ به في مكان منفصل، بفقده لا يمكن فك التصديرات.

---

## 6) حلول المشاكل الشائعة

| الرسالة / العرض | السبب | الحل |
|---|---|---|
| `CLOUD_VOLUME_MISSING` | لا Volume أو المسار ليس `/var/data` | أضف Volume بمسار `/var/data` لهذه الخدمة تحديدًا |
| `CLOUD_DATABASE_NOT_EMPTY` | القاعدة ليست فارغة والعلامة مفقودة | استخدم قاعدة جديدة فارغة؛ لا تمسح بيانات للإصلاح |
| `CLOUD_STORAGE_NOT_EMPTY` | مجلد `storage` فيه ملفات | لا تحذفها — اربط نفس القاعدة القديمة وال Volume نفسه |
| `Set Cloud__PublicOrigin to the HTTPS origin` | `RAILWAY_PUBLIC_DOMAIN` غير موجود | **Generate Domain** أو اضبط `Cloud__PublicOrigin=https://…` |
| `Explicit Cloud__Initialize=EMPTY_ONLY required` | أول إقلاع بلا هذا المتغير | أضفه ثم أعد النشر |
| البناء يفشل عند `npm ci` | `package-lock.json` غير مرفوع | تأكد أنه ضمن الـ commit |
| Healthcheck يفشل | الترحيل لم يكتمل/قاعدة بطيئة | ارفع `healthcheckTimeout` في `railway.json` (حاليًا 180 ث) |
| `Database__Provider` … | المتغير متروك من إعدادات قديمة | PostgreSQL عبر `DATABASE_URL` كافٍ — احذف `Database__*` إن وُجد |

---

## 7) ملاحظات تشغيلية

- **حجم القرص:** Volume صغير افتراضيًا؛ راقب `backups/` وملفات الدروس المرفوعة (الصور/الفيديو) وارفع الحجم عند الحاجة.
- **نسخة واحدة فقط:** `numReplicas: 1` — لا ترفعها؛ المنصة تفترض سيطرة واحدة على `control/` والقاعدة.
- **البريد/الصور:** الخطوط والـ fontconfig مثبتة في الصورة؛ ImageMagick يأتي عبر `Magick.Native` ولا يحتاج تثبيتًا.
- **التحديث لاحقًا:** ادفع إلى `main` ← Railway يعيد البناء تلقائيًا. صور Docker تُبنى من الصفر فتبقى نظيفة.
