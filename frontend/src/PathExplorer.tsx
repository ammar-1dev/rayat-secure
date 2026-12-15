import { useEffect, useId, useMemo, useRef, useState, useCallback, type CSSProperties, type PointerEvent } from 'react';
import { createPortal } from 'react-dom';
import { Link, useSearchParams } from 'react-router-dom';
import { BookOpen, Globe2, ShieldCheck, LockKeyhole, ScanSearch, SquareTerminal, GripVertical, ArrowLeft, ArrowRight, Search, X, RotateCcw, RefreshCw, Route, Check, Play, CircleDot } from 'lucide-react';
import { useAuth, useData, useCatalog, ErrorBox, Empty } from './ui';
import { useCyber } from './cyber';
import { ShapeBackdrop } from './Brand';
import { reconcileOrder, reorderIds } from './geometry';
import { useDialogFocus } from './useDialogFocus';
const icons=[BookOpen,Globe2,ShieldCheck,LockKeyhole,ScanSearch,SquareTerminal];
const tones=['var(--tone-6)','var(--tone-1)','var(--tone-2)','var(--tone-3)','var(--tone-4)','var(--tone-5)'];
function readOrder(key:string):string[]{try{const x=JSON.parse(localStorage.getItem(key)||'[]');return Array.isArray(x)?x.filter((id:unknown)=>typeof id==='string'):[]}catch{return []}}

