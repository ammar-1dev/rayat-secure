import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
const source=fs.readFileSync(new URL('../src/LocalLearning.tsx',import.meta.url),'utf8');
const experience=fs.readFileSync(new URL('../src/Experience.tsx',import.meta.url),'utf8');
const player=fs.readFileSync(new URL('../src/RichPlayer.tsx',import.meta.url),'utf8');
test('chat follows the preserved clarification list inside the same aside',()=>{
 const start=experience.indexOf('export function ClarificationPanel');
 const panel=experience.slice(start,experience.indexOf('export function AttemptResult',start));
 assert.match(panel,/<aside className="clarification-sidebar">/);
 assert.ok(panel.indexOf('className="clarification-list"')<panel.indexOf('<LocalLabChat'));
 assert.ok(panel.indexOf('<LocalLabChat')<panel.indexOf('</aside>'));
 assert.match(panel,/clarifications\/\$\{q.id\}\/reveal/);
});
test('legacy labs stay opt-in and do not invent a rubric',()=>{
 assert.match(source,/assistantDefaults=\(\)=>\(\{enabled:false/);
 assert.match(source,/newRubricQuestion=\(\)=>/);
});
test('student question has bounded input and a shorter-than-ten-second deadline',()=>{
 assert.match(source,/maxLength=\{500\}/);
 assert.match(source,/timeoutMs:9500/);
 assert.match(source,/pending.current\?\.abort/);
});
test('multiline aliases keep the newline while typing and normalize on blur',()=>{
 assert.match(source,/aliases=e.target.value.split\('\\n'\)/);
 assert.match(source,/onBlur=\{e=>change\(\(r:any\)=>r.criteria\[i\].aliases=lines/);
});
test('author distinguishes private model references and explicit review approvals',()=>{
 assert.match(source,/GRADING_REFERENCE='GradingReference'/);
 assert.match(source,/confirmReviewed:reviewed,confirmLearningSafe:safe/);
 assert.match(source,/referenceAssetId===r.assetId/);
});
test('full-score-on-pass rule is visible and uncertain polarity is not called a definitive wrong answer',()=>{
 assert.ok(source.includes('نقطة كاملة'));
 assert.match(player,/x.needsReview/);
 assert.match(player,/data-short-answer="true"/);
});
