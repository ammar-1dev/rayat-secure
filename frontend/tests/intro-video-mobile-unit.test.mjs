import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const read=(file)=>readFileSync(new URL('../src/'+file,import.meta.url),'utf8');
const welcome=read('Welcome.tsx'),skip=read('SlideSkip.tsx'),css=read('refinements.css');

test('welcome video adapts preload and clears its loading overlay when playable',()=>{
  assert.match(welcome,/preload=\{isMobile \? 'metadata' : 'auto'\}/);
  assert.match(welcome,/onCanPlay=\{\(\) => setBuffering\(false\)\}/);
  assert.match(welcome,/poster=\{selected\.url === .*intro-poster\.jpg/);
  assert.match(welcome,/vg-welcome-poster.*intro-poster\.jpg/);
});

test('portrait mobile keeps the entire landscape frame centered on a navy canvas',()=>{
  const mobile=css.slice(css.lastIndexOf('@media(max-width:768px)'));
  assert.match(mobile,/aspect-ratio:9\/16/);
  assert.match(mobile,/align-items:center;justify-content:center/);
  assert.match(mobile,/object-fit:contain/);
  assert.match(mobile,/background:#0B1120/);
  assert.match(mobile,/max-width:100%;max-height:100%;aspect-ratio:16\/9/);
  assert.match(css,/html\[data-theme\] \.vg-welcome-fullscreen \.vg-welcome-film video\{max-width:100%;display:block;background:#0B1120;object-fit:cover/);
});

test('mobile swipe control uses a safe-area inset and its hint fades after 3s or touch',()=>{
  assert.match(css,/max-width:90%;min-width:0;margin:0 auto;padding:0 0 calc\(env\(safe-area-inset-bottom,24px\)/);
  assert.match(skip,/setTimeout\(\(\)=>setHintVisible\(false\),3000\)/);
  assert.match(skip,/setHintVisible\(false\)/);
  assert.match(css,/\.vg-slide-label\.is-hidden\{opacity:0\}/);
});
