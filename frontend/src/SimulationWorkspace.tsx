import {lockInert, lockBodyScroll} from './interactionLocks';
import {useEffect,useLayoutEffect,useRef,useState,type PointerEvent as ReactPointerEvent} from 'react';
import {createPortal} from 'react-dom';
import {Terminal,Play,Clock3,Maximize2,Minimize2,Minus,X,Copy,ClipboardPaste,RotateCcw,Check,ShieldCheck,Grip,Folder,FileText,Network,Monitor,ArrowUp,Move,ChevronLeft,LoaderCircle,Bot,Send,BookOpen} from 'lucide-react';
import {api,request,SIM_DEADLINE_MS} from './api';
import {simulationInputState,SIM_TIMEOUT_MESSAGE} from './simulationTimeout';
import {useCyber} from './cyber';
import {useStudentGuide} from './StudentGuide';
import {AssessmentGuard} from './AssessmentGuard';
import {ExternalSessionWorkspace} from './ExternalSessionWorkspace';
import {TerminalFileEditor,type TerminalEditorState} from './TerminalFileEditor';
import {engineNames,clockNames,fitSimulation,standardSimulationBounds,remainingSimulation,simulationClosed,clockText,pasteKey,type SimBounds} from './simulation';
import {resolveSimAppearance,simFamilyOf,TERMINAL_EXT,CODE_EXT} from './simThemes';
import {emptyTerminalHistory,moveTerminalHistory,completeTerminalCommand,completeTerminalPath,terminalDraft,terminalEnter,terminalWindowTitle,terminalPromptLayout} from './terminalInput';
import './simulations.css';

