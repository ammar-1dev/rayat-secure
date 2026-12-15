import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { clearAttemptDraftIfUnchanged, readAttemptDraft, saveAttemptDraft } from '../src/assessmentRecovery.js';

const root = join(dirname(fileURLToPath(import.meta.url)), '..', 'src');
const player = readFileSync(join(root, 'Player.tsx'), 'utf8');
const css = readFileSync(join(root, 'assessment-layout.css'), 'utf8');

function memoryStorage() {
  const values = new Map();
  return {
    getItem: key => values.get(key) ?? null,
    setItem: (key, value) => values.set(key, value),
    removeItem: key => values.delete(key),
  };
}

test('drafts keep answers, review markers and current question isolated per attempt', () => {
  const storage = memoryStorage();
  const draft = { answers: { q1: ['a'], q2: ['b', 'c'] }, reviewQuestionIds: ['q2'], currentQuestionId: 'q2' };
  saveAttemptDraft('attempt-A', draft, storage);
  assert.deepEqual(readAttemptDraft('attempt-A', storage), draft);
  assert.equal(readAttemptDraft('attempt-B', storage), null);
});

test('malformed drafts fail closed and a successful old save cannot erase a newer draft', () => {
  const storage = memoryStorage();
  storage.setItem('rayat-assessment-draft:bad', '{broken');
  assert.equal(readAttemptDraft('bad', storage), null);
  const older = { answers: { q1: ['a'] }, reviewQuestionIds: [], currentQuestionId: 'q1' };
  const newer = { answers: { q1: ['b'] }, reviewQuestionIds: ['q1'], currentQuestionId: 'q2' };
  saveAttemptDraft('attempt-A', older, storage);
  saveAttemptDraft('attempt-A', newer, storage);
  clearAttemptDraftIfUnchanged('attempt-A', older, storage);
  assert.deepEqual(readAttemptDraft('attempt-A', storage), newer);
  clearAttemptDraftIfUnchanged('attempt-A', newer, storage);
  assert.equal(readAttemptDraft('attempt-A', storage), null);
});

test('player snapshots before network writes, rehydrates the same attempt, and retains monitoring hold', () => {
  assert.match(player, /saveAttemptDraft\(attempt\.id,draft\)/);
  assert.match(player, /readAttemptDraft\(a\.id\)/);
  assert.match(player, /clearAttemptDraftIfUnchanged\(attempt\.id,draft\)/);
  assert.match(player, /attempt\.monitoring\?\.held\) return Promise\.resolve\(\)/);
  assert.match(player, /!attempt\.monitoring\?\.held&&<ExamQuestions/);
});

test('question prose, long options and images wrap or fit the scrollable paper; short viewports avoid fixed-height clipping', () => {
  assert.match(css, /\.exam-paper > \.question \{[\s\S]*?overflow: auto !important/);
  assert.match(css, /\.answer-option \.option-copy \{[\s\S]*?overflow-wrap: anywhere/);
  assert.match(css, /\.question-image,[\s\S]*?max-width: 100%/);
  assert.match(css, /height: min\(620px, max\(260px, calc\(100dvh - 360px\)\)\)/);
});
