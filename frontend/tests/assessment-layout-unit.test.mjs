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
const navigation = readFileSync(join(root, 'Navigation.tsx'), 'utf8');

test('mobile header stays on one line and exposes all routes in a toggle-controlled popup', () => {
  assert.match(css, /@media \(max-width: 800px\)[\s\S]*?flex-wrap: nowrap !important/);
  assert.match(css, /\.app \.vg-header\.mobile-nav-open \.vg-header-menu/);
  assert.match(css, /\.app \.vg-header\.mobile-nav-open \.vg-primary-nav/);
  assert.match(navigation, /className="vg-header-menu"/);
  assert.match(navigation, /className="vg-mobile-nav-trigger/);
  assert.match(navigation, /aria-controls="vg-mobile-menu"/);
  assert.match(navigation, /vg-header-actions/);
  assert.match(css, /\.app \.vg-header \.vg-primary-nav > \.header-nav-item:is\(\.active, \[aria-current="page"\]\)/);
});

test('mobile menu renders every role-authorized route instead of only the short primary strip', () => {
  assert.match(navigation, /className="vg-mobile-tools-nav"/);
  assert.match(navigation, /extra\.map\(\(\[to,text,Icon\]\)=>\s*<NavLink key=\{to\} to=\{to\} end onClick=\{\(\)=>setOpen\(false\)\}/);
  assert.match(css, /mobile-nav-open \.vg-mobile-tools-nav \{[\s\S]*?display: grid !important[\s\S]*?grid-template-columns: repeat\(2, minmax\(0, 1fr\)\)/);
  assert.match(css, /\.vg-mobile-tools-nav \{ display: none; \}/);
});

test('open mobile admin menu expands every route and actions without overlapping page content', () => {
  assert.match(css, /vg-header\.mobile-nav-open \{[\s\S]*?z-index: 1600 !important/);
  assert.match(css, /mobile-nav-open \.vg-header-menu \{[\s\S]*?max-height: min\(78dvh, calc\(100dvh - 68px\)\)[\s\S]*?overflow-y: auto !important[\s\S]*?background: var\(--vg-surface\) !important/);
  assert.match(css, /mobile-nav-open \.vg-primary-nav \{[\s\S]*?height: auto !important[\s\S]*?grid-auto-rows: minmax\(42px, auto\)/);
  assert.match(navigation, /\["Doctor","Admin","SuperAdmin"\]\.includes\(user\?\.role\|\|''\)&&<NavLink className="header-nav-item" to="\/student-groups"/);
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
