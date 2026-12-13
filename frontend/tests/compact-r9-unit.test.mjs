import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
const src=new URL('../src/',import.meta.url),read=n=>fs.readFileSync(new URL(n,src),'utf8');
const css=read('compact-r9.css'),player=read('Player.tsx');
test('R9 is the last shared presentation layer, not a replacement of the accepted CSS',()=>{const s=read('main.tsx');assert.ok(s.indexOf('compact-r9.css')>s.indexOf('polish-r8.css'));assert.match(s,/experience-r6.css/);assert.match(s,/refinements-r7.css/)});
test('the selected day palette is sage with an opaque readable surface',()=>{assert.match(css,/--vg-bg:#eef4ee/);assert.match(css,/--vg-surface:#fbfdf9/);assert.match(css,/--vg-text:#243b30/);
/* PART 1 (v17.4.48): القانون الموحّد في tokens.css فوق كل الطبقات؛ الوضع الفاتح #F4F7F9 ونص #0B192C،
   والوضع الداكن #0B1120 وبطاقات #1A2332. cyber.tsx لم يعد يحمل hex: يقرأ theme-color من --vg-bg. */
const tokens=read('tokens.css');
assert.match(tokens,/--vg-bg: #F4F7F9;/);assert.match(tokens,/--vg-text: #0B192C;/);assert.match(tokens,/--vg-bg: #0B1120;/);assert.match(tokens,/--vg-surface: #1A2332;/);
assert.doesNotMatch(read('cyber.tsx'),/#[0-9a-f]{6}/i);});
test('day ornament uses local non-repeating shapes rather than a tiled circuit grid',()=>{assert.match(css,/data:image\/svg\+xml/);assert.match(css,/background-repeat:no-repeat/);assert.match(css,/%3Crect/);assert.match(css,/%3Ccircle/);assert.doesNotMatch(css,/background-repeat:repeat[;}]/)});
test('all scrollable regions have a thin fallback and visible themed native thumb',()=>{assert.match(css,/\*\{scrollbar-width:thin;scrollbar-color:var\(--r9-scroll-thumb\) transparent\}/);assert.match(css,/--r9-scroll-size:6px/);assert.match(css,/::-webkit-scrollbar-thumb\{background:var\(--r9-scroll-thumb\)/)});
test('scrollbar tracks and corners are transparent and arrow buttons are removed',()=>{assert.match(css,/::-webkit-scrollbar-track\{background:transparent/);assert.match(css,/::-webkit-scrollbar-corner\{background:transparent/);assert.match(css,/::-webkit-scrollbar-button\{display:none;width:0;height:0/)});
test('no global scrollbar hiding or document scroll lock was added',()=>{assert.doesNotMatch(css,/scrollbar-width:none/);assert.doesNotMatch(css,/::-webkit-scrollbar\{[^}]*display:none/);assert.doesNotMatch(css,/(?:html|body)\s*\{[^}]*overflow:\s*hidden/)});
test('both inset side-panel regions are keyboard focusable and keep full content scrollable',()=>{assert.match(player,/lab-map-grid r9-panel-scroll" tabIndex=\{0\}/);assert.match(player,/className="r9-panel-scroll" role="region" tabIndex=\{0\}/);assert.match(css,/\.r9-panel-scroll\{[^}]*overflow:auto/);assert.match(css,/\.r9-panel-scroll:focus-visible/)});
test('registration spacing is reduced without clipping fields or forcing textareas to input height',()=>{assert.match(css,/formal-register-form \.field\{margin-bottom:11px/);assert.match(css,/formal-register-form select\{min-height:40px/);assert.doesNotMatch(css,/textarea\{[^}]*max-height/)});
test('continuous steps keep every item and required review control',()=>{assert.match(read('FocusBlocks.tsx'),/focus-continuous-steps/);assert.match(read('FocusBlocks.tsx'),/items.map/);assert.match(read('FocusBlocks.tsx'),/اطلعت على هذه الخطوة/);assert.match(css,/focus-continuous-steps li>div\{display:grid/);assert.doesNotMatch(css,/focus-continuous-steps[^}]*display:none/)});
test('compact steps use one short connector instead of a horizontal rule per item',()=>{assert.match(css,/focus-continuous-steps li\{[^}]*border:0/);assert.match(css,/li:not\(:last-child\)::after/);assert.match(css,/focus-step-number\{width:27px/)});
test('narrow screens restore the review control to its own readable row',()=>{assert.match(css,/@media\(max-width:780px\)/);assert.match(css,/step-read-confirm\{grid-row:auto;grid-column:1;min-height:32px/)});
test('forced-colors mode can restore native scrollbars and system-color focus',()=>{assert.match(css,/@media\(forced-colors:active\)/);assert.match(css,/background:CanvasText/);assert.match(css,/outline-color:Highlight/)});
