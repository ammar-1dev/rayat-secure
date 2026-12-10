import {useEffect,useState,useSyncExternalStore} from 'react';
import {Timer} from 'lucide-react';
import {useLocation} from 'react-router-dom';
import {retryStore,remainingSeconds,formatRemaining} from './retryBudget';
export function useRetryCountdown(path?:string){
 const all=useSyncExternalStore(retryStore.subscribe,retryStore.getSnapshot),[tick,setNow]=useState(Date.now());
 useEffect(()=>{const timer=setInterval(()=>setNow(Date.now()),250);return()=>clearInterval(timer)},[]);
 const now=Math.max(tick,Date.now());
 const active=all.filter(x=>(!path||x.path===path)&&x.until>now).at(-1);
 const seconds=remainingSeconds(active?.until||0,now);return{seconds,label:formatRemaining(seconds),active};
}
export function RetryCountdown(){const{pathname}=useLocation();const{seconds,label,active}=useRetryCountdown();if(pathname==='/login'||!seconds||!active)return null;
 return <section className="retry-countdown" aria-label="الوقت المتبقي لإعادة المحاولة"><Timer size={23}/><div><strong>إعادة المحاولة متاحة بعد</strong><p>الوقت محدد من الخادم. لا حاجة لتكرار الإرسال أو تحديث الصفحة.</p></div><time dir="ltr" aria-label={'المتبقي '+seconds+' ثانية'}>{label}</time></section>;
}
