import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';

const root = path.resolve(import.meta.dirname, '..');
const read = rel => fs.readFileSync(path.join(root, rel), 'utf8');

test('unified simulation extensions and 6+ built-in themes exist', () => {
  const src = read('src/simThemes.ts');
  assert.match(src, /TERMINAL_EXT\s*=\s*'\.rayatterm'/);
  assert.match(src, /CODE_EXT\s*=\s*'\.rayatcode'/);
  const themeIds = ['dark-slate', 'clean-light', 'midnight-cyber', 'matrix-terminal', 'solarized-dark', 'warm-paper'];
  for (const id of themeIds) {
    assert.ok(src.includes(`id: '${id}'`), `missing theme ${id} in simThemes.ts`);
  }
});

test('simulations.css defines all 6 data-sim-theme palettes and wires fonts to terminal and code editors', () => {
  const css = read('src/simulations.css');
  for (const id of ['dark-slate', 'clean-light', 'midnight-cyber', 'matrix-terminal', 'solarized-dark', 'warm-paper']) {
    assert.ok(css.includes(`[data-sim-theme="${id}"]`), `missing CSS theme ${id}`);
  }
  assert.match(css, /\.sim-overlay\s+\.sim-terminal\{[^}]*--sim-font-family[^}]*--sim-font-size/);
  assert.match(css, /\.sim-overlay\s+\.sim-code-editor\{[^}]*--sim-font-family[^}]*--sim-font-size/);
});

test('SimulationWorkspace fixes camelCase CodeResultView, inputGate, Verify button, and unlockedFlag gate', () => {
  const ws = read('src/SimulationWorkspace.tsx');
  assert.match(ws, /result\.compiled\?\?result\.Compiled/);
  assert.match(ws, /disabled=\{!inputGate\.enabled\}/);
  assert.match(ws, /perform\('Verify'/);
  assert.match(ws, /value\.unlockedFlag/);
  assert.match(ws, /sim-tasks-progress/);
  assert.match(ws, /data-sim-theme=\{resolvedTheme\.themeId\}/);
  assert.match(ws, /perform\('Submit',\{fields:\{code\},flag\}\)/);
});

test('UnifiedTransferPanel strictly separates .rayatterm and .rayatcode import cards', () => {
  const panel = read('src/UnifiedTransferPanel.tsx');
  assert.match(panel, /data-transfer-family="terminal"/);
  assert.match(panel, /data-transfer-family="code"/);
  assert.match(panel, /accept="\.rayatterm,\.json"/);
  assert.match(panel, /accept="\.rayatcode,\.json"/);
  assert.match(panel, /linux-network-demo\.rayatterm/);
  assert.match(panel, /python-sum-demo\.rayatcode/);
  assert.match(panel, /cpp-sum-demo\.rayatcode/);
  assert.match(panel, /data-import-wizard/);
});

test('SimulationCenter separates Terminal and Code library sections and links UnifiedTransferPanel', () => {
  const center = read('src/SimulationCenter.tsx');
  assert.match(center, /data-library-section="terminal"/);
  assert.match(center, /data-library-section="code"/);
  assert.match(center, /UnifiedTransferPanel/);
  assert.match(center, /\/simulations\/library\/\$\{row\.id\}\/export/);
});

test('SimulationEditor includes unified Terminal/Code pickers, appearance editor, and flagConfig toggle', () => {
  const ed = read('src/SimulationEditor.tsx');
  assert.match(ed, /SimAppearanceEditor/);
  assert.match(ed, /محاكي ترمينال جاهز/);
  assert.match(ed, /محاكي برمجة جاهز/);
  assert.match(ed, /revealOnTasksComplete/);
});

test('public example files and schemas are valid JSON matching unified Format 2', () => {
  const check = (rel, expectedType, expectedKind) => {
    const obj = JSON.parse(read(`public/examples/${rel}`));
    assert.equal(obj.format, 2);
    assert.equal(obj.type, expectedType);
    assert.equal(obj.kind, expectedKind);
    assert.ok(obj.appearance?.theme, `${rel} missing theme`);
    assert.ok(Array.isArray(obj.variables) && obj.variables.length > 0, `${rel} missing variables`);
    assert.equal(obj.flagConfig?.revealOnTasksComplete, true);
  };
  check('linux-network-demo.rayatterm', 'RayatSecure-TerminalSim', 'terminal');
  check('python-sum-demo.rayatcode', 'RayatSecure-CodeSim', 'code');
  check('cpp-sum-demo.rayatcode', 'RayatSecure-CodeSim', 'code');

  const ts = JSON.parse(read('public/examples/terminal-sim.schema.json'));
  const cs = JSON.parse(read('public/examples/code-sim.schema.json'));
  assert.equal(ts.properties.type.const, 'RayatSecure-TerminalSim');
  assert.equal(cs.properties.type.const, 'RayatSecure-CodeSim');
});
