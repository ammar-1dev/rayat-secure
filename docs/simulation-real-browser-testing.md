# اختبار محاكاة خارجية بمتصفح وخادم وقاعدة فعلية — محلي فقط

الاختبار `frontend/tests/simulation-external-real-integration.spec.ts` معطّل افتراضيًا، ولا يستعمل API وهميًا عند تفعيله. ينشئ برنامج `scripts/simulation-browser-e2e-seed` حسابًا وجلسة ومختبرًا تجريبيًا في قاعدة مؤقتة فقط، ويسجل ملف جلسة خاصًا خارج المشروع. لا تستخدمه مع بيانات حقيقية أو قاعدة إنتاج.

المتطلبات: PostgreSQL اختباري على `127.0.0.1:55432`، مستخدم محلي `user` وقاعدة قالب `flag_prefix_test`؛ .NET 10 وNode 24؛ تثبيت تبعيات الواجهة ومتصفح Playwright. يجب أن يكون المنفذ 5080 لخادم الاختبار و4173 لمعاينة الواجهة غير مستخدمين.

1. شغّل `dotnet run --project scripts/simulation-browser-e2e-seed/Seed.csproj -- seed` من جذر المشروع. يحفظ ملف جلسة بصلاحيات المالك فقط في `/home/user/audit/simulation-browser-test-private.json`. لا تنشره أو تشاركه.
2. شغّل واجهة API المحلية على `127.0.0.1:5080` في بيئة Development، مع `ConnectionStrings__Database` من خاصية `connection` في الملف، ومفاتيح اختبار محلية لـ `Jwt__Key` و`Security__FlagKey`، و`Security__SinglePage=false`، و`Simulation__ExternalStudentRuntime=false`، وجذر تخزين اختباري معزول. لا تفعّل تشغيل الطالب.
3. ابنِ الواجهة وشغّل معاينة Vite على `127.0.0.1:4173` مع وكيل `/api` إلى 5080، ثم من `frontend` شغّل `SIMULATION_REAL_E2E=1 CYBERLABS_TEST_URL=http://127.0.0.1:4173 npx playwright test tests/simulation-external-real-integration.spec.ts`.
4. أوقف الواجهة والخادم ثم نفّذ `dotnet run --project scripts/simulation-browser-e2e-seed/Seed.csproj -- cleanup` لحذف قاعدة الاختبار والجلسة. البرنامج يرفض حذف أي قاعدة لا تحمل بادئة الاختبار المحددة.

الاختبار يمر عبر مصادقة الخادم الحقيقية، والاستيراد والحفظ والاسترجاع وباني المسودة على PostgreSQL. لا يثبت تشغيل الطلاب أو أمان HTML غير الموثوق، ولا يختبر بيئة الإنتاج. عنوان المصدر التجريبي يعمل داخل الجهاز نفسه، وليس داخل متصفح المستخدم على شبكة أخرى.
