# نشر البيئات المُدارة

## المتطلبات

- Windows Server أو Windows 11 مع صلاحيات مدير.
- .NET 10 (ASP.NET Core Runtime).
- PostgreSQL 15 أو أحدث.
- عامل `LabAgent` على جهاز مستضيف البيئات.

## الخطوات

1. استخرج الحزمة كاملة (لا تفصل `runtime/` عن `SETUP.cmd`).
2. ثبّت ASP.NET Core Runtime 10 ثم شغّل `SETUP.cmd`.
3. أدخل سلسلة اتصال PostgreSQL عند الطلب.
4. بعد نجاح التثبيت، شغّل `START-LOCAL.cmd` ثم افتح المنفذ المحلي.
5. لتشغيل الشبكة: `START-LAN.cmd` (HTTPS بشهادة محلية).

## العامل

`runtime\lab-agent\CyberLabs.LabAgent.exe` يُدار كخدمة.
في Linux: `runtime\lab-agent-linux\`.

## التحقق

- `health` يجب أن يعيد `RayatSecure_READY`.
- ملف التفويض الناتج: `admin-preview.rayatsecure.json`.
- موصّل Windows للطلاب: `RayatSecure-Connect.exe` (مرفق في `runtime/connectors`).

## استكشاف الأخطاء

| العَرَض | السبب المرجّح |
|---|---|
| SETUP يتوقف عند Preflight | `runtime\CyberLabs.Api.dll` مفقود — أعد فك الأرشيف كاملًا |
| فشل الاتصال بقاعدة البيانات | خدمة PostgreSQL متوقفة أو المنفذ مغلق |
| صفحة بيضاء | لم يُبنَ `wwwroot` — استخدم الحزمة الرسمية لا المصدر وحده |
