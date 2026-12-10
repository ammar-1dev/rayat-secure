// Source/UI contract checks complement the actual Chromium acceptance; not a simulated load test.
import test from 'node:test';import assert from 'node:assert/strict';import fs from 'node:fs';
const read=n=>fs.readFileSync(new URL('../src/'+n,import.meta.url),'utf8'),catalog=read('CatalogTasks.tsx'),visual=read('VisualBuilder.tsx'),player=read('ManagedTasks.tsx');
test('Task navigation describes ordinary instructions and environment work, not just a file link',()=>assert.match(visual,/<option value="Task">مهمة — ملف أو تعليمات أو بيئة تدريب<\/option>/));
test('managed task canvas does not promise a file download',()=>{assert.match(visual,/s\.taskMode === "ManagedEnvironment"\s*\? "تظهر البيئة المخصصة وأسئلتها/);assert.match(visual,/ليست مهمة تنزيل ملف/)});
test('ordinary instructions do not falsely require an uploaded file',()=>assert.match(visual,/تعليمات وفلاغات عادية؛ الملفات المرفقة اختيارية/));
test('shared environment has no standalone change-single-flag shortcut',()=>assert.match(visual,/!\["ZipPool", "LinkPool", "Personalized", "ManagedEnvironment"\]\.includes/));
test('ordinary task and prepared environment have distinct accessible selectors',()=>{assert.match(catalog,/label="نوع المهمة"/);assert.match(catalog,/value="Ordinary"/);assert.match(catalog,/value="Environment"/);assert.match(catalog,/label="طريقة تشغيل البيئة"/)});
test('shared mode cannot accidentally enable student reset or legacy template allocations',()=>{assert.match(catalog,/shared:true,choices:\[\],templateIds:\[\]/);assert.match(catalog,/allowReset:false,maxResets:0/)});
test('each candidate shows selected versus available flag count and budget',()=>{assert.match(catalog,/chosen\.flags\.length\} من \{e\.flags\.length/);assert.match(catalog,/chosen\.flags\.reduce/);assert.match(catalog,/changeFlags\(e\.id/)});
test('selection edits retain source identity instead of reusing a cross-section objective ID',()=>{assert.match(catalog,/catalogSourceId:f\.id/);assert.match(catalog,/p\.catalogSourceId\|\|p\.id/)});
test('an author chooses both random and balanced distribution explicitly',()=>{assert.match(catalog,/<option value="Balanced">/);assert.match(catalog,/<option value="Random">/)});
test('subset selection panel contains no correct-answer or verifier editor',()=>assert.doesNotMatch(catalog,/newFlag|flagHash|verifier|correctAnswer/i));
test('learner heading and explanation come only from assigned exercise projection',()=>{assert.match(player,/data\.assigned\.title/);assert.match(player,/data\.assigned\.description/);assert.doesNotMatch(player,/data\.assigned\.verifier/)});
test('shared player uses the server deadline and an individual-only stop label',()=>{assert.match(player,/session\.expiresAt/);assert.match(player,/إنهاء وصولي فقط/);assert.doesNotMatch(player,/expiresAt\s*:\s*Date\.now\(\)/)});
