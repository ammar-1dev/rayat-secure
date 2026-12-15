import {createContext,useContext,useEffect,useRef,useState,type ReactNode} from 'react';
import {createPortal} from 'react-dom';
import {useLocation} from 'react-router-dom';
import {BookOpen,ShieldCheck,DoorOpen,LibraryBig,ClipboardList,UserRound,ArrowLeft,ArrowRight,X,Check,Clock3,Map,Bookmark,CheckCircle2} from 'lucide-react';
import {api} from './api';
import {useAuth} from './ui';
import {useDialogFocus} from './useDialogFocus';

const topics=[
 {id:'learn',title:'رحلتك داخل المختبر',icon:BookOpen,lead:'استكشف، سجّل، ثم ابدأ عندما تكون مستعدًا.',points:['كل شرح القسم معًا؛ زر اللغة يغيّر شرح القسم كاملًا. افتح نشاط المحاكاة من داخل الشرح.','افتح الخريطة يمينًا والمساعد يسارًا عند الحاجة.','راجع العناصر المطلوبة، ثم احفظ الاطلاع؛ فتح النص وحده لا يحفظ قراءته.']},
 {id:'exam',title:'قبل أن يبدأ الاختبار',icon:ShieldCheck,lead:'الوقت والمحاولات والنتيجة يحددها الخادم.',points:['سؤال واحد وخريطة مرقمة؛ علّم سؤالًا للمراجعة وراقب حالة الحفظ.','بدء الاختبار أو فتح تطبيق التقييم العملي يبدأ مهلة المحاولة؛ الإغلاق أو التصغير لا يوقفان موعد التقييم.','في آخر سؤال سلّم الاختبار كاملًا وأكد. المراجعة مرة واحدة دون كشف حلول غير مختارة.']},
 {id:'rooms',title:'الغرف والمجموعات',icon:DoorOpen,lead:'الدكتور يحدد المحتوى والطلاب، ثم يشارك رمز الدخول.',points:['أدخل رمز الغرفة من10 أرقام؛ يلزم وجودك في قائمة المشاركين.','المجموعة وسيلة لاختيار الطلاب، وليست حسابًا أو نتيجة مشتركة.','وقت الغرفة يستمر للجميع؛ قراءة هذا الدليل لا تمدده ولا توقفه.']},
 {id:'library',title:'المكتبة',icon:LibraryBig,lead:'ابحث عن مورد موثوق وارجع إليه وقت الحاجة.',points:['استخدم البحث والفئات للوصول إلى الموارد المتاحة لحسابك.','افتح تفاصيل المورد ثم المعاينة أو التنزيل المصرح.','احترم حقوق الملفات وخصوصيتها؛ لا تشارك رابطًا خاصًا أو كلمة مرور.']},
 {id:'assignments',title:'التكاليف الجامعية',icon:ClipboardList,lead:'تظهر هذه الخدمة عندما تُفعّلها الإدارة.',points:['انضم إلى التكليف المسموح لك وفق رمز الدكتور وتعليماته.','راجع الموعد واسم الملف والصيغة قبل رفع تسليمك.','انتظر اكتمال الرفع والتسليم واحتفظ بالإيصال؛ اختيار ملف وحده لا يكفي.']},
 {id:'account',title:'حسابك بأمان',icon:UserRound,lead:'معلومات واضحة، وأدواتك في مكان واحد.',points:['هوية الطالب المعتمد يصححها المسؤول؛ لا تُعدّلها من حسابك.','اختر خلفية معتمدة، وغيّر كلمة مرورك وأدر جلسات حسابك.','تابع الإشعارات، وأعد فتح «دليل المنصة» متى احتجت خارج محاولة اختبار جارية.']},
] as const;
function GuideArt({index}:{index:number}){const Icon=topics[index].icon;return <svg className="r10-guide-art" viewBox="0 0 340 255" fill="none" aria-hidden="true"><defs><linearGradient id="r10-guide-g" x1="15" y1="10" x2="325" y2="240" gradientUnits="userSpaceOnUse"><stop stopColor="currentColor" stopOpacity=".12"/><stop offset="1" stopColor="currentColor" stopOpacity=".02"/></linearGradient></defs><path d="M45 28H310V210L287 233H20V53Z" fill="url(#r10-guide-g)" stroke="currentColor" strokeOpacity=".3"/><path d="M20 67H310M266 67V210" stroke="currentColor" strokeOpacity=".23"/><circle cx="39" cy="48" r="4" fill="currentColor"/><circle cx="54" cy="48" r="4" fill="currentColor" opacity=".45"/><path d="M192 48H287" stroke="currentColor" strokeWidth="4" strokeLinecap="round" opacity=".28"/>{[91,121,151].map((y,i)=><rect key={y} x="278" y={y} width="17" height="17" rx="4" fill="currentColor" opacity={i===index%3?.75:.18}/>)}<circle cx="139" cy="139" r="43" fill="var(--surface)" stroke="currentColor" strokeWidth="1.5"/><Icon x={116} y={116} width={46} height={46} strokeWidth={1.5}/>{index===1?<><Clock3 x={51} y={91} width={23} height={23}/><Bookmark x={207} y={91} width={22} height={22}/><CheckCircle2 x={207} y={172} width={23} height={23}/></>:<><Map x={51} y={91} width={23} height={23}/><CheckCircle2 x={208} y={93} width={23} height={23}/><BookOpen x={209} y={172} width={23} height={23}/></>}<path d="M75 106L99 120M180 119L205 108M179 161L207 179" stroke="currentColor" strokeDasharray="4 5" strokeOpacity=".5"/><path d="M62 194H174M62 205H151" stroke="currentColor" strokeOpacity=".22" strokeWidth="4" strokeLinecap="round"/><path d="M298 29H311V42M20 218V233H35" stroke="currentColor" strokeWidth="2"/><circle cx="42" cy="217" r="12" fill="var(--surface)" stroke="currentColor"/><Check x={35} y={210} width={14} height={14}/></svg>}

