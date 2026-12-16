import {useEffect,useState} from 'react';
import {api,request,tabToken} from './api';
import {useAuth,LoadingScreen} from './ui';
import {SecurityAlert} from './SecurityAlert';
import {pageSessionAlert} from './pageSessionAlert';
export function SingleWindow({children}:{children:React.ReactNode}){
 const [allowed,setAllowed]=useState<boolean|null>(null),[reason,setReason]=useState<"occupied"|"unsupported"|"unavailable">("occupied");
 useEffect(()=>{let live=true;let release:()=>void=()=>{};const locks=navigator.locks;
 if(locks){locks.request('rayat-one-window',{ifAvailable:true},async lock=>{if(!live)return;if(!lock){setAllowed(false);return;}setAllowed(true);await new Promise<void>(r=>release=r);}).catch(()=>{setReason("unavailable");setAllowed(false)});}
 else{setReason("unsupported");setAllowed(false);} // Fail closed: use a modern browser over HTTPS or localhost.
 return()=>{live=false;release()};},[]);
 if(allowed===null)return <LoadingScreen/>;
 if(!allowed)return <SecurityAlert chip="SECURITY ALERT · SINGLE WINDOW GUARD" title={reason==="occupied"?"الموقع مفتوح في نافذة أخرى":"هذا المتصفح أو الاتصال لا يدعم متطلبات التشغيل"} message={reason==="occupied"?"تبقى النافذة الأولى فعالة. أغلقها ثم أعد المحاولة هنا؛ لا نطردها أو نمس إجاباتها.":"لا يدل هذا على وجود نافذة أخرى. افتح المنصة بمتصفح حديث عبر HTTPS عند استخدام الشبكة، أو localhost على جهاز الخادم، ثم أعد المحاولة. لم نعطّل حماية النافذة الواحدة."} code={reason==="occupied"?"ERR_WINDOW_OCCUPIED_423":"ERR_BROWSER_UNSUPPORTED_416"} onRetry={()=>location.reload()}/>;
 return children;
}
export function PageSession({children}:{children:React.ReactNode}){
 const {user,loading}=useAuth();const [ready,setReady]=useState(false),[error,setError]=useState(''),[errorCode,setErrorCode]=useState(''),[errorStatus,setErrorStatus]=useState(0);
 useEffect(()=>{setReady(false);setError('');setErrorStatus(0);if(!user)return;let live=true;let timer:ReturnType<typeof setTimeout>;const claim=async()=>{try{await api('/auth/page/claim','POST',{token:tabToken});if(live){setReady(true);setError('');setErrorCode('')}}catch(e:any){if(live){setReady(false);setError(e.message);setErrorCode(e?.code||'');setErrorStatus(e?.status||0)}}finally{if(live)timer=setTimeout(claim,15000)}};claim();const leave=()=>{request('/auth/page/release',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({token:tabToken}),keepalive:true},false).catch(()=>{})};window.addEventListener('pagehide',leave);return()=>{live=false;clearTimeout(timer);window.removeEventListener('pagehide',leave);leave();};},[user?.id]);
 if(loading)return <LoadingScreen/>;if(!user)return children;if(error){const detail=pageSessionAlert(error,errorCode,errorStatus);return <SecurityAlert title={detail.title} message={detail.message} code={detail.code} onRetry={()=>location.reload()}/>;}if(!ready)return <LoadingScreen/>;return children;
}
