# قرار الخط — كلمة RayatSecure

## النمط المطلوب (مرجع `image-5.png`)
- «Rayat» رفيع جدًا · «Secure» عريض جدًا، وملتصقان بلا مسافة.
- اللون واحد للشطرين.

## الاختبار
قِيست 15 خطًا (Space Grotesk · Outfit · Manrope · Inter · Archivo · Roboto ·
Figtree · Sora · Nunito Sans · Jost · Lexend · Mulish · Karla) بمطابقة
قناع ثنائي (IoU) على صورة المرجع بعد تسوية العرض والارتفاع.

| الخط | أفضل IoU | الوزنان |
|---|---|---|
| **Sora** | **0.8313** | 200 / 700 |
| Inter | 0.7478 | 300 / 800 |
| Figtree | 0.7265 | 300 / 800 |
| Space Grotesk (السابق) | 0.3439 | 350 / 700 |

**القرار: Sora** — أقرب خط متاح (Google Fonts، رخصة SIL OFL).

## ملاحظة قياس
المرجع يبدو أن «Secure» فيه مشدود أفقيًا (Extended) بنسبة ~1.4×، ولا يوجد
خط متاح يطابق ذلك تمامًا؛ اخترنا أقرب خط + أوزان متطرفة بدل تمديد صناعي
يشوّه الحروف.

## التطبيق
- `frontend/src/fonts/Sora.woff2` (48 KB متغيّر 100–800) + `Sora-LICENSE.txt`.
- `frontend/src/r18.css`:
  ```css
  @font-face{font-family:'Sora Wordmark';src:url('./fonts/Sora.woff2') format('woff2');font-weight:100 800;font-display:swap}
  .vg-wordmark-text{font-family:'Sora Wordmark',...;font-size:23px}
  .w-light{font-weight:200}
  .w-bold{font-weight:700}
  ```
- لا تغيير في بقية المنصة: الخط يُستخدم للشعار فقط.
