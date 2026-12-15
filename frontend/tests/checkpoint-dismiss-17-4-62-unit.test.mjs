import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, join } from 'node:path';

const here = dirname(fileURLToPath(import.meta.url));
const player = readFileSync(join(here, '..', 'src', 'RichPlayer.tsx'), 'utf8');
const styles = readFileSync(join(here, '..', 'src', 'assessment-ux.css'), 'utf8');

test('checkpoint has an accessible close-and-rewatch control', () => {
  assert.match(player, /aria-label="إغلاق السؤال وإعادة مشاهدة المقطع"/);
  assert.match(player, /<span>إعادة مشاهدة المقطع<\/span>/);
  assert.match(player, /onClick=\{closeCheckpointForReview\}/);
  assert.match(player, /disabled=\{checking \|\| checkpointPassed\}/);
  assert.match(styles, /\.vq-dismiss\s*\{/);
});

test('closing rewinds a few seconds and resumes without completing or skipping the checkpoint', () => {
  const close = player.slice(player.indexOf('const closeCheckpointForReview ='), player.indexOf('useEffect(() => {\n    live.current = true'));
  assert.match(close, /Math\.max\(0, checkpoint\.seconds - 3\)/);
  assert.match(close, /resumeRequested\.current = true/);
  assert.match(close, /setCheckpoint\(null\)/);
  assert.match(close, /سيظهر السؤال مجددًا عند الوصول إلى موضعه/);
  assert.doesNotMatch(close, /setPassed\(|api\(/);
  const rewound = (seconds) => Math.max(0, seconds - 3);
  assert.equal(rewound(30), 27);
  assert.equal(rewound(2), 0);
});
