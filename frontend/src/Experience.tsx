import {useEffect,useState,useRef,type CSSProperties} from 'react';
import {CircleCheck, CircleX, ClipboardCheck, ArrowLeft, Info, ShieldCheck} from 'lucide-react';
import {resultPresentation,visualPercent} from './interfacePresentation';
import {api,ApiError} from './api';
import {LocalLabChat} from './LocalLearning';
import {RichText,RichEditor} from './RichText';
import {useAction,ErrorBox,Field} from './ui';
export function ClarificationEditor({section,edit,disabled=false}:any){return <section className="panel"><h3>الأسئلة التوضيحية</h3><p>اختيارية؛ كشف الحل يخصم التكلفة مرة واحدة من درجة القسم، ولا يمنع تركها إكمال الدرس. لا تُضاف تكلفتها إلى توزيع ميزانية المحتوى.</p>{(section.clarifications||[]).map((q:any,i:number)=><div className="question" key={q.id}><Field label="السؤال"><input value={q.question} onChange={e=>edit((s:any)=>s.clarifications[i].question=e.target.value)}/></Field><Field label="تكلفة كشف الحل"><input type="number" min="0" max={section.points} step="0.01" value={q.cost} onChange={e=>edit((s:any)=>s.clarifications[i].cost=Number(e.target.value))}/></Field><RichEditor disabled={disabled} value={q.answer} label="الحل التوضيحي" onChange={v=>edit((s:any)=>s.clarifications[i].answer=v)}/><button type="button" onClick={()=>edit((s:any)=>s.clarifications.splice(i,1))}>حذف التوضيح</button></div>)}<button type="button" onClick={()=>edit((s:any)=>{s.clarifications??=[];s.clarifications.push({id:crypto.randomUUID(),question:'سؤال توضيحي جديد',answer:'اكتب الشرح هنا',cost:0});})}>إضافة سؤال توضيحي</button></section>}
export function ClarificationPanel({runId,section,items,closed,onChange,assistantEnabled=false,chatClosed=false}:any){
 const [answers,setAnswers]=useState<Record<string,string>>({}),[open,setOpen]=useState(''),{busy,run}=useAction();
 useEffect(()=>{setAnswers({});setOpen('');},[runId,section.id]);
 return <aside className="clarification-sidebar"><div className="assistant-heading"><span className="assistant-orb">✦</span><div><h3>مساحة التوضيح</h3><small>إجابات أعدّها مؤلف الدرس، وليست مولّدة بالذكاء الاصطناعي</small></div></div><div className="clarification-list">{!(section.clarifications||[]).length&&<p>لم يُضف المؤلف أسئلة توضيحية لهذا القسم.</p>}{(section.clarifications||[]).map((q:any)=>{const used=items.some((i:any)=>i.itemId===q.id&&i.kind==='Clarification');return <section className="clarification-card" key={q.id}><button disabled={busy||(closed&&!used)} aria-expanded={open===q.id} onClick={()=>{if(open===q.id){setOpen('');return;}if(answers[q.id]){setOpen(q.id);return;}if(!used&&!confirm(`كشف هذا الحل يخصم ${q.cost} نقطة من درجة القسم مرة واحدة. لن تصبح درجة القسم سالبة. هل تتابع؟`))return;run(async()=>{const x=await api(`/play/runs/${runId}/sections/${section.id}/clarifications/${q.id}/reveal`,'POST',{confirm:true});setAnswers(a=>({...a,[q.id]:x.answer}));setOpen(q.id);onChange();});}}>{q.question}<small>{used?'تم الكشف — دون خصم جديد':closed?'درجة القسم مغلقة':`تكلفة الكشف: ${q.cost} نقطة`}</small></button>{open===q.id&&answers[q.id]&&<div className="assistant-answer"><RichText value={answers[q.id]}/></div>}</section>})}</div>{assistantEnabled&&<LocalLabChat key={runId+':'+section.id} runId={runId} sectionId={section.id} closed={chatClosed}/>}</aside>;
}
export function AttemptResult({attempt,passPercentage,maximumPoints,labMaximum,onContinue,allowAnswerReview=true}:any){
 const [review,setReview]=useState<any>(null),[error,setError]=useState(''),[busy,setBusy]=useState(false),[consumed,setConsumed]=useState(false);
 const reviewRequest=useRef(crypto.randomUUID());
 const outcome=resultPresentation(attempt.passed);
 useEffect(()=>{const close=()=>{setReview(null);setConsumed(true);};window.addEventListener('pagehide',close);return()=>window.removeEventListener('pagehide',close);},[]);
 const openReview=async()=>{
  setBusy(true);setError('');
  try{const x=await api(`/play/attempts/${attempt.id}/review?requestId=${reviewRequest.current}`,'POST');setReview(x);setConsumed(true);}
  catch(e){setError((e as Error).message);setConsumed(e instanceof ApiError&&e.code==='REVIEW_CONSUMED');}
  finally{setBusy(false);}
 };
 return <section className={'attempt-result-page r8-result is-'+outcome.tone+(review?' is-review':'')} aria-labelledby="attempt-result-title">
  <header className="result-outcome">
   <span className="result-status-icon" aria-hidden="true">{review?<ClipboardCheck size={27}/>:attempt.passed?<CircleCheck size={28}/>:<CircleX size={28}/>}</span>
   <div><span className="eyebrow">نتيجة التقييم · المحاولة {attempt.number}</span><h1 id="attempt-result-title">{review?'مراجعة إجابات المحاولة':outcome.title}</h1><p>{review?'إجابتك وحالتها، دون كشف الحل الصحيح.':attempt.passed?'أحسنت. تم تثبيت نتيجتك.':allowAnswerReview?'راجع إجاباتك قبل المتابعة.':'تم تثبيت نتيجتك.'}</p></div>
  </header>
  <div className="result-metrics">
   <div className="result-your-score"><strong><bdi>{attempt.percentage}%</bdi></strong><span>نتيجتك</span><div className="result-score-track" aria-hidden="true" style={{'--score':visualPercent(attempt.percentage)+'%','--pass':visualPercent(passPercentage)+'%'} as CSSProperties}><i/><b title={'حد الاجتياز '+passPercentage+'%'}/></div></div>
   <div><strong><bdi>{passPercentage}%</bdi></strong><span>حد الاجتياز</span></div>
   <div><strong><bdi dir="ltr">{attempt.awardedPoints} / {maximumPoints}</bdi></strong><span>النقاط المكتسبة</span></div>
  </div>
  {attempt.labFinished&&<div className="result-lab-total"><ShieldCheck size={17}/><span>مجموع المختبر</span><strong><bdi dir="ltr">{attempt.runPoints} / {labMaximum}</bdi></strong></div>}
  {error&&<ErrorBox text={error}/>}
  {review&&<div className="result-review-list" role="region" tabIndex={0} aria-label="مراجعة أسئلة المحاولة">
   {review.questions.map((q:any,i:number)=><article className={'question result-review-question '+(q.correct?'is-correct':'is-incorrect')} key={q.id}>
    <header><h3>{i+1}. {q.text}</h3><span className={'badge '+(q.correct?'approved':'rejected')}>{q.correct?<CircleCheck size={15}/>:<CircleX size={15}/>} {q.correct?'إجابة صحيحة':'إجابة خاطئة أو ناقصة'}</span></header>
    <h4>إجابتك</h4>{q.selectedAnswers.length?q.selectedAnswers.map((o:any)=><div key={o.id} className="review-option"><span>{o.text}</span></div>):<p>لم تُجب عن هذا السؤال.</p>}
    {!q.correct&&q.guidance&&<div className="guidance"><strong>إرشاد بعد التسليم</strong><p>{q.guidance}</p></div>}
   </article>)}
  </div>}
  {!review&&<p className="result-review-hint"><Info size={15}/>{!allowAnswerReview?'المراجعة غير متاحة لهذا الاختبار؛ نتيجتك محفوظة.':consumed?'المراجعة مغلقة؛ ملخصك محفوظ.':'المراجعة مرة واحدة؛ بعد مغادرتها يبقى الملخص.'}</p>}
  <div className="result-actions">
   {allowAnswerReview&&!review&&!consumed&&<button type="button" className="primary result-review-action" disabled={busy} onClick={openReview}><ClipboardCheck size={17}/>{busy?'جارٍ فتح المراجعة…':'مراجعة إجاباتي'}</button>}
   <button type="button" className={review||consumed||!allowAnswerReview?'primary':'secondary'} disabled={busy} onClick={()=>{setReview(null);onContinue();}}>{attempt.labFinished?'إنهاء المختبر والعودة للرئيسية':'متابعة الوحدة'}<ArrowLeft size={17}/></button>
  </div>
  <details className="result-details"><summary>تفاصيل النتيجة{attempt.monitoring?.warningCount>0?' والمراقبة':''}</summary><div><p>{allowAnswerReview?'تظهر إجاباتك وحالتها فقط عند فتح المراجعة. الإرشاد متاح عند الخطأ دون كشف الحل الصحيح؛ الملخص والنقاط يبقيان محفوظين.':'تظهر النتيجة والنقاط فقط؛ لم يفعّل مؤلف الاختبار مراجعة الإجابات.'}</p>{attempt.monitoring?.warningCount>0&&<p>وقائع تحتاج مراجعة: {attempt.monitoring.warningCount}. لا تضيف وقتًا ولا تخصم درجات تلقائيًا.</p>}</div></details>
 </section>;
}
