import {useLayoutEffect,useRef,useState} from 'react';
import {createPortal} from 'react-dom';
import {X} from 'lucide-react';
import {api} from './api';
import {lockBodyScroll,lockInert} from './interactionLocks';
import {standardSimulationBounds} from './simulation';
import {externalFieldBatches} from './externalFieldBatches';

type Field={id:string;maxLength:number};
type Grade={percentage:number;goals:{id:string;complete:boolean}[]};
type Preview={id:string;revision:number;document:{name:string;html:string;fields:Field[]};values:Record<string,string>;grade:Grade};
type Save={revision:number;requestId:string;changes:Record<string,string>};
// Author-only; token/source isolate the bridge from unrelated frames, not from
// malicious code inside the imported frame. Never pass reference answers or secrets.
export function ExternalDesignPreview({initial,onClose}:{initial:Preview;onClose:()=>void}){
 const [bounds,setBounds]=useState(()=>standardSimulationBounds()),[status,setStatus]=useState('جارٍ تهيئة المعاينة…'),[failed,setFailed]=useState(false),[ready,setReady]=useState(false);
 const frame=useRef<HTMLIFrameElement>(null),channel=useRef(crypto.randomUUID()),port=useRef<MessagePort|null>(null),frameLoads=useRef(0),current=useRef(initial),draft=useRef({...initial.values}),pending=useRef<Save|null>(null),saving=useRef(false),timer=useRef<ReturnType<typeof setTimeout>|null>(null),mounted=useRef(true),count=useRef({second:0,n:0});
 const same=(a:Record<string,string>,b:Record<string,string>)=>initial.document.fields.every(f=>a[f.id]===b[f.id]);
 const navigationWarning='انتقل التصميم خارج المعاينة؛ أعد فتحها لاستئناف الحفظ التجريبي.';
 const flush=useRef<()=>void>(()=>{});
 flush.current=()=>{
  if(saving.current)return;
  if(!pending.current&&same(draft.current,current.current.values)){setStatus(frameLoads.current>1?navigationWarning+' حُفظت التعديلات السابقة.':'البيانات التجريبية محفوظة');return;}
  const changes=externalFieldBatches(initial.document.fields,current.current.values,draft.current)[0];
  const request=pending.current??{revision:current.current.revision,requestId:crypto.randomUUID(),changes};pending.current=request;saving.current=true;setFailed(false);setStatus(frameLoads.current>1?navigationWarning+' جارٍ حفظ التعديلات السابقة…':'جارٍ حفظ البيانات التجريبية…');
  api<Preview>(`/simulations/external/previews/${initial.id}/save`,'POST',request).then(next=>{
   current.current=next;pending.current=null;if(!mounted.current)return;if(frameLoads.current<=1){port.current?.postMessage({type:'rayat:result',token:channel.current,grade:next.grade});setStatus('البيانات التجريبية محفوظة');}else setStatus(navigationWarning+(same(draft.current,next.values)?' حُفظت التعديلات السابقة.':' جارٍ حفظ التعديلات السابقة…'));
  }).catch(()=>{if(mounted.current){setFailed(true);setStatus(frameLoads.current>1?navigationWarning+' تعذر تأكيد حفظ التعديلات السابقة؛ أعد المحاولة أو أغلق بعد التحقق.':'تعذر تأكيد الحفظ. أعد المحاولة أو أغلق المعاينة بعد التحقق.');}}).finally(()=>{
   saving.current=false;if(mounted.current&&!pending.current&&!same(draft.current,current.current.values))flush.current();
  });
 };
 // Register the bridge before the iframe load callback can initiate the handshake.
 useLayoutEffect(()=>{
  mounted.current=true;const release=lockBodyScroll(),releases=Array.from(document.querySelectorAll<HTMLElement>('.app')).map(lockInert);
  const resize=()=>setBounds(standardSimulationBounds());window.addEventListener('resize',resize);
  const initTimeout=setTimeout(()=>{if(frameLoads.current<=1)setStatus('تعذرت تهيئة المعاينة. أغلقها وأعد فتحها.');},15000);
  const receiveField=(event:MessageEvent)=>{
   if(frameLoads.current!==1||!port.current||!event.data||typeof event.data!=='object'||event.data.token!==channel.current)return;
   if(event.data.type==='rayat:initialized'){clearTimeout(initTimeout);setReady(true);if(!pending.current&&!saving.current&&same(draft.current,current.current.values))setStatus('البيانات التجريبية محفوظة');return;}
   if(event.data.type!=='rayat:field')return;
   const now=Math.floor(Date.now()/1000);if(count.current.second!==now)count.current={second:now,n:0};if(++count.current.n>30)return;
   const field=initial.document.fields.find(f=>f.id===event.data.field),value=event.data.value;
   if(!field||typeof value!=='string'||value.length>field.maxLength||value.includes('\0'))return;
   if(draft.current[field.id]===value)return;draft.current={...draft.current,[field.id]:value};setStatus('تعديل تجريبي بانتظار الحفظ…');
   if(timer.current)clearTimeout(timer.current);timer.current=setTimeout(()=>{timer.current=null;flush.current();},700);
  };
  const receive=(event:MessageEvent)=>{
   if(frameLoads.current!==1||port.current||event.source!==frame.current?.contentWindow||!event.data||event.data.type!=='rayat:ready'||event.data.token!==channel.current||event.ports.length!==1)return;
   const connected=event.ports[0];port.current=connected;connected.onmessage=receiveField;connected.start();
   connected.postMessage({type:'rayat:init',token:channel.current,values:{...draft.current},grade:current.current.grade});
  };
  window.addEventListener('message',receive);return()=>{mounted.current=false;clearTimeout(initTimeout);window.removeEventListener('resize',resize);window.removeEventListener('message',receive);if(timer.current)clearTimeout(timer.current);port.current?.close();port.current=null;release();releases.forEach(fn=>fn());};
 },[initial]);
 const close=()=>{if((saving.current||pending.current||!same(draft.current,current.current.values))&&!confirm('قد توجد تغييرات تجريبية لم يُؤكد حفظها. إغلاق المعاينة؟'))return;onClose();};
 const policy="default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; img-src data: blob:; font-src data:; connect-src 'none'; media-src 'none'; frame-src 'none'; object-src 'none'; base-uri 'none'; form-action 'none'";
 // Installed before package markup. The document may listen for rayat-ready, read
 // event.detail.values and call rayatSimulation.setField(id, string).
 // A transferred port belongs to the sending document, not the iframe's reusable
 // WindowProxy. Never send stored values to a newly navigated document on load.
 // Imported code still receives values and is untrusted; this is not data isolation.
 const bridge=`<script>(function(){let t=${JSON.stringify(channel.current)},v={},g=null,p=null;window.rayatSimulation=Object.freeze({setField:function(k,x){if(p&&typeof k==='string'&&typeof x==='string'){v[k]=x;p.postMessage({type:'rayat:field',token:t,field:k,value:x})}},getValues:function(){return Object.assign({},v)},getResults:function(){return g?JSON.parse(JSON.stringify(g)):null}});addEventListener('message',function(e){if(e.source!==parent||e.data?.type!=='rayat:connect'||p)return;const c=new MessageChannel();p=c.port1;p.onmessage=function(e){if(!e.data||e.data.token!==t)return;if(e.data.type==='rayat:init'){v=Object.assign({},e.data.values);g=e.data.grade||null;document.dispatchEvent(new CustomEvent('rayat-ready',{detail:{values:Object.assign({},v),grade:g}}));p.postMessage({type:'rayat:initialized',token:t})}else if(e.data.type==='rayat:result'){g=e.data.grade||null;document.dispatchEvent(new CustomEvent('rayat-result',{detail:{grade:g}}))}};parent.postMessage({type:'rayat:ready',token:t},'*',[c.port2])})})()</script>`;
 const source='<!doctype html><meta http-equiv="Content-Security-Policy" content="'+policy+'"><meta name="referrer" content="no-referrer">'+bridge+initial.document.html;
 return createPortal(<div className="sim-overlay" dir="rtl"><div className="sim-window sim-external-design-window" role="dialog" aria-modal="true" aria-label={'معاينة تصميم '+initial.document.name} style={{left:bounds.x,top:bounds.y,width:bounds.w,height:bounds.h}}>
  <header className="sim-window-bar"><div className="sim-window-brand"><b>{initial.document.name} · معاينة المؤلف</b></div><button type="button" aria-label="إغلاق معاينة التصميم" onClick={close}><X size={18}/></button></header>
  <div className="sim-external-preview-warning">معاينة المؤلف ببيانات تجريبية فقط؛ لا تدخل كلمات مرور أو معلومات حقيقية. لا تُسجل درجات طلاب، ولا يُضمن منع كل انتقال خارجي. <span role="status">{status}</span>{failed&&<button type="button" onClick={()=>flush.current()}>إعادة محاولة الحفظ</button>}</div>
  <iframe ref={frame} title={'تصميم '+initial.document.name} sandbox="allow-scripts" inert={!ready} referrerPolicy="no-referrer" srcDoc={source} onLoad={()=>{if(++frameLoads.current>1){port.current?.close();port.current=null;setReady(false);setStatus(navigationWarning);return;}frame.current?.contentWindow?.postMessage({type:'rayat:connect'},'*');}}/>
 </div></div>,document.body);
}
