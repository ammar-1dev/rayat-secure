# تراخيص الخطوط — RayatSecure 17.4.49

جميع الخطوط محزومة محليًا (self-hosted) وتعمل دون أي اتصال بالإنترنت أو طلبات خارجية.

| العائلة | الأوزان | الدور في المنصة | الترخيص |
|---|---|---|---|
| **Amiri** (Khaled Hosny / Alif Type) | 400 / 700 | العناوين العربية (`--vg-font-ar-display`) | SIL Open Font License 1.1 |
| **Rakkas** و **El Messiri** | متعددة | El Messiri للنص العربي؛ Rakkas احتياطي للعناوين | SIL Open Font License 1.1 |
| **Michroma** | 400 | الشعار RayatSecure والعناوين الإنجليزية الكبرى (`--vg-font-en-logo`) | SIL Open Font License 1.1 |
| **Rajdhani** | 500 / 700 | النص التقني والأرقام والساعة (`--vg-font-en-tech`) | SIL Open Font License 1.1 |
| **Share Tech Mono** | 400 | النصوص الطرفية والكود (`--vg-font-en-mono`) | SIL Open Font License 1.1 |
| **Inter** | 400 / 600 | النص الإنجليزي العادي (`--vg-font-en-body`) | SIL Open Font License 1.1 |

## ملاحظات تقنية

- الخطوط العربية واللاتينية محددة بامتداد `unicode-range` (عربي / لاتيني فقط) — لا تُنزَّل الشرائح السيريلية أو الديفاناغارية إطلاقًا.
- `--vg-font-*` هي المتغيرات المرجعية الوحيدة؛ أي تعديل مستقبلي يتم من `tokens.css` قسم 0.
- خط Amiri للعناوين العربية فقط وEl Messiri للنصوص؛ كلاهما محلي؛ تبقى خطوط اللاتينية والكود مستقلة.
- ملفات التراخيص النصية الكاملة (`LICENSE` الخاصة بكل عائلة) مرفقة في هذا المجلد.

© 2026 RayatSecure — الأخطاء الأصلية محفوظة لمصمميها الأصليين بموجب OFL.
