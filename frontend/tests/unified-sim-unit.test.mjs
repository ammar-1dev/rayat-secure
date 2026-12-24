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
  assert.doesNotMatch(src, /SimFlagConfig|normalizeFlagConfig/);
  for (const id of ['code-vscode-dark', 'code-monokai', 'code-dracula', 'code-github-light', 'code-nord']) {
    assert.ok(src.includes(`id: '${id}'`), `missing code theme ${id}`);
  }
  for (const id of ['term-ubuntu-purple', 'term-kali-cyber', 'term-matrix-green', 'term-solarized-dark', 'term-powershell-blue']) {
    assert.ok(src.includes(`id: '${id}'`), `missing terminal theme ${id}`);
  }
});

test('simulations.css defines all 10 data-sim-theme palettes, compare banner, and nano/vim editor styles', () => {
  const css = read('src/simulations.css');
  for (const id of [
    'code-vscode-dark', 'code-monokai', 'code-dracula', 'code-github-light', 'code-nord',
    'term-ubuntu-purple', 'term-kali-cyber', 'term-matrix-green', 'term-solarized-dark', 'term-powershell-blue',
  ]) {
    assert.ok(css.includes(`[data-sim-theme="${id}"]`), `missing CSS theme ${id}`);
  }
  assert.match(css, /\.sim-overlay\s+\.sim-terminal\{[^}]*--sim-font-family[^}]*--sim-font-size/);
  assert.match(css, /\.sim-overlay\s+\.sim-code-editor\{[^}]*--sim-font-family[^}]*--sim-font-size/);
  assert.match(css, /\.sim-compare-banner/);
  assert.match(css, /\.sim-nano/);
});

