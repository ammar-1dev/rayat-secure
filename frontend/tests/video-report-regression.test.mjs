import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {join,dirname} from 'node:path';
import {fileURLToPath} from 'node:url';
const root=join(dirname(fileURLToPath(import.meta.url)),'..','src');
const read=name=>readFileSync(join(root,name),'utf8');
test('light header covers underlying page while maintaining backdrop blur',()=>{const css=read('theme-parity.css');assert.match(css,/background: rgba\(246, 250, 252, \.96\) !important/);assert.match(css,/backdrop-filter: blur\(18px\)/)});
test('video checkpoint remains scrollable and aligned to the overlay',()=>{const css=read('assessment-ux.css');assert.match(css,/video-quiz-overlay \.checkpoint-question \{[\s\S]*?max-height: 100%;[\s\S]*?overflow-y: auto/)});
test('checkpoint submission uses local spinner and confirms exact watched point',()=>{const wait=read('waiting.ts'),player=read('RichPlayer.tsx');assert.match(wait,/checkpoints\\\/\[\^\/\]\+\$\/\.test\(path\)/);assert.match(player,/await busyBeat\.current;[\s\S]*?await beat\(checkpoint\.seconds\)/);assert.match(player,/const position = positionOverride \?\? video\.current\.currentTime/)});
test('security alert is portaled to the viewport and its card is centered',()=>{assert.match(read('SecurityAlert.tsx'),/return createPortal\([\s\S]*?document\.body/);assert.match(read('security-alert.css'),/\.sa-content \{[^}]*width: min\(560px, 100%\); margin: auto/)});

test('real wait classifier excludes only checkpoint submission, not unrelated writes',async()=>{
  const ts=await import('typescript');
  const source=read('waiting.ts');
  const js=ts.transpile(source,{module:ts.ModuleKind.ES2022,target:ts.ScriptTarget.ES2022});
  const {needsWaiting}=await import('data:text/javascript;base64,'+Buffer.from(js).toString('base64'));
  assert.equal(needsWaiting('/play/runs/a/sections/b/videos/c/checkpoints/d','POST'),false);
  assert.equal(needsWaiting('/play/runs/a/sections/b/videos/c/start','POST'),false);
  assert.equal(needsWaiting('/play/runs/a/sections/b/practice/c','POST'),true);
  assert.equal(needsWaiting('/library/permissions/a','PUT'),true);
});
