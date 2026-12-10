export type ReadingReadiness = {id:string;seen:boolean;imageState?:'loading'|'loaded'|'error';error?:string};
export type Requirement = {id:string;title:string;kind:string;blockId?:string;reason:string;action:string;target:'intro'|'block'|'end'|'save'|'review'|'practice'|'assessment'|'task';reviewItems?:{id:string;title:string}[];location:string};
const reviewKinds=new Set(['Checklist','Steps','Reveal','Accordion']);
/** Explains a server-reported omission using current, explicitly labelled client visibility state. It never awards progress. */
export function explainRequirements(section:any,missing:any[],items:any[],readiness:ReadingReadiness[],introSeen:boolean,introImageError=false):Requirement[]{
 if(!section)return[];
 const complete=new Set(items.map(x=>x.itemId)),blocks=section.blocks||[],states=new Map(readiness.map(x=>[x.id,x])),result:Requirement[]=[];
 const rows=missing.flatMap(g=>g.id===section.id?(g.items||[]):[]).filter(i=>!complete.has(i.id));
 const readingPending=rows.some(i=>blocks.some((b:any)=>b.id===i.id&&!['Video','Simulation'].includes(b.kind)));
 if(readingPending&&!introSeen)result.push({id:section.id+':intro',title:'مقدمة القسم'+(section.imageAssetId?' وصورتها':''),kind:'intro',location:'بداية القسم',reason:introImageError?'تعذر تحميل صورة المقدمة؛ أعد تحميلها ثم مرّر إلى نهاية المقدمة.':'مرّر إلى نهاية مقدمة القسم'+(section.imageAssetId?' بعد اكتمال تحميل صورتها.':'.'),action:introImageError?'إصلاح تحميل الصورة':'انتقل إلى نهاية المقدمة',target:'intro'});
 for(const row of rows){
  const block=blocks.find((b:any)=>b.id===row.id),index=block?blocks.indexOf(block)+1:0,checkpointBlock=blocks.find((b:any)=>(b.checkpoints||[]).some((c:any)=>c.id===row.id)),checkpoint=checkpointBlock?.checkpoints.find((c:any)=>c.id===row.id),practice=(section.practice||[]).find((p:any)=>p.id===row.id);
  let kind=practice?'practice':checkpoint?'checkpoint':block?.kind==='Video'?'video':block?.kind==='Simulation'?'simulation':block?'reading':['SectionTest','Practical'].includes(section.type)?'assessment':section.type==='Task'?'task':'section';
  let requirement:Requirement={id:row.id,title:row.title||block?.title||practice?.text||section.title,kind,blockId:block?.id||checkpointBlock?.id,reason:row.reason||'لم يُحفظ إنجاز هذا المتطلب بعد.',action:'انتقل إلى العنصر',target:'block',location:block?'الشرح · العنصر '+index:checkpointBlock?'الفيديو · الثانية '+Math.floor(checkpoint.seconds):practice?'التدريب · السؤال '+((section.practice||[]).indexOf(practice)+1):'القسم الحالي'};
  if(kind==='reading'){
   const state=states.get(block.id),reviews=reviewKinds.has(block.kind)?(block.focusItems||[]).filter((i:any)=>!complete.has(i.id)):[];
   if(state?.imageState==='error'){requirement.reason='تعذر تحميل الصورة؛ القراءة غير جاهزة للحفظ. أعد تحميلها من موضعها.';requirement.action='إصلاح تحميل الصورة'}
   else if(block.kind==='Image'&&state?.imageState!=='loaded'){requirement.reason='لم يكتمل تحميل الصورة بعد. افتح موضعها وانتظر التحميل أو أعد المحاولة عند ظهور خطأ.';requirement.action='انتقل إلى الصورة'}
   else if(state?.error){requirement.reason=state.error;requirement.action='انتقل إلى خطأ الحفظ'}
   else if(reviews.length){requirement.reason=block.kind==='Checklist'?'حدّد نقاط القائمة المتبقية ثم اقرأ حتى نهاية الجزء.':block.kind==='Steps'?'أكد الاطلاع على الخطوات المتبقية ثم اقرأ حتى نهاية الجزء.':'افتح التفسيرات المتبقية، ثم اقرأ حتى نهاية الجزء.';requirement.reviewItems=reviews.map((i:any)=>({id:i.id,title:i.title}));requirement.target='review';requirement.action='انتقل إلى المراجعة'}
   else if(!state?.seen){requirement.reason='لم تظهر نهاية هذا الجزء في الصفحة الحالية بعد. مرّر إلى نهايته بعد المراجعة.';requirement.action='انتقل إلى نهاية الجزء';requirement.target='end'}
   else{requirement.reason='جاهز للحفظ، لكن إقرار قراءة هذا الجزء لم يُحفظ بعد. استخدم «حفظ قراءة القسم» بعد استكمال بقية المتطلبات.';requirement.action='انتقل إلى حفظ القراءة';requirement.target='save'}
  }else if(kind==='simulation'){requirement.reason='افتح التطبيق وأكمل أهدافه ثم سلّمه؛ حفظ القراءة لا يُنجز المحاكاة.';requirement.action='انتقل إلى التطبيق'}else if(kind==='video'){const state=states.get(block.id);if(state?.error)requirement.reason=state.error;else requirement.reason='أكمل '+(block.requiredWatchPercent??100)+'% من زمن الفيديو المتحقق، وأجب عن أسئلته.';requirement.action='انتقل إلى الفيديو'}
  else if(kind==='checkpoint'){requirement.reason='أجب عن سؤال الفيديو عند الثانية '+Math.floor(checkpoint.seconds)+'؛ لا يمكن تجاوز موضعه بالسحب.';requirement.action='انتقل إلى موضع الفيديو'}
  else if(kind==='practice'){requirement.reason='لم تُقبل إجابة هذا التدريب بعد. أكمله بصورة مستقلة عن حفظ القراءة.';requirement.target='practice';requirement.action='انتقل إلى التدريب'}
  else if(kind==='assessment'){requirement.target='assessment';requirement.reason='الاختبار لم يُجتز بعد؛ راجع حالته ومحاولاته وحد النجاح. لا يغيّر «متابعة» نتيجته.';requirement.action='انتقل إلى حالة الاختبار'}
  else if(kind==='task'){requirement.target='task';requirement.reason='لم تُقبل إجابة التحدي بعد؛ افتح ملفه المخصص إذا كان مطلوبًا.';requirement.action='انتقل إلى التحدي'}
  else{requirement.target=introSeen?'save':'intro';requirement.reason=introImageError?'تعذر تحميل صورة مقدمة القسم؛ أعد تحميلها أولًا.':introSeen?'قرأت المقدمة؛ بقي حفظ إقرار القراءة من زر «حفظ قراءة القسم».':'مرّر إلى نهاية المقدمة وصورتها أولًا ثم احفظ القراءة.';requirement.action=introSeen?'انتقل إلى حفظ القراءة':'انتقل إلى مقدمة القسم'}
  result.push(requirement);
 }
 return result;
}
