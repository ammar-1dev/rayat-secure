import { useAutoTour } from "./tours";
import { TOUR_EXAM } from "./tour-data";
import {useEffect,useMemo,useRef,useState} from 'react';
import {createPortal} from 'react-dom';
import {Bookmark,BookmarkCheck,ChevronLeft,ChevronRight,Check,Send,Circle,ShieldCheck,Lock} from 'lucide-react';
import {questionFooterAction,examFooterActions} from './assessmentPresentation';
import {answeredPercent} from './interfacePresentation';
import {AssetImage} from './AssetPicker';

export function ExamQuestions({attempt,answers,setAnswers,disabled,optionsShown,setOptionsShown,reviewIds,setReviewIds,currentId,setCurrentId,onSubmit}:any){
  useAutoTour(TOUR_EXAM);
 const stage=useRef<HTMLDivElement>(null);
 /* 17.4.59 — على الجوال تُطوى الخريطة أسفل الورقة (لتفادي بطاقة الأزرار العائمة فوقها) */
 const [mapOpen,setMapOpen]=useState(false);
 /* 17.4.59 — العدّاد المرئي: نُبقي الثواني في الحالة لنلوّن آخر 5 دقائق (نبض أحمر)
    ولنعرض القيمة داخل الشريط الجانبي بدل كتابتها في DOM يدويًا. المصدر enforcedExpiry
    (المحاكاة الحرة بلا مؤقت => null => لا ساعة ولا نبض). */
 const [remaining,setRemaining]=useState<number|null>(null);
 // Keep navigation in view; long questions remain readable in the paper's own scroll area.
 // No browser fullscreen API, monitoring event suppression, timer or server-state changes.
 useEffect(()=>{
  const element=stage.current;if(!element)return;
  let frame=0,live=true;
  const fit=()=>{cancelAnimationFrame(frame);frame=requestAnimationFrame(()=>{
   if(!live)return;
   const top=element.getBoundingClientRect().top+window.scrollY;
   const height=Math.max(280,Math.floor(innerHeight-Math.max(0,top)-18));
   element.style.setProperty('--r8-exam-height',height+'px');
  })};
  window.scrollTo({top:0,behavior:'instant'});fit();
  const observer=new ResizeObserver(fit);
  for(const selector of ['.vg-header','.learner-page>.page-heading','.lesson-section-heading','.attempt-bar','.r7-lesson-toolbar']){
   const node=document.querySelector(selector);if(node)observer.observe(node);
  }
  window.addEventListener('resize',fit);window.visualViewport?.addEventListener('resize',fit);
  document.fonts?.ready.then(()=>{if(live)fit()});
  return()=>{live=false;cancelAnimationFrame(frame);observer.disconnect();window.removeEventListener('resize',fit);window.visualViewport?.removeEventListener('resize',fit)};
 },[attempt.id]);
 // ساعة الـHUD: تُحسب محليًا من enforcedExpiry فقط (بلا تأثير على منطق الوقت أو الحفظ).
 // 17.4.57 — كانت تقرأ expiresAt الخام: في المحاكاة الحرة (بلا رصد) كانت الساعة تظهر 0:00
 // رغم أن الخادم لا يفرض مهلة. الآن بلا enforcedExpiry => «بلا مؤقت» لا «0:00».
 const hudEnd=attempt?.enforcedExpiry?new Date(attempt.enforcedExpiry).getTime():0;
 useEffect(()=>{
  if(!hudEnd){setRemaining(null);return}
  const tick=()=>setRemaining(Math.max(0,Math.floor((hudEnd-Date.now())/1000)));
  tick();const id=setInterval(tick,1000);
  return()=>clearInterval(id);
 },[hudEnd]);
 const clock=(s:number)=>`${Math.floor(s/60)}:${String(s%60).padStart(2,'0')}`;
 /* آخر 5 دقائق: تنبيه بصري (نبض) فقط — لا تغيير في منطق الوقت أو التسليم */
 const lowTime=remaining!=null&&remaining<=300;
 const qs=attempt.questions||[],index=Math.max(0,qs.findIndex((q:any)=>q.id===currentId)),question=qs[index];
 if(!question)return null;
 const marked=reviewIds.includes(question.id);
 /* 17.4.57 — عدّاد الإجابات الفوري.
    كان يُشتق حصريًا من props.answers القادمة من الخادم؛ مع الحفظ المؤجل (500ms) والتحقق
    الخادمي كانت بعض النقرات لا تنعكس فورًا فيظهر «0» رغم وجود إجابات.
    الآن: answeredCount محلي يزيد عند أول اختيار لكل سؤال (onClick، لا in-effect)
    ويُعاد ضبطه من الخادم فقط عندما يتغيّر معرّف المحاولة — فلا حلقة ولا ضياع. */
 const [answeredCount,setAnsweredCount]=useState(0);
 useEffect(()=>{setAnsweredCount(0)},[attempt.id]);
 /* القيمة المعروضة = الأكبر بين المحلي والاشتقاقي: لا تتراجع أبدًا أثناء الجلسة،
    وتتزامن تلقائيًا إذا أعاد الخادم إجابات أكثر (استئناف/تحديث). */
 const answered=useMemo(()=>{
  const fromProps=qs.filter((q:any)=>answers[q.id]?.length).length;
  return Math.max(answeredCount,Math.min(fromProps,qs.length));
 },[answeredCount,answers,qs]);
 const pick=(qid:string,next:string[])=>{
  const had=!!(answers[qid]?.length),has=next.length>0;
  if(!had&&has)setAnsweredCount(n=>Math.min(n+1,qs.length));
  else if(had&&!has)setAnsweredCount(n=>Math.max(0,n-1));
  setAnswers((a:any)=>({...a,[qid]:next}));
 };
 return <>
 <div ref={stage} className="assessment-stage r8-assessment-stage">
  <aside className={'exam-question-map'+(mapOpen?' is-open':'')} aria-label="خريطة أسئلة الاختبار" data-tour="e-rules">
   <button type="button" className="exam-map-toggle" aria-expanded={mapOpen} onClick={()=>setMapOpen(v=>!v)}>
     {mapOpen?'إخفاء الخريطة':'إظهار الخريطة'}
   </button>
   <header><h3>خريطة الأسئلة</h3><p>أجبت عن <bdi>{answered} / {qs.length}</bdi></p></header>
   {remaining!=null&&(
     <div className={'exam-map-timer'+(lowTime?' is-low':'')} role="timer" aria-live="off">
       <span>الوقت المتبقي</span>
       <bdi dir="ltr">{clock(remaining)}</bdi>
     </div>
   )}
   <div className="question-map-progress" aria-hidden="true"><i style={{width:answeredPercent(answered,qs.length)+'%'}}/></div>
   <nav aria-label="الانتقال إلى سؤال">{qs.map((q:any,i:number)=><button type="button" key={q.id} disabled={disabled} className={(q.id===question.id?'current ':'')+(answers[q.id]?.length?'answered ':'')+(reviewIds.includes(q.id)?'marked':'')} aria-current={q.id===question.id?'step':undefined} aria-label={'السؤال '+(i+1)+(answers[q.id]?.length?'، مجاب':'، غير مجاب')+(reviewIds.includes(q.id)?'، للمراجعة':'')} onClick={()=>setCurrentId(q.id)}>{i+1}{reviewIds.includes(q.id)&&<Bookmark size={9}/>}</button>)}</nav>
   <div className="question-map-legend"><span><Check size={11}/>مجاب</span><span><Bookmark size={11}/>للمراجعة</span><span><Circle size={9}/>غير مجاب</span></div>
   <small>الحالة ليست تصحيحًا.</small>
  </aside>
  <section className="exam-paper">
   <header className="exam-paper-head"><span>السؤال <bdi>{index+1} / {qs.length}</bdi></span><button type="button" className={'question-bookmark'+(marked?' active':'')} aria-pressed={marked} disabled={disabled} onClick={()=>setReviewIds((ids:string[])=>ids.includes(question.id)?ids.filter(id=>id!==question.id):[...ids,question.id])}>{marked?<BookmarkCheck size={17}/>:<Bookmark size={17}/>} {marked?'محدد للمراجعة':'علامة للمراجعة'}</button></header>
   <div className="question" key={question.id} tabIndex={0} data-tour="e-questions" aria-label={'محتوى السؤال '+(index+1)}>
    <span className="question-type-chip">{(question.type==='TrueFalse'?'صح أو خطأ':question.type==='MultipleChoice'?'اختيار متعدد':'اختيار واحد')}</span>
    <h3><span>{index+1}</span>{attempt.monitoring?.splitView&&optionsShown[question.id]?'نص السؤال مخفي أثناء عرض الخيارات':(String(question.text||'').trim()||'حدد الإجابة الصحيحة لهذا السؤال.')}</h3>
    {!(attempt.monitoring?.splitView&&optionsShown[question.id])&&String(question.textAr||'').trim()&&<p className="question-ar" dir="rtl" lang="ar">{question.textAr}</p>}
    {!String(question.text||'').trim()&&<small className="question-type-note" role="status">نص السؤال لم يُحفظ في هذه النسخة من المحتوى؛ الخيارات أدناه هي المتاحة — أبلغ المشرف لإعادة نشر النسخة المصححة.</small>}
    {question.imageAssetId&&(!attempt.monitoring?.splitView||!optionsShown[question.id])&&<AssetImage id={question.imageAssetId} className="question-image" alt="صورة السؤال"/>}
    {question.type==='TrueFalse'&&<small className="question-type-note">سؤال صح أو خطأ — اختر إجابة واحدة.</small>}
    {question.type==='MultipleChoice'&&<small className="question-type-note">يمكنك اختيار أكثر من إجابة.</small>}
    {attempt.monitoring?.splitView&&<button type="button" className="split-question-action" onClick={()=>setOptionsShown((x:any)=>({...x,[question.id]:!x[question.id]}))}>{optionsShown[question.id]?'العودة إلى السؤال':'إظهار خيارات الإجابة'}</button>}
    <div className="question-options">{(!attempt.monitoring?.splitView||optionsShown[question.id])?question.options.map((o:any,j:number)=>{
     const selected=answers[question.id]?.includes(o.id)||false;
     return <label className={'answer-option '+(selected?'checked':'')} key={o.id}>
      <input disabled={disabled} type={question.type==='MultipleChoice'?'checkbox':'radio'} name={question.id} checked={selected} onChange={e=>pick(question.id,question.type==='MultipleChoice'?e.target.checked?[...(answers[question.id]||[]),o.id]:(answers[question.id]||[]).filter((id:string)=>id!==o.id):[o.id])}/>
      <span className="option-letter" aria-hidden="true">{selected?<Check size={16}/>:['أ','ب','ج','د','هـ','و','ز','ح','ط','ي','ك','ل'][j]}</span>
      <span className="option-copy">{question.type==='TrueFalse'?({True:'✔ صحيح',False:'✘ خطأ'} as any)[String(o.text).trim()]||o.text:<>{o.text}{String(o.textAr||'').trim()&&<><br/><span className="option-ar" dir="rtl" lang="ar">{o.textAr}</span></>}</>}</span><span className="option-selected-label" aria-hidden="true">{selected?'اختيارك':''}</span>
      {o.imageAssetId&&<AssetImage id={o.imageAssetId} className="option-image" alt="صورة الخيار"/>}
     </label>
    }):<p className="split-question-note">اعرض الخيارات للإجابة.</p>}</div>
   </div>
   <footer className="exam-paper-nav">
    <button type="button" className="exam-nav-btn is-prev" disabled={disabled||index===0} onClick={()=>setCurrentId(qs[index-1].id)}><ChevronRight size={16}/>السؤال السابق</button>
    <div className="exam-nav-progress" role="group" aria-label="مؤشر إتمام الحل">
      <span className="exam-nav-progress-label">مؤشر إتمام الحل</span>
      <div className="exam-nav-progress-track" aria-hidden="true"><i style={{width:answeredPercent(answered,qs.length)+'%'}}/></div>
      <bdi className="exam-nav-progress-count">{answered} / {qs.length}</bdi>
    </div>
    <div className="exam-nav-actions">
      {examFooterActions(index,qs.length).next
        ? <button type="button" className="question-next exam-nav-btn is-next" disabled={disabled} onClick={()=>setCurrentId(qs[index+1].id)}>السؤال التالي<ChevronLeft size={16}/></button>
        : <button type="button" className="question-next exam-nav-btn is-next" disabled aria-describedby="exam-last-hint">السؤال التالي<ChevronLeft size={16}/></button>}
      {examFooterActions(index,qs.length).submit&&(
        <button type="button" data-tour="e-submit" className="exam-submit-ghost exam-nav-btn" disabled={disabled||!onSubmit} onClick={onSubmit}>
          <Send size={15}/>تسليم الاختبار
        </button>
      )}
    </div>
    {examFooterActions(index,qs.length).next
      ? null
      : <small id="exam-last-hint" className="exam-last-hint">هذا آخر سؤال — راجع خريطة الأسئلة ثم سلّم.</small>}
   </footer>
  </section>
 </div>
 {/* 17.4.59 — شريط الجوال العائم: تنقّل سريع دون حجب محتوى الورقة */}
 <div className="exam-mobile-fab" role="navigation" aria-label="تنقل سريع">
  <button type="button" aria-label="السؤال السابق" disabled={disabled||index===0} onClick={()=>setCurrentId(qs[index-1].id)}><ChevronRight size={17}/></button>
  <button type="button" className="fab-count" onClick={()=>{setMapOpen(true);document.querySelector('.exam-question-map')?.scrollIntoView({block:'start',behavior:'smooth'})}}>
    <bdi>{index+1} / {qs.length}</bdi>
  </button>
  {examFooterActions(index,qs.length).next
    ? <button type="button" aria-label="السؤال التالي" disabled={disabled} onClick={()=>setCurrentId(qs[index+1].id)}><ChevronLeft size={17}/></button>
    : <button type="button" aria-label="تسليم الاختبار" disabled={disabled||!onSubmit} className="fab-submit" onClick={onSubmit}><Send size={16}/></button>}
 </div>
 {/* ═══ شريط حالة بيئة الاختبار (HUD) — يُرسم في body عبر Portal ═══ */}
 {createPortal(
  <div className="exam-hud" role="status" aria-live="polite">
   <span className="exam-hud-chip is-secure"><i className="exam-hud-dot" aria-hidden="true"/>SECURE EXAM MODE: ACTIVE</span>
   <span className="exam-hud-sep" aria-hidden="true"/>
   <span className="exam-hud-chip is-time"><Lock size={13} aria-hidden="true"/><span className="exam-hud-label">TIME REMAINING</span><bdi dir="ltr" className={'exam-hud-mono'+(lowTime?' is-low':'')} data-exam-clock>{remaining!=null?clock(remaining):'--:--'}</bdi></span>
   <span className="exam-hud-sep" aria-hidden="true"/>
   <span className="exam-hud-chip is-anticheat"><ShieldCheck size={14} aria-hidden="true"/>ANTI-CHEAT: ENABLED</span>
   <span className="exam-hud-sep" aria-hidden="true"/>
   <span className="exam-hud-chip is-progress"><bdi>{answered}</bdi> / <bdi>{qs.length}</bdi> <span className="exam-hud-label">ANSWERED</span></span>
  </div>,
  document.body)}
 </>;
}
