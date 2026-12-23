import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';

const root = path.resolve(import.meta.dirname, '..');
const repoRoot = path.resolve(root, '..');
const read = rel => fs.readFileSync(path.join(root, rel), 'utf8');
const readRepo = rel => fs.readFileSync(path.join(repoRoot, rel), 'utf8');

test('unified simulation extensions and 5 dedicated Code + 5 dedicated Terminal themes exist', () => {
  const src = read('src/simThemes.ts');
  assert.match(src, /TERMINAL_EXT\s*=\s*'\.rayatterm'/);
  assert.match(src, /CODE_EXT\s*=\s*'\.rayatcode'/);
  for (const id of ['code-vscode-dark', 'code-monokai', 'code-dracula', 'code-github-light', 'code-nord']) {
    assert.ok(src.includes(`id: '${id}'`), `missing code theme ${id}`);
  }
  for (const id of ['term-ubuntu-purple', 'term-kali-cyber', 'term-matrix-green', 'term-solarized-dark', 'term-powershell-blue']) {
    assert.ok(src.includes(`id: '${id}'`), `missing terminal theme ${id}`);
  }
});

test('simulations.css defines all 10 data-sim-theme palettes (5 code + 5 terminal) and wires fonts', () => {
  const css = read('src/simulations.css');
  for (const id of [
    'code-vscode-dark', 'code-monokai', 'code-dracula', 'code-github-light', 'code-nord',
    'term-ubuntu-purple', 'term-kali-cyber', 'term-matrix-green', 'term-solarized-dark', 'term-powershell-blue',
  ]) {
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

test('UnifiedTransferPanel accepts strictly .rayatterm and .rayatcode only', () => {
  const panel = read('src/UnifiedTransferPanel.tsx');
  assert.match(panel, /data-transfer-family="terminal"/);
  assert.match(panel, /data-transfer-family="code"/);
  assert.match(panel, /accept="\.rayatterm"/);
  assert.match(panel, /accept="\.rayatcode"/);
  assert.match(panel, /linux-network-demo\.rayatterm/);
  assert.match(panel, /python-sum-demo\.rayatcode/);
  assert.match(panel, /cpp-sum-demo\.rayatcode/);
  assert.match(panel, /data-import-wizard/);
  assert.match(panel, /خطوة بخطوة/);
  assert.match(panel, /مقارنة/);
});

test('SimulationCenter shows strictly Terminal and Code sections with no legacy UI', () => {
  const center = read('src/SimulationCenter.tsx');
  assert.match(center, /data-library-section="terminal"/);
  assert.match(center, /data-library-section="code"/);
  assert.match(center, /UnifiedTransferPanel/);
  assert.match(center, /\/simulations\/library\/\$\{row\.id\}\/export/);
  assert.doesNotMatch(center, /legacy|createLegacy|ExternalSimulation/i);
});

test('SimulationEditor includes only unified Terminal/Code pickers, appearance editor, and flagConfig toggle', () => {
  const ed = read('src/SimulationEditor.tsx');
  assert.match(ed, /SimAppearanceEditor/);
  assert.match(ed, /محاكي ترمينال/);
  assert.match(ed, /محاكي برمجة/);
  assert.match(ed, /revealOnTasksComplete/);
  assert.doesNotMatch(ed, /المكتبة القديمة/);
});

test('all legacy formats are completely removed from active code, API, and public examples', () => {
  const legacyPattern = /rayatvm|rayatapp|rayatsimpkg|rayatsimbundle|packages\/import|packages\/export|external\/portable|ParsePortable|SimPortable/;
  for (const rel of ['src/UnifiedTransferPanel.tsx', 'src/SimulationCenter.tsx', 'src/SimulationEditor.tsx']) {
    assert.doesNotMatch(read(rel), legacyPattern, `legacy format still referenced in ${rel}`);
  }
  for (const rel of ['backend/src/CyberLabs.Api/Program.cs', 'backend/src/CyberLabs.Api/SimulationEndpoints.cs']) {
    assert.doesNotMatch(readRepo(rel), legacyPattern, `legacy format still referenced in ${rel}`);
  }
  assert.equal(fs.existsSync(path.join(repoRoot, 'backend/src/CyberLabs.Api/SimulationLibraryPortableEndpoints.cs')), false);
  const examples = fs.readdirSync(path.join(root, 'public/examples')).sort();
  assert.deepEqual(examples, [
    'code-sim.schema.json',
    'cpp-sum-demo.rayatcode',
    'linux-network-demo.rayatterm',
    'python-sum-demo.rayatcode',
    'terminal-sim.schema.json',
  ]);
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
