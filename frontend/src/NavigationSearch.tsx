import {useEffect,useMemo,useRef,useState} from 'react';
import {createPortal} from 'react-dom';
import {useNavigate} from 'react-router-dom';
import {ArrowLeft, Search, X, type LucideIcon} from 'lucide-react';
import {useDialogFocus} from './useDialogFocus';
import './navigation-search.css';

export type NavigationSearchItem = { label:string; to?:string; action?:'paths'|'logout'|'guide'; Icon:LucideIcon; group:string };
import {filterNavigationItems} from './navigationSearchIndex';
export function NavigationSearch({items,onClose,onPaths,onLogout,onGuide}:{items:NavigationSearchItem[];onClose:()=>void;onPaths:()=>void;onLogout:()=>void;onGuide:()=>void}){
 const ref=useRef<HTMLDivElement>(null),input=useRef<HTMLInputElement>(null),navigate=useNavigate();
 const [query,setQuery]=useState(''),[selected,setSelected]=useState(0);
 const results=useMemo(()=>filterNavigationItems(items,query),[items,query]);
 useDialogFocus(ref,onClose);
 useEffect(()=>{input.current?.focus({preventScroll:true})},[]);
 useEffect(()=>setSelected(0),[query]);
 const choose=(item:NavigationSearchItem)=>{if(item.action==='paths'){onPaths();return;}if(item.action==='logout'){onLogout();return;}if(item.action==='guide'){onGuide();return;}onClose();if(item.to)navigate(item.to);};
 return createPortal(<div className="nav-search-overlay" dir="rtl" onMouseDown={e=>{if(e.target===e.currentTarget)onClose()}}>
   <div ref={ref} tabIndex={-1} className="nav-search-dialog" role="dialog" aria-modal="true" aria-labelledby="nav-search-title">
    <div className="nav-search-top"><div><span className="nav-search-eyebrow">RAYATSECURE · QUICK FIND</span><h2 id="nav-search-title">ابحث في المنصة</h2><p>انتقل سريعًا إلى الصفحات والأدوات المتاحة لحسابك.</p></div><button type="button" className="nav-search-close" onClick={onClose} aria-label="إغلاق البحث"><X size={20}/></button></div>
    <label className="nav-search-field"><Search size={21} aria-hidden="true"/><span className="sr-only">ابحث عن صفحة أو أداة</span><input ref={input} value={query} autoComplete="off" placeholder="ابحث عن صفحة أو أداة…" onChange={e=>setQuery(e.target.value)} onKeyDown={e=>{if(e.key==='ArrowDown'&&results.length){e.preventDefault();setSelected(i=>(i+1)%results.length)}else if(e.key==='ArrowUp'&&results.length){e.preventDefault();setSelected(i=>(i+results.length-1)%results.length)}else if(e.key==='Enter'&&results[selected]){e.preventDefault();choose(results[selected])}}}/>{query&&<button type="button" onClick={()=>{setQuery('');input.current?.focus()}} aria-label="مسح البحث"><X size={17}/></button>}</label>
    <div className="nav-search-meta"><span>{query?'نتائج البحث':'صفحات وأدوات سريعة'}</span><span aria-live="polite">{results.length} نتيجة</span></div>
    <div className="nav-search-results" aria-label="نتائج البحث">{results.length?results.map((item,i)=>{const Icon=item.Icon;return <button type="button" key={`${item.to||item.action}-${item.label}`} className={'nav-search-result'+(i===selected?' is-selected':'')} onMouseEnter={()=>setSelected(i)} onClick={()=>choose(item)}><span className="nav-search-result-icon"><Icon size={19}/></span><span className="nav-search-result-copy"><strong>{item.label}</strong><small>{item.group}</small></span><ArrowLeft size={16} className="nav-search-arrow"/></button>}):<div className="nav-search-empty" role="status"><Search size={25}/><strong>لا توجد نتائج مطابقة</strong><p>جرّب كلمة أخرى أو اسمًا أقصر.</p></div>}</div>
    <div className="nav-search-foot"><span>النتائج حسب صلاحيات حسابك</span><span dir="ltr">↑ ↓ &nbsp; ENTER &nbsp; ESC</span></div>
   </div>
 </div>,document.body);
}
