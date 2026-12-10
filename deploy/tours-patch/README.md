# جولات إرشادية — RayatSecure 17.3.2

ملفات المحرك (انسخها إلى `frontend/src/`):
- `tours.tsx` — ToursProvider / useTour / useAutoTour (portal + طبقة تعتيم بفجوة).
- `tours.css` — الأنماط + `[data-theme="dark"]`.
- `tour-data.ts` — 7 جولات عربية مع «لماذا؟» لكل خطوة.

## التركيب
1. انسخ الملفات الثلاثة إلى `frontend/src/`.
2. في `main.tsx`: استورد `ToursProvider` و`./tours.css`، وغلّف `<App/>`.
3. في كل صفحة تريد جولتها: استدعِ `useAutoTour(TOUR_X)` داخل المكوّن.
4. أضف `data-tour="المفتاح"` للعنصر الذي تريد إبرازه.

الجولات السبع: dashboard / builder / simulation / play / exam / users / reports.
