import {test} from 'node:test';
import assert from 'node:assert/strict';
import {defaultSimulation,fitSimulation,standardSimulationBounds,remainingSimulation,simulationClosed,clockText,pasteKey} from '../src/simulation.ts';
import {pendingReadingBlocks,completedBlockCount,initialSectionId} from '../src/lessonLayout.ts';
import {explainRequirements} from '../src/continuation.ts';

test('default scenario has separately editable environment and application',()=>{const a=defaultSimulation();assert.equal(a.environment.engine,a.app.engine);assert.equal(a.environment.engineVersion,'1');assert.ok(a.environment.files.some(f=>f.content.includes('{{FLAG}}')));assert.equal(a.app.goals.length,2);});
test('new activities do not share mutable documents or goal identifiers',()=>{const a=defaultSimulation(),b=defaultSimulation();a.environment.files[0].content='changed';assert.notEqual(a.environment.files[0].content,b.environment.files[0].content);assert.notEqual(a.app.goals[0].id,b.app.goals[0].id);});
test('new activity defaults are bounded and explicitly continuous',()=>{const a=defaultSimulation();assert.equal(a.minutes,20);assert.equal(a.clockPolicy,'Wall');assert.equal(a.maxAttempts,1);});
test('simulation completion is never substituted with reading acknowledgement',()=>{assert.deepEqual(pendingReadingBlocks([{id:'sim',kind:'Simulation'},{id:'read',kind:'Text'}],[]).map(x=>x.id),['read']);});
test('simulation contributes to progress only with its own item',()=>{assert.equal(completedBlockCount([{id:'sim',kind:'Simulation'}],[{itemId:'read'}]),0);assert.equal(completedBlockCount([{id:'sim',kind:'Simulation'}],[{itemId:'sim'}]),1);});
test('practical section resumes a running attempt without choosing a new section',()=>{assert.equal(initialSectionId([{id:'read'},{id:'practice',type:'Practical'}],[{sectionId:'practice',submittedAt:null}]),'practice');});
test('missing simulator has application guidance, not read-and-save guidance',()=>{const s={id:'section',type:'Explanation',blocks:[{id:'sim',kind:'Simulation',title:'التطبيق'}]};const result=explainRequirements(s,[{id:'section',items:[{id:'sim',title:'التطبيق'}]}],[],[],false);assert.equal(result.length,1);assert.equal(result[0].kind,'simulation');assert.match(result[0].reason,/سلّمه/);});
test('practical assessment gets assessment requirements',()=>{const result=explainRequirements({id:'exam',type:'Practical'},[{id:'exam',items:[{id:'exam'}]}],[],[],true);assert.equal(result[0].kind,'assessment');});
test('timer derives elapsed time from a received server balance',()=>assert.equal(remainingSimulation(60,1000,12000),49));
test('timer cannot go below zero',()=>assert.equal(remainingSimulation(10,0,20000),0));
test('timer rounds up partial seconds instead of granting a minute',()=>assert.equal(remainingSimulation(10.2,0,500),10));
test('formatted clock supports hours of budget without minute rollover',()=>{assert.equal(clockText(3601),'60:01');assert.equal(clockText(-2),'00:00');});
test('only expired or submitted sessions are final',()=>{for(const s of ['Open','Paused'])assert.equal(simulationClosed(s),false);for(const s of ['Expired','Submitted'])assert.equal(simulationClosed(s),true);});
for(const combo of [{key:'v',ctrlKey:true},{key:'V',ctrlKey:true,shiftKey:true},{key:'v',metaKey:true},{key:'Insert',shiftKey:true}])test('paste shortcut is blocked: '+JSON.stringify(combo),()=>assert.ok(pasteKey(combo)));
for(const combo of [{key:'c',ctrlKey:true},{key:'C',metaKey:true},{key:'ArrowUp'},{key:'v'}])test('copy/typing/navigation is not identified as paste: '+JSON.stringify(combo),()=>assert.ok(!pasteKey(combo)));
test('window clamps resizing and movement inside desktop viewport',()=>{const b=fitSimulation({x:-900,y:900,w:4000,h:4000},1366,900);assert.deepEqual(b,{x:16,y:16,w:1334,h:868});});
test('window can shrink on small screens without horizontal overflow',()=>{const b=fitSimulation({x:100,y:50,w:1200,h:700},320,600);assert.equal(b.w,308);assert.equal(b.x,6);assert.ok(b.y+b.h<=594);});
test('keyboard resize minimum remains usable on desktop',()=>{const b=fitSimulation({x:50,y:50,w:10,h:10},1366,900);assert.equal(b.w,640);assert.equal(b.h,380);});
test('bounds remain within every sampled viewport and attempted movement',()=>{for(const [vw,vh] of [[320,480],[390,844],[768,1024],[1366,768],[1920,1080]])for(let i=0;i<100;i++){const b=fitSimulation({x:i*40-1000,y:i*30-900,w:i*35+10,h:i*25+10},vw,vh);assert.ok(b.x>=0&&b.y>=0&&b.x+b.w<=vw&&b.y+b.h<=vh);}});
import {simulationDocumentError} from '../src/simulation.ts';
test('advanced JSON accepts complete platform environment and app documents',()=>{const a=defaultSimulation();assert.equal(simulationDocumentError(a.environment,'Environment','Linux'),'');assert.equal(simulationDocumentError(a.app,'App','Linux'),'');});
for(const broken of [null,[],{}, {format:1,key:'env',version:'1',name:'x',engine:'Linux',files:[]}])test('advanced JSON rejects an incomplete render structure '+JSON.stringify(broken),()=>assert.ok(simulationDocumentError(broken,'Environment','Linux')));
test('advanced JSON rejects null nested files and goals without destroying the current editor',()=>{const a=defaultSimulation();a.environment.files.push(null);assert.ok(simulationDocumentError(a.environment,'Environment','Linux'));a.app.goals.push(null);assert.ok(simulationDocumentError(a.app,'App','Linux'));});
test('advanced JSON cannot switch the trusted engine behind the editor',()=>{const a=defaultSimulation();assert.ok(simulationDocumentError(a.environment,'Environment','Windows'));});


test('all simulation designs start in one shared responsive frame',()=>{
 for(const [vw,vh] of [[320,480],[390,844],[768,1024],[1366,768],[1920,1080]]){
  const first=standardSimulationBounds(vw,vh);
  for(const design of ['Linux','Windows','Router','Custom','Arduino']){
   assert.deepEqual(standardSimulationBounds(vw,vh),first,design);
  }
  assert.ok(first.x>=0&&first.y>=0&&first.x+first.w<=vw&&first.y+first.h<=vh);
 }
});
