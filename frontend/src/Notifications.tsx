import {useEffect,useMemo,useState,useSyncExternalStore} from 'react';
import {Link,useNavigate} from 'react-router-dom';
import {Bell,Cpu,Send} from 'lucide-react';
import {api} from './api';
import {Heading,Loading,ErrorBox,Empty,useData,useAuth,labels} from './ui';
import {ManualNotificationCenter} from './ManualNotifications';
import './studio.css';
const CHANGE='rayat-notification-reads',MANUAL_CHANGE='rayat-manual-notifications-changed';
const key=(id:string)=>'rayat_seen_notifications.'+id;
const raw=(id:string)=>{try{return localStorage.getItem(key(id))||'[]'}catch{return '[]'}};
function parse(text:string):string[]{try{const data=JSON.parse(text);return Array.isArray(data)?data.filter(x=>typeof x==='string'):[]}catch{return []}}
function subscribe(listener:()=>void){window.addEventListener(CHANGE,listener);window.addEventListener('storage',listener);return()=>{window.removeEventListener(CHANGE,listener);window.removeEventListener('storage',listener)}}
function useSeen(id:string){const value=useSyncExternalStore(subscribe,()=>raw(id));return useMemo(()=>new Set(parse(value)),[value])}
function markSeen(id:string,ids:string[]){const current=raw(id),next=JSON.stringify([...new Set([...parse(current),...ids])].slice(-500));if(next===current)return;try{localStorage.setItem(key(id),next)}catch{}window.dispatchEvent(new Event(CHANGE))}
export function NotificationBell(){
 const {user}=useAuth(),id=user?.id||'',student=user?.role==='Student',seen=useSeen(id),[items,setItems]=useState<any[]>([]),[manualUnread,setManualUnread]=useState(0),nav=useNavigate();
 useEffect(()=>{if(!id){setItems([]);setManualUnread(0);return}let live=true;const controller=new AbortController();const load=()=>{api<any>('/notifications','GET',undefined,{signal:controller.signal}).then(data=>{if(live)setItems(data.items||[])}).catch(()=>{});if(student)api<any>('/manual-notifications/inbox?page=1','GET',undefined,{signal:controller.signal}).then(data=>{if(live)setManualUnread(data.unread||0)}).catch(()=>{})};load();window.addEventListener('focus',load);window.addEventListener(MANUAL_CHANGE,load);const timer=setInterval(load,60000);return()=>{live=false;controller.abort();clearInterval(timer);window.removeEventListener('focus',load);window.removeEventListener(MANUAL_CHANGE,load)}},[id,student]);
 const count=items.filter(x=>!seen.has(x.id)).length+manualUnread;
 return <button type="button" className="notification-bell" onClick={()=>nav('/notifications')} aria-label={'مركز الإشعارات'+(count?'، '+count+' غير مقروءة':'، لا إشعارات غير مقروءة')}><Bell size={18}/>{count>0&&<span className="notification-count" aria-hidden="true">{Math.min(count,99)}</span>}</button>
}
export function NotificationsPage(){
 const {user}=useAuth(),id=user?.id||'',q=useData<any>('/notifications'),seen=useSeen(id),[hideRead,setHideRead]=useState(false),[source,setSource]=useState('manual');
 const items:any[]=q.data?.items||[];
 useEffect(()=>{if(source==='system'&&q.data&&id)markSeen(id,(q.data.items||[]).map((x:any)=>x.id))},[q.data,id,source]);
 const shown=hideRead?items.filter(x=>!seen.has(x.id)):items;
 return <div className="studio-page notifications-page"><Heading eyebrow="مركز الإشعارات" title="أحداثك المهمة في مكان واحد" text="رسائل يدوية موجّهة وردود نهائية محفوظة، وإشعارات تلقائية من المنصة في قسم مستقل."/><div className="notification-source-tabs" role="group" aria-label="مصدر الإشعارات"><button type="button" className={source==='manual'?'primary':'secondary'} aria-pressed={source==='manual'} onClick={()=>setSource('manual')}><Send size={17}/>{user?.role==='Student'?'الرسائل الموجّهة':'الإرسال والردود'}</button><button type="button" className={source==='system'?'primary':'secondary'} aria-pressed={source==='system'} onClick={()=>setSource('system')}><Cpu size={17}/>تلقائية من المنصة</button></div>{source==='manual'?<ManualNotificationCenter enabled={q.data?.enabled!==false}/>:<>{q.loading&&<Loading/>}{q.error&&<ErrorBox text={q.error} retry={q.reload}/>} {q.data&&<><div className="studio-form-row"><label className="studio-check"><input type="checkbox" checked={hideRead} onChange={e=>setHideRead(e.target.checked)}/>إخفاء ما قرأته</label><span className="muted">{q.data.enabled?'الإشعارات مفعّلة':'الإشعارات معطّلة من المالك'}</span><button type="button" className="secondary" onClick={q.reload}>تحديث الأحداث</button></div><p className="r10-mini-note">هذه أحداث يولدها النظام، وليست رسائل يدوية ولا تطلب ردًا. حالة قراءتها محلية لهذا الحساب على هذا المتصفح.</p>{!shown.length?<Empty title={hideRead?'لا توجد إشعارات غير مقروءة':'لا توجد إشعارات تلقائية'}/>:<div className="notification-list">{shown.map(x=><article className={'notification-item system-notification '+x.severity} key={x.id}><span className="system-notification-source"><Cpu size={20}/><small>تلقائي</small></span><span className="studio-pill">{labels[x.type]||x.type}</span><div><b>{x.title}</b><p>{x.body}</p><small>{new Date(x.at).toLocaleString('ar')}</small></div><Link className="button secondary" to={x.url}>فتح</Link></article>)}</div>}{user?.role==='SuperAdmin'&&<div className="studio-quick"><Link to="/studio/settings">إعدادات الإشعارات التلقائية والتفعيل</Link></div>}</>}</>}</div>
}
