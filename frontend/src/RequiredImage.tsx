import {useState} from 'react';
import {ImageOff,RefreshCw} from 'lucide-react';
export function RequiredImage({src,alt,className,onStatus}:{src:string;alt:string;className?:string;onStatus:(state:'loaded'|'error')=>void}){
 const [error,setError]=useState(false),[revision,setRevision]=useState(0);
 return <><img src={src+(revision?(src.includes('?')?'&':'?')+'reload='+revision:'')} alt={alt} className={className} loading="lazy" hidden={error} onLoad={()=>{setError(false);onStatus('loaded')}} onError={()=>{setError(true);onStatus('error')}}/>{error&&<div className="r10-image-error" role="alert" tabIndex={-1}><ImageOff size={23}/><div><strong>تعذر تحميل الصورة المطلوبة</strong><p>{alt}. لا يمكن حفظ قراءة هذا الجزء قبل تحميلها. تحقق من الاتصال، ثم أعد المحاولة؛ إن استمر الخطأ أبلغ المسؤول باسم الصورة والقسم.</p></div><button type="button" className="secondary" onClick={()=>{setError(false);setRevision(n=>n+1)}}><RefreshCw size={15}/>إعادة تحميل الصورة</button></div>}</>
}
