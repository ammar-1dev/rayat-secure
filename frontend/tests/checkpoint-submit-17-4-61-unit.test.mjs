/** Regression coverage for checkpoint UI/server verification ordering. */
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, join } from 'node:path';

const here = dirname(fileURLToPath(import.meta.url));
const player = readFileSync(join(here, '..', 'src', 'RichPlayer.tsx'), 'utf8');

function submitAllowed(heartbeat, checkpointSeconds) {
  return !!heartbeat && heartbeat.verifiedSeconds >= checkpointSeconds - 0.2;
}

test('a failed heartbeat never submits a checkpoint answer or erases the chosen answer', () => {
  const form = player.slice(player.indexOf('const heartbeat = await beat(checkpoint.seconds);'), player.indexOf('const x = await api(root + "/checkpoints/"'));
  assert.match(form, /!heartbeat\s*\|\|/);
  assert.match(form, /heartbeat\.verifiedSeconds < checkpoint\.seconds - 0\.2/);
  assert.match(form, /اختيارك باقٍ هنا/);
  assert.match(form, /دون إعادة مشاهدة الموضع/);
  assert.doesNotMatch(form, /setSelected\(\[\]\)/);
  assert.equal(submitAllowed(null, 30), false);
  assert.equal(submitAllowed({ verifiedSeconds: 29.79 }, 30), false);
});

test('a confirmed checkpoint heartbeat proceeds while preserving server tolerance', () => {
  assert.equal(submitAllowed({ verifiedSeconds: 29.8 }, 30), true);
  assert.equal(submitAllowed({ verifiedSeconds: 30 }, 30), true);
  const form = player.slice(player.indexOf('const heartbeat = await beat(checkpoint.seconds);'), player.indexOf('const x = await api(root + "/checkpoints/"'));
  assert.ok(form.indexOf('heartbeat.verifiedSeconds < checkpoint.seconds - 0.2') < form.indexOf('setCheckpointNotice("");'));
});

test('heartbeat errors return a failed result that checkpoint submission can detect', () => {
  const beat = player.slice(player.indexOf('const beat = async (positionOverride?: number) =>'), player.indexOf('const begin = async () =>'));
  assert.match(beat, /catch \(e\)[\s\S]*?return null;/);
});
