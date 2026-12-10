import { chromium } from 'playwright';
import fs from 'node:fs';

const SRC = process.env.GUIDE_SRC || '/home/user/work/dalil-html-17.4.0.html';
const OUT = process.argv[2] || '/home/user/work/dalil-v2.pdf';

const b = await chromium.launch({
  headless: true,
  args: ['--no-sandbox', '--disable-dev-shm-usage', '--disable-gpu', '--font-render-hinting=none'],
});
const c = await b.newContext({ viewport: { width: 900, height: 1200 }, locale: 'ar' });
const p = await c.newPage();

await p.goto('file://' + SRC, { waitUntil: 'load', timeout: 60000 });
await p.evaluate(() => document.fonts.ready);
await p.waitForTimeout(1200);

// عدّ الصفحات المقصودة
const pages = await p.locator('.page').count();
console.log('أقسام الصفحات:', pages);

await p.pdf({
  path: OUT,
  format: 'A4',
  printBackground: true,
  preferCSSPageSize: true,
  margin: { top: '0mm', bottom: '0mm', left: '0mm', right: '0mm' },
  displayHeaderFooter: true,
  headerTemplate: '<div></div>',
  footerTemplate: `
    <div style="width:100%;padding:0 15mm;font-family:sans-serif;font-size:7.5pt;color:#5B7480;
                display:flex;justify-content:space-between;align-items:center;direction:rtl;">
      <span>${process.env.GUIDE_FOOTER || 'دليل المنصة الشامل — الإصدار 17.4.0'}</span>
      <span style="font-family:serif;">RayatSecure Learning Platform</span>
      <span class="pageNumber"></span>
    </div>`,
});
await b.close();

const kb = Math.round(fs.statSync(OUT).size / 1024);
console.log(`✓ ${OUT} — ${kb} KB`);
