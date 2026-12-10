import{test}from'node:test';import assert from'node:assert/strict';import fs from'node:fs';
import{emptyTarget,uniqueById,targetPayload,fromAudience,targetingStudentPath,finalReplyLabels}from'../src/targeting.ts';
const read=n=>fs.readFileSync(new URL('../src/'+n,import.meta.url),'utf8');
test('new target state is empty, not an implicit all-students audience',()=>assert.deepEqual(emptyTarget(),{groups:[],students:[]}));
test('target states do not share mutable arrays',()=>{const a=emptyTarget(),b=emptyTarget();a.students.push({id:'x'});assert.equal(b.students.length,0)});
test('repeated explicit students are deduplicated by identity',()=>assert.deepEqual(uniqueById([{id:'a',name:'old'},{id:'b'},{id:'a',name:'new'}]),[{id:'a',name:'new'},{id:'b'}]));
test('payload uses group ids and explicit students, not a fabricated count',()=>assert.deepEqual(targetPayload({groups:[{id:'g',revision:4,count:20}],students:[{id:'s'},{id:'s'}]}),{groupIds:['g'],studentIds:['s'],groupRevisions:{g:4}}));
test('a duplicate group keeps one current revision',()=>assert.deepEqual(targetPayload({groups:[{id:'g',revision:1},{id:'g',revision:2}],students:[]}),{groupIds:['g'],studentIds:[],groupRevisions:{g:2}}));
test('restoring a saved audience never promotes group-only recipients into individual additions',()=>{const v=fromAudience({groups:[{groupId:'g',name:'saved',revision:3,count:2}],students:[{id:'one',selectedDirectly:false},{id:'two',selectedDirectly:true}]});assert.deepEqual(v.students,[{id:'two',selectedDirectly:true}]);assert.equal(v.groups[0].id,'g');assert.equal(v.groups[0].revision,3)});
test('legacy room members default to direct selections',()=>assert.deepEqual(fromAudience({students:[{id:'legacy'}]}).students,[{id:'legacy'}]));
test('missing audience fields are safe and never select everyone',()=>assert.deepEqual(fromAudience(null),emptyTarget()));
test('shared student search omits invalid and empty numeric filters',()=>assert.equal(targetingStudentPath('','no',''),'/targeting/students'));
test('shared search safely encodes text and academic filters',()=>{const url=new URL('https://example.invalid'+targetingStudentPath('طالب & +','Bachelor','4'));assert.equal(url.searchParams.get('search'),'طالب & +');assert.equal(url.searchParams.get('year'),'4');assert.equal(url.searchParams.get('program'),'Bachelor')});
test('notification reply labels show chosen options only',()=>assert.deepEqual(finalReplyLabels({replyKind:'MultipleChoice',options:[{id:'a',text:'ألف'},{id:'b',text:'باء'},{id:'c',text:'جيم'}]},{selectedOptionIds:['c','a','foreign'],text:'ignore'}),['ألف','جيم']));
test('free-text replies stay literal strings for React text rendering',()=>assert.deepEqual(finalReplyLabels({replyKind:'FreeText'},{text:'<img onerror=alert(1)>',selectedOptionIds:[]}),['<img onerror=alert(1)>']));
test('absent reply does not fabricate an answer',()=>assert.deepEqual(finalReplyLabels({},null),[]));
test('rooms coursework and notifications mount the very same target picker',()=>{for(const f of['Rooms.tsx','Coursework.tsx','ManualNotifications.tsx']){assert.match(read(f),/TargetPicker/);assert.match(read(f),/targetPayload\(target\)/)}});
test('per-group viewing is an explicit expandable button, not an accidental group toggle',()=>{const s=read('TargetPicker.tsx');assert.match(s,/عرض أعضاء مجموعة/);assert.match(s,/aria-expanded=\{memberId===g.id\}/);assert.match(s,/<GroupMembers id=/)});
test('audience preview is server-resolved and stale asynchronous results are ignored',()=>{const s=read('TargetPicker.tsx');assert.match(s,/\/targeting\/preview/);assert.match(s,/latest.current===requested/);assert.match(s,/snapshotSaved|لم يُحفظ أو يُرسل شيء/)});
test('student group management hides editing on read-only groups and does not imply creation permission',()=>{const s=read('StudentGroups.tsx');assert.match(s,/permissions.data\?\.canCreate/);assert.match(s,/group.canManage&&/);assert.match(s,/student-group-permissions/)});
test('manual notices and automatic platform events have separate sections and icons',()=>{const s=read('Notifications.tsx');assert.match(s,/source==='manual'/);assert.match(s,/تلقائية من المنصة/);assert.match(s,/<Cpu /);assert.match(read('ManualNotifications.tsx'),/يدوي ·/)});
test('final reply needs explicit confirmation and never includes a grade field',()=>{const s=read('ManualNotifications.tsx');assert.match(s,/confirmFinal:confirmed/);assert.match(s,/أؤكد إرسال رد نهائي/);assert.match(s,/if\(saved\)return <FinalReply/);assert.doesNotMatch(s,/awardedPoints|correctAnswers|dangerouslySetInnerHTML/)});
test('manual send retains one request id through retries',()=>{const s=read('ManualNotifications.tsx');assert.match(s,/requestId=useRef\(crypto.randomUUID\(\)\)/);assert.match(s,/requestId:requestId.current/)});
test('new coursework requires target plus code and displays saved audience only in the doctor branch',()=>{const s=read('Coursework.tsx');assert.match(s,/targeting:restricted\?targetPayload\(target\):null/);assert.match(s,/الدخول يتطلب أن يكون الطالب ضمن القائمة/);assert.match(s,/<SavedAudience audience=\{data.audience\}/)});
test('new panels preserve reflow and native local scrolling without global clipping',()=>{const s=read('targeting-r10.css');assert.match(s,/min-inline-size:0/);assert.match(s,/overflow:auto/);assert.doesNotMatch(s,/(body|html)\s*\{[^}]*overflow\s*:\s*hidden/);assert.match(s,/@media\(pointer:coarse\)/)});

test('changing the selected reply or free text clears prior confirmation',()=>{const s=read('ManualNotifications.tsx');assert.match(s,/setText\(e.target.value\);setConfirmed\(false\)/);assert.match(s,/setSelected\([^;]+;setConfirmed\(false\)/)});

test('long manual category labels wrap inside their card instead of clipping at phone widths',()=>assert.match(read('targeting-r10.css'),/\.notifications-page \.studio-pill\{max-inline-size:100%;white-space:normal;overflow-wrap:anywhere/));
test('the reusable modal may reset the unsaved latch only after an explicit saved version',()=>{assert.match(read('ui.tsx'),/resetChangesKey\?: number/);assert.match(read('ManualNotifications.tsx'),/resetChangesKey=\{savedVersion\}/)});

test('touch target overrides are specific enough to beat compact group chip and pager rules',()=>assert.match(read('targeting-r10.css'),/fieldset\.target-picker \.r10-room-group-picker :is\(button,summary\)/));
