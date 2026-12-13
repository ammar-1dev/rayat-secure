# تراخيص الخطوط — RayatSecure 17.4.49

جميع الخطوط محزومة محليًا (self-hosted) وتعمل دون أي اتصال بالإنترنت أو طلبات خارجية.

| العائلة | الأوزان | الدور في المنصة | الترخيص |
|---|---|---|---|
| **Rakkas** | 400 | العناوين الكبرى العربية فقط (`--vg-font-ar-display`) | SIL Open Font License 1.1 |
| **El Messiri** | 400 / 600 / 700 | النص العربي والواجهة بالكامل (`--vg-font-ar-body`) | SIL Open Font License 1.1 |
| **Michroma** | 400 | الشعار RayatSecure والعناوين الإنجليزية الكبرى (`--vg-font-en-logo`) | SIL Open Font License 1.1 |
| **Rajdhani** | 500 / 700 | النص التقني والأرقام والساعة (`--vg-font-en-tech`) | SIL Open Font License 1.1 |
| **Share Tech Mono** | 400 | النصوص الطرفية والكود (`--vg-font-en-mono`) | SIL Open Font License 1.1 |
| **Inter** | 400 / 600 | النص الإنجليزي العادي (`--vg-font-en-body`) | SIL Open Font License 1.1 |

## ملاحظات تقنية

- كل ملفات `.woff2` مُصفّحة بامتداد `unicode-range` (عربي / لاتيني فقط) — لا تُنزَّل الشرائح السيريلية أو الديفاناغارية إطلاقًا.
- `--vg-font-*` هي المتغيرات المرجعية الوحيدة؛ أي تعديل مستقبلي يتم من `tokens.css` قسم 0.
- ملفات الخطوط القديمة (IBM Plex Arabic، Space Grotesk، Sora Wordmark) إما أُزيلت من الاستخدام أو تُرجِعها "جسر التوافق" في `fonts.css` إلى العائلات الجديدة، فلا تُنتج طلبات شبكة.
- ملفات التراخيص النصية الكاملة (`LICENSE` الخاصة بكل عائلة) مرفقة في هذا المجلد.

© 2026 RayatSecure — الأخطاء الأصلية محفوظة لمصمميها الأصليين بموجب OFL.