export function PathsDialog({onClose}:{onClose:()=>void}) {
  const ref=useRef<HTMLDivElement>(null),{theme,motion}=useCyber();
  useDialogFocus(ref,onClose);
  return createPortal(<div className="vg-path-overlay" data-theme={theme} data-motion={motion} dir="rtl"><div ref={ref} tabIndex={-1} role="dialog" aria-modal="true" aria-label="استكشاف مسارات التعلّم" className="vg-path-dialog"><ShapeBackdrop kind="shell"/><div className="vg-path-dialog-scroll"><PathExplorer onClose={onClose}/></div></div></div>,document.body);
}
export function PathExplorer({onClose}:{onClose?:()=>void}) {
  const {user}=useAuth(),q=useData('/collections/Path'),p=useData(user?.role==='Student'?'/play/my-progress':null);
  const [params]=useSearchParams(),[search,setSearch]=useState(''),[selectedPath,setSelectedPath]=useState(params.get('path')||''),[selectedLab,setSelectedLab]=useState(''),[isLoading,setIsLoading]=useState(true),[jumpToLabs,setJumpToLabs]=useState(false),[catalogRefresh,setCatalogRefresh]=useState(0),[catalogLoading,setCatalogLoading]=useState(false),[refreshing,setRefreshing]=useState(false),[catalogLabIds,setCatalogLabIds]=useState<Record<string,string[]>>({});
  const labsAnchor=useRef<HTMLDivElement>(null);
  useEffect(()=>{if(!jumpToLabs)return;requestAnimationFrame(()=>labsAnchor.current?.scrollIntoView({behavior:window.matchMedia('(prefers-reduced-motion: reduce)').matches?'auto':'smooth',block:'start'}));setJumpToLabs(false)},[jumpToLabs]);
  const reportCatalogLoading=useCallback((value:boolean)=>setCatalogLoading(value),[]);
  const reportCatalogIds=useCallback((pathId:string,ids:string[])=>setCatalogLabIds(previous=>previous[pathId]===ids?previous:{...previous,[pathId]:ids}),[]);
  const key='rayat.pathOrder.'+(user?.id||'guest'),[order,setOrder]=useState<string[]>(()=>readOrder(key));
  const [drag,setDrag]=useState(''),[target,setTarget]=useState(''),[announcement,setAnnouncement]=useState('');
  const pointerStart=useRef<{id:string;x:number;y:number}|null>(null);
  const uid='paths'+useId().replace(/[^a-zA-Z0-9]/g,'');
  useEffect(()=>setOrder(readOrder(key)),[key]);
  useEffect(()=>setIsLoading(q.loading||p.loading),[q.loading,p.loading]);
  useEffect(()=>{if(!refreshing||q.loading||p.loading||catalogLoading)return;const timer=window.setTimeout(()=>{setRefreshing(false);setAnnouncement('تم تحديث بيانات المسارات والمختبرات.')},350);return()=>window.clearTimeout(timer)},[refreshing,q.loading,p.loading,catalogLoading]);
  const all:any[]=q.data||[],allIds=all.map(x=>x.id as string);
  const ordered=useMemo(()=>reconcileOrder(order,allIds).map(id=>all.find(x=>x.id===id)).filter(Boolean),[order,q.data]);
  const shown=ordered.filter(x=>x.name.toLocaleLowerCase().includes(search.toLocaleLowerCase()));
  const current=all.find(x=>x.id===selectedPath)||shown[0]||null;
  const completed=(x:any,ids?:string[]) => (ids||x?.labIds||[]).filter((id:string)=>(p.data||[]).some((r:any)=>(r.labId||r.labID)===id&&!r.roomId&&r.finishedAt)).length;
  const currentCatalogIds=current?catalogLabIds[current.id]:undefined;
  const currentTotal=currentCatalogIds?.length??current?.labIds?.length??0;
  const currentCompleted=completed(current,currentCatalogIds);
  const pathProgress=currentTotal?Math.round(currentCompleted/currentTotal*100):0;
  const refreshData=()=>{setRefreshing(true);q.reload();p.reload();setCatalogRefresh(value=>value+1)};
  const save=(ids:string[],name:string)=>{setOrder(ids);try{localStorage.setItem(key,JSON.stringify(ids))}catch{}setAnnouncement(name+' — تم حفظ ترتيب العرض على هذا الجهاز. لا يتغيّر تسلسل متطلبات الدراسة.');};
  const move=(from:string,to:string)=>{const ids=reorderIds(reconcileOrder(order,allIds),from,to);save(ids,all.find(x=>x.id===from)?.name||'المسار');setDrag('');setTarget('');};
  const step=(delta:number)=>{if(!current)return;const ids=reconcileOrder(order,allIds),i=ids.indexOf(current.id),to=ids[i+delta];if(to)move(current.id,to)};
  const pointerMove=(e:PointerEvent<HTMLButtonElement>)=>{const start=pointerStart.current;if(!start)return;if(Math.hypot(e.clientX-start.x,e.clientY-start.y)<8)return;setDrag(start.id);const el=document.elementFromPoint(e.clientX,e.clientY)?.closest<HTMLElement>('[data-path-id]');if(el)setTarget(el.dataset.pathId||'')};
  const pointerEnd=(e:PointerEvent<HTMLButtonElement>)=>{const start=pointerStart.current;if(start){const el=document.elementFromPoint(e.clientX,e.clientY)?.closest<HTMLElement>('[data-path-id]');if(el?.dataset.pathId&&Math.hypot(e.clientX-start.x,e.clientY-start.y)>=8)move(start.id,el.dataset.pathId)}pointerStart.current=null;setDrag('');setTarget('')};
  const count=shown.length, mapWidth=Math.max(580,count*174);
  const nodeX=(i:number)=>mapWidth-(i+.5)*(mapWidth/Math.max(1,count)),nodeY=(i:number)=>i%2?174:112;
  const ribbon=shown.map((_,i)=>i?`C${(nodeX(i-1)+nodeX(i))/2} ${nodeY(i-1)} ${(nodeX(i-1)+nodeX(i))/2} ${nodeY(i)} ${nodeX(i)} ${nodeY(i)}`:`M${nodeX(i)} ${nodeY(i)}`).join(' ');
  const pos=current?reconcileOrder(order,allIds).indexOf(current.id):-1;
  return <section className="vg-path-explorer">
    <header className="vg-path-heading"><div><span className="eyebrow">RAYATSECURE / LEARNING PATHS</span><h1 id={uid+"title"}>اختر مسارك. وارسم خطوتك التالية.</h1><p>مسارات مترابطة وواضحة، تربط المعرفة بالتجربة.</p></div>{onClose&&<button className="icon" aria-label="إغلاق المسارات" onClick={onClose}><X size={22}/></button>}</header>
    <div className="vg-path-toolbar"><span className="vg-data-tag">كل المسارات <b>{all.length}</b></span><label className="search"><Search size={17}/><span className="sr-only">ابحث عن مسار</span><input aria-label="ابحث عن مسار" value={search} onChange={e=>setSearch(e.target.value)} placeholder="ابحث عن مسار…"/></label><button className={'icon vg-path-refresh '+(refreshing?'is-refreshing':'')} title="تحديث بيانات المسارات والمختبرات" aria-label="تحديث بيانات المسارات والمختبرات" onClick={refreshData} disabled={refreshing}><RefreshCw size={17}/></button><button className="icon" title="إعادة الترتيب الافتراضي" aria-label="إعادة الترتيب الافتراضي" onClick={()=>save(allIds,'المسارات')}><RotateCcw size={17}/></button></div>
    <p className="vg-path-hint">انقر مرة على المسار لعرض تفاصيله، وانقر مرتين للانتقال مباشرةً إلى خريطة المختبرات. اسحب المقبض لإعادة ترتيب العرض.</p>
    <p className="sr-only" role="status">{refreshing?'جارٍ تحديث بيانات المسارات والمختبرات…':announcement}</p>
    {isLoading?<div className="vg-path-loading" role="status" aria-label="جارٍ تحميل المسارات"><span/><span/><span/><b>نجهّز خريطة مساراتك…</b></div>:q.error?<ErrorBox text={q.error} retry={q.reload}/>:!all.length?<Empty title="أول مسار يبدأ من هنا" text="لم تنشر الإدارة مسارات بعد. استكشف المختبرات المتاحة؛ سيُحفظ تقدّمك تلقائيًا."><Link className="button primary" onClick={onClose} to="/">استكشف المختبرات <ArrowLeft size={17}/></Link></Empty>:!shown.length?<Empty title="لا يوجد مسار مطابق" text="جرّب كلمة أخرى أو امسح البحث."/>:<>
      <div className="vg-path-scroll" role="region" aria-label="خريطة المسارات؛ يمكن التمرير أفقيًا" tabIndex={0}>
        <div className="vg-path-map" style={{width:mapWidth,minWidth:'100%'}}>
          <svg className="vg-path-ribbon" viewBox={`0 0 ${mapWidth} 290`} preserveAspectRatio="none" aria-hidden="true"><defs><linearGradient id={uid}>{tones.map((c,i)=><stop key={c} offset={i/(tones.length-1)} stopColor={c}/>)}</linearGradient></defs><path d={ribbon} fill="none" stroke="var(--border)" strokeWidth="18"/><path d={ribbon} fill="none" stroke={`url(#${uid})`} strokeWidth="12" opacity=".56"/></svg>
          <div className="vg-path-nodes" role="list">{shown.map((item,i)=>{const Icon=icons[i%icons.length],available=catalogLabIds[item.id],n=completed(item,available),total=available?.length??item.labIds.length,pct=total?n/total*100:0;return <div role="listitem" data-path-id={item.id} className={'vg-path-node '+(i%2?'lower ':'')+(current?.id===item.id?'selected ':'')+(drag===item.id?'dragging ':'')+(target===item.id?'drop-target':'')} key={item.id} style={{'--path-tone':tones[i%tones.length],'--node-i':i} as CSSProperties} onDragOver={e=>{e.preventDefault();setTarget(item.id)}} onDrop={e=>{e.preventDefault();const from=e.dataTransfer.getData('text/plain')||drag;if(from)move(from,item.id)}}>
            <button className="vg-path-circle" aria-label={item.name+'، '+(available!==undefined?total+' مختبر منشور':item.labIds.length+' مختبر مرتبط')+'، '+n+' مكتمل'} aria-pressed={current?.id===item.id} onClick={()=>{setSelectedPath(item.id);setSelectedLab('')}} onDoubleClick={()=>{setSelectedPath(item.id);setSelectedLab('');setJumpToLabs(true)}}><svg viewBox="0 0 100 100" aria-hidden="true"><circle cx="50" cy="50" r="46" className="vg-path-circle-line"/><circle cx="50" cy="50" r="46" className="vg-path-circle-progress" strokeDasharray={`${pct/100*289} 289`} transform="rotate(-90 50 50)"/></svg><Icon size={29}/><span className="vg-path-number">{String(i+1).padStart(2,'0')}</span></button>
            <button className="vg-path-grip" aria-label={'سحب وإعادة ترتيب '+item.name} title="اسحب لإعادة ترتيب العرض" draggable onDragStart={e=>{e.dataTransfer.setData('text/plain',item.id);e.dataTransfer.effectAllowed='move';setDrag(item.id)}} onDragEnd={()=>{setDrag('');setTarget('')}} onPointerDown={e=>{if(e.pointerType==='mouse')return;pointerStart.current={id:item.id,x:e.clientX,y:e.clientY};e.currentTarget.setPointerCapture(e.pointerId)}} onPointerMove={pointerMove} onPointerUp={pointerEnd} onPointerCancel={()=>{pointerStart.current=null;setDrag('');setTarget('')}} onKeyDown={e=>{if(e.key==='ArrowLeft'||e.key==='ArrowRight'){e.preventDefault();setSelectedPath(item.id);const ids=reconcileOrder(order,allIds),idx=ids.indexOf(item.id),dest=ids[idx+(e.key==='ArrowLeft'?1:-1)];if(dest)move(item.id,dest)}}}><GripVertical size={14}/></button>
            <h3>{item.name}</h3><small>{available!==undefined?`${total} منشور`:`${item.labIds.length} مرتبط`}{user?.role==='Student'?' · '+Math.round(pct)+'% مكتمل':''}</small>
          </div>})}</div>
        </div>
      </div>
      {current&&<section className="vg-path-detail" aria-label={'تفاصيل '+current.name}><div className="vg-path-detail-title"><span className="vg-path-detail-icon"><Route size={25}/></span><div><span className="eyebrow">من مساراتك التعليمية</span><h2>{current.name}</h2><p>{current.description||'مسار تعليمي يربط المختبرات في تجربة واحدة.'}</p><small>{currentCatalogIds?`${currentTotal} مختبر منشور${currentTotal!==current.labIds.length?` من ${current.labIds.length} مرتبط`:''}`:`${current.labIds.length} مختبر مرتبط`} · {currentCompleted} مكتمل · التقدم {pathProgress}% · الصعوبة: متدرّج</small></div><div className="vg-path-reorder"><button className="small secondary" disabled={pos<=0} onClick={()=>step(-1)} aria-label="نقل المسار إلى السابق"><ArrowRight size={14}/> السابق</button><button className="small secondary" disabled={pos<0||pos>=all.length-1} onClick={()=>step(1)} aria-label="نقل المسار إلى التالي">التالي <ArrowLeft size={14}/></button></div></div><div ref={labsAnchor} className="vg-labs-anchor" tabIndex={-1}><SelectedPathLabs key={current.id} id={current.id} onClose={onClose} selectedLab={selectedLab} setSelectedLab={setSelectedLab} completedIds={(p.data||[]).filter((r:any)=>r.finishedAt&&!r.roomId).map((r:any)=>r.labId||r.labID)} refreshKey={catalogRefresh} onCatalogLoading={reportCatalogLoading} onCatalogIds={reportCatalogIds}/></div></section>}
      {p.error&&<ErrorBox text="تعذر تحميل تقدّمك؛ بيانات المسارات متاحة، ويمكنك إعادة تحميل التقدّم." retry={p.reload}/>}
    </>}
    <div className="vg-path-foot"><small>إعادة الترتيب للعرض الشخصي فقط؛ لا تغيّر المحتوى أو متطلبات التعلّم.</small>{onClose&&<Link to="/paths" className="button secondary small" onClick={onClose}>فتح صفحة المسارات <ArrowLeft size={14}/></Link>}</div>
  </section>;
}
function SelectedPathLabs({id,onClose,selectedLab,setSelectedLab,completedIds,refreshKey,onCatalogLoading,onCatalogIds}:{id:string;onClose?:()=>void;selectedLab:string;setSelectedLab:(id:string)=>void;completedIds:string[];refreshKey:number;onCatalogLoading:(value:boolean)=>void;onCatalogIds:(pathId:string,ids:string[])=>void}) {
  const q=useCatalog(id),labs=q.data||[];
  const lastRefresh=useRef(refreshKey);
  useEffect(()=>{onCatalogLoading(q.loading)},[q.loading,onCatalogLoading]);
  useEffect(()=>{if(lastRefresh.current!==refreshKey){lastRefresh.current=refreshKey;q.reload()}},[refreshKey,q.reload]);
  useEffect(()=>{if(q.data)onCatalogIds(id,q.data.map((lab:any)=>lab.id))},[id,q.data,onCatalogIds]);
  const done=new Set(completedIds);
  const firstOpen=labs.findIndex((lab:any)=>!done.has(lab.id));
  const activeIndex=firstOpen<0?Math.max(0,labs.length-1):firstOpen;
  const selectedIndex=labs.findIndex((lab:any)=>lab.id===selectedLab);
  const activeLab=(selectedIndex>=0?labs[selectedIndex]:labs[activeIndex])||null;
  const pct=labs.length?Math.round(labs.filter((lab:any)=>done.has(lab.id)).length/labs.length*100):0;
  const points=labs.map((_:any,i:number)=>({x:36+i*118,y:i%2?160:70}));
  const connector=points.slice(1).map((point,i)=>`M ${points[i].x} ${points[i].y} Q ${(points[i].x+point.x)/2} ${(points[i].y+point.y)/2-30} ${point.x} ${point.y}`).join(' ');
  if(q.error)return <ErrorBox text={q.error}/>;
  if(!q.data)return <div className="vg-lab-map-loading" role="status"><span/><span/><span/><b>جارٍ تحميل مختبرات المسار…</b></div>;
  if(!labs.length)return <div className="vg-path-labs"><p>لا توجد مختبرات منشورة مرتبطة بهذا المسار حاليًا. قد تكون المختبرات موجودة في الكتالوج العام لكنها غير مضافة إلى هذا المسار؛ تحقّق من ربط المختبرات في الإدارة.</p></div>;
  return <div className="vg-path-journey">
    <div className="vg-lab-map-scroll" role="region" aria-label="خريطة مختبرات المسار" tabIndex={0}>
      <div className="vg-lab-map" style={{width:Math.max(560,72+118*(labs.length-1))}}>
        <svg className="vg-lab-connectors" viewBox={`0 0 ${Math.max(560,72+118*(labs.length-1))} 230`} aria-hidden="true"><path d={connector}/></svg>
        {labs.map((lab:any,i:number)=>{const completed=done.has(lab.id),locked=!completed&&i>activeIndex,isCurrent=!completed&&i===activeIndex;const state=completed?'completed':locked?'locked':'current';const point=points[i];return <button key={lab.id} className={`vg-lab-node ${state} ${activeLab?.id===lab.id?'selected':''}`} style={{left:point.x,top:point.y,animationDelay:`${i*80}ms`}} onClick={()=>!locked&&setSelectedLab(lab.id)} disabled={locked} aria-pressed={activeLab?.id===lab.id} aria-label={`${lab.name}، ${completed?'مكتمل':locked?'مقفل':'متاح'}`}>
          <span className="vg-lab-node-orb">{completed?<Check size={20}/>:locked?<LockKeyhole size={17}/>:isCurrent?<CircleDot size={19}/>:<span>{String(i+1).padStart(2,'0')}</span>}</span><b>{lab.name}</b><small>{completed?'مكتمل':locked?'مقفل':isCurrent?'أنت هنا':'متاح'}</small>
        </button>})}
      </div>
    </div>
    <section className="vg-path-glass-panel" aria-live="polite">
      <div className="vg-path-panel-copy"><span className="eyebrow">{activeLab?'تفاصيل المختبر':'تفاصيل المسار'}</span><h3>{activeLab?.name||'مسار التعلّم'}</h3><p>{activeLab?.description||'تابع تقدّمك عبر المختبرات المتصلة في هذا المسار.'}</p>
        <div className="vg-path-meta"><span><b>الصعوبة</b>{activeLab?.difficulty||'متدرّج'}</span><span><b>التقدم</b>{pct}%</span><span><b>المختبرات</b>{labs.length}</span><span><b>أنت الآن في</b>{labs.every((lab:any)=>done.has(lab.id))?'اكتمل المسار':labs[activeIndex]?.name||'—'}</span></div>
        <div className="vg-path-progress"><span style={{width:`${pct}%`}}/></div>
      </div>
      <Link className="button primary vg-path-cta" to={'/labs/'+((activeLab&&!done.has(activeLab.id)?activeLab:labs[activeIndex])?.id||'')} onClick={onClose} aria-disabled={!activeLab||labs.every((lab:any)=>done.has(lab.id))}>
        {activeLab?(labs.every((lab:any)=>done.has(lab.id))?'اكتمل المسار':done.has(activeLab.id)?'أكمل المسار':'ابدأ المختبر'):'اكتمل المسار'} <Play size={16}/>
      </Link>
    </section>
  </div>;
}