export function SimulationLauncher({activity,runId,sectionId,activityId,previewSpec,previewLabId,practical=false,finished=false,completed=false,onChange=()=>{}}:any){
 const [session,setSession]=useState<any>(null),[busy,setBusy]=useState(false),[error,setError]=useState(''),[last,setLast]=useState<any>(null),[requested,setRequested]=useState(false);const trigger=useRef<HTMLButtonElement>(null),guide=useStudentGuide();
 const real=!!runId&&!previewSpec&&!previewLabId;
 async function requestApproval(){if(busy)return;setBusy(true);setError('');try{await api('/assessment/approval/request','POST',{runId});setRequested(true);}catch(e){setError((e as Error).message);}finally{setBusy(false);}}
 const a=activity||previewSpec;const external=!!a?.external;if(!a?.environment&&!external)return <p className="notice">لم تُضبط بيئة هذا النشاط بعد.</p>;const launchEnvironment=a.environment||{accent:'teal',engine:'Custom',name:'محاكاة خارجية'};
 const family=external?'external':simFamilyOf(launchEnvironment.engine);
 async function open(newAttempt=false){if(busy)return;setBusy(true);setError('');try{const launch=async()=>{const route=previewSpec?'/simulations/preview':previewLabId?`/simulations/preview/labs/${previewLabId}/sections/${sectionId}/activities/${activityId}`:`/simulations/runs/${runId}/sections/${sectionId}/activities/${activityId}/open`;const s=await api(route,'POST',previewSpec||{newAttempt});setSession(s);setLast(s);};if(practical&&!previewSpec&&!previewLabId)await guide.beforeExam(launch);else await launch();}catch(e){setError((e as Error).message);}finally{setBusy(false);}}
 const ended=last&&simulationClosed(last.status);
 const learningSubmitted=!practical&&!previewSpec&&!previewLabId&&(completed||!!ended);
 const examPassed=practical&&(completed||!!(ended&&last.passed));
 const examFailed=practical&&!!(ended&&!last.passed);
 const launchBtnLabel=last&&!ended
  ?'استئناف التطبيق'
  :learningSubmitted
   ?'تم التسليم · عرض النتيجة'
   :examPassed
    ?'تم الاجتياز · عرض النتيجة'
    :ended
     ?'عرض حالة الجلسة'
     :completed
      ?'عرض حالة التطبيق'
      :a.buttonLabel||'افتح المختبر';
 return <div className={'sim-launch-card accent-'+(launchEnvironment.accent||'teal')+' is-family-'+family+((learningSubmitted||examPassed)?' is-submitted':'')} data-simulation-launcher data-sim-family={family}>
  <div className="sim-launch-icon">{launchEnvironment.engine==='Router'?<Network size={29}/>:launchEnvironment.engine==='Windows'?<Monitor size={29}/>:<Terminal size={29}/>}</div>
  <div className="sim-launch-detail"><span className="sim-kicker">{family==='code'?'CODE SIMULATOR':family==='external'?'EXTERNAL SIMULATION':'TERMINAL / NETWORK LAB'} · {previewSpec||previewLabId?'معاينة معزولة':practical?'تقييم عملي':'مساحة التطبيق'}</span><h3>{a.app?.name||a.name||a.external?.name||'بيئة التطبيق'}</h3><p>{launchEnvironment.name} <span>·</span> {engineNames[launchEnvironment.engine]} <span>·</span> {a.minutes} دقيقة</p><small><Clock3 size={13}/>{clockNames[a.clockPolicy]}{a.clockPolicy==='Active'?' · الانقطاع يُحسم بعد مهلة اتصال25 ثانية':''}</small>
   {ended&&<p className={'sim-launch-result '+(last.passed||learningSubmitted?'success':'is-failed')}>
    <Check size={14}/>
    {last.status==='Expired'
     ?`انتهى الوقت · النتيجة: ${last.percentage}%`
     :practical
      ?(last.passed?`ناجح ومعتمد · النتيجة: ${last.percentage}%`:`لم تتحقق نسبة النجاح · النتيجة: ${last.percentage}%`)
      :`تم التسليم والاعتماد · النتيجة: ${last.percentage}%`}
   </p>}
   {!ended&&completed&&<p className="sim-launch-result success"><Check size={14}/> {practical?'تم اجتياز الاختبار العملي واعتماده':'تم التسليم واعتماد الإنجاز في المختبر'}</p>}
  </div>
  <div className="sim-launch-actions"><button ref={trigger} type="button" className={(learningSubmitted||examPassed)?'sim-btn-submitted':'primary'} disabled={busy||finished} onClick={()=>open()}>{busy?<LoaderCircle size={17} className="sim-spin"/>:(learningSubmitted||examPassed)?<Check size={17}/>:<Play size={17}/>} {launchBtnLabel}</button>{(examFailed||(ended&&!last.passed&&!learningSubmitted))&&!previewSpec&&!previewLabId&&<button type="button" disabled={busy||finished} onClick={()=>{if(confirm('بدء محاولة جديدة من الرصيد المسموح؟ تبقى المحاولة السابقة محفوظة.'))open(true)}}>محاولة جديدة وفق السياسة</button>}</div>
  {error&&<p className="sim-inline-error" role="alert">{error}</p>}
  {practical&&!previewSpec&&!previewLabId&&real&&(/اعتماد|approval/i.test(error)||requested)&&<div className="notice exam-approval-note"><p>{requested?'أُرسل طلب اعتماد هذا المتصفح — انتظر موافقة المراقب المخوّل، ثم افتح النشاط.' :'التقييم العملي مقيّد — يلزم اعتماد المتصفح قبل البدء.'}</p><button type="button" disabled={busy} onClick={requestApproval}>{requested?'إعادة إرسال الطلب':'طلب اعتماد هذا المتصفح'}</button></div>}
  {session&&(session.external?<ExternalSessionWorkspace initial={session} onChange={onChange} onClose={(value:any)=>{setLast(value);setSession(null);onChange();requestAnimationFrame(()=>trigger.current?.focus());}}/>:<SimulationWorkspace initial={session} onChange={onChange} onClose={(value:any)=>{setLast(value);setSession(null);onChange();requestAnimationFrame(()=>trigger.current?.focus());}}/>)}
 </div>;
}
function CodeResultView({result}:any){
 if(!result)return null;
 const compiled=!!(result.compiled??result.Compiled);
 const executed=!!(result.executed??result.Executed);
 const casesPassed=Number(result.casesPassed??result.CasesPassed??0);
 const casesTotal=Number(result.casesTotal??result.CasesTotal??0);
 const percentage=Number(result.percentage??result.Percentage??0);
 const errorMsg=result.error??result.Error??'';
 const cases:any[]=result.cases??result.Cases??[];
 const stderr=result.stderr??result.Stderr??'';
 const stdout=result.stdout??result.Stdout??'';
 return <div className={'sim-code-result'+(casesTotal>0&&casesPassed===casesTotal?' passed':'')} data-code-result>
  <div className="sim-code-result-head">
   <span className={'sim-code-badge '+(compiled?'ok':'fail')}>{compiled?<Check size={13}/>:<X size={13}/>} {compiled?'تم التجميع':'فشل التجميع'}</span>
   <span className={'sim-code-badge '+(executed?'ok':'')}>{executed?<Check size={13}/>:<X size={13}/>} {executed?'تم التنفيذ':'لم يُشغَّل'}</span>
   <span className="sim-code-badge">الاختبارات {casesPassed}/{casesTotal}</span>
   <span className={'sim-code-badge '+(percentage>=100?'ok':'')}>{percentage}%</span>
  </div>
  {errorMsg&&<p className="sim-code-error">{errorMsg}</p>}
  {cases.length>0&&<div className="sim-code-cases">{cases.map((c:any,i:number)=>{
   const ok=!!(c.passed??c.Passed);
   const inp=c.input??c.Input??'';
   const exp=c.expected??c.Expected??'';
   const act=c.actual??c.Actual??'';
   const reason=c.reason??c.Reason??'';
   return <div key={i} className={'sim-code-case '+(ok?'ok':'fail')}><span>{ok?<Check size={12}/>:<X size={12}/>} حالة {i+1}</span><small>المدخل: <code dir="ltr">{inp||'(فارغ)'}</code></small><small>المتوقع: <code dir="ltr">{exp}</code></small>{!ok&&<small>الناتج: <code dir="ltr">{act||'(فارغ)'}</code></small>}{!ok&&reason&&<small className="fail">{reason}</small>}</div>;
  })}</div>}
  {stderr&&<details className="sim-code-stream"><summary>أخطاء الترجمة/التنفيذ</summary><pre dir="ltr">{stderr}</pre></details>}
  {stdout&&<details className="sim-code-stream"><summary>المخرجات</summary><pre dir="ltr">{stdout}</pre></details>}
 </div>;
}
function renderInlineCode(text:string){
 const parts=text.split(/(`[^`]+`)/g);
 return parts.map((p,i)=>p.startsWith('`')&&p.endsWith('`')&&p.length>2?<code key={i} className="sim-inline-code" dir="ltr">{p.slice(1,-1)}</code>:p);
}
function InstructionSteps({text}:{text:string}){
 const lines=(text||'').split(/\r?\n/);
 const blocks:Array<{kind:'text';text:string}|{kind:'steps';items:Array<{num:string;body:string}>}>=[];
 let curSteps:Array<{num:string;body:string}>|null=null;
 for(const raw of lines){
  const line=raw.trim();
  if(!line){if(curSteps){blocks.push({kind:'steps',items:curSteps});curSteps=null;}continue;}
  const m=/^(?:([0-9٠-٩]+)[.)]|[-•*])\s+(.+)$/.exec(line);
  if(m){
   if(!curSteps)curSteps=[];
   curSteps.push({num:m[1]||String(curSteps.length+1),body:m[2]});
  }else{
   if(curSteps){blocks.push({kind:'steps',items:curSteps});curSteps=null;}
   blocks.push({kind:'text',text:line});
  }
 }
 if(curSteps)blocks.push({kind:'steps',items:curSteps});
 if(blocks.length===0)return <p className="sim-instruction-text">{text}</p>;
 return <div className="sim-instructions-body" data-instructions-steps>{blocks.map((b,i)=>b.kind==='text'?<p key={i} className="sim-instruction-text">{renderInlineCode(b.text)}</p>:<ol key={i} className="sim-steps-list">{b.items.map((st,j)=><li key={j} className="sim-step-item"><span className="sim-step-num" aria-hidden="true">{st.num}</span><span className="sim-step-text">{renderInlineCode(st.body)}</span></li>)}</ol>)}</div>;
}
export function SimulationWorkspace({initial,onClose,onChange=()=>{}}:any){
 const {theme}=useCyber();const [value,setValue]=useState(initial),[error,setError]=useState(''),[busy,setBusy]=useState(false),[input,setInput]=useState(''),[flag,setFlag]=useState(''),[notice,setNotice]=useState(''),[tab,setTab]=useState('terminal'),[mobileTab,setMobileTab]=useState('workspace'),[max,setMax]=useState(false),[minimized,setMinimized]=useState(false),[split,setSplit]=useState(63),[confirming,setConfirming]=useState(false),[seconds,setSeconds]=useState(Math.ceil(initial.remainingSeconds)),[waitLeft,setWaitLeft]=useState<number|null>(null),[stale,setStale]=useState(false);
 const initialBounds=()=>standardSimulationBounds();
 const [bounds,setBounds]=useState<SimBounds>(initialBounds),current=useRef(initial),pending=useRef(false),mounted=useRef(true),clock=useRef({remaining:initial.remainingSeconds,local:performance.now()}),root=useRef<HTMLDivElement>(null),command=useRef<HTMLTextAreaElement>(null),terminal=useRef<HTMLDivElement>(null),prompt=useRef<HTMLLabelElement>(null),end=useRef<HTMLDivElement>(null),followOutput=useRef(true),historyState=useRef(emptyTerminalHistory()),expiryFetch=useRef(false),closing=useRef(false);
 const e=value.activity.environment,app=value.activity.app,closed=simulationClosed(value.status),held=!!value.attempt?.monitoring?.held,locked=closed||seconds<=0||held||!!error;
 const isCode=e.engine==='Code';
 const [code,setCode]=useState<string>(value.code||app.code||'');
 const [codeDirty,setCodeDirty]=useState(false);
 const [liveCompare,setLiveCompare]=useState<any>(initial.codeComparison??null);
 const [comparing,setComparing]=useState(false);
 const compareAbort=useRef<AbortController|null>(null);
 const lastComparedCode=useRef<string>(initial.code??initial.activity?.app?.code??'');
 const [editorFile,setEditorFile]=useState<TerminalEditorState|null>(null);
 const [showAi,setShowAi]=useState(false),[aiQuestion,setAiQuestion]=useState(''),[aiHistory,setAiHistory]=useState<any[]>([]),[aiBusy,setAiBusy]=useState(false),[aiError,setAiError]=useState('');
 const aiAbort=useRef<AbortController|null>(null),aiEnd=useRef<HTMLDivElement>(null);
 useEffect(()=>()=>aiAbort.current?.abort(),[]);
 useEffect(()=>{if(showAi&&aiHistory.length)aiEnd.current?.scrollIntoView({block:'nearest',behavior:'smooth'});},[showAi,aiHistory.length,aiBusy]);
 const [closingUi,setClosingUi]=useState(false);
 /* 17.4.60 — مصدر واحد لحالة الإدخال. قديمًا: readOnly={busy} دائم + disabled={locked}
    حيث locked يتضمن !!error => خطأ واحد (حتى مهلة) يقفل الطرفية نهائيًا حتى الإغلاق. */
 const inputGate=simulationInputState({locked:closed||seconds<=0||held,busy,stale});
 const blockClipboard=(!!value.attempt?.monitoring?.blockClipboard||!!value.blockClipboard)&&!value.attempt?.submittedAt&&!closed;
 function accept(next:any){if(!mounted.current)return;current.current=next;clock.current={remaining:next.remainingSeconds,local:performance.now()};setValue(next);setSeconds(Math.ceil(next.remainingSeconds));setError('');if(simulationClosed(next.status)){setConfirming(false);onChange();}}
 // Code engine: keep the editor in sync with the server-saved source after a save or submit,
 // but never clobber unsaved local edits.
 useEffect(()=>{if(!codeDirty&&value.code&&value.code!==code){setCode(value.code);}},[value.code]);
 useEffect(()=>{if(value.codeComparison)setLiveCompare(value.codeComparison);},[value.codeComparison]);
 // Live keystroke-by-keystroke code comparison against server reference (debounced 120ms, zero reference leak, zero DB write).
 useEffect(()=>{
  if(!isCode||!value.codeComparison||closed||held||seconds<=0)return;
  if(code===lastComparedCode.current)return;
  if(compareAbort.current)compareAbort.current.abort();
  const ctrl=new AbortController();
  compareAbort.current=ctrl;
  const timer=setTimeout(async()=>{
   setComparing(true);
   try{
    const res=await request(`/simulations/sessions/${current.current.id}/compare`,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({code}),signal:ctrl.signal});
    if(res.ok&&!ctrl.signal.aborted&&mounted.current){
     const data=await res.json();
     if(data&&typeof data.similarityPercent==='number'){lastComparedCode.current=code;setLiveCompare(data);}
    }
   }catch{/* ignore abort or transient compare blip */}
   finally{if(!ctrl.signal.aborted&&mounted.current)setComparing(false);}
  },120);
  return()=>{clearTimeout(timer);ctrl.abort();};
 },[code,isCode,closed,held,value.id]);
 /* 17.4.60 — انتظار محدود دائمًا:
    - api() الآن يقطع كل /simulations/ عند 10s (SIM_DEADLINE_MS) ويرمي REQUEST_TIMEOUT
      برسالة صريحة؛ فلا يمكن أن يعلق spinner إلى الأبد.
    - waitLeft يعطي المستخدم عدّادًا مرئيًا بدل دوّار ثابت بلا معنى.
    - finally يضمن إخفاء الدوّار وإعادة تفعيل الإدخال في كل المسارات. */
 async function perform(kind:string,extra:any={}){if(pending.current)return;pending.current=true;setBusy(true);setWaitLeft(Math.ceil(SIM_DEADLINE_MS/1000));
  const ticker=setInterval(()=>setWaitLeft(left=>left==null?null:Math.max(0,left-1)),1000);
  try{const res=await api(`/simulations/sessions/${current.current.id}/actions`,'POST',{kind,requestId:crypto.randomUUID(),revision:current.current.revision,input:'',flag:'',...extra});if(res?.session){accept(res.session);return res;}accept(res);return res;}
  catch(e){
    const err=e as any;
    if(mounted.current){
      /* مهلة => التنفيذ غير مؤكد: نوقف الإرسال حتى تحديث الحالة (لا افتراض حفظ) */
      if(err?.code==='REQUEST_TIMEOUT'){setStale(true);setError(SIM_TIMEOUT_MESSAGE);}
      else{
        setError(err?.message||'تعذر تنفيذ الأمر.');
        if(err?.code==='SIM_COMPLETION_REQUIRED'){
          setConfirming(false);
        }
      }
    }
    return null;
  }
  finally{clearInterval(ticker);pending.current=false;if(mounted.current){setBusy(false);setWaitLeft(null);}}}
 async function refreshState(){if(pending.current)return;pending.current=true;setBusy(true);
  try{accept(await api(`/simulations/sessions/${current.current.id}`));setStale(false);}
  catch(e){setError((e as Error).message);}
  finally{pending.current=false;setBusy(false);}}
 const performRef=useRef(perform);performRef.current=perform;
 /* 17.4.60 — نبضة صامتة منفصلة عن perform: كانت Heartbeat كل 10s تمرّ بنفس المسار
    فتُظهر «busy» وتعطّل الإدخال وتشعل الدوّار دوريًا (وبالتصادم مع أمر المستخدم
    كان الأمر يُهمَل بصمت لأن pending.current=true). الآن: لا تعطّل شيئًا، ولا تعيد
    الرسم إلا بعد قبول حالة جديدة، وتتجاهل خطأها المؤقت. */
 const beat=async()=>{
  if(!mounted.current||pending.current||simulationClosed(current.current.status))return;
  try{
   const next=await api(`/simulations/sessions/${current.current.id}/actions`,'POST',{kind:'Heartbeat',requestId:crypto.randomUUID(),revision:current.current.revision});
   if(mounted.current&&next&&next.revision>=current.current.revision)accept(next);
  }catch{/* نبضة صامتة: لا نُفزع المستخدم بسبب انقطاع لحظي */}
 };
 const beatRef=useRef(beat);beatRef.current=beat;
 async function close(){if(closing.current||pending.current)return;closing.current=true;setClosingUi(true);const s=current.current;if(!simulationClosed(s.status)){const next=await perform('Pause');if(!next){closing.current=false;if(mounted.current)setClosingUi(false);return;}}onClose(current.current);}
 const closeRef=useRef(close);closeRef.current=close;
 useEffect(()=>{mounted.current=true;const previous=document.activeElement as HTMLElement;const pasteInput=(event:Event)=>{const cur=current.current;if((cur.attempt?.monitoring?.blockClipboard||cur.blockClipboard)&&!cur.attempt?.submittedAt&&!simulationClosed(cur.status)&&['insertFromPaste','insertFromDrop','insertFromYank'].includes((event as InputEvent).inputType)){event.preventDefault();setNotice('اللصق والإفلات غير متاحين في هذا الاختبار.');}};root.current?.addEventListener('beforeinput',pasteInput,true);requestAnimationFrame(()=>command.current?.focus());const beat=setInterval(()=>{if(!simulationClosed(current.current.status))beatRef.current();},10000);/* 17.4.60 — كان كل نبضة 250ms تستدعي setSeconds بقيمة جديدة حتى وهي ثابتة
       (remainingSimulation تُرجع كسرًا) => إعادة رسم المحاكي كاملًا 4 مرات/ثانية.
       الآن: تحديث الحالة فقط عند تغيّر الثواني المعروضة. */
    const count=setInterval(()=>{
      const next=simulationClosed(current.current.status)
        ? Math.ceil(current.current.remainingSeconds)
        : Math.ceil(remainingSimulation(clock.current.remaining,clock.current.local,performance.now()));
      setSeconds(prev=>prev===next?prev:next);
    },250);
  const pagehide=()=>{if(!simulationClosed(current.current.status))request(`/simulations/sessions/${current.current.id}/actions`,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({kind:'Pause',requestId:crypto.randomUUID(),revision:current.current.revision}),keepalive:true}).catch(()=>{});};window.addEventListener('pagehide',pagehide);
  return()=>{mounted.current=false;clearInterval(beat);clearInterval(count);window.removeEventListener('pagehide',pagehide);root.current?.removeEventListener('beforeinput',pasteInput,true);if(!closing.current)pagehide();previous?.focus();};
 },[]);
 useEffect(()=>{if(minimized){requestAnimationFrame(()=>root.current?.querySelector<HTMLButtonElement>('[data-restore-simulation]')?.focus());return;}const releaseScroll=lockBodyScroll();const releases=Array.from(document.querySelectorAll<HTMLElement>('.app')).map(lockInert);requestAnimationFrame(()=>command.current?.focus());return()=>{releaseScroll();releases.forEach(release=>release());};},[minimized]);
 // The editable prompt is part of the scrollback, never a detached bottom toolbar.
 function showPrompt(){const node=command.current,label=prompt.current;if(node&&label)label.style.visibility=node.parentElement?.classList.contains('is-stacked-prompt')||node.scrollTop<1?'':'hidden';}
 function fitCommand(reveal=false){const node=command.current,label=prompt.current;if(!node||!label||!node.getClientRects().length)return;const edit=node.parentElement!,fontSize=parseFloat(getComputedStyle(node).fontSize),layout=terminalPromptLayout(label.getBoundingClientRect().width,node.clientWidth,fontSize);edit.classList.toggle('is-stacked-prompt',layout.stacked);edit.style.setProperty('--sim-prompt-indent',`${layout.indent}px`);const previousScroll=node.scrollTop;node.style.height='0px';const height=Math.min(node.scrollHeight,Math.max(fontSize*2,(terminal.current?.clientHeight||300)-(layout.stacked?label.offsetHeight:0)-32));node.style.height=`${height}px`;node.style.overflowY=node.scrollHeight>height+1?'auto':'hidden';node.scrollTop=document.activeElement===node&&node.selectionEnd===node.value.length?node.scrollHeight:previousScroll;showPrompt();if(reveal)end.current?.scrollIntoView({block:'nearest'});}

 useLayoutEffect(()=>{fitCommand(document.activeElement===command.current);},[input,value.prompt,tab,mobileTab,minimized]);
 useEffect(()=>{const node=terminal.current;if(!node)return;const observer=new ResizeObserver(()=>fitCommand(document.activeElement===command.current));observer.observe(node);return()=>observer.disconnect();},[tab,minimized,mobileTab]);
 useEffect(()=>{if(followOutput.current||document.activeElement===command.current&&!getSelection()?.toString())end.current?.scrollIntoView({block:'nearest'});},[value.transcript?.length,value.revision]);
 useEffect(()=>{const resize=()=>setBounds(b=>fitSimulation(b));window.addEventListener('resize',resize);return()=>window.removeEventListener('resize',resize);},[]);
 useEffect(()=>{if(seconds<=0&&!closed&&!expiryFetch.current&&!pending.current){expiryFetch.current=true;api(`/simulations/sessions/${current.current.id}`).then(accept).catch(e=>setError(e.message)).finally(()=>{expiryFetch.current=false;});}},[seconds,closed]);
 function drag(ev:ReactPointerEvent,mode:'move'|'resize'|'split'){
  if(mode==='move'&&(ev.target as HTMLElement).closest('button,input,select')||mode!=='split'&&max)return;
  ev.preventDefault();const start={x:ev.clientX,y:ev.clientY,b:{...bounds},split};const target=ev.currentTarget as HTMLElement;target.setPointerCapture(ev.pointerId);
  const move=(event:PointerEvent)=>{if(mode==='move')setBounds(fitSimulation({...start.b,x:start.b.x+event.clientX-start.x,y:start.b.y+event.clientY-start.y}));else if(mode==='resize')setBounds(fitSimulation({...start.b,w:start.b.w+event.clientX-start.x,h:start.b.h+event.clientY-start.y}));else setSplit(Math.max(35,Math.min(76,start.split+(event.clientX-start.x)/(root.current?.clientWidth||1000)*100)));};
  const done=()=>{target.removeEventListener('pointermove',move);target.removeEventListener('pointerup',done);target.removeEventListener('pointercancel',done);};target.addEventListener('pointermove',move);target.addEventListener('pointerup',done);target.addEventListener('pointercancel',done);
 }
 function blockPaste(event:any){if(!blockClipboard)return;event.preventDefault();setNotice('النسخ واللصق والإفلات غير متاحين في هذا الاختبار.');}
 async function copyOutput(){if(blockClipboard){setNotice('النسخ غير متاح في هذا الاختبار.');return;}const sel=getSelection()?.toString();const text=sel||transcript.map((t:any)=>(t.input?t.prompt+' '+t.input+'\n':'')+t.output).join('\n');try{if(!navigator.clipboard)throw new Error();await navigator.clipboard.writeText(text);setNotice(sel?'نُسخ النص المحدد.':'نُسخت مخرجات الطرفية.');}catch{setNotice('تعذر النسخ التلقائي في هذا المتصفح. حدّد النص الظاهر ثم استخدم نسخ.');}}
 async function pasteIntoInput(){if(blockClipboard){setNotice('اللصق غير متاح في هذا الاختبار.');return;}try{if(!navigator.clipboard)throw new Error();const text=terminalDraft(await navigator.clipboard.readText());setInput(prev=>terminalDraft(prev+text));command.current?.focus();}catch{setNotice('تعذر اللصق التلقائي؛ استخدم Ctrl+V داخل سطر الأوامر.');}}
 function focusTrap(event:React.KeyboardEvent){if(minimized)return;if(blockClipboard&&pasteKey(event)){blockPaste(event);return;}if(event.key==='Escape'){event.stopPropagation();if(showAi)setShowAi(false);else if(confirming)setConfirming(false);else closeRef.current();return;}if(event.key==='Tab'&&event.target!==command.current){const nodes=root.current?.querySelectorAll<HTMLElement>('button:not(:disabled),input:not(:disabled),textarea:not(:disabled),select:not(:disabled),[tabindex="0"]');if(!nodes?.length)return;const first=nodes[0],last=nodes[nodes.length-1];if(event.shiftKey&&document.activeElement===first){event.preventDefault();last.focus();}else if(!event.shiftKey&&document.activeElement===last){event.preventDefault();first.focus();}}}
 /* 17.4.60 — سجل الطرفية: آخر 100 سطر فقط في الـDOM.
    الخادم يحتفظ بالسجل كاملًا (للأرشيف والتسليم)؛ نحن نحدّ العرض لمنع تضخّم العقد.
    القص من الأقدم، وعدد الاقتصاص معلوم للمستخدم في التذييل (ليس إخفاءً صامتًا). */
 const TERMINAL_LIMIT = 100;
 const rawTranscript:any[]=value.transcript||[];
 const transcript=rawTranscript.length>TERMINAL_LIMIT?rawTranscript.slice(-TERMINAL_LIMIT):rawTranscript;
 const trimmed=rawTranscript.length-transcript.length;
 const history=(value.transcript||[]).filter((t:any)=>t.input).map((t:any)=>t.input);
 async function send(){
  const raw=input.trim();if(!raw||!inputGate.enabled)return;
  const edMatch=/^(nano|vi|vim|notepad|edit)(?:\s+(.+))?$/i.exec(raw);
  if(edMatch&&!isCode&&(e.engine==='Linux'||e.engine==='Windows')){
   const target=(edMatch[2]||'').trim().replace(/^["']|["']$/g,'');
   if(!target){setNotice(`اكتب اسم الملف بعد ${edMatch[1]}، مثال: ${edMatch[1]} notes.txt`);return;}
   const res=await perform('ReadFile',{input:target,fields:{editor:/^vi/i.test(edMatch[1])?'vim':'nano'}});
   if(res?.editorFile){setEditorFile(res.editorFile);setInput('');historyState.current=emptyTerminalHistory();}
   return;
  }
  const result=await perform('Command',{input});if(result){setInput('');historyState.current=emptyTerminalHistory();command.current?.focus();}
 }
 async function saveEditorFile(path:string,content:string):Promise<boolean>{
  const res=await perform('WriteFile',{fields:{path,content}});
  return !!res;
 }
 async function saveCode(){if(isCode&&code.length>0){const before=code;setCodeDirty(false);const next=await perform('Fields',{fields:{code}});if(next&&next.code!==undefined)setCode(next.code);else setCode(before);}}
 async function verifyWork(){if(busy||!inputGate.enabled)return;if(isCode){setCodeDirty(false);await perform('Verify',{fields:{code}});}else await perform('Verify');}
 async function submitCode(){if(isCode){setCodeDirty(false);await perform('Submit',{fields:{code},flag});}else setConfirming(true);}
 const simFamily=simFamilyOf(e.engine);
 const resolvedTheme=resolveSimAppearance(e.appearance,theme,simFamily==='code'?'code':'terminal');
 const goalsTotal=value.goals.length;
 const goalsDone=value.goals.filter((g:any)=>g.complete).length;
 const goalsPercent=goalsTotal>0?Math.round((goalsDone/goalsTotal)*100):0;
 const needsLegacyFlagField=!closed&&e.engine==='Custom'&&value.goals.some((g:any)=>g.flag);
 const cmp=liveCompare??value.codeComparison;
 const isCompareOnly=!!value.activity?.compareOnly;
 const liveGoalsDone=value.goals.filter((g:any)=>g.complete||(isCompareOnly&&g.kind==='CodeMatches'&&!!cmp?.accepted)).length;
 const passThreshold=Number(cmp?.passThreshold??value.passThreshold??value.activity?.passPercentage??100);
 const requiredPercent=isCompareOnly&&cmp?Number(cmp.similarityPercent):Number(value.requiredPercent??goalsPercent);
 const requireCompletion=!!value.requireCompletion;
 const canSubmit=value.canSubmit!==false||(isCompareOnly&&!!cmp?.accepted);
 const canAskAi=!closed&&(value.preview?(!!value.activity?.assistantEnabled||!!value.assistantPreviewAvailable):!!value.activity?.assistantEnabled);
 const aiPreviewBadge=value.preview?(value.activity?.assistantEnabled?'معاينة المؤلف · مُفعّل للطلاب':'معاينة المؤلف · مُعطّل للطلاب حاليًا'):'من الملف المرفق فقط';
 async function askAi(ev:React.FormEvent){
  ev.preventDefault();
  const q=aiQuestion.trim();
  if(aiBusy||!canAskAi||locked||q.length<2)return;
  aiAbort.current?.abort();
  const controller=new AbortController();
  aiAbort.current=controller;
  setAiBusy(true);setAiError('');
  try{
   const answer=await api(`/simulations/sessions/${current.current.id}/assistant`,'POST',{question:q},{signal:controller.signal,timeoutMs:9500});
   if(!controller.signal.aborted){setAiHistory(old=>[...old.slice(-11),{question:q,...answer}]);setAiQuestion('');}
  }catch(err){if(!controller.signal.aborted)setAiError((err as Error).message||'تعذر البحث في ملف المرجع.');}
  finally{if(!controller.signal.aborted)setAiBusy(false);}
 }
 const layout=max?{left:8,top:8,width:'calc(100vw - 16px)',height:'calc(100dvh - 16px)'}:{left:bounds.x,top:bounds.y,width:bounds.w,height:bounds.h};
 return createPortal(<div className={'sim-overlay '+resolvedTheme.tone+(minimized?' is-minimized':'')} data-sim-theme={resolvedTheme.themeId} style={resolvedTheme.style}>
  <div ref={root} className={'sim-window accent-'+e.accent+' is-family-'+simFamily+(max?' is-max':'')+(minimized?' is-minimized':'')+(!minimized&&canAskAi?' has-ai-fab':'')} data-simulation-workspace data-sim-family={simFamily} role={minimized?'region':'dialog'} aria-modal={!minimized} aria-label={app.name+' — المحاكي'} style={layout} onKeyDown={focusTrap} onPaste={blockPaste} onCopy={blockPaste} onCut={blockPaste} onDrop={blockPaste} onDragOver={event=>{if(blockClipboard)event.preventDefault()}} onBeforeInput={event=>{if(['insertFromPaste','insertFromDrop'].includes((event.nativeEvent as InputEvent).inputType))blockPaste(event);}}>
   {closingUi&&<div className="sim-closing-overlay" role="status" aria-live="assertive" data-closing-overlay>
    <div className="sim-closing-card">
     <div className="sim-closing-logo"><Terminal size={28}/><LoaderCircle size={48} className="sim-spin sim-closing-ring"/></div>
     <h3>جارٍ الانتظار وحفظ الجلسة…</h3>
     <p>يُحفظ وقتك وحالتك بأمان على الخادم قبل الإغلاق.</p>
     <span className="sim-closing-timer" dir="ltr">{waitLeft??Math.ceil(SIM_DEADLINE_MS/1000)}s</span>
    </div>
   </div>}
   <header className="sim-window-bar" onPointerDown={event=>drag(event,'move')}><div className="sim-window-brand"><span className="sim-brand-icon"><Terminal size={18}/></span><div><b>{e.name}</b><small>{minimized?'مصغّر · المؤقت مستمر':value.preview?'AUTHOR PREVIEW · لا درجات':simFamily==='code'?`CODE SIMULATOR (${CODE_EXT})`:`TERMINAL LAB (${TERMINAL_EXT})`} · {e.version}</small></div></div><div className={'sim-time '+(seconds<=60?'is-urgent':'')} role="timer" aria-label={'الوقت المتبقي '+clockText(seconds)}><Clock3 size={16}/><bdi>{clockText(seconds)}</bdi></div><div className="sim-window-actions"><button type="button" data-restore-simulation={minimized||undefined} title={minimized?'استعادة المحاكي':'تصغير المحاكي'} aria-label={minimized?'استعادة المحاكي':'تصغير المحاكي'} onClick={()=>setMinimized(!minimized)}>{minimized?<Maximize2 size={17}/>:<Minus size={17}/>}</button><button type="button" title={max?'استعادة الحجم':'تكبير مساحة العمل'} aria-label={max?'استعادة الحجم':'تكبير مساحة العمل'} onClick={()=>{setMinimized(false);setMax(!max);}}>{max?<Minimize2 size={17}/>:<Maximize2 size={17}/>}</button><button type="button" aria-label={closingUi?'جارٍ الإغلاق…':'إغلاق المحاكي'} title={closingUi?'جارٍ حفظ الجلسة وإغلاق المحاكي…':'إغلاق المحاكي'} disabled={busy||closingUi} onClick={close}>{closingUi?<LoaderCircle size={18} className="sim-spin"/>:<X size={20}/>}</button></div></header>
   <div className="sim-session-strip"><span><i className={error?'offline':closed?'closed':''}/>{error?'تعذر مزامنة الحالة':closed?'الجلسة مغلقة':'حالة محفوظة على الخادم'}</span><span>{clockNames[value.activity.clockPolicy]} · محاولة {value.number}</span><span><Copy size={12}/> {blockClipboard?'النسخ واللصق ممنوعان':'النسخ واللصق متاحان'}</span></div>
   <nav className="sim-mobile-tabs"><button className={mobileTab==='workspace'?'active':''} onClick={()=>setMobileTab('workspace')}>التطبيق</button><button className={mobileTab==='instructions'?'active':''} onClick={()=>setMobileTab('instructions')}>الشرح والأهداف</button></nav>
   <div className={'sim-split mobile-'+mobileTab} style={{gridTemplateColumns:`minmax(0,${split}fr) 8px minmax(0,${100-split}fr)`}}>
    <section className="sim-workspace-pane" aria-label="مساحة المحاكاة">
     {!isCode&&<div className="sim-tool-tabs"><button className={tab==='terminal'?'active':''} onClick={()=>setTab('terminal')}><Terminal size={14}/> الطرفية</button>{(e.view==='FilesAndTerminal'||e.engine==='Windows')&&<button className={tab==='files'?'active':''} onClick={()=>setTab('files')}><Folder size={14}/> الملفات</button>}{(e.view==='TopologyAndTerminal'||e.engine==='Router')&&<button className={tab==='network'?'active':''} onClick={()=>setTab('network')}><Network size={14}/> الشبكة</button>}<button className="sim-copy" type="button" title="نسخ المحدد أو المخرجات" aria-label="نسخ المخرجات" disabled={blockClipboard} onClick={copyOutput}><Copy size={14}/></button><button type="button" title="لصق في سطر الأوامر" aria-label="لصق في سطر الأوامر" disabled={blockClipboard||!inputGate.enabled} onClick={pasteIntoInput}><ClipboardPaste size={14}/></button></div>}
     {isCode?<div className="sim-code-pane" data-code-editor>
      <div className="sim-code-head"><span className="sim-kicker">{app.language==='python'?'PYTHON':'C++'} · {value.activity?.compareOnly?'TEXT MATCH GRADING':'WRITE THE FULL PROGRAM'}</span><span className="sim-code-lang">{app.language==='python'?'Python 3':'C++17'}</span></div>
      {cmp&&<div className={'sim-compare-banner '+(cmp.accepted?'is-pass':'is-pending')} data-code-comparison role="status" aria-live="polite">
       <div className="sim-compare-stats">
        <strong>نسبة التطابق: <span dir="ltr">{cmp.similarityPercent}%</span></strong>
        <span>المطلوب: <b dir="ltr">{cmp.passThreshold}%</b></span>
        <span className={'sim-compare-delta '+(cmp.accepted?'ok':'wait')}>
         {cmp.accepted?`تجاوزت المطلوب بـ +${cmp.deltaPercent}%`:`متبقٍ ${Math.abs(cmp.deltaPercent)}% للنجاح`}
        </span>
        {cmp.referenceLength>0&&<small dir="ltr">أخطاء المحارف: {cmp.differingChars} / {cmp.referenceLength}</small>}
        {comparing&&<small className="sim-compare-live">جارٍ التحديث…</small>}
       </div>
       <div className="sim-compare-track-wrap" dir="ltr">
        <span className="sim-compare-bound">0%</span>
        <div className="sim-compare-track" aria-label="مقياس نسبة التطابق مقارنة بعتبة النجاح">
         <i style={{width:Math.min(100,Math.max(0,Number(cmp.similarityPercent)))+'%'}}/>
         <b style={{left:`${Math.min(99.2,Math.max(0.8,Number(cmp.passThreshold)))}%`}} title={`عتبة النجاح ${cmp.passThreshold}%`}>
          <span>{cmp.passThreshold}%</span>
         </b>
        </div>
        <span className="sim-compare-bound">100%</span>
       </div>
       {Array.isArray(cmp.differingLines)&&cmp.differingLines.length>0&&<small className="sim-compare-lines">أسطر مختلفة: <code dir="ltr">{cmp.differingLines.slice(0,12).join(', ')}{cmp.additionalDifferences||cmp.differingLines.length>12?'…':''}</code></small>}
      </div>}
      <textarea className="sim-code-editor" dir="ltr" aria-label="محرّر الكود البرمجي" spellCheck={false} value={code} disabled={!inputGate.enabled} placeholder="اكتب البرنامج الكامل هنا…" onChange={event=>{setCode(event.target.value);setCodeDirty(true);}} onKeyDown={event=>{if(event.key==='Tab'&&!event.shiftKey&&!busy){event.preventDefault();const el=event.currentTarget;const s=el.selectionStart,en=el.selectionEnd;const next=code.slice(0,s)+'  '+code.slice(en);setCode(next);setCodeDirty(true);requestAnimationFrame(()=>el.selectionStart=el.selectionEnd=s+2);}}}/>
      <div className="sim-code-actions"><button type="button" disabled={busy||!inputGate.enabled||!codeDirty} onClick={saveCode}>حفظ الكود على الخادم</button><button type="button" className="primary" disabled={busy||!inputGate.enabled} onClick={verifyWork}>{value.activity?.compareOnly?'فحص نسبة التطابق':'تشغيل وتحقق من الحالات'}</button><span className="sim-code-hint">{codeDirty?'لديك تعديلات غير محفوظة':'الكود محفوظ على الخادم'} · {code.length} محرف</span></div>
      {value.codeResult&&<CodeResultView result={value.codeResult}/>}
     </div>:tab==='network'?<div className="sim-topology"><span className="sim-kicker">VIRTUAL IPv4 TOPOLOGY</span><svg viewBox="0 0 560 270" role="img" aria-label="مخطط الأجهزة والروابط الافتراضية">{value.links.map((l:any,i:number)=>{const ai=value.devices.findIndex((d:any)=>d.name===l.from),bi=value.devices.findIndex((d:any)=>d.name===l.to);return <line key={i} x1={60+(ai%4)*145} y1={65+Math.floor(ai/4)*100} x2={60+(bi%4)*145} y2={65+Math.floor(bi/4)*100}/>;})}{value.devices.map((d:any,i:number)=><g key={d.name} transform={`translate(${60+(i%4)*145},${65+Math.floor(i/4)*100})`}><rect x={-37} y={-23} rx={12} width={74} height={46}/><text textAnchor="middle" y={5}>{d.name}</text><text className="sim-svg-label" textAnchor="middle" y={44}>{d.interfaces.filter((p:any)=>p.up).length} UP</text></g>)}</svg><p>شبكة افتراضية تعليمية. ping يحاكي الاتصال المباشر بين واجهتين مرتبطتين وفي الشبكة نفسها؛ ليست محاكاة بروتوكولات كاملة.</p><button onClick={()=>setTab('terminal')}>العودة إلى طرفية الإعداد</button></div>:tab==='files'?<div className="sim-file-explorer"><div className="sim-explorer-address"><button disabled={locked||busy} aria-label="المجلد الأب" onClick={()=>perform('Command',{input:'cd ..'})}><ArrowUp size={15}/></button><bdi>{value.cwd}</bdi></div><div className="sim-file-list">{value.files.map((f:any)=><button key={f.path} disabled={locked||busy} onClick={async()=>{await perform('Command',{input:(f.directory?'cd ':'type ')+JSON.stringify(f.path)});if(!f.directory)setTab('terminal');}}>{f.directory?<Folder size={27}/>:<FileText size={27}/>}<span>{f.name}</span><small>{f.directory?'مجلد':f.bytes+' حرف'}</small></button>)}</div><p>مستكشف ملفات افتراضي. افتح الملف لعرض محتواه في الطرفية؛ لا وصول إلى ملفات جهازك.</p></div>:<>
      {e.engine==='Router'&&<div className="sim-device-select"><label>الجهاز النشط <select aria-label="الجهاز النشط" disabled={locked||busy} value={value.device} onChange={event=>perform('Device',{input:event.target.value})}>{value.devices.map((d:any)=><option key={d.name}>{d.name}</option>)}</select></label><span>CLI · engine 1</span></div>}
      {editorFile?<TerminalFileEditor file={editorFile} busy={busy} onSave={saveEditorFile} onClose={()=>{setEditorFile(null);requestAnimationFrame(()=>command.current?.focus());}}/>:<div className="sim-terminal-shell" data-terminal-shell>
       <div className="sim-terminal-titlebar" aria-hidden="true"><Terminal size={13}/><span className="sim-terminal-title">{terminalWindowTitle(e.engine,e.name)}</span><span className="sim-terminal-decoration" title="للمظهر فقط؛ التحكم الفعلي من شريط مساحة العمل"><span data-terminal-decoration="minimize"><Minus size={13}/></span><span data-terminal-decoration="close"><X size={14}/></span></span></div>
       <div ref={terminal} className="sim-terminal" dir="ltr" tabIndex={0} aria-label="الطرفية التفاعلية ومخرجاتها القابلة للنسخ" onScroll={event=>{const node=event.currentTarget;followOutput.current=node.scrollHeight-node.clientHeight-node.scrollTop<32;}} onClick={event=>{if(!getSelection()?.toString()&&!(event.target as HTMLElement).closest('textarea,button,a,select'))command.current?.focus({preventScroll:true});}}>
        {value.activity?.board&&<div className="sim-status-gate">
          <div className="sim-status-gate__row">
            <span className="sim-status-gate__chip is-live">{value.activity.board.board==="esp32"?"ESP32":"ARDUINO"}</span>
            <span className="sim-status-gate__label">
              {value.earned||0} من {value.activity.board.unlockPoints||0} نقطة
              <small>{value.unlocked?'العتبة مكتملة — الفلاغ متاح':'تُحسب كل خطوة صحيحة مرة واحدة'}</small>
            </span>
            <span className={'sim-status-gate__state'+(value.unlocked?' is-open':'')}>{value.unlocked?'مفتوح':'مقفل'}</span>
          </div>
          {(value.activity.board.components||[]).length>0&&<div className="sim-status-gate__row">
            <span className="sim-status-gate__chip">PINS</span>
            <span className="sim-status-gate__label">حالة المنافذ الافتراضية
              <small>{(value.activity.board.components||[]).map((c:any)=>{const live=(value.components||[]).find((x:any)=>x.pin===c.pin);return 'D'+c.pin+' '+(live?.value||'LOW')}).join(' · ')}</small>
            </span>
          </div>}
          {(value.activity.board.serialFlags||[]).map((f:any)=><div className="sim-status-gate__row" key={f.key}>
            <span className="sim-status-gate__chip">{f.key}</span>
            <span className="sim-status-gate__label">{f.title}
              <small>{value.unlocked?<>اكتب <code>{f.command}</code> في الطرفية ثم سلّم ما يظهر</>:'يتطلب بلوغ العتبة أولاً'}</small>
            </span>
            {value.serialOut&&value.unlocked&&<code className="sim-status-gate__value" dir="ltr">{value.serialOut}</code>}
          </div>)}
        </div>}
        {trimmed>0&&<div className="sim-terminal-trim" role="status">تم اقتصاص {trimmed} سطرًا أقدم من العرض — السجل الكامل محفوظ على الخادم.</div>}{transcript.map((t:any,i:number)=><div className="sim-terminal-entry" key={i}>{t.input&&<div className="sim-terminal-command"><span>{t.prompt}</span> {t.input}</div>}{t.output&&<pre>{t.output}</pre>}</div>)}
        <form className="sim-command-line" dir="ltr" onSubmit={event=>{event.preventDefault();send();}} aria-label="سطر أوامر الطرفية">
         <div className="sim-command-edit"><label ref={prompt} htmlFor={'sim-command-'+value.id}>{value.prompt}</label><textarea ref={command} id={'sim-command-'+value.id} aria-label="أمر المحاكاة" aria-describedby={'sim-command-help-'+value.id} rows={1} value={input} disabled={!inputGate.enabled} aria-busy={busy} title={inputGate.reason||undefined} maxLength={2000} autoComplete="off" autoCorrect="off" autoCapitalize="none" spellCheck={false} enterKeyHint="send" onScroll={showPrompt} onChange={event=>{setInput(terminalDraft(event.target.value));historyState.current=emptyTerminalHistory();}} onKeyDown={event=>{
          if(terminalEnter(event.nativeEvent)){event.preventDefault();send();return;}
          if(event.nativeEvent.isComposing||event.nativeEvent.keyCode===229)return;
          if(event.key==='ArrowUp'||event.key==='ArrowDown'){event.preventDefault();if(busy)return;const next=moveTerminalHistory(history,historyState.current,event.key==='ArrowUp'?'previous':'next',input);historyState.current=next.state;setInput(next.value);requestAnimationFrame(()=>command.current?.setSelectionRange(next.value.length,next.value.length));}
          if(event.key==='Tab'&&!event.shiftKey&&!busy){const nextCmd=completeTerminalCommand(input,e.commands||[]);const next=nextCmd!==input?nextCmd:completeTerminalPath(input,value.allPaths||value.files||[],value.cwd||'/');if(next!==input){event.preventDefault();setInput(next);historyState.current=emptyTerminalHistory();}}
          if((event.ctrlKey||event.metaKey)&&event.key.toLowerCase()==='c'&&!getSelection()?.toString()&&event.currentTarget.selectionStart===event.currentTarget.selectionEnd){event.preventDefault();if(!busy){setInput('');historyState.current=emptyTerminalHistory();}}
         }}/></div><button type="submit" disabled={!inputGate.enabled||!input.trim()} title={inputGate.reason||'تنفيذ الأمر · Enter'} aria-label="تنفيذ الأمر">{busy?<LoaderCircle size={14} className="sim-spin"/>:<ChevronLeft size={17}/>}</button>
        </form><span id={'sim-command-help-'+value.id} className="sim-visually-hidden">اكتب هنا داخل الطرفية. Enter للتنفيذ، والسهمان أعلى وأسفل لسجل الأوامر، وTab لإكمال الأوامر أو المسارات. المحررات التفاعلية: nano / vi / vim. {blockClipboard?'النسخ واللصق غير متاحين أثناء الاختبار.':'النسخ واللصق متاحان.'}</span><div ref={end}/>
       </div>
      </div>}
     </>}
    </section>
    <div className="sim-divider" role="separator" aria-orientation="vertical" aria-label="تغيير مساحة الشرح والتطبيق" aria-valuenow={split} aria-valuemin={35} aria-valuemax={76} tabIndex={0} onPointerDown={event=>drag(event,'split')} onKeyDown={event=>{if(event.key==='ArrowRight'||event.key==='ArrowLeft'){event.preventDefault();setSplit(s=>Math.max(35,Math.min(76,s+(event.key==='ArrowRight'?2:-2))));}}}><span/></div>
    <aside className="sim-instructions" dir="rtl"><div className="sim-instructions-head"><span className={'sim-family-badge is-'+simFamily}>{simFamily==='code'?'برمجة · CODE':'ترمينال · TERMINAL'}</span><h2>{app.name}</h2><p>{engineNames[e.engine]} · محرك {e.engineVersion}</p></div><div className="sim-instructions-scroll">{value.reviewAllowed===false&&closed?<p className="notice">مراجعة التفاصيل غير متاحة لهذا الاختبار؛ نتيجتك معروضة أدناه.</p>:<><h3>المطلوب خطوة بخطوة</h3><InstructionSteps text={app.instructions}/><h3>قائمة المهام <span>{liveGoalsDone}/{goalsTotal} · {requiredPercent}%{passThreshold<100?` (النجاح ≥ ${passThreshold}%)`:''}</span></h3><div className="sim-tasks-progress" role="progressbar" aria-valuenow={requiredPercent} aria-valuemin={0} aria-valuemax={100}><i style={{width:Math.min(100,Math.max(0,requiredPercent))+'%'}}/></div><ul className="sim-objectives">{value.goals.map((goal:any)=>{const done=goal.complete||(isCompareOnly&&goal.kind==='CodeMatches'&&!!cmp?.accepted);return <li key={goal.id} className={done?'complete':''}><span className="sim-objective-box" aria-hidden="true">{done?<Check size={13}/>:null}</span><div>{goal.title}{goal.points>0&&<small className="sim-goal-points">{goal.points} نقطة</small>}</div></li>;})}</ul></>}{value.attempt&&<AssessmentGuard attempt={value.attempt} beforeLeave={async()=>{}} onState={monitoring=>setValue((v:any)=>({...v,attempt:{...v.attempt,monitoring}}))}/>}
      {needsLegacyFlagField&&<label className="sim-flag-field">فلاغ اللوحة / التحدي<input dir="ltr" aria-label="فلاغ المحاكاة" disabled={locked||busy} value={flag} maxLength={500} placeholder="rayat{...}" onChange={event=>setFlag(event.target.value)}/></label>}
      {!closed&&requireCompletion&&!canSubmit&&<div className="sim-notice sim-mandatory-notice" role="status"><strong>إجباري الإكمال:</strong> نسبتك الحالية <b>{requiredPercent}%</b> والمطلوب <b>{passThreshold}%</b> على الأقل قبل التسليم{value.attempt?' (يُسلَّم تلقائيًا عند انتهاء وقت الاختبار)':''}.</div>}
      {error&&<div className={'sim-error'+(stale?' is-timeout':'')} role="alert">{stale&&<strong className="sim-timeout-title">لم يُستلم رد الخادم — الحالة غير معلومة</strong>}<p>{error}</p><button disabled={busy} onClick={refreshState}>تحديث حالة الجلسة</button><small>إذا انتهت مهلة الاتصال، أغلق العرض وأعد الفتح لاستئناف نفس الرصيد؛ لا تعِد إرسال أمر غير مؤكد.</small><button disabled={busy} onClick={()=>{closing.current=true;onClose(current.current);}}>إغلاق العرض دون افتراض حفظ</button></div>}
      {notice&&<p className="sim-notice" role="status">{notice}<button aria-label="إخفاء الملاحظة" onClick={()=>setNotice('')}>×</button></p>}
      {closed||seconds<=0?(()=>{
       const isExam=!!value.attempt;
       const isExpired=value.status==='Expired'||seconds<=0&&value.status!=='Submitted';
       const finalPct=Number(value.percentage??requiredPercent??0);
       const statusTone=value.passed?'passed':(!isExam&&!value.preview&&closed?'submitted':'pending');
       const statusTitle=isExpired
        ?'انتهى الوقت المسموح لك'
        :value.preview
         ?'انتهت معاينة التسليم'
         :isExam
          ?(value.passed?'ناجح — تم اجتياز الاختبار العملي':'لم تتحقق نسبة النجاح المطلوبة')
          :(value.passed?'تم التسليم والنجاح بنجاح':'تم التسليم واعتماد المشاركة');
       const closeLabel=value.preview?'إغلاق المعاينة':isExam?'إغلاق والعودة للمختبر':'تم التسليم · متابعة اللاب';
       return <div className={'sim-closed-result '+statusTone} data-sim-result-card role="status">
        <div className="sim-result-head">
         <span className="sim-result-icon"><ShieldCheck size={22}/></span>
         <div>
          <h3>{statusTitle}</h3>
          <span className="sim-result-mode">{value.preview?'معاينة المؤلف · لا تُحتسب درجات':isExam?'اختبار عملي · يُشترط التحقق من الإكمال':'وضع التعلم · يُعتمد الإنجاز عند الخروج'}</span>
         </div>
        </div>
        {closed?<div className="sim-result-score">
         <div className="sim-result-score-num" dir="ltr">{finalPct}%</div>
         <div className="sim-result-bar-wrap" dir="ltr">
          <div className="sim-result-bar">
           <i style={{width:Math.min(100,Math.max(0,finalPct))+'%'}}/>
           <b style={{left:`${Math.min(99,Math.max(1,passThreshold))}%`}}/>
          </div>
         </div>
         <div className="sim-result-metrics">
          <span><b>الأهداف</b> {liveGoalsDone}/{goalsTotal}</span>
          <span><b>المطلوب للنجاح</b> <bdi dir="ltr">{passThreshold}%</bdi></span>
          <span><b>الحالة</b> {value.passed?'ناجح':(!isExam&&!value.preview?'تم التسليم':'غير مجتاز')}</span>
         </div>
        </div>:<p className="sim-result-syncing">جارٍ تثبيت النتيجة النهائية من الخادم…</p>}
        {closed&&value.rewardFlag&&<div className="sim-reward"><strong>فلاغ النجاح الخاص بك</strong><code dir="ltr">{value.rewardFlag}</code><small>احتفظ به؛ هذا الفلاغ مرتبط بمحاولتك.</small></div>}
        {closed&&<button type="button" className="sim-result-close primary" onClick={()=>{closing.current=true;onClose(current.current);}}><Check size={16}/> {closeLabel}</button>}
        <p className="sim-result-footnote">{isExam&&!value.passed?'لم تُسجَّل المرحلة كمكتملة؛ يمكنك مراجعة نتيجتك وإعادة المحاولة وفق سياسة الاختبار.':'إعادة الفتح لا تعيد الوقت أو تمحو المحاولة؛ آخر نتيجة موثقة محفوظة على الخادم.'}</p>
       </div>;
      })():<>
       {confirming?<div className="sim-submit-confirm"><h3>تأكيد التسليم النهائي</h3><p>سيُغلق التطبيق وتُفحص حالته على الخادم. لا يمكن استبدال هذا التسليم؛ أي محاولة أخرى تخضع للسياسة المحددة.</p><div><button disabled={busy||locked||!canSubmit} className="primary" onClick={async()=>{await(isCode?submitCode():perform('Submit',{flag}));}}>تأكيد التسليم</button><button disabled={busy} onClick={()=>setConfirming(false)}>مراجعة عملي</button></div></div>:<button className="sim-submit primary" disabled={locked||busy||!canSubmit} title={!canSubmit?`إجباري الإكمال: حقّق ${passThreshold}% أولًا`:undefined} onClick={()=>setConfirming(true)}><ShieldCheck size={17}/> {canSubmit?'فحص وتسليم التطبيق':`التسليم مقفل (${requiredPercent}% / ${passThreshold}%)`}</button>}
       {value.activity.allowReset&&<button className="sim-reset" disabled={busy||locked} onClick={()=>{if(confirm('إعادة الملفات والإعدادات إلى البداية؟ سيبقى الوقت المستهلك والمحاولة كما هما.'))perform('Reset');}}><RotateCcw size={13}/> إعادة ضبط البيئة دون إعادة الوقت</button>}
      </>}
     </div><footer className="sim-instructions-footer"><ShieldCheck size={14}/> محاكاة معزولة · لا نظام تشغيل حقيقي</footer></aside>
   </div>
   <footer className="sim-window-footer"><span><Move size={12}/> اسحب الشريط العلوي للتحريك <b>·</b> الفاصل لتوزيع المساحة</span><span>{e.engine} / {e.engineVersion} <b>·</b> {value.preview?'PREVIEW':'SERVER VERIFIED'}</span></footer>
   {!minimized&&canAskAi&&<button type="button" className={'sim-ai-fab'+(showAi?' is-open':'')+(value.preview&&!value.activity?.assistantEnabled?' is-preview':' is-live')} data-sim-ai-toggle aria-expanded={showAi} aria-label="اسأل الذكاء الاصطناعي من ملف المرجع" title={showAi?'إغلاق المساعد الذكي':'اسأل الذكاء الاصطناعي'} onClick={()=>setShowAi(v=>!v)}>
    <span className="sim-ai-fab-ring" aria-hidden="true"/>
    <span className="sim-ai-fab-icon">{showAi?<X size={21}/>:<Bot size={22}/>}</span>
    <span className="sim-ai-fab-dot" aria-hidden="true"/>
    <span className="sim-ai-fab-label" aria-hidden="true">{showAi?'إغلاق':'المساعد الذكي'}</span>
   </button>}
   {!minimized&&canAskAi&&showAi&&<aside className="sim-ai-drawer" dir="rtl" data-sim-ai-panel aria-label="مساعد الذكاء الاصطناعي المربوط بملف المحاكي" onKeyDown={ev=>{if(ev.key==='Escape'){ev.stopPropagation();setShowAi(false);}}}>
    <header className="sim-ai-drawer-head">
     <div><Bot size={18}/><strong>مساعد الذكاء الاصطناعي</strong><span className="sim-ai-badge">{aiPreviewBadge}</span></div>
     <button type="button" aria-label="إغلاق مساعد الذكاء الاصطناعي" onClick={()=>setShowAi(false)}><X size={16}/></button>
    </header>
    <div className="sim-ai-drawer-body" role="log" aria-live="polite">
     {!aiHistory.length&&<div className="sim-ai-welcome">
      <BookOpen size={24}/>
      <strong>اسألني عن محتوى هذا المحاكي</strong>
      <p>أبحث في الملف المرجعي الذي أرفقه الأستاذ وأعرض لك مقتطفات موثقة بأرقام الصفحات.</p>
      <div className="sim-ai-chips">
       {['اشرح الخطوة المطلوبة','أين ورد هذا الأمر؟','ما الفكرة الأساسية؟'].map(chip=><button key={chip} type="button" onClick={()=>setAiQuestion(chip)}>{chip}</button>)}
      </div>
     </div>}
     {aiHistory.map((h,i)=><article className="sim-ai-exchange" key={i}>
      <div className="sim-ai-q" dir="auto">{h.question}</div>
      <div className={'sim-ai-a'+(h.found===false?' is-empty':'')}>
       <p dir="auto">{h.answer}</p>
       {Array.isArray(h.sources)&&h.sources.map((s:any,j:number)=><details key={j} open={j===0}>
        <summary><FileText size={13}/>{s.document} <span>ص {s.page}</span></summary>
        <blockquote dir="auto">{s.text}</blockquote>
       </details>)}
      </div>
     </article>)}
     {aiBusy&&<div className="sim-ai-working" role="status"><LoaderCircle size={15} className="sim-spin"/> جارٍ البحث في ملف المرجع…</div>}
     {aiError&&<p className="sim-inline-error" role="alert">{aiError}</p>}
     <div ref={aiEnd}/>
    </div>
    <form className="sim-ai-compose" onSubmit={askAi}>
     <textarea rows={2} maxLength={500} dir="auto" aria-label="سؤالك لمساعد المحاكي" placeholder="اكتب سؤالك هنا… (Enter للإرسال)" disabled={aiBusy||locked} value={aiQuestion} onChange={ev=>setAiQuestion(ev.target.value)} onKeyDown={ev=>{if(ev.key==='Enter'&&!ev.shiftKey&&!ev.nativeEvent.isComposing){ev.preventDefault();ev.currentTarget.form?.requestSubmit();}}}/>
     <button type="submit" className="primary" disabled={aiBusy||locked||aiQuestion.trim().length<2}>{aiBusy?<LoaderCircle size={15} className="sim-spin"/>:<Send size={15}/>} إرسال</button>
    </form>
    <footer className="sim-ai-drawer-foot"><ShieldCheck size={12}/> يستند فقط إلى الملف المرفق · لا تتغير الدرجات ولا تُنفّذ أوامر</footer>
   </aside>}
   {!max&&<button type="button" className="sim-resize-grip" aria-label="تغيير حجم نافذة المحاكاة" title="اسحب لتغيير الحجم، أو استخدم الأسهم" onPointerDown={event=>drag(event,'resize')} onKeyDown={event=>{if(event.key.startsWith('Arrow')){event.preventDefault();setBounds(b=>fitSimulation({...b,w:b.w+(event.key==='ArrowRight'?24:event.key==='ArrowLeft'?-24:0),h:b.h+(event.key==='ArrowDown'?24:event.key==='ArrowUp'?-24:0)}));}}}><Grip size={15}/></button>}
  </div>
 </div>,document.body);
}
