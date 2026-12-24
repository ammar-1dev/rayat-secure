import {useEffect,useLayoutEffect,useRef,useState} from 'react';
import {createPortal} from 'react-dom';
import {Bot,Clock3,Send,X} from 'lucide-react';
import {api} from './api';
import {lockBodyScroll,lockInert} from './interactionLocks';
import {externalFieldBatches} from './externalFieldBatches';
import {clockText,simulationClosed,standardSimulationBounds} from './simulation';
import {AssessmentGuard} from './AssessmentGuard';

type Field={id:string;maxLength:number};
type Save={revision:number;requestId:string;fields:Record<string,string>};
/** Experimental runtime: untrusted HTML is not isolated from its own field data.
 * Server-side Production lock remains mandatory. Never send reference content to the frame. */
export function ExternalSessionWorkspace({initial,onClose,onChange=()=>{}}:any){
 const [value,setValue]=useState<any>(initial),[bounds,setBounds]=useState(()=>standardSimulationBounds()),[ready,setReady]=useState(false),[status,setStatus]=useState('جارٍ تهيئة المحاكاة…'),[error,setError]=useState(''),[busy,setBusy]=useState(false),[showAssistant,setShowAssistant]=useState(false),[question,setQuestion]=useState(''),[answers,setAnswers]=useState<any[]>([]),[asking,setAsking]=useState(false),[askError,setAskError]=useState(''),[seconds,setSeconds]=useState(Math.ceil(initial.remainingSeconds));
 const frame=useRef<HTMLIFrameElement>(null),port=useRef<MessagePort|null>(null),channel=useRef(crypto.randomUUID()),loads=useRef(0),mounted=useRef(true),current=useRef<any>(initial),draft=useRef<Record<string,string>>({...initial.values}),pending=useRef<Save|null>(null),saving=useRef<Promise<boolean>|null>(null),timer=useRef<ReturnType<typeof setTimeout>|null>(null),answerAbort=useRef<AbortController|null>(null),count=useRef({second:0,n:0}),clock=useRef({seconds:initial.remainingSeconds,at:performance.now()}),action=useRef(false);
 const fields:Field[]=initial.document?.fields||[];
 const canAsk=!!value.external&&(value.preview?(!!value.activity?.assistantEnabled||!!value.assistantPreviewAvailable):!!value.activity?.assistantEnabled);
 const isClosed=simulationClosed(value.status),held=!!value.attempt?.monitoring?.held;
 const same=()=>fields.every(f=>draft.current[f.id]===current.current.values?.[f.id]);
 function accept(next:any){if(!mounted.current)return;current.current=next;setValue(next);clock.current={seconds:next.remainingSeconds,at:performance.now()};setSeconds(Math.ceil(next.remainingSeconds));if(simulationClosed(next.status)){port.current?.close();port.current=null;setReady(false);onChange();}}
 async function flush():Promise<boolean>{
  if(saving.current)return saving.current;
  const work=(async()=>{try{
   while(!same()||pending.current){
    if(simulationClosed(current.current.status)||current.current.attempt?.monitoring?.held)throw new Error('الجلسة مغلقة أو معلقة؛ تعذر حفظ التعديلات.');
    const changes=pending.current?.fields??externalFieldBatches(fields,current.current.values,draft.current)[0];if(!changes)break;
    const req=pending.current??{revision:current.current.revision,requestId:crypto.randomUUID(),fields:changes};pending.current=req;setStatus('جارٍ حفظ التعديلات…');
    const next=await api(`/simulations/sessions/${current.current.id}/actions`,'POST',{kind:'Fields',...req,input:'',flag:''});
    pending.current=null;accept(next);if(loads.current===1&&port.current&&!simulationClosed(next.status))port.current.postMessage({type:'rayat:result',token:channel.current,grade:next.grade});
   }
   if(mounted.current){setError('');setStatus(loads.current>1?'انتقل التصميم خارج المحاكاة؛ أغلق النافذة وأعد فتحها.':'التعديلات محفوظة');}return true;
  }catch(e){if(mounted.current){setError((e as Error).message||'تعذر تأكيد الحفظ.');setStatus('تعذر تأكيد الحفظ؛ أعد المحاولة قبل الإغلاق.');}return false;}})();
  saving.current=work;try{return await work;}finally{saving.current=null;}
 }
 const flushRef=useRef(flush);flushRef.current=flush;
 async function perform(kind:'Pause'|'Submit'|'Reset'){
  if(action.current||busy)return;action.current=true;setBusy(true);setError('');
  try{if(timer.current){clearTimeout(timer.current);timer.current=null;}if(!await flush())return;
   const next=simulationClosed(current.current.status)?current.current:await api(`/simulations/sessions/${current.current.id}/actions`,'POST',{kind,revision:current.current.revision,requestId:crypto.randomUUID(),input:'',flag:''});accept(next);
   if(kind==='Pause')onClose(next);else if(kind==='Reset'){draft.current={...next.values};setStatus('أعيد ضبط الحالة. أعد فتح المحاكاة لتحديث التصميم.');port.current?.close();port.current=null;setReady(false);}
  }catch(e){if(mounted.current)setError((e as Error).message||'تعذر تنفيذ الطلب.');}finally{action.current=false;if(mounted.current)setBusy(false);}
 }
 const performRef=useRef(perform);performRef.current=perform;
 async function ask(event:React.FormEvent){event.preventDefault();if(asking||question.trim().length<2||isClosed||held)return;const text=question.trim();const controller=new AbortController();answerAbort.current=controller;setAsking(true);setAskError('');try{const answer=await api(`/simulations/sessions/${current.current.id}/assistant`,'POST',{question:text},{signal:controller.signal,timeoutMs:9500});if(!controller.signal.aborted){setAnswers(old=>[...old.slice(-9),{question:text,...answer}]);setQuestion('');}}catch(e){if(!controller.signal.aborted)setAskError((e as Error).message||'تعذر البحث في المرجع.');}finally{if(!controller.signal.aborted)setAsking(false);}}
 useLayoutEffect(()=>{
  mounted.current=true;const release=lockBodyScroll(),releases=Array.from(document.querySelectorAll<HTMLElement>('.app')).map(lockInert);const resize=()=>setBounds(standardSimulationBounds());window.addEventListener('resize',resize);
  const receiveField=(event:MessageEvent)=>{if(loads.current!==1||!port.current||!event.data||typeof event.data!=='object'||event.data.token!==channel.current)return;if(event.data.type==='rayat:initialized'){setReady(true);setStatus('الجلسة متصلة');return;}if(event.data.type!=='rayat:field'||simulationClosed(current.current.status)||current.current.attempt?.monitoring?.held||action.current)return;
   const now=Math.floor(Date.now()/1000);if(count.current.second!==now)count.current={second:now,n:0};if(++count.current.n>30)return;const field=fields.find(f=>f.id===event.data.field),text=event.data.value;if(!field||typeof text!=='string'||text.length>field.maxLength||text.includes('\0')||draft.current[field.id]===text)return;draft.current={...draft.current,[field.id]:text};setStatus('تعديل بانتظار الحفظ…');if(timer.current)clearTimeout(timer.current);timer.current=setTimeout(()=>{timer.current=null;void flushRef.current();},700);
  };
  const receive=(event:MessageEvent)=>{if(loads.current!==1||port.current||event.source!==frame.current?.contentWindow||!event.data||event.data.type!=='rayat:ready'||event.data.token!==channel.current||event.ports.length!==1)return;const connected=event.ports[0];port.current=connected;connected.onmessage=receiveField;connected.start();connected.postMessage({type:'rayat:init',token:channel.current,values:{...draft.current},grade:current.current.grade});};window.addEventListener('message',receive);
  const heartbeat=setInterval(()=>{if(!mounted.current||action.current||saving.current||simulationClosed(current.current.status))return;api(`/simulations/sessions/${current.current.id}/actions`,'POST',{kind:'Heartbeat',requestId:crypto.randomUUID(),revision:current.current.revision,input:'',flag:''}).then(next=>{if(mounted.current&&next.revision>=current.current.revision)accept(next)}).catch(()=>{});},10000);
  const tick=setInterval(()=>setSeconds(Math.max(0,Math.ceil(clock.current.seconds-(performance.now()-clock.current.at)/1000))),1000);
  return()=>{mounted.current=false;answerAbort.current?.abort();if(timer.current)clearTimeout(timer.current);clearInterval(heartbeat);clearInterval(tick);window.removeEventListener('resize',resize);window.removeEventListener('message',receive);port.current?.close();port.current=null;release();releases.forEach(fn=>fn());};
 },[initial]);
 const policy="default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; img-src data: blob:; font-src data:; connect-src 'none'; media-src 'none'; frame-src 'none'; object-src 'none'; base-uri 'none'; form-action 'none'";
 const bridge=`<script>(function(){let t=${JSON.stringify(channel.current)},v={},g=null,p=null;window.rayatSimulation=Object.freeze({setField:function(k,x){if(p&&typeof k==='string'&&typeof x==='string'){v[k]=x;p.postMessage({type:'rayat:field',token:t,field:k,value:x})}},getValues:function(){return Object.assign({},v)},getResults:function(){return g?JSON.parse(JSON.stringify(g)):null}});addEventListener('message',function(e){if(e.source!==parent||e.data?.type!=='rayat:connect'||p)return;const c=new MessageChannel();p=c.port1;p.onmessage=function(e){if(!e.data||e.data.token!==t)return;if(e.data.type==='rayat:init'){v=Object.assign({},e.data.values);g=e.data.grade||null;document.dispatchEvent(new CustomEvent('rayat-ready',{detail:{values:Object.assign({},v),grade:g}}));p.postMessage({type:'rayat:initialized',token:t})}else if(e.data.type==='rayat:result'){g=e.data.grade||null;document.dispatchEvent(new CustomEvent('rayat-result',{detail:{grade:g}}))}};parent.postMessage({type:'rayat:ready',token:t},'*',[c.port2])})})()</script>`;
 const source=initial.document?'<!doctype html><meta http-equiv="Content-Security-Policy" content="'+policy+'"><meta name="referrer" content="no-referrer">'+bridge+initial.document.html:'';
 return createPortal(<div className="sim-overlay" dir="rtl"><div className="sim-window sim-external-design-window sim-external-session" role="dialog" aria-modal="true" aria-label={'محاكاة '+(initial.document?.name||initial.activity?.name||'خارجية')} style={{left:bounds.x,top:bounds.y,width:bounds.w,height:bounds.h}}>
  <header className="sim-window-bar"><div className="sim-window-brand"><b>{initial.document?.name||initial.activity?.name||'المحاكاة الخارجية'}</b><small>بيئة تطوير تجريبية · لا تستخدم بيانات حساسة</small></div><div className="sim-time" role="timer"><Clock3 size={16}/><bdi>{clockText(seconds)}</bdi></div><button type="button" aria-label="إغلاق المحاكاة" disabled={busy} onClick={()=>void perform('Pause')}><X size={18}/></button></header>
  <div className="sim-external-preview-warning">تصميم خارجي غير موثوق؛ لا تدخل بيانات حقيقية أو حساسة. التشغيل للطلاب في الإنتاج مقفل. <span role="status">{status}</span>{error&&<span role="alert"> {error} <button type="button" onClick={()=>void flush()}>إعادة محاولة الحفظ</button></span>}</div>
  {value.attempt&&<AssessmentGuard attempt={value.attempt} beforeLeave={async()=>{await flushRef.current();}} onState={monitoring=>setValue((old:any)=>{const next={...old,attempt:{...old.attempt,monitoring}};current.current=next;return next;})}/>}
  <div className="sim-external-session-body">
   {initial.document&&value.reviewAllowed!==false?<iframe ref={frame} title={'تصميم '+initial.document.name} sandbox="allow-scripts" inert={!ready||held||isClosed||busy} referrerPolicy="no-referrer" srcDoc={source} onLoad={()=>{if(++loads.current>1){port.current?.close();port.current=null;setReady(false);setStatus('انتقل التصميم خارج المحاكاة؛ أغلقها وأعد فتحها.');return;}frame.current?.contentWindow?.postMessage({type:'rayat:connect'},'*');}}/>:<div className="notice">{value.reviewAllowed===false?'تفاصيل المحاكاة غير متاحة للمراجعة.':'تفاصيل المحاكاة غير متاحة.'}</div>}
   {canAsk&&<aside className="sim-pdf-assistant"><button type="button" className="primary sim-pdf-toggle" aria-expanded={showAssistant} onClick={()=>setShowAssistant(x=>!x)}><Bot size={22}/>{showAssistant?'إخفاء مساعد المحاكاة':'إظهار مساعد المحاكاة'}</button>{showAssistant&&<section className="sim-pdf-panel" aria-label="مساعد مرجع المحاكاة"><h3>اسأل مرجع المحاكاة</h3><p>بحث محلي في PDF المعتمد؛ ليست إجابة مولّدة.</p><div role="log" aria-live="polite">{answers.map((a,i)=><article key={i}><strong dir="auto">{a.question}</strong><p dir="auto">{a.answer}</p>{a.sources?.map((s:any,j:number)=><blockquote key={j}><b>{s.document} · ص {s.page}</b><p dir="auto">{s.text}</p></blockquote>)}</article>)}</div>{askError&&<p role="alert">{askError}</p>}<form onSubmit={ask}><label htmlFor="sim-pdf-question">سؤالك</label><textarea id="sim-pdf-question" rows={3} maxLength={500} value={question} disabled={asking||isClosed||held} onChange={e=>setQuestion(e.target.value)}/><button type="submit" disabled={asking||isClosed||held||question.trim().length<2}><Send size={16}/>{asking?'جارٍ البحث…':'إرسال'}</button></form></section>}</aside>}
  </div>
  <footer className="sim-external-session-footer"><span>{isClosed?(value.passed?'اكتملت المحاكاة':'انتهت المحاكاة'):'الوقت مستمر أثناء فتح الجلسة'}</span>{!isClosed&&<><button type="button" disabled={busy||held||!value.activity?.allowReset} onClick={()=>void perform('Reset')}>إعادة الضبط</button><button type="button" className="primary" disabled={busy||held} onClick={()=>{if(confirm('تسليم المحاكاة الآن؟'))void perform('Submit')}}>تسليم المحاكاة</button></>}</footer>
 </div></div>,document.body);
}