type Action=()=>void|Promise<void>;
type Pending={action:Action;resolve:()=>void;reject:(error:unknown)=>void};
const GuideContext=createContext<{beforeExam:(action:Action)=>Promise<void>;openHelp:()=>Promise<void>}>({beforeExam:async action=>{await action()},openHelp:async()=>{}});
export const useStudentGuide=()=>useContext(GuideContext);
export function StudentGuideProvider({children}:{children:ReactNode}){
 const {user}=useAuth(),location=useLocation(),[open,setOpen]=useState(false),[version,setVersion]=useState(1),[beforeExam,setBeforeExam]=useState(false),pending=useRef<Pending|null>(null),checking=useRef(false),generation=useRef(0);
 const cancel=()=>{generation.current++;setOpen(false);const task=pending.current;pending.current=null;task?.resolve()};
 useEffect(()=>{cancel()},[location.pathname,user?.id]);
 useEffect(()=>()=>{generation.current++;pending.current?.resolve();pending.current=null},[]);
 async function request(action?:Action){
  if(user?.role!=='Student'||user.approval!=='Approved'){if(action)await action();return}
  if(open||checking.current||pending.current)throw Error('الدليل مفتوح أو جارٍ التحقق؛ تابع النافذة الحالية.');
  checking.current=true;const serial=generation.current;
  try{
   const status=await api('/student-guide');if(serial!==generation.current)return;
   if(action&&(!status.required||status.hasActiveAttempt)){await action();return}
   if(status.hasActiveAttempt)throw Error('أكمل محاولة الاختبار الجارية أولًا؛ فتح الدليل لا يوقف المؤقت.');
   setVersion(status.version);setBeforeExam(!!action);setOpen(true);
   if(action)await new Promise<void>((resolve,reject)=>{pending.current={action,resolve,reject}});
  }finally{checking.current=false}
 }
 async function finish(){
  const serial=generation.current;await api('/student-guide/complete','POST',{version});if(serial!==generation.current)return;
  const task=pending.current;pending.current=null;setOpen(false);if(task){try{await task.action();task.resolve()}catch(error){task.reject(error)}}
 }
 return <GuideContext.Provider value={{beforeExam:action=>request(action),openHelp:()=>request()}}>{children}{open&&<GuideDialog version={version} beforeExam={beforeExam} onClose={cancel} onFinish={finish}/>}</GuideContext.Provider>
}
function GuideDialog({beforeExam,onClose,onFinish}:{version:number;beforeExam:boolean;onClose:()=>void;onFinish:()=>Promise<void>}){
 const ref=useRef<HTMLDivElement>(null),[index,setIndex]=useState(0),[busy,setBusy]=useState(false),[error,setError]=useState('');useDialogFocus(ref,()=>{if(!busy)onClose()});const topic=topics[index],Icon=topic.icon;
 return createPortal(<div className="r10-guide-overlay" dir="rtl"><div ref={ref} className="r10-guide-dialog" role="dialog" aria-modal="true" aria-labelledby="r10-guide-title" aria-describedby="r10-guide-context" tabIndex={-1}><header><div><span className="eyebrow">دليل المنصة المصوّر</span><h2 id="r10-guide-title">خطوتك الأولى، بوضوح</h2></div><button className="icon" aria-label="إغلاق دليل المنصة" disabled={busy} onClick={onClose}><X size={20}/></button></header><p id="r10-guide-context" className="r10-guide-context">{beforeExam?'قبل أول اختبار — لم نبدأ محاولة أو مؤقتها.':'جولة سريعة في أدواتك، ويمكنك العودة إليها لاحقًا.'}</p><nav className="r10-guide-topics" aria-label="موضوعات دليل المنصة">{topics.map((t,i)=><button type="button" key={t.id} aria-current={index===i?'step':undefined} disabled={busy} onClick={()=>setIndex(i)}><t.icon size={17}/><span>{t.title}</span></button>)}</nav><div className="r10-guide-body" tabIndex={0} role="region" aria-label="شرح موضوع الدليل"><GuideArt index={index}/><section aria-live="polite"><span className="r10-guide-topic-icon"><Icon size={24}/></span><h3>{topic.title}</h3><p>{topic.lead}</p><ol>{topic.points.map((point,i)=><li key={point}><span aria-hidden="true">{i+1}</span><p>{point}</p></li>)}</ol></section></div>{error&&<p role="alert" className="r10-inline-error">{error}</p>}<footer><span className="r10-guide-count"><bdi>{index+1} / {topics.length}</bdi><small>شرح الأدوات، لا إجابات الاختبار</small></span><div className="actions"><button type="button" className="secondary" disabled={busy||index===0} onClick={()=>setIndex(i=>i-1)}><ArrowRight size={16}/>السابق</button>{index<topics.length-1?<button type="button" className="primary" disabled={busy} onClick={()=>setIndex(i=>i+1)}>التالي<ArrowLeft size={16}/></button>:<button type="button" className="primary" disabled={busy} onClick={async()=>{setError('');setBusy(true);try{await onFinish()}catch(e){setError((e as Error).message)}finally{setBusy(false)}}}>{busy?'جارٍ الحفظ…':beforeExam?'فهمت، متابعة إلى الاختبار':'تم الاطلاع'}<Check size={17}/></button>}</div></footer></div></div>,document.body)
}
