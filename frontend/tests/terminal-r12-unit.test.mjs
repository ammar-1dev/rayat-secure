import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {emptyTerminalHistory,moveTerminalHistory,completeTerminalCommand,terminalDraft,terminalEnter,terminalWindowTitle,terminalPromptLayout} from '../src/terminalInput.ts';

const history=['pwd','ls -a','cat README.txt'];
function move(value,state,direction){return moveTerminalHistory(history,state,direction,value);}
test('history begins at the unsent command, not at a previous item',()=>assert.deepEqual(emptyTerminalHistory(),{index:-1,draft:''}));
test('up recalls newest command while saving the exact draft',()=>assert.deepEqual(move('echo pending',emptyTerminalHistory(),'previous'),{value:'cat README.txt',state:{index:0,draft:'echo pending'}}));
test('older history is bounded at its first item',()=>{let v={value:'draft',state:emptyTerminalHistory()};for(let i=0;i<20;i++)v=move(v.value,v.state,'previous');assert.equal(v.value,'pwd');assert.equal(v.state.index,2);assert.equal(v.state.draft,'draft');});
test('down after up restores the unsent draft without executing it',()=>{let v=move('echo pending',emptyTerminalHistory(),'previous');v=move(v.value,v.state,'next');assert.equal(v.value,'echo pending');assert.equal(v.state.index,-1);});
test('down at the draft preserves the current value',()=>assert.equal(move('  draft  ',emptyTerminalHistory(),'next').value,'  draft  '));
test('empty server history cannot erase the draft',()=>assert.deepEqual(moveTerminalHistory([],emptyTerminalHistory(),'previous','still here'),{value:'still here',state:emptyTerminalHistory()}));
test('history navigation does not mutate the server transcript or its cursor state',()=>{const h=[...history],state={index:-1,draft:''};moveTerminalHistory(h,state,'previous','x');assert.deepEqual(h,history);assert.deepEqual(state,{index:-1,draft:''});});
test('editing a recalled command starts an independent draft',()=>{const edited='cat another.txt';const next=move(edited,emptyTerminalHistory(),'previous');assert.equal(move(next.value,next.state,'next').value,edited);});
test('the draft sanitizer preserves quotes, operators and spaces',()=>assert.equal(terminalDraft('echo "ready now" > report.txt'),'echo "ready now" > report.txt'));
test('a soft keyboard cannot insert extra executable command lines',()=>assert.equal(terminalDraft('echo one\r\necho two\n'), 'echo one echo two '));
test('the editable command shares the existing 2000-character bound',()=>assert.equal(terminalDraft('x'.repeat(3000)).length,2000));
test('Arabic text remains plain editable text',()=>assert.equal(terminalDraft('echo مرحبًا'),'echo مرحبًا'));
test('unique completion uses only the supported command list',()=>assert.equal(completeTerminalCommand('pw',['pwd','ls']),'pwd '));
test('completion respects case-insensitive command matching',()=>assert.equal(completeTerminalCommand('WH',['whoami','ls']),'whoami '));
test('repeated descriptors cannot create an ambiguous completion',()=>assert.equal(completeTerminalCommand('pw',['pwd','pwd']),'pwd '));
test('ambiguous prefixes do not choose an arbitrary command',()=>assert.equal(completeTerminalCommand('c',['cat','cd','cp']),'c'));
test('completion never guesses file paths or extends arguments',()=>assert.equal(completeTerminalCommand('cat RE',['cat']),'cat RE'));
test('no completion exists for empty or unsupported tokens',()=>{assert.equal(completeTerminalCommand('',['pwd']),'');assert.equal(completeTerminalCommand('sudo',['pwd']),'sudo');});
test('ordinary Enter executes a single command',()=>assert.equal(terminalEnter({key:'Enter'}),true));
test('an IME confirmation Enter must not execute a command',()=>assert.equal(terminalEnter({key:'Enter',isComposing:true}),false));
test('legacy IME keycode 229 must not execute a command',()=>assert.equal(terminalEnter({key:'Enter',keyCode:229}),false));
test('navigation keys are not submissions',()=>assert.equal(terminalEnter({key:'ArrowUp'}),false));
for(const [engine,title]of [['Linux','Terminal'],['Windows','Windows Terminal'],['Router','Router Console']])test(engine+' gets a distinct decorative window title',()=>assert.equal(terminalWindowTitle(engine,'student@lab'),title+' — student@lab'));

const source=readFileSync(new URL('../src/SimulationWorkspace.tsx',import.meta.url),'utf8');
test('editable native control lives inside the same terminal as the server transcript',()=>{const terminal=source.indexOf('<div ref={terminal} className="sim-terminal"'),form=source.indexOf('<form className="sim-command-line"',terminal),end=source.indexOf('<div ref={end}',form);assert.ok(terminal>0&&form>terminal&&end>form);assert.ok(source.slice(terminal,form).includes('sim-terminal-entry'));assert.match(source.slice(form,end),/<textarea ref={command}/);assert.equal((source.match(/className="sim-command-line"/g)||[]).length,1);});
test('inner window controls are nonfocusable decoration, not workspace action buttons',()=>{const start=source.indexOf('<div className="sim-terminal-titlebar"'),end=source.indexOf('<div ref={terminal}',start);const chrome=source.slice(start,end);assert.match(chrome,/aria-hidden="true"/);assert.match(chrome,/data-terminal-decoration="minimize"/);assert.match(chrome,/data-terminal-decoration="close"/);assert.doesNotMatch(chrome,/<button|onClick|tabIndex/);});
test('real outer controls still use the existing workspace handlers',()=>{assert.match(source,/onClick=\{\(\)=>setMinimized\(!minimized\)\}/);assert.match(source,/disabled=\{busy(\|\|closingUi)?\} onClick=\{close\}/);assert.match(source,/setMax\(!max\)/);});
test('server revision and request identities remain authoritative',()=>{assert.match(source,/requestId:crypto.randomUUID\(\),revision:current.current.revision/);assert.match(source,/perform\('Command',\{input\}\)/);assert.match(source,/setInterval\(\(\)=>\{if\(!simulationClosed\(current.current.status\)\)beatRef.current\(\);\},10000\)/);});
test('clipboard and drop protection remain on the actual workspace',()=>{assert.match(source,/onPaste=\{blockPaste\} onCopy=\{blockPaste\} onCut=\{blockPaste\} onDrop=\{blockPaste\}/);assert.match(source,/if\(!blockClipboard\)return/);assert.match(source,/insertFromPaste','insertFromDrop','insertFromYank/);assert.match(source,/pasteKey\(event\)/);});
test('input selection is explicitly preserved when Ctrl+C copies it',()=>assert.match(source,/selectionStart===event.currentTarget.selectionEnd/));
test('terminal input follows the shared gate and exposes its busy state accessibly',()=>{assert.match(source,/const inputGate=simulationInputState\(\{locked:closed\|\|seconds<=0\|\|held,busy,stale\}\)/);assert.match(source,/disabled=\{!inputGate\.enabled\}/);assert.match(source,/aria-busy=\{busy\}/)});

test('a short prompt shares the first editable line without narrowing later lines',()=>assert.deepEqual(terminalPromptLayout(220,600,13),{stacked:false,indent:228}));
test('a long mobile prompt gets its own full line instead of truncation or a tiny input',()=>assert.deepEqual(terminalPromptLayout(220,280,16),{stacked:true,indent:0}));
test('the first-line indent rounds up to keep text from overlapping the prompt',()=>assert.deepEqual(terminalPromptLayout(10.1,200,13),{stacked:false,indent:19}));
