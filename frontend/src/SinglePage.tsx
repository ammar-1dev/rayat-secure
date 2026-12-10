import {useEffect,useState} from 'react';
import {api,request,tabToken} from './api';
import {useAuth,Loading} from './ui';
export function SingleWindow({children}:{children:React.ReactNode}){
 const [allowed,setAllowed]=useState<boolean|null>(null),[reason,setReason]=useState<"occupied"|"unsupported"|"unavailable">("occupied");
 useEffect(()=>{let live=true;let release:()=>void=()=>{};const locks=navigator.locks;
 if(locks){locks.request('rayat-one-window',{ifAvailable:true},async lock=>{if(!live)return;if(!lock){setAllowed(false);return;}setAllowed(true);await new Promise<void>(r=>release=r);}).catch(()=>{setReason("unavailable");setAllowed(false)});}
 else{setReason("unsupported");setAllowed(false);} // Fail closed: use a modern browser over HTTPS or localhost.
 return()=>{live=false;release()};},[]);
 if(allowed===null)return <Loading/>;
 if(!allowed)return <div dir="rtl" className="panel" style={{margin:'10vh auto',maxWidth:650}}><h1>{reason==="occupied"?"الموقع مفتوح في نافذة أخرى":"هذا المتصفح أو الاتصال لا يدعم متطلبات التشغيل"}</h1><p>{reason==="occupied"?"تبقى النافذة الأولى فعالة. أغلقها ثم أعد المحاولة هنا؛ لا نطردها أو نمس إجاباتها.":"لا يدل هذا على وجود نافذة أخرى. افتح المنصة بمتصفح حديث عبر HTTPS عند استخدام الشبكة، أو localhost على جهاز الخادم، ثم أعد المحاولة. لم نعطّل حماية النافذة الواحدة."}</p><button onClick={()=>location.reload()}>إعادة المحاولة</button></div>;
 return children;
}
export function PageSession({children}:{children:React.ReactNode}){
 const {user,loading}=useAuth();const [ready,setReady]=useState(false),[error,setError]=useState('');
 useEffect(()=>{setReady(false);setError('');if(!user)return;let live=true;let timer:ReturnType<typeof setTimeout>;const claim=async()=>{try{await api('/auth/page/claim','POST',{token:tabToken});if(live){setReady(true);setError('')}}catch(e:any){if(live){setReady(false);setError(e.message)}}finally{if(live)timer=setTimeout(claim,15000)}};claim();const leave=()=>{request('/auth/page/release',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({token:tabToken}),keepalive:true},false).catch(()=>{})};window.addEventListener('pagehide',leave);return()=>{live=false;clearTimeout(timer);window.removeEventListener('pagehide',leave);leave();};},[user?.id]);
 if(loading)return <Loading/>;if(!user)return children;if(error)return <div className="panel" dir="rtl"><h2>تعذر تفعيل هذه الصفحة</h2><p>{error}</p><p>إن أغلقت الصفحة السابقة فجأة فقد يلزم الانتظار حتى90 ثانية. لا تستخدم IP بوصفه هوية الجهاز.</p><button onClick={()=>location.reload()}>إعادة المحاولة</button></div>;if(!ready)return <Loading/>;return children;
}
