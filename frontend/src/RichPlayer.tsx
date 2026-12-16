import {SimulationLauncher} from "./SimulationWorkspace";
import {RequiredImage} from './RequiredImage';
import {goToRequirement} from './ContinueRequirements';
import {explainRequirements,type ReadingReadiness} from './continuation';
import {ReadingEnd} from "./ReadingEnd";
import { FocusBlock, isFocus } from "./FocusBlocks";
import {VgProgress} from './VgControls';
import { LinkCard, DownloadCard } from "./LinkCard";
import { RichText } from "./RichText";
import { BilingualText, useContentLanguage } from "./Bilingual";
import { focusContentBlock, contentText, completedBlockCount, pendingReadingBlocks } from "./lessonLayout";
import { useEffect, useRef, useState } from "react";
import { Check, CheckCircle2, Download, Play, Video, LoaderCircle, X } from "lucide-react";
import { useToasts } from "./QuizToasts";
import { api, download } from "./api";
import { useAction, Field, ErrorBox } from "./ui";
export function RichLesson({
  runId,
  section,
  items,
  videos = [],
  finished,
  onChange,
  introSeen = true,
  onReadinessChange,
  onMarkRead,
  readIds = [],
}: {
  runId: string;
  section: any;
  introSeen?:boolean;
  onReadinessChange?:(state:ReadingReadiness[])=>void;
  onMarkRead?:(blockId:string)=>void;
  readIds?:string[];
  items: any[];
  videos?: any[];
  finished: boolean;
  onChange: () => void;
}) {
  const language = useContentLanguage();
  const { busy, run } = useAction();
  const [savedReading, setSavedReading] = useState<string[]>([]);
  const [savingCount, setSavingCount] = useState(0);
  const [savingTotal, setSavingTotal] = useState(0);
  const [reviewErrors,setReviewErrors]=useState<Record<string,{message:string;itemId:string;active:boolean}>>({});
  /* 17.4.53 — حفظ الخطوة يجري في الخلفية: دوّار على المربع نفسه دون حظر بقية الواجهة */
  const [reviewBusy,setReviewBusy]=useState<Record<string,string|null>>({});
  const [seen,setSeen]=useState<string[]>([]),[imageStates,setImageStates]=useState<Record<string,'loaded'|'error'>>({}),[mediaErrors,setMediaErrors]=useState<Record<string,string>>({});
  const blocks = section.blocks || [];
  const reviewed=items.filter(i=>i.kind==='ReviewItem').map(i=>i.itemId);
  const markSeen=(id:string)=>setSeen(ids=>ids.includes(id)?ids:[...ids,id]);
  const readyToRead=(b:any)=>seen.includes(b.id)&&(b.kind!=='Image'||imageStates[b.id]==='loaded')&&(!['Checklist','Steps','Reveal','Accordion'].includes(b.kind)||(b.focusItems||[]).every((i:any)=>reviewed.includes(i.id)));
  /* 17.4.53 — كان run() يرفع busy العام فيُلوّن كل أزرار الصفحة ويُعطّل الواجهة
     أثناء انتظار الشبكة، فيبدو كأن الصفحة تجمّدت. الآن: حالة لكل عنصر + finally مضمون. */
  const updateReview=(b:any,itemId:string,active:boolean)=>{
    setReviewBusy(old=>old[b.id]?old:{...old,[b.id]:itemId});
    setSeen(ids=>ids.filter(id=>id!==b.id));
    return (async()=>{
      try{
        await api(`/play/runs/${runId}/sections/${section.id}/blocks/${b.id}/review-items`,'POST',{itemId,active});
        setReviewErrors(old=>{const next={...old};delete next[b.id];return next});
        onChange();
      }catch(error){
        const message=error instanceof TypeError?'تعذر الاتصال بالخادم. تحقق من الشبكة ثم أعد حفظ هذا العنصر.':(error as Error).message;
        setReviewErrors(old=>({...old,[b.id]:{message,itemId,active}}));
      }finally{
        setReviewBusy(old=>{const next={...old};delete next[b.id];return next});
      }
    })();
  };
  const effectiveItems = [...items, ...savedReading.map(itemId => ({itemId}))];
  const pending = pendingReadingBlocks(blocks, effectiveItems);
  const completed = completedBlockCount(blocks, effectiveItems);
  const reading = blocks.filter((b: any) => !['Video','Simulation'].includes(b.kind));
  const outstanding=pending.filter(b=>!readyToRead(b));
  const readiness:ReadingReadiness[]=blocks.map((b:any)=>({id:b.id,seen:seen.includes(b.id),...(b.kind==='Image'?{imageState:imageStates[b.id]||'loading'}:{}),...(mediaErrors[b.id]||reviewErrors[b.id]?{error:mediaErrors[b.id]||('لم يُحفظ تفاعل المراجعة: '+reviewErrors[b.id].message)}:{})}));
  const readinessJson=JSON.stringify(readiness);
  useEffect(()=>{onReadinessChange?.(JSON.parse(readinessJson))},[readinessJson,onReadinessChange]);
  const jumpToFirst=()=>{const req=explainRequirements(section,[{id:section.id,items:pending.map(b=>({id:b.id,title:b.title}))}],effectiveItems,readiness,introSeen)[0];if(req)goToRequirement(req)};
  if (!blocks.length) return null;
  return <div className="rich-lesson continuous-lesson">
    <div className="lesson-progress-strip"><div><strong>محتوى القسم كاملًا</strong><span>اقرأ وتفاعل بالترتيب الذي يناسبك</span></div><span className="reading-count"><bdi dir="ltr">{completed} / {blocks.length}</bdi> مكتمل</span><VgProgress label="تقدّم عناصر القسم" value={completed} max={blocks.length}/></div>
    <div className="continuous-blocks">{blocks.map((b: any, index: number) => {
      const done = effectiveItems.some(i => i.itemId === b.id);
      const title = contentText(b.title, b.titleEn, language);
      const text = contentText(b.text, b.textEn, language);
      return <section id={'lx-block-' + b.id} className={'learning-block reading-card kind-' + b.kind.toLowerCase()} key={b.id} tabIndex={-1} data-block-id={b.id} aria-label={title.text || 'عنصر الشرح ' + (index + 1)}>
        <div className="reading-card-meta"><span className="reading-index">{String(index + 1).padStart(2, '0')}</span><span>{isFocus(b.kind) ? 'مراجعة ذاتية · دون نقاط' : b.kind === 'Video' ? 'فيديو تفاعلي' : b.kind === 'Image' ? 'صورة توضيحية' : b.kind==='Simulation'?'تطبيق بالمحاكاة':'شرح'}</span><span className={'reading-state' + (done ? ' is-complete' : '')}>{done ? <><CheckCircle2 size={15}/>{b.kind==='Simulation'?'اكتمل التطبيق':'تم الاطلاع'}</> : !isFocus(b.kind) ? b.points + ' نقطة' : ''}</span></div>
        {!isFocus(b.kind) && <h3 className="reading-card-title" dir={title.language === 'en' ? 'ltr' : 'rtl'}>{title.text || (b.kind === 'Image' ? 'صورة توضيحية' : b.kind === 'Video' ? 'فيديو الدرس' : 'شرح الدرس')}</h3>}
        {b.kind === 'Simulation' ? <SimulationLauncher activity={b.simulation} runId={runId} sectionId={section.id} activityId={b.id} finished={finished} completed={done} onChange={onChange}/> : b.kind === 'Video' ? <VerifiedVideo runId={runId} sectionId={section.id} block={b} items={items} initialWatched={videos.find((v: any) => v.blockId === b.id)?.verifiedSeconds || 0} done={done} disabled={finished || done} onChange={onChange} onComplete={onChange} onErrorState={(error:string)=>setMediaErrors(old=>old[b.id]===error?old:{...old,[b.id]:error})}/>
          : isFocus(b.kind) ? <FocusBlock block={focusContentBlock(b,language)} sessionKey={runId + ':' + section.id + ':' + b.id} continuous reviewedIds={done?(b.focusItems||[]).map((i:any)=>i.id):reviewed} onReviewItem={(itemId,active)=>updateReview(b,itemId,active)} locked={done||finished} pendingItemId={reviewBusy[b.id]||null} saveErrorItemId={reviewErrors[b.id]?.itemId||null}/>
          : b.kind === 'Text' ? <BilingualText ar={b.text || ''} en={b.textEn}/>
          : <figure className="lesson-figure"><RequiredImage className="lesson-image" src={b.url} alt={title.text || 'صورة تعليمية'} onStatus={status=>setImageStates(old=>old[b.id]===status?old:{...old,[b.id]:status})}/>{text.text && <figcaption dir={text.language === 'en' ? 'ltr' : 'rtl'}><RichText value={text.text}/></figcaption>}</figure>}
        {reviewErrors[b.id]&&<div className="r10-inline-error" role="alert"><strong>لم يُحفظ تفاعل المراجعة في «{title.text}»</strong><p>{reviewErrors[b.id].message}</p><button type="button" className="secondary" disabled={busy} onClick={()=>updateReview(b,reviewErrors[b.id].itemId,reviewErrors[b.id].active)}>إعادة حفظ المراجعة</button></div>}
        {!['Video','Simulation'].includes(b.kind)&&onMarkRead&&(
          <div className="lx-read-row">
            {(()=>{const isDone=done||readIds.includes(b.id);return (
              <button type="button"
                className={'lx-read-btn'+(isDone?' is-done':'')}
                aria-pressed={isDone}
                disabled={isDone}
                onClick={()=>onMarkRead(b.id)}>
                <span className="lx-read-tick" aria-hidden="true">{isDone?'✓':''}</span>
                <span>{isDone?'تمّت القراءة':'تم القراءة'}</span>
              </button>);})()}
            <span className="lx-read-meta">عنصر {index + 1} من {blocks.length}</span>
          </div>
        )}
        {!['Video','Simulation'].includes(b.kind)&&<ReadingEnd key={b.id+':'+(b.focusItems||[]).filter((i:any)=>reviewed.includes(i.id)).length} ready={b.kind!=='Image'||imageStates[b.id]==='loaded'} onSeen={()=>markSeen(b.id)}/>}
      </section>;
    })}</div>
    {reading.length > 0 && <div className="reading-completion" tabIndex={-1}><div><strong>{pending.length ? 'انتهيت من قراءة الشرح؟' : 'تم حفظ الاطلاع على عناصر الشرح'}</strong><p>اقرأ حتى نهايات الأجزاء، وأكمل المراجعات، ثم احفظ. الفيديو والتدريب مستقلان؛ هذه إقرارات اطلاع وليست إثبات فهم.</p>{(outstanding.length>0||!introSeen)&&<p className="reading-required" role="status">متبقٍ للاطلاع والمراجعة: {outstanding.length+(introSeen?0:1)} عنصرًا{!introSeen?'، منها مقدمة القسم وصورته':''}<button type="button" className="text-button" onClick={jumpToFirst}>انتقل إلى أول متطلب</button></p>}</div><button type="button" className="primary" disabled={finished || busy || !pending.length || outstanding.length>0 || !introSeen} onClick={() => run(async () => {
      setSavingCount(0);
      setSavingTotal(pending.length);
      try {
        for (const [index, b] of pending.entries()) {
          await api(`/play/runs/${runId}/sections/${section.id}/blocks/${b.id}/complete`, 'POST',{confirmed:true});
          setSavedReading(ids => ids.includes(b.id) ? ids : [...ids, b.id]);
          setSavingCount(index + 1);
        }
      } finally { onChange(); }
    })}><CheckCircle2 size={18}/>{busy ? `حفظ القراءة ${savingCount} / ${savingTotal}` : pending.length ? 'حفظ قراءة القسم' : 'القراءة محفوظة'}</button></div>}
  </div>;
}
export function PracticePanel({
  runId,
  section,
  items,
  finished,
  onChange,
}: any) {
  return section.practice?.length ? (
    <section className="practice-panel">
      <div className="practice-heading">
        <span className="practice-mark">✦</span>
        <div>
          <span className="eyebrow">من الفهم إلى التطبيق</span>
          <h3>طبّق ما تعلّمته</h3>
        </div>
        <span className="badge">
          {
            section.practice.filter((p: any) =>
              items.some((i: any) => i.itemId === p.id),
            ).length
          }{" "}
          / {section.practice.length}
        </span>
      </div>
      <p className="practice-lead">
        استرجع ما تعلّمته وأجب بإجابة قصيرة وفق صيغة السؤال. هذه التدريبات جزء
        من إكمال القسم؛ نقاطها محددة مسبقًا، ويظهر التلميح عند الحاجة.
      </p>
      {section.practice.map((p: any) => (
        <PracticeAnswer
          key={p.id}
          runId={runId}
          sid={section.id}
          question={p}
          done={items.some((i: any) => i.itemId === p.id)}
          disabled={finished}
          onChange={onChange}
        />
      ))}
    </section>
  ) : null;
}
function PracticeAnswer({
  runId,
  sid,
  question: p,
  done,
  disabled,
  onChange,
}: any) {
  const [value, setValue] = useState(""),
    [message, setMessage] = useState(""),
    { busy, run } = useAction();
  return (
    <form
      className="practice-question"
      data-practice-id={p.id}
      tabIndex={-1}
      onSubmit={(e) => {
        e.preventDefault();
        run(async () => {
          const x = await api(
            `/play/runs/${runId}/sections/${sid}/practice/${p.id}`,
            "POST",
            { answer: value },
          );
          if (x.correct) {
            setMessage(p.type==='Rubric'?`إجابة مقبولة — حصلت على ${p.points} نقطة كاملة.`:"صحيحة!");
            onChange();
          } else setMessage(x.needsReview?"تعذر قبول الصياغة تلقائيًا بسبب النفي أو التعارض. راجع تعبيرك أو تواصل مع المؤلف.":"غير مقبولة. " + (x.hint || ""));
        });
      }}
    >
      <Field label={p.text} hint={p.points + " نقطة"}>
        {p.type==='Rubric'?<><textarea data-short-answer="true" rows={4} disabled={done||disabled||busy} value={value} onChange={e=>setValue(e.target.value)} maxLength={p.maxCharacters||2000} placeholder="اكتب إجابتك هنا…"/><p className="ll-short-rule">تصحيح بعناصر معتمدة · الدرجة كاملة عند القبول · حتى {p.maxAttempts} محاولات · {value.length} / {p.maxCharacters||2000} محرف</p></>:<input
          disabled={done || disabled}
          value={value}
          onChange={(e) => setValue(e.target.value)}
          maxLength={1000}
        />}
      </Field>
      {done ? (
        <span className="badge approved">تم الإنجاز ✓</span>
      ) : (
        <button disabled={disabled || busy} className="primary">
          تحقق من التدريب
        </button>
      )}
      {message && <p>{message}</p>}
    </form>
  );
}
export function TaskFile({ runId, sid, disabled, onHint }: any) {
  const { busy, run } = useAction();
  const [file, setFile] = useState<any>(null),
    [error, setError] = useState("");
  const [retry, setRetry] = useState(0);
  useEffect(() => {
    let live = true;
    setFile(null);
    setError("");
    api(`/play/runs/${runId}/sections/${sid}/task-file`, "POST")
      .then((x) => {
        if (live) {setFile(x);onHint?.(x.flagHint||"")}
      })
      .catch((e) => {
        if (live) setError(e.message);
      });
    return () => {
      live = false;
    };
  }, [runId, sid, retry]);
  return (
    <div className="panel task-zip-card">
      <h3>{file?.targetUrl ? "موقع مهمتك المخصص" : "ملفك المخصص للتحليل"}</h3>
      <p>
        {file?.targetUrl
          ? "افتح موقع المهمة، حل التحدي هناك ثم عد لإدخال الفلاغ هنا. يبقى رابطك نفسه عند العودة ومحاولات الفلاغ الخاطئة."
          : "حمّل الملف وافتحه على جهازك، ثم أدخل فلاغه هنا. يبقى نفس الملف عند تحديث الصفحة والعودة وإعادة محاولة الفلاغ."}
      </p>
      {error && <ErrorBox text={error} retry={() => setRetry((x) => x + 1)} />}
      {!file && !error && <p role="status">جارٍ تخصيص ملفك…</p>}
      {file?.targetUrl && (
        <LinkCard url={file.targetUrl} label={"اضغط هنا — " + file.fileName} />
      )}
      {file && !file.targetUrl && (
        <>
          <strong>{file.fileName}</strong>
          <small className="block">
            SHA-256 — للتحقق من سلامة الملف المنزّل، وليس الفلاغ
          </small>
          <code>{file.sha256}</code>
          <div className="actions">
            <DownloadCard
              disabled={busy || disabled}
              label="اضغط هنا — تنزيل ملفي"
              onClick={() =>
                run(() =>
                  download(file.url.replace(/^\/api/, ""), file.fileName),
                )
              }
            />
          </div>
        </>
      )}
      <small>
        حلّل محتوى التحديات في بيئة تعليمية مناسبة ومعزولة. التحقق من صيغة ZIP
        ليس فحصًا للبرمجيات الضارة.
      </small>
    </div>
  );
}
function VerifiedVideo({
  runId,
  sectionId,
  block,
  items,
  initialWatched,
  done,
  disabled,
  onChange,
  onComplete,
  onErrorState,
}: any) {
  const resumeRequested = useRef(false);
  const stage = useRef<HTMLDivElement>(null),
    video = useRef<HTMLVideoElement>(null),
    nonce = useRef(""),
    verified = useRef(initialWatched || 0),
    busyBeat = useRef<Promise<any> | null>(null),
    completed = useRef(false),
    starting = useRef(false),
    live = useRef(true);
  const [hasStarted,setHasStarted]=useState(false),[playing,setPlaying]=useState(false);
  const [checkpointNotice, setCheckpointNotice] = useState("");
  /* 17.4.56 — تحقق inline (لا منتظر عام)، وتنبيه ذاتي الإخفاء بدل رسالة عالقة */
  const [checking, setChecking] = useState(false);
  /* 17.4.58 — كشف فشل التحقق: إن كانت الإجابة صحيحة خادميًا فلا شيء هنا؛
     أما إذا بقي السؤال مفتوحًا (خطأ/شبكة/سباق) فيُفعّل زر التحقق مرة أخرى.
     كان العطل: سبينر يظهر ويختفي في نفس التصيير لأن setChecking(false) في finally
     تُجمَّع مع setChecking(true) قبل أول طلاء — فيبدو الزر «معطلًا» بلا سبب. */
  const [attemptFailed, setAttemptFailed] = useState(false);
  const [checkpointPassed, setCheckpointPassed] = useState(false);
  const closeTimer = useRef<ReturnType<typeof setTimeout> | null>(null);
  useEffect(() => () => { if (closeTimer.current) clearTimeout(closeTimer.current); }, []);
  const { push: toast, toasts } = useToasts(3000);
  /* 17.4.57 — تجميد الفيديو بلا تغذية راجعة.
     isBuffering يبدأ true (المصدر لم يُحمّل بعد)، يضبطه waiting/canplay/playing/pause.
     مؤقت أمان: لو لم يصل canplay (شبكة بطيئة)، لا يبقى الغلاف للأبد. */
  const [isBuffering, setIsBuffering] = useState(true);
  /* 17.4.57 — بدء التشغيل: زر معطّل + سبينر حتى يرد /start، فلا نقرتان تفتحان nonce مزدوجًا. */
  const [startingBusy, setStartingBusy] = useState(false);
  const bufferFallback = useRef<ReturnType<typeof setTimeout> | null>(null);
  const markBuffering = (on: boolean, holdMs = 0) => {
    if (bufferFallback.current) { clearTimeout(bufferFallback.current); bufferFallback.current = null; }
    setIsBuffering(on);
    if (on && holdMs > 0) bufferFallback.current = setTimeout(() => setIsBuffering(false), holdMs);
  };
  useEffect(() => () => { if (bufferFallback.current) clearTimeout(bufferFallback.current); }, []);
  const [error, setError] = useState(""),
    [watched, setWatched] = useState(initialWatched || 0),
    [checkpoint, setCheckpoint] = useState<any>(null),
    [selected, setSelected] = useState<string[]>([]),
    [passed, setPassed] = useState<string[]>(
      items
        .filter((i: any) => i.kind === "Checkpoint")
        .map((i: any) => i.itemId),
    ),
    { busy, run } = useAction();
  useEffect(() => {
    if (!checkpoint && resumeRequested.current) {
      resumeRequested.current = false;
      video.current?.focus({ preventScroll: true });
      video.current
        ?.play()
        .catch(() => {
          setCheckpointNotice("إجابة صحيحة — حُفظت إجابتك.");
          setError("المتصفح منع الاستئناف التلقائي؛ اضغط بدء / استئناف المشاهدة للمتابعة.");
        });
    }
    if (checkpoint) {
      const target = stage.current?.querySelector<HTMLElement>(".checkpoint-question input");
      target?.focus();
    }
  }, [checkpoint]);
  useEffect(()=>{onErrorState?.(error)},[error]);
  const root = `/play/runs/${runId}/sections/${sectionId}/videos/${block.id}`;
  useEffect(() => {
    completed.current = disabled;
  }, [disabled]);
  const beat = async (positionOverride?: number) => {
    if (!nonce.current || completed.current || !video.current) return;
    if (busyBeat.current) return busyBeat.current;
    const position = positionOverride ?? video.current.currentTime;
    busyBeat.current = (async () => {
      try {
        const x = await api(root + "/heartbeat", "POST", {
          nonce: nonce.current,
          position,
        });
        verified.current = x.verifiedSeconds;
        if (live.current) setWatched(x.verifiedSeconds);
        if (x.completed) {
          completed.current = true;
          onComplete();
        }
        return x;
      } catch (e) {
        video.current?.pause();
        if (live.current) setError((e as Error).message);
        return null;
      } finally {
        busyBeat.current = null;
      }
    })();
    return busyBeat.current;
  };
  const begin = async () => {
    if (starting.current) return;
    if (completed.current) { try { await video.current?.play(); } catch { setError("تعذر تشغيل الفيديو؛ أعد المحاولة."); } return; }
    starting.current = true;
    setStartingBusy(true);
    setError("");
    try {
      document.querySelectorAll("video").forEach((v) => {
        if (v !== video.current) v.pause();
      });
      const x = await api(root + "/start", "POST");
      nonce.current = x.nonce;
      verified.current = x.verifiedSeconds;
      setWatched(x.verifiedSeconds);
      if (video.current) {
        video.current.currentTime = x.verifiedSeconds;
        await video.current.play();
      }
    } catch (e) {
      setError((e as Error).message);
    } finally {
      starting.current = false;
      setStartingBusy(false);
    }
  };
  const closeCheckpointForReview = () => {
    if (!checkpoint || checking || checkpointPassed) return;
    if (video.current) {
      video.current.pause();
      video.current.currentTime = Math.max(0, checkpoint.seconds - 3);
    }
    setCheckpointNotice("أُغلق السؤال مؤقتًا وأُعيد الفيديو قليلًا؛ سيظهر السؤال مجددًا عند الوصول إلى موضعه.");
    resumeRequested.current = true;
    setCheckpoint(null);
  };
  useEffect(() => {
    live.current = true;
    const timer = setInterval(() => {
      if (video.current && !video.current.paused) beat();
    }, 2000);
    const pause = () => {
      if (document.hidden) {
        video.current?.pause();
        beat();
      }
    };
    document.addEventListener("visibilitychange", pause);
    return () => {
      live.current = false;
      clearInterval(timer);
      document.removeEventListener("visibilitychange", pause);
    };
  }, [root]);
  return (
    <div className="verified-video" ref={stage}>
      <div className="video-requirement"><Video size={20}/><div><strong>يلزم مشاهدة {block.requiredWatchPercent??100}% من هذا الفيديو قبل المتابعة</strong><small>{done?'اكتمل شرط المشاهدة والأسئلة.':'التقدم محسوب من زمن المشاهدة المتحقق، وجميع أسئلة الفيديو مطلوبة.'}</small></div><bdi>{Math.min(100,Math.floor(watched/Math.max(1,block.durationSeconds)*100))}%</bdi></div>
      <div className={'video-canvas'+(!hasStarted?' is-idle':'')}>
      {isBuffering && hasStarted && (
        <div className="video-buffering" role="status" aria-live="polite">
          <span className="vq-spin" aria-hidden="true"><LoaderCircle size={26} /></span>
          <small>جارٍ تحميل الفيديو…</small>
        </div>
      )}
      <video
        ref={video}
        tabIndex={0}
        aria-label={block.title || "فيديو الدرس"}
        src={block.url}
        preload="auto"
        onError={() =>
          setError(
            "تعذر تشغيل الفيديو في المتصفح. جرّب تصديره MP4 بترميز H.264/AAC، وتحقق من بقاء الملف على الخادم.",
          )
        }
        controls={disabled || (!!nonce.current && !checkpoint)}
        controlsList="nodownload noplaybackrate nofullscreen"
        disablePictureInPicture
        playsInline
        /* 17.4.57 — تغذية راجعة للتجميد/التحميل */
        onLoadStart={() => markBuffering(true, 8000)}
        onWaiting={() => markBuffering(true, 8000)}
        onStalled={() => markBuffering(true, 8000)}
        onCanPlay={() => markBuffering(false)}
        onSeeked={() => markBuffering(false)}
        onLoadedData={() => markBuffering(false)}
        onRateChange={() => {
          if (video.current) video.current.playbackRate = 1;
        }}
        onSeeking={() => {
          const v = video.current;
          if (!disabled && v && v.currentTime > verified.current + 2.2)
            v.currentTime = verified.current;
        }}
        onPlay={() => {
          setHasStarted(true);setPlaying(true);
          if ((!nonce.current && !disabled) || checkpoint)
            video.current?.pause();
        }}
        onEnded={async () => {
          await busyBeat.current;
          await beat();
        }}
        onPause={() => {
          setPlaying(false);
          if (!starting.current) beat();
        }}
        onTimeUpdate={() => {
          const v = video.current;
          if (!v || completed.current) return;
          const cp = block.checkpoints
            .filter((c: any) => !passed.includes(c.id))
            .sort((a: any, b: any) => a.seconds - b.seconds)[0];
          if (cp && !checkpoint && v.currentTime >= cp.seconds) {
            v.pause();
            v.currentTime = cp.seconds;
            setCheckpointNotice("");
            setSelected([]);
            setCheckpointPassed(false);
            setAttemptFailed(false);
            setCheckpoint(cp);
            beat();
          }
        }}
      />
      {!hasStarted&&<button type="button" className="video-center-play" aria-label="تشغيل فيديو الدرس" disabled={busy||startingBusy} onClick={begin}><span>{startingBusy?<LoaderCircle size={32} className="vq-spin"/>:<Play size={34} fill="currentColor"/>}</span><strong>{startingBusy?'جارٍ تجهيز التشغيل…':'تشغيل الفيديو التفاعلي'}</strong><small>أسئلة قصيرة أثناء المشاهدة · {block.requiredWatchPercent??100}% مطلوبة</small></button>}
      </div>
      <button
        type="button"
        className="video-fullscreen"
        onClick={() => {
          if (document.fullscreenElement) document.exitFullscreen();
          else
            stage.current
              ?.requestFullscreen()
              .catch(() => setError("تعذر ملء الشاشة؛ تابع داخل الصفحة."));
        }}
      >
        ملء الشاشة / عودة
      </button>
      <div className="video-progress">
        <span>
          <Video size={16} /> مشاهدة متحقّق منها:{" "}
          {Math.floor(watched)} /{" "}
          {Math.ceil(block.durationSeconds)} ثانية
        </span>
        {!disabled && !checkpoint && hasStarted && !playing && (
          <button onClick={begin} disabled={busy||startingBusy} aria-busy={startingBusy}>
            {startingBusy?<LoaderCircle size={16} className="vq-spin"/>:<Play size={16} />}
            {startingBusy?'جارٍ التجهيز…':'بدء / استئناف المشاهدة'}
          </button>
        )}
      </div>
      {error && !checkpoint && <ErrorBox text={error} />}
      {checkpointNotice && <p className="video-inline-status" role="status">{checkpointNotice}</p>}
      <small>
        تشغيل بسرعة طبيعية؛ يُوقَف التقدم عند سؤال الفيديو. الخادم يتحقق من
        الزمن، ولا يمكنه إثبات الانتباه البشري.
      </small>
      {/* 17.4.56 — السؤال كتراكب زجاجي فوق الفيديو (Netflix-style) */}
      {checkpoint && !disabled && (
        <div className="video-quiz-overlay" role="presentation">
          <form
            className={"checkpoint-question vq-card" + (checkpointPassed ? " is-passed" : "")}
            data-checkpoint-id={checkpoint.id}
            tabIndex={-1}
            role="dialog"
            aria-modal="true"
            aria-label="سؤال الفيديو"
            onSubmit={async (e) => {
              e.preventDefault();
              if (checking || !selected.length) return;
              setChecking(true);
              setAttemptFailed(false);
              try {
                await busyBeat.current;
                // After any in-flight pulse completes, confirm the exact reached checkpoint.
                // The server still validates elapsed time and rejects unobserved seeks.
                const heartbeat = await beat(checkpoint.seconds);
                if (
                  !heartbeat ||
                  heartbeat.verifiedSeconds < checkpoint.seconds - 0.2
                ) {
                  setAttemptFailed(true);
                  setCheckpointNotice(
                    "لم يؤكد الخادم وصولك إلى هذا السؤال بعد. اختيارك باقٍ هنا؛ اضغط تحقق مرة أخرى دون إعادة مشاهدة الموضع.",
                  );
                  return;
                }
                setCheckpointNotice("");
                const x = await api(root + "/checkpoints/" + checkpoint.id, "POST", { optionIds: selected });
                if (!x.correct) {
                  setError("");
                  setAttemptFailed(true);
                  toast("الإجابة غير صحيحة — راجع الخيارات وحاول مجددًا.", "error", 3000);
                  return;
                }
                setPassed((p) => (p.includes(checkpoint.id) ? p : [...p, checkpoint.id]));
                setError("");
                /* 17.4.58 — إغلاق متدرّج: أظهر «إجابة صحيحة» داخل البطاقة 1.5s
                   (المستخدم يقرأ التأكيد) ثم تُغلق وتستأنف المشاهدة تلقائيًا.
                   قبل ذلك كانت تُغلق فورًا في غياب أي إقرار بصري. */
                setCheckpointPassed(true);
                toast("إجابة صحيحة ✓", "success", 1500);
                onChange();
                closeTimer.current = setTimeout(() => {
                  closeTimer.current = null;
                  setCheckpointPassed(false);
                  setCheckpointNotice("إجابة صحيحة — يستمر الفيديو تلقائيًا.");
                  resumeRequested.current = true;
                  setCheckpoint(null);
                  setSelected([]);
                }, 1500);
              } catch (err) {
                setAttemptFailed(true);
                toast((err as Error).message || "تعذر التحقق من الإجابة.", "error", 3000);
              } finally {
                setChecking(false);   // finally: لا دوّار عالق
              }
            }}
          >
            <header className="vq-head">
              <span className="vq-badge">
                سؤال الفيديو · {checkpoint.points} نقطة
              </span>
              {checking && (
                <span className="vq-inline" role="status" aria-live="polite">
                  <LoaderCircle size={13} className="vq-spin" aria-hidden="true" />
                  جاري التحقق…
                </span>
              )}
              <button
                type="button"
                className="vq-dismiss"
                aria-label="إغلاق السؤال وإعادة مشاهدة المقطع"
                title="إغلاق السؤال وإعادة مشاهدة المقطع"
                disabled={checking || checkpointPassed}
                onClick={closeCheckpointForReview}
              >
                <X size={17} aria-hidden="true" />
                <span>إعادة مشاهدة المقطع</span>
              </button>
            </header>
            <h3>{checkpoint.question.text}</h3>
            {String(checkpoint.question.textAr || "").trim() && (
              <p className="checkpoint-ar" dir="rtl" lang="ar">
                {checkpoint.question.textAr}
              </p>
            )}
            {checkpoint.question.type === "MultipleChoice" && <p>اختر جميع الإجابات الصحيحة.</p>}
            <div className="vq-options">
              {checkpoint.question.options.map((o: any) => {
                const on = selected.includes(o.id);
                return (
                  <label className={"answer-option vq-option" + (on ? " is-selected" : "")} key={o.id}>
                    <input
                      disabled={checkpointPassed}
                      required={checkpoint.question.type !== "MultipleChoice"}
                      type={checkpoint.question.type === "MultipleChoice" ? "checkbox" : "radio"}
                      name={checkpoint.id}
                      checked={on}
                      onChange={(e) =>
                        setSelected((a) =>
                          checkpoint.question.type === "MultipleChoice"
                            ? e.target.checked
                              ? [...a, o.id]
                              : a.filter((id) => id !== o.id)
                            : [o.id],
                        )
                      }
                    />
                    <span className="vq-radio" aria-hidden="true">{on && <Check size={11} strokeWidth={3} />}</span>
                    <span>
                      {checkpoint.question.type === "TrueFalse" ? (
                        ({ True: "✔ صحيح", False: "✘ خطأ" } as any)[String(o.text).trim()] || o.text
                      ) : (
                        <>
                          {o.text}
                          {String(o.textAr || "").trim() && (
                            <>
                              <br />
                              <span className="option-ar" dir="rtl" lang="ar">{o.textAr}</span>
                            </>
                          )}
                        </>
                      )}
                    </span>
                  </label>
                );
              })}
            </div>
            <footer className="vq-foot">
              <button
                className="primary vq-submit"
                disabled={checking || checkpointPassed || !selected.length}
              >
                {checkpointPassed ? (
                  <>
                    <Check size={16} strokeWidth={3} aria-hidden="true" /> إجابة صحيحة
                  </>
                ) : checking ? (
                  <>
                    <LoaderCircle size={15} className="vq-spin" aria-hidden="true" /> جاري التحقق…
                  </>
                ) : (
                  <>تحقق من الإجابة</>
                )}
              </button>
              <small className="vq-hint">
                {attemptFailed
                  ? "جرّب إجابة أخرى ثم «تحقق من الإجابة» — النموذج لم يُقفل."
                  : "يُوقف الفيديو عند السؤال حتى تُجيب."}
              </small>
            </footer>
          </form>
        </div>
      )}
      {toasts}
    </div>
  );
}
