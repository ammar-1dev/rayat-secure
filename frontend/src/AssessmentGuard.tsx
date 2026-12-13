import {useEffect,useRef} from 'react';
import {request} from './api';
import {LockKeyhole} from 'lucide-react';
import {assessmentHoldNotice} from './assessmentPresentation';
const trackedInDocument=new Set<string>();
export function AssessmentGuard({attempt,onState,beforeLeave}:{attempt:any,onState:(state:any)=>void,beforeLeave:()=>Promise<any>}){
 useEffect(()=>{if(!attempt?.monitoring?.blockClipboard||attempt.submittedAt||!attempt?.monitoring?.restricted)return;let last=0;const block=(event:ClipboardEvent)=>{event.preventDefault();event.stopPropagation();if(Date.now()-last>2000&&attempt.monitoring.restricted){last=Date.now();request('/assessment/attempts/'+attempt.id+'/observe',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({eventId:crypto.randomUUID(),kind:'Clipboard'})}).catch(()=>{});}};for(const name of ['copy','cut','paste'])document.addEventListener(name,block as EventListener,true);return()=>{for(const name of ['copy','cut','paste'])document.removeEventListener(name,block as EventListener,true)};},[attempt?.id,attempt?.submittedAt,attempt?.monitoring?.blockClipboard]);
 const current=useRef({attempt,onState,beforeLeave});current.current={attempt,onState,beforeLeave};const hidden=useRef(false);
 useEffect(()=>{if(!attempt?.monitoring?.restricted||attempt.submittedAt)return;let alive=true;let timer:ReturnType<typeof setTimeout>;
 /* 17.4.54 — إصلاح سباق: كل طلبobservation يحمل رقم دورانه؛ الردود القديمة تُسقط.
    بدون ذلك قد يصل ردّ Heartbeat سابق بعد Hidden فيطمس حالة الانتباه الأخيرة. */
 let seq=0,applied=0;
 const observe=async(kind:string,flush=false)=>{const my=++seq;try{if(flush)await current.current.beforeLeave().catch(()=>{});const r=await request('/assessment/attempts/'+attempt.id+'/observe',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({eventId:crypto.randomUUID(),kind}),keepalive:true});const m=await r.json();if(alive&&my>applied){applied=my;current.current.onState(m);}}catch{/* On reconnection the server detects a tracking gap; no time is added. */}};
 const beat=async()=>{await observe('Heartbeat');if(alive)timer=setTimeout(beat,15000)};beat();
 const visibility=()=>{if(document.hidden&&!hidden.current){hidden.current=true;observe('Hidden',true);}else if(!document.hidden){hidden.current=false;observe('Heartbeat');}};
 const leave=()=>{if(!hidden.current){hidden.current=true;observe('Hidden',true)}};
 if(!trackedInDocument.has(attempt.id)){trackedInDocument.add(attempt.id);if((performance.getEntriesByType('navigation')[0] as PerformanceNavigationTiming)?.type==='reload')observe('Reload');}
 document.addEventListener('visibilitychange',visibility);window.addEventListener('pagehide',leave);
 return()=>{alive=false;clearTimeout(timer);document.removeEventListener('visibilitychange',visibility);window.removeEventListener('pagehide',leave)};
 },[attempt?.id,attempt?.submittedAt,attempt?.monitoring?.restricted]);
 const m=attempt?.monitoring;if(!m)return null;const notice=assessmentHoldNotice(m);
 return notice?<div className={'assessment-hold'+(notice.denied?' is-denied':'')} role="alert"><LockKeyhole size={25} aria-hidden="true"/><div><h3>{notice.title}</h3><p>{notice.detail}</p></div></div>:m.warningCount>0?<small className="monitor-event-note">تنبيهات للمراجعة: <bdi>{m.warningCount}</bdi></small>:null;
}
export function ClipboardGuard({enabled,children,onBlocked}:{enabled:boolean,children:React.ReactNode,onBlocked?:()=>void}){const block=(e:React.ClipboardEvent)=>{if(enabled){e.preventDefault();onBlocked?.()}};return <div onCopy={block} onCut={block} onPaste={block}>{children}</div>}