test('SimulationWorkspace wires top % comparison banner, nano/vim editor, paste, path Tab completion, and RequireCompletion gate', () => {
  const ws = read('src/SimulationWorkspace.tsx');
  assert.match(ws, /result\.compiled\?\?result\.Compiled/);
  assert.match(ws, /disabled=\{!inputGate\.enabled\}/);
  assert.match(ws, /perform\('Verify'/);
  assert.match(ws, /data-code-comparison/);
  assert.match(ws, /\/compare`/);
  assert.match(ws, /InstructionSteps/);
  assert.match(ws, /المطلوب خطوة بخطوة/);
  assert.match(ws, /تجاوزت المطلوب بـ/);
  assert.match(ws, /TerminalFileEditor/);
  assert.match(ws, /completeTerminalPath/);
  assert.match(ws, /pasteIntoInput/);
  assert.match(ws, /requireCompletion/);
  assert.match(ws, /SIM_COMPLETION_REQUIRED/);
  assert.match(ws, /data-closing-overlay/);
  assert.match(ws, /جارٍ الانتظار وحفظ الجلسة/);
  assert.match(ws, /value\.blockClipboard/);
  assert.match(ws, /data-sim-theme=\{resolvedTheme\.themeId\}/);
  assert.doesNotMatch(ws, /unlockedFlag|revealOnTasksComplete|flagConfig/);
});

test('UnifiedTransferPanel accepts strictly .rayatterm and .rayatcode only without flagConfig', () => {
  const panel = read('src/UnifiedTransferPanel.tsx');
  assert.match(panel, /data-transfer-family="terminal"/);
  assert.match(panel, /data-transfer-family="code"/);
  assert.match(panel, /accept="\.rayatterm"/);
  assert.match(panel, /accept="\.rayatcode"/);
  assert.match(panel, /linux-network-demo\.rayatterm/);
  assert.match(panel, /python-sum-demo\.rayatcode/);
  assert.match(panel, /cpp-sum-demo\.rayatcode/);
  assert.match(panel, /cpp-variables-loop-exam\.rayatcode/);
  assert.match(panel, /renameIdentifiers/);
  assert.doesNotMatch(panel, /flagConfig|revealFlag|revealOnTasksComplete/);
});

test('SimulationCenter and SimulationEditor separate Library preview from Lab runtime & security settings', () => {
  const center = read('src/SimulationCenter.tsx');
  assert.match(center, /data-library-section="terminal"/);
  assert.match(center, /data-library-section="code"/);
  assert.match(center, /libraryPreview/);
  assert.match(center, /\/simulations\/library\/\$\{row\.id\}\/export/);
  assert.doesNotMatch(center, /requireCompletion/);
  assert.doesNotMatch(center, /flagConfig|normalizeFlagConfig|legacy|createLegacy|ExternalSimulation/i);

  const ed = read('src/SimulationEditor.tsx');
  assert.match(ed, /SimAppearanceEditor/);
  assert.match(ed, /تفعيل كل الأوامر القياسية/);
  assert.match(ed, /libraryPreview/);
  assert.match(ed, /data-sim-lab-controls/);
  assert.match(ed, /requireCompletion/);
  assert.match(ed, /blockClipboard/);
  assert.match(ed, /bindBrowser/);
  assert.match(ed, /restricted/);
  assert.match(ed, /allowAnswerReview/);
  assert.match(ed, /awardFlagOnSuccess/);
  assert.match(ed, /cooldownMinutes/);
  assert.match(ed, /renameIdentifiers/);
  assert.match(ed, /تصدير نسخة مطابقة/);
  assert.doesNotMatch(ed, /revealOnTasksComplete|flagConfig|المكتبة القديمة/);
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
    'cpp-variables-loop-exam.rayatcode',
    'linux-network-demo.rayatterm',
    'python-sum-demo.rayatcode',
    'terminal-sim.schema.json',
  ]);
});

test('public example files and schemas match pivot Format 2 (compare-only Code, same-length renameIdentifiers, no flagConfig)', () => {
  const check = (rel, expectedType, expectedKind) => {
    const obj = JSON.parse(read(`public/examples/${rel}`));
    assert.equal(obj.format, 2);
    assert.equal(obj.type, expectedType);
    assert.equal(obj.kind, expectedKind);
    assert.ok(obj.appearance?.theme, `${rel} missing theme`);
    assert.ok(Array.isArray(obj.variables) && obj.variables.length > 0, `${rel} missing variables`);
    assert.equal(obj.flagConfig, undefined, `${rel} should not carry flagConfig`);
  };
  check('linux-network-demo.rayatterm', 'RayatSecure-TerminalSim', 'terminal');
  check('python-sum-demo.rayatcode', 'RayatSecure-CodeSim', 'code');
  check('cpp-sum-demo.rayatcode', 'RayatSecure-CodeSim', 'code');
  check('cpp-variables-loop-exam.rayatcode', 'RayatSecure-CodeSim', 'code');

  const cppExam = JSON.parse(read('public/examples/cpp-variables-loop-exam.rayatcode'));
  assert.equal(cppExam.passPercentage, 80);
  assert.equal(cppExam.variants.length, 4);
  assert.deepEqual(cppExam.renameIdentifiers, ['nodesCount', 'latencyMs', 'grade', 'isSecure']);
  assert.equal(cppExam.goals.length, 1);
  assert.equal(cppExam.goals[0].kind, 'CodeMatches');
  assert.equal(cppExam.goals[0].minimumPercent, 80);

  const ts = JSON.parse(read('public/examples/terminal-sim.schema.json'));
  const cs = JSON.parse(read('public/examples/code-sim.schema.json'));
  assert.equal(ts.properties.type.const, 'RayatSecure-TerminalSim');
  assert.equal(cs.properties.type.const, 'RayatSecure-CodeSim');
  assert.equal(ts.properties.flagConfig, undefined);
  assert.equal(cs.properties.flagConfig, undefined);
  assert.ok(cs.properties.renameIdentifiers);
  assert.ok(cs.properties.dynamicReplacements);
  assert.ok(ts.properties.dynamicReplacements);
  assert.ok(ts.properties.passPercentage);
});

test('dynamic replacement rules editor uses one unified auto-detect input list, live preview, and library delete button', () => {
  const ed = read('src/SimulationEditor.tsx');
  assert.match(ed, /SimDynamicRulesEditor/);
  assert.match(ed, /data-sim-dynamic-rules/);
  assert.match(ed, /\/simulations\/dynamic-preview/);
  assert.match(ed, /dynamicReplacements/);
  assert.match(ed, /detectRuleBadge/);
  assert.match(ed, /إضافة عنصر/);
  assert.match(ed, /kind:'auto'/);
  assert.doesNotMatch(ed, /aria-label=\{'نوع التبديل /);

  const panel = read('src/UnifiedTransferPanel.tsx');
  assert.match(panel, /dynamicReplacements/);

  const center = read('src/SimulationCenter.tsx');
  assert.match(center, /DELETE/);
  assert.match(center, /\/simulations\/library\/\$\{row\.id\}/);
  assert.match(center, /<Trash2/);
  assert.match(center, /حذف من المكتبة/);

  const apiSrc = readRepo('backend/src/CyberLabs.Api/SimulationEndpoints.cs');
  assert.match(apiSrc, /MapDelete\("\/library\/\{id:guid\}"/);
  assert.match(apiSrc, /MapPost\("\/dynamic-preview"/);
  assert.match(apiSrc, /SimulationService\.Manage\(u,p\)/);
});

test('per-simulation AI reference file lives in import/export packages while Lab editor keeps only the ON/OFF toggle', () => {
  const ed = read('src/SimulationEditor.tsx');
  assert.match(ed, /SimAssistantConfig/);
  assert.match(ed, /data-sim-assistant-config/);
  assert.match(ed, /externalAssistantEnabled/);
  assert.match(ed, /assistantReference/);
  assert.doesNotMatch(ed, /ReferenceComposer/);
  assert.doesNotMatch(ed, /\/local-learning\/documents/);

  const transfer = read('src/UnifiedTransferPanel.tsx');
  assert.match(transfer, /SimReferenceAttachmentBox/);
  assert.match(transfer, /data-sim-ref-attach/);
  assert.match(transfer, /\/simulations\/unified\/extract-reference/);
  assert.match(transfer, /assistantReference/);
  assert.match(transfer, /removeAssistantReference/);

  const ws = read('src/SimulationWorkspace.tsx');
  assert.match(ws, /data-sim-ai-toggle/);
  assert.match(ws, /data-sim-ai-panel/);
  assert.match(ws, /value\.activity\?\.assistantEnabled/);
  assert.match(ws, /\/simulations\/sessions\/\$\{current\.current\.id\}\/assistant/);

  const refs = readRepo('backend/src/CyberLabs.Api/LocalReferences.cs');
  assert.match(refs, /activity\.AssistantReference!=null\|\|activity\.ExternalAssistantReference!=null/);

  const simEps = readRepo('backend/src/CyberLabs.Api/SimulationEndpoints.cs');
  assert.match(simEps, /spec\.AssistantReference!=null/);
  const uEps = readRepo('backend/src/CyberLabs.Api/UnifiedSimulationEndpoints.cs');
  assert.match(uEps, /MapPost\("\/unified\/extract-reference"/);

  const ts = JSON.parse(read('public/examples/terminal-sim.schema.json'));
  const cs = JSON.parse(read('public/examples/code-sim.schema.json'));
  assert.ok(ts.properties.assistantReference);
  assert.ok(cs.properties.assistantReference);

  // Separated Terminal vs Code picker cards with active selection indicator
  assert.match(ed, /data-picker-family="terminal"/);
  assert.match(ed, /data-picker-family="code"/);
  assert.match(ed, /data-sim-active-selection/);
  assert.match(ed, /مُختار حاليًا/);

  // Every unified example embeds an AI reference backed by a real PDF under samples/simulations/ai-references/
  for (const ex of ['linux-network-demo.rayatterm', 'python-sum-demo.rayatcode', 'cpp-sum-demo.rayatcode', 'cpp-variables-loop-exam.rayatcode']) {
    const obj = JSON.parse(read(`public/examples/${ex}`));
    assert.ok(obj.assistantReference?.title, `${ex} missing assistantReference`);
    assert.match(obj.assistantReference.sourceSha256, /^[a-f0-9]{64}$/);
    assert.ok(fs.existsSync(path.join(repoRoot, 'samples/simulations/ai-references', obj.assistantReference.sourceName)), `missing PDF for ${ex}`);
    if (ex.endsWith('.rayatcode')) assert.equal(obj.starterCode, '', `${ex} starterCode must be empty`);
  }

  // AI assistant is testable in Author Preview (both built-in and external workspaces)
  const extWs = read('src/ExternalSessionWorkspace.tsx');
  assert.match(ws, /assistantPreviewAvailable/);
  assert.match(extWs, /assistantPreviewAvailable/);
  assert.match(ws, /معاينة المؤلف/);

  // Coordinated submission result card, Learning auto-completion badge, and RTL placeholder fix
  assert.match(ws, /data-sim-result-card/);
  assert.match(ws, /تم التسليم · متابعة اللاب/);
  assert.match(ws, /تم التسليم · عرض النتيجة/);
  assert.match(read('src/simulations.css'), /\.sim-code-editor::placeholder/);
  assert.match(read('src/Player.tsx'), /SimulationLauncher[^>]*completed=\{completed\}/);

  // Floating bottom-left AI orb replaces crowded header pill with zero-overlap reserved space
  assert.match(ws, /className=\{'sim-ai-fab'/);
  assert.match(ws, /has-ai-fab/);
  assert.doesNotMatch(ws, /sim-ai-toggle-btn/);
  assert.match(read('src/simulations.css'), /\.sim-window\.has-ai-fab\.is-family-code \.sim-code-actions/);
  assert.match(read('src/simulations.css'), /\.sim-ai-fab\s*\{/);
});
