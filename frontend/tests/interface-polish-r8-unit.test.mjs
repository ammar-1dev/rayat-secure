import {test} from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {resultPresentation,visualPercent,answeredPercent} from '../src/interfacePresentation.ts';
import {contrastRatio} from '../src/readableColors.ts';
const source=name=>fs.readFileSync(new URL('../src/'+name,import.meta.url),'utf8');
const css=source('polish-r8.css');
function tokens(theme){const block=theme==='dark'?css.match(/:root\s*\{([^}]+)\}/)[1]:css.match(/html\[data-theme=light\]\s*\{([^}]+)\}/)[1];return Object.fromEntries([...block.matchAll(/--([\w-]+):\s*(#[a-f\d]{6})/gi)].map(m=>[m[1],m[2]]))}
test('a server failed result has an unmistakable failed title and a non-color cue',()=>{const p=resultPresentation(false);assert.equal(p.tone,'failed');assert.match(p.title,/لم تنجح/);assert.equal(p.icon,'cross')});
test('only the server true pass flag yields a success presentation',()=>{assert.equal(resultPresentation(true).tone,'passed');for(const value of[false,null,undefined,0,1,'true','false',{},[]])assert.equal(resultPresentation(value).tone,'failed')});
test('status presentation never derives points, pass thresholds, deadlines or a grade from percentage',()=>{const s=source('interfacePresentation.ts').split('export function visualPercent')[0];assert.doesNotMatch(s,/percentage|awardedPoints|Date\.|passPercentage/);assert.match(source('Experience.tsx'),/resultPresentation\(attempt\.passed\)/)});
test('the visual track preserves valid numeric percentages',()=>{for(const n of[0,12.5,60,80,100])assert.equal(visualPercent(n),n);assert.equal(visualPercent('60'),60)});
test('the visual track bounds out-of-range data without changing the displayed server metric',()=>{assert.equal(visualPercent(-12),0);assert.equal(visualPercent(112),100);assert.match(source('Experience.tsx'),/\{attempt\.percentage\}%/)});
test('invalid track values stay finite and cannot inject CSS',()=>{for(const v of[NaN,Infinity,-Infinity,undefined,null,{},[],Symbol('x'),'invalid','0%;background:url(bad)'])assert.equal(visualPercent(v),0)});
test('answered progress is safe for empty, invalid and out-of-range totals',()=>{assert.equal(answeredPercent(3,5),60);assert.equal(answeredPercent(0,0),0);assert.equal(answeredPercent(4,-1),0);assert.equal(answeredPercent(7,5),100);assert.equal(answeredPercent(-1,5),0);assert.equal(answeredPercent(NaN,5),0)});
for(const theme of['dark','light']){
 const t=tokens(theme);
 test(theme+' interface body, muted text and blue labels retain normal-text contrast on intended surfaces',()=>{for(const fg of['vg-text','vg-muted','r8-blue'])for(const bg of['vg-bg','vg-surface','vg-soft'])assert.ok(contrastRatio(t[fg],t[bg])>=4.5,fg+' on '+bg)});
 test(theme+' outcome and selected-answer text retain contrast with their own backgrounds',()=>{for(const [fg,bg]of[['r8-fail','r8-fail-bg'],['r8-pass','r8-pass-bg'],['r8-warning','r8-warning-bg'],['r8-selected-text','r8-selected-bg']])assert.ok(contrastRatio(t[fg],t[bg])>=4.5,fg+' on '+bg);assert.ok(contrastRatio('#ffffff',t['r8-blue-fill'])>=4.5)});
 test(theme+' controls retain a contrasting visible outline',()=>{for(const bg of['vg-surface','vg-soft'])assert.ok(contrastRatio(t['r8-outline'],t[bg])>=3,'outline on '+bg)});
}
test('day mode is pale red and overrides the former higher-specificity blue network image',()=>{assert.equal(tokens('light')['vg-bg'],'#fff3ef');assert.match(css,/html\[data-theme=light\] \.vg-ambient \.vg-ambient-network\{[^}]*data:image\/svg\+xml/)});
test('catalogue cards show the short authored description while preserving both destinations',()=>{const card=source('PublicPages.tsx').split('export function LabCard')[1].split('export function Home')[0];assert.match(card,/className="ck-desc"[^>]*>\{lab\.description/);assert.match(card,/onStart\(lab\.id\)/);assert.match(card,/workspace\//);assert.match(card,/aria-label=\{'مساحة العمل/);assert.match(source('LearningJourney.tsx'),/lab\.description/)});
test('selected answers are explicitly labeled without consulting correctness before submission',()=>{const q=source('ExamQuestions.tsx');assert.match(q,/اختيارك/);assert.match(q,/selected\?<Check/);assert.doesNotMatch(q,/\.correct|isCorrect|correctAnswer/);assert.match(q,/aria-current=/);assert.match(q,/aria-pressed=/)});
test('review remains a single-use server POST and does not render correct unselected solutions',()=>{const s=source('Experience.tsx');assert.match(s,/\/review\?requestId=\$\{reviewRequest\.current\}`,'POST'/);assert.match(s,/useRef\(crypto\.randomUUID\(\)\)/);assert.match(s,/setConsumed\(true\)/);assert.match(s,/pagehide/);assert.match(s,/q\.selectedAnswers\.map/);assert.doesNotMatch(s,/q\.options\.map|correctOptions|correctAnswers/)});
test('compact paper keeps scrollable full question content, zoom and keyboard focus rather than hiding the page',()=>{assert.match(css,/\.exam-paper>\.question\{[^}]*overflow:auto/);assert.match(source('ExamQuestions.tsx'),/aria-label=\{'محتوى السؤال/);assert.doesNotMatch(source('main.tsx'),/maximum-scale|user-scalable=no/);assert.doesNotMatch(css,/\b(?:body|html)\s*\{[^}]*overflow\s*:\s*hidden/)});
test('R8 is the final stylesheet, preserving the accepted layers under the refinements',()=>{const s=source('main.tsx');assert.ok(s.indexOf('./polish-r8.css')>s.indexOf('./refinements-r7.css'));assert.match(s,/experience-r6\.css/)});
