import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..', 'src');
const css = readFileSync(join(root, 'assessment-layout.css'), 'utf8');
const exam = readFileSync(join(root, 'ExamQuestions.tsx'), 'utf8');
const entry = readFileSync(join(root, 'main.tsx'), 'utf8');
const player = readFileSync(join(root, 'Player.tsx'), 'utf8');

test('mobile navigation stays visible in a second header row without horizontal overflow rules', () => {
  assert.match(css, /@media \(max-width: 800px\)[\s\S]*?grid-template-areas: "brand" "actions" "nav"/);
  assert.match(css, /\.app \.vg-header \.vg-primary-nav\s*\{[\s\S]*?display: flex !important/);
  assert.match(css, /\.app \.vg-header \.vg-primary-nav > \.header-nav-item:is\(\.active, \[aria-current="page"\]\)/);
});

test('assessment presentation uses one final CSS stage layout and keeps the question body scrollable', () => {
  assert.match(entry, /"\.\/assessment-layout\.css"/);
  assert.match(player, /r8-assessment-active/);
  assert.match(css, /grid-template-columns: minmax\(250px, 300px\) minmax\(0, 1fr\)/);
  assert.match(css, /\.exam-paper > \.question\s*\{[\s\S]*?overflow: auto !important/);
  assert.match(css, /grid-template-columns: minmax\(0, 1fr\) !important/);
  assert.doesNotMatch(exam, /r8-exam-height|scrollTo\(\{top:0/);
});

test('paper, answer options, map states, navigation and HUD receive dedicated semantic layout styles', () => {
  for (const selector of [
    '.exam-paper > .question',
    '.question-options',
    '.answer-option.checked',
    '.exam-question-map nav button.current',
    '.exam-question-map nav button.answered',
    '.exam-paper-nav',
    '.exam-hud',
  ]) assert.ok(css.includes(selector), `missing ${selector}`);
  assert.match(css, /\.exam-mobile-fab \{ display: none !important; \}/);
});
