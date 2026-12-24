import { useAutoTour } from "./tours";
import { TOUR_PLAY } from "./tour-data";
import {FlexibleTaskPlayer} from "./ManagedTasks";
import {SimulationLauncher} from "./SimulationWorkspace";
import {RequiredImage} from './RequiredImage';
import {ContinueRequirements} from './ContinueRequirements';
import {explainRequirements,type ReadingReadiness} from './continuation';
import {useStudentGuide} from './StudentGuide';
import {ExamQuestions} from "./ExamQuestions";
import {ReadingEnd} from "./ReadingEnd";
import {useRetryCountdown} from "./RetryCountdown";
import {AssessmentGuard,ClipboardGuard} from "./AssessmentGuard";
import {clearAttemptDraftIfUnchanged,holdReleaseNeedsReload,readAttemptDraft,saveAttemptDraft,type AttemptDraft} from './assessmentRecovery';
import {SessionBannedModal,banReasonOf} from "./SessionBanned";
import {FinishAction} from "./FinishAction";
import {AssessmentModeBadge} from "./AssessmentModeToggle";
import {VgProgress} from './VgControls';
import {AttemptResult,ClarificationPanel} from "./Experience";
import {RichText} from "./RichText";
import {BilingualText, ContentLanguageScope, ContentLanguageButton, type ContentLang} from "./Bilingual";
import {contentText, sectionHasTranslation, initialSectionId} from "./lessonLayout";
import {AssetImage} from "./AssetPicker";
import "./studio.css";
import { useEffect, useRef, useState, useCallback } from "react";
import { createPortal } from "react-dom";
import { useParams, Link, Navigate, useNavigate } from "react-router-dom";
import {
  CheckCircle2,
  Clock3,
  Lock,
  Check,
  Flag,
  HelpCircle,
  FileText,
  Trophy,
  Play, Map, Bot, X, ChevronsLeft, ChevronsRight, ArrowRight, ArrowLeft, ListChecks,
} from "lucide-react";
import { api } from "./api";
import { RichLesson, PracticePanel, TaskFile } from "./RichPlayer";
import {
  useData,
  useAction,
  Heading,
  Loading,
  ErrorBox,
  Empty,
  Field,
  Badge,
  date,
} from "./ui";
export function Player() {
  useAutoTour(TOUR_PLAY);
  const navigate=useNavigate(),guide=useStudentGuide();
  const [readiness,setReadiness]=useState<ReadingReadiness[]>([]),[sectionImageError,setSectionImageError]=useState(false),[continueError,setContinueError]=useState(''),[continueRequest,setContinueRequest]=useState(0);
  /* 17.4.52 — آخر مخالفة مراقبة معروفة (لاشتقاق سبب الحظر) */
  const [lastViolation,setLastViolation]=useState<any>(null);
  const readStatus=useCallback((state:ReadingReadiness[])=>setReadiness(old=>JSON.stringify(old)===JSON.stringify(state)?old:state),[]);
  const { id } = useParams(),
    q = useData("/play/runs/" + id),
    [selected, setSelected] = useState(""),
    [mapOpen, setMapOpen] = useState(false),
    [helpOpen, setHelpOpen] = useState(false),
    [practiceOpen, setPracticeOpen] = useState(false),
    [readIds, setReadIds] = useState<string[]>([]),
    [contentLanguage, setContentLanguage] = useState<ContentLang>(() => { try { return sessionStorage.getItem('rayat-content-language') === 'ar' ? 'ar' : 'en'; } catch { return 'en'; } }),
    [result,setResult]=useState<any>(null),[missing,setMissing]=useState<any[]>([]),[startError,setStartError]=useState(""),
    [attempt, setAttempt] = useState<any>(null),
    [answers, setAnswers] = useState<Record<string, string[]>>({}),
    [flag, setFlag] = useState(""),
    [taskHint,setTaskHint]=useState(""),[plainSeen,setPlainSeen]=useState(false),[sectionImageLoaded,setSectionImageLoaded]=useState(false),
    [reviewIds,setReviewIds]=useState<string[]>([]),[currentQuestionId,setCurrentQuestionId]=useState(""),
    [optionsShown,setOptionsShown]=useState<Record<string,boolean>>({}),
    [now, setNow] = useState(Date.now()),
    { busy, run } = useAction(),
    expired = useRef(""),
    lastAttempt = useRef(""),
    enteredSections = useRef(new Set<string>()),
    saving = useRef<Promise<any> | null>(null),
    saveSequence = useRef(0),
    clock = useRef({ server: Date.now(), local: performance.now() });
  useEffect(() => {
    const t = setInterval(
      () =>
        setNow(clock.current.server + performance.now() - clock.current.local),
      1000,
    );
    return () => clearInterval(t);
  }, []);
  useEffect(() => {
    if (q.data) {
      const d = q.data.definition,
        all = [
          ...d.modules.flatMap((m: any) => m.sections),
          ...(d.finalTest ? [d.finalTest] : []),
        ];
      if (!all.some((section:any)=>section.id===selected))setSelected(initialSectionId(all,q.data.attempts||[],q.data.run?.progress||{}));
    }
  }, [q.data, selected]);
  useEffect(()=>{
    if(!id||!selected||!q.data?.definition||q.data?.run?.finishedAt)return;
    const sections=[...q.data.definition.modules.flatMap((m:any)=>m.sections),...(q.data.definition.finalTest?[q.data.definition.finalTest]:[])];
    const key=id+':'+selected;if(!enteredSections.current.has(key)&&sections.some((section:any)=>section.id===selected)){enteredSections.current.add(key);void api('/play/runs/'+id+'/sections/'+selected+'/enter','POST').catch(()=>{enteredSections.current.delete(key)});}
  },[id,selected,q.data?.definition,q.data?.run?.finishedAt]);
  useEffect(() => {
    const a =
      q.data?.attempts.filter((a: any) => a.sectionId === selected&&[...q.data.definition.modules.flatMap((m:any)=>m.sections),...(q.data.definition.finalTest?[q.data.definition.finalTest]:[])].some((s:any)=>s.id===selected&&s.type==='SectionTest')).at(-1) ||
      null;
    if (lastAttempt.current !== a?.id || a?.submittedAt) {
      const draft = a?.id && !a.submittedAt ? readAttemptDraft(a.id) : null;
      setAnswers(draft?.answers || a?.answers || {});
      lastAttempt.current = a?.id || "";
    }
    setFlag("");
    setAttempt(a);
  }, [selected, q.data]);
  const retry=useRetryCountdown();
  useEffect(()=>{
    if(!attempt?.id)return;
    setMapOpen(false);
    const draft=readAttemptDraft(attempt.id);
    setReviewIds(draft?.reviewQuestionIds||attempt.reviewQuestionIds||[]);
    setCurrentQuestionId(draft?.currentQuestionId||attempt.currentQuestionId||attempt.questions?.[0]?.id||'');
  },[attempt?.id]);
  const previousHold=useRef<{id:string;held:boolean}|null>(null);
  useEffect(()=>{
    if(!attempt?.id){previousHold.current=null;return;}
    const current={id:attempt.id,held:!!attempt.monitoring?.held};
    const previous=previousHold.current;
    previousHold.current=current;
    // An observe response contains monitoring metadata only. Reload the run
    // after release so the server can return the protected question snapshot.
    if(holdReleaseNeedsReload(previous,current))q.reload();
  },[attempt?.id,attempt?.monitoring?.held,q.reload]);
  const submitting = useRef(false);
  const [answerStatus, setAnswerStatus] = useState("");
  // The single hold notice owns monitoring feedback; do not retain a stale
  // autosave "waiting" message after a monitor has released or denied it.
  useEffect(() => { setAnswerStatus(""); }, [attempt?.id, attempt?.monitoring?.held]);
  useEffect(() => {
    if (attempt?.serverTime) {
      clock.current = {
        server: new Date(attempt.serverTime).getTime() + (attempt._displayDelayMs || 0),
        local: performance.now(),
      };
      setNow(clock.current.server);
    }
  }, [attempt?.serverTime]);
  useEffect(() => {
    if (!attempt || attempt.submittedAt) return;
    const t = setInterval(()=>{if(!submitting.current)q.reload();}, 10000);
    return () => clearInterval(t);
  }, [attempt?.id, attempt?.submittedAt]);
  const persist = () => {
    if (!attempt || attempt.submittedAt || submitting.current || attempt.monitoring?.held) return Promise.resolve();
    const sequence = ++saveSequence.current;
    const draft:AttemptDraft={answers,reviewQuestionIds:reviewIds,currentQuestionId:currentQuestionId||''};
    // Keep a tab-scoped recovery copy before starting network I/O. If monitoring
    // temporarily blocks writes, resuming this same attempt can still restore it.
    saveAttemptDraft(attempt.id,draft);
    setAnswerStatus("جارٍ حفظ الإجابات…");
    const promise = (saving.current || Promise.resolve())
      .catch(() => {})
      .then(() =>
        api("/play/attempts/" + attempt.id + "/answers", "PUT", { answers,reviewQuestionIds:reviewIds,currentQuestionId:currentQuestionId||null }),
      );
    saving.current = promise;
    promise
      .then(() => {
        clearAttemptDraftIfUnchanged(attempt.id,draft);
        if (sequence === saveSequence.current)
          setAnswerStatus("الإجابات محفوظة");
      })
      .catch((e) => {
        if (sequence === saveSequence.current)
          setAnswerStatus(e.code === "ASSESSMENT_WAITING" ? "بانتظار مراجعة الواقعة؛ الموعد مستمر" : e.status === 409 ? "تعذر الحفظ في الحالة الحالية" : e.message);
      });
    return promise;
  };
  useEffect(() => {
    if (!attempt || attempt.submittedAt) return;
    saveAttemptDraft(attempt.id,{answers,reviewQuestionIds:reviewIds,currentQuestionId:currentQuestionId||''});
  }, [answers,reviewIds,currentQuestionId,attempt?.id,attempt?.submittedAt]);
  useEffect(() => {
    if (!attempt || attempt.submittedAt) return;
    const t = setTimeout(() => {
      persist().catch(() => {});
    }, 500);
    return () => clearTimeout(t);
  }, [answers,reviewIds,currentQuestionId, attempt?.id, attempt?.submittedAt]);

  const submit = async () => {
    if (!attempt || attempt.submittedAt || submitting.current) return;
    submitting.current = true;
    try {
    const a = await api("/play/attempts/" + attempt.id + "/submit", "POST", {
      answers,
    });
    clearAttemptDraftIfUnchanged(attempt.id,{answers,reviewQuestionIds:reviewIds,currentQuestionId:currentQuestionId||''});
    setAttempt(a);
    const d=q.data?.definition;const section=[...(d?.modules||[]).flatMap((m:any)=>m.sections),...(d?.finalTest?[d.finalTest]:[])].find((s:any)=>s.id===selected);
    setResult({attempt:a,allowAnswerReview:(a as any).allowAnswerReview ?? (section?.test?.allowAnswerReview!==false),labMaximum:q.data?.lab.totalPoints,passPercentage:section?.test.passPercentage,maximumPoints:(section?.points||0)-(section?.practice||[]).reduce((n:number,p:any)=>n+p.points,0)});
    } finally { submitting.current = false; }
  };
  useEffect(() => {
    /* 17.4.57 — الإرسال التلقائي بانتهاء الوقت يخصّ المحاولة المقيّدة فقط.
       كان يقرأ expiresAt الخام: في المحاكاة الحرة (بلا رصد) ينتهي expiresAt الخادمي
       بعد مدة الاختبار فيُرسَل المحاولة تلقائيًا بلا داعٍ. المصدر الآن enforcedExpiry
       (null في المحاكاة الحرة) — نفس مصدر العدّاد المعروض. */
    if (
      attempt &&
      !attempt.submittedAt &&
      (attempt as any).enforcedExpiry &&
      new Date((attempt as any).enforcedExpiry).getTime() <= now &&
      expired.current !== attempt.id
    ) {
      expired.current = attempt.id;
      run(submit, "انتهى الوقت وتم إرسال المحاولة.");
    }
  }, [now, attempt]);
  const activityChanged = () => q.reload();
  const changeContentLanguage = (next: ContentLang) => {
    setContentLanguage(next);
    try { sessionStorage.setItem('rayat-content-language', next); } catch { /* display preference only */ }
  };
  useEffect(() => {
    setHelpOpen(false); setMissing([]);setTaskHint("");setPlainSeen(false);setSectionImageLoaded(false);setSectionImageError(false);setContinueError('');
    if (selected) document.querySelector<HTMLElement>('.learner-document')?.scrollIntoView({ block: 'start' });
  }, [selected]);
  useEffect(()=>{const media=matchMedia('(max-width:1179px)');const fit=()=>{if(media.matches&&mapOpen&&helpOpen)setHelpOpen(false)};fit();media.addEventListener('change',fit);return()=>media.removeEventListener('change',fit)},[mapOpen,helpOpen]);
  useEffect(()=>{
    const close=(e:KeyboardEvent)=>{if(e.key!=='Escape'||document.activeElement?.closest('[role=dialog],.modal-bg,.sim-overlay'))return;const inside=document.activeElement?.closest('#lab-map-panel,#lab-help-panel,#lab-practice-panel');setMapOpen(false);setHelpOpen(false);setPracticeOpen(false);if(inside)document.getElementById(inside.id==='lab-map-panel'?'lab-map-launcher':inside.id==='lab-help-panel'?'lab-help-launcher':'lab-practice-launcher')?.focus()};
    const outside=(e:MouseEvent)=>{const target=e.target;if(!(target instanceof Element)||target.closest('#lab-map-panel,#lab-help-panel,#lab-practice-panel,.lx-fabs,[role=dialog],.modal-bg,.sim-overlay'))return;setMapOpen(false);setHelpOpen(false);setPracticeOpen(false)};
    document.addEventListener('keydown',close);document.addEventListener('click',outside);return()=>{document.removeEventListener('keydown',close);document.removeEventListener('click',outside)};
  },[]);
  useEffect(()=>{if(innerWidth>780)return;const panel=helpOpen?'lab-help-panel':mapOpen?'lab-map-panel':null;if(panel){const frame=requestAnimationFrame(()=>document.getElementById(panel)?.scrollIntoView({block:'start',behavior:'instant'}));return()=>cancelAnimationFrame(frame)}},[mapOpen,helpOpen]);
  if(result)return <AttemptResult {...result} onContinue={()=>{const finished=result.attempt.labFinished;setResult(null);if(finished)navigate("/");else activityChanged();}}/>;
  if (q.data?.run?.finishedAt)
    return <Navigate to={"/results/" + id} replace />;
  if (q.loading && !q.data) return <Loading />;
  if (q.error) return <><ErrorBox text={q.error} retry={q.reload} />{q.error.includes("المحاولة مرتبطة بمتصفح آخر")&&<div className="panel"><p>إذا تعذّر استخدام متصفحك السابق، اطلب اعتماد هذا المتصفح من المراقب.</p><button disabled={busy} onClick={()=>run(()=>api("/assessment/approval/request","POST",{runId:id}),"أُرسل طلب اعتماد المتصفح إلى المراقب.")}>طلب اعتماد متصفح بديل</button></div>}</>;
  if (!q.data) return null;
  const { lab, definition: d, run: r } = q.data,
    all = [
      ...d.modules.flatMap((m: any) => m.sections),
      ...(d.finalTest ? [d.finalTest] : []),
    ],
    s = all.find((s: any) => s.id === selected),
    done = Object.keys(r.progress),
    completed = done.includes(selected),
    coreDone =
      completed || q.data.items?.some((i: any) => i.itemId === selected),
    /* 17.4.54 — المؤقّت يُقرأ من enforcedExpiry (يعيده الخادم null في المحاكاة الحرة).
       كان يُقرأ من expiresAt الخام فتُعرض عدّاد منتهٍ حتى في وضع المحاكاة بلا رصد. */
    seconds =
      attempt && (attempt as any).enforcedExpiry
        ? Math.max(0, Math.floor((new Date((attempt as any).enforcedExpiry).getTime() - now) / 1000))
        : 0;
  const requirements=explainRequirements(s,missing,q.data.items||[],readiness,plainSeen&&(!s.imageAssetId||sectionImageLoaded),sectionImageError);
  const continueSection=()=>run(async()=>{
    setContinueError('');
    try{
      const x=await api(`/play/runs/${id}/continue`,"POST");
      const isCompleted=Object.prototype.hasOwnProperty.call(x.progress,s.id);
      if(x.finishedAt){q.reload();return}
      if(isCompleted){const next=all[all.findIndex((a:any)=>a.id===s.id)+1];if(next)setSelected(next.id);setMissing([])}
      else {setMissing(x.missing.filter((m:any)=>m.id===s.id));setContinueRequest(n=>n+1)}
      q.reload();
    }catch(error){setContinueError((error as Error).message);throw error}
  });
  /* ── أدوات صفحة الدرس 17.4.43 ── */
  const blocksOf = (section: any): any[] =>
    Array.isArray(section?.blocks) ? section.blocks : [];
  const readPercent = (() => {
    const bs = blocksOf(s);
    if (!bs.length) return done.includes(selected) ? 100 : 0;
    const read = bs.filter((x: any) => readIds.includes(x.id) || (q.data?.items || []).some((i: any) => i.itemId === x.id)).length;
    return Math.round((read / bs.length) * 100);
  })();
  const markRead = (blockId: string) =>
    setReadIds((old) => (old.includes(blockId) ? old : [...old, blockId]));
  const sectionIndex = all.findIndex((x: any) => x.id === selected);
  const nextSection = sectionIndex >= 0 ? all[sectionIndex + 1] : undefined;
  /* 17.4.54 — مصدر واحد لحالة زر الإنجاز: يُحسب مرة، تُستهلك مرة.
     كان المنطق مكررًا داخل JSX (ready + done) فكان عرضة لانحراف بين الرقمين. */
  const finishGate = (() => {
    const practice = (s as any)?.practice || [];
    const total = practice.length;
    const serverDone = (q.data?.items || []).filter(
      (i: any) => i.kind === 'Practice' && i.sectionId === s?.id,
    ).length;
    const done = total === 0 ? 0 : Math.min(total, serverDone);
    const testPending = s?.type === 'SectionTest' && !!attempt && !attempt.submittedAt;
    return {
      ready: !testPending && (total === 0 || done >= total),
      done,
      total,
      reason: testPending ? 'سلّم إجابات الاختبار أولاً' : undefined,
      final: !nextSection,
    };
  })();
  return (
    <ContentLanguageScope language={contentLanguage}><div className={'learner-page r15-focus-page'+((mapOpen||helpOpen||practiceOpen)?' lxp-dim':'')+(s?.type==='SectionTest'&&attempt&&!attempt.submittedAt?' r8-assessment-active':'')}>
      <header className="lx-head">
        <div className="lx-head-main">
          <Link className="lx-back" to={r.roomId ? "/rooms/" + r.roomId : "/student"} aria-label="العودة إلى لوحتي">
            <ArrowRight size={17} />
          </Link>
          <div className="lx-head-titles">
            <span className="lx-eyebrow">{r.roomId ? "تحدّي الغرفة" : "لاب تعليمي"}<i/>{lab.difficulty || "متوسط"}</span>
            <h1 className="lx-title">{lab.name}</h1>
          </div>
        </div>
        <div className="lx-head-side">
          <div className="lx-head-progress" data-tour="p-timer">
            <span>تقدّم المختبر</span>
            <div className="lx-head-bar"><i style={{width: Math.round(100*done.length/Math.max(1,all.length)) + '%'}}/></div>
            <bdi className="lx-head-count" dir="ltr">{done.length} / {all.length}</bdi>
          </div>
          <span className="lx-points"><Trophy size={15}/><bdi dir="ltr">{r.points} / {lab.totalPoints}</bdi></span>
        </div>
      </header>
      {r.finishedAt && (
        <div className="notice success">
          <CheckCircle2 size={22} />
          <div>
            <strong>تم تثبيت النتيجة: {r.points} نقطة</strong>
            <p>
              {date(r.finishedAt)}
              {r.roomId ? " · لا تُضاف نقاط الغرفة إلى الرصيد العام." : ""}
            </p>
          </div>
        </div>
      )}
      {/* ═══ أدوات عائمة (Hide & Seek) ═══ */}
      <nav className="lx-fabs" aria-label="أدوات الدرس">
        <button id="lab-map-launcher" type="button"
          className={'lx-fab lx-fab-map'+(mapOpen?' is-open':'')}
          aria-label={mapOpen?'إخفاء خريطة المختبر':'إظهار خريطة المختبر'}
          title="خريطة المختبر" aria-expanded={mapOpen} aria-controls="lab-map-panel"
          onClick={()=>{setMapOpen(v=>!v);setHelpOpen(false);setPracticeOpen(false)}}>
          <Map size={21}/><span>الخريطة</span>
        </button>
        <button id="lab-help-launcher" type="button"
          className={'lx-fab lx-fab-bot'+(helpOpen?' is-open':'')}
          aria-label={helpOpen?'إخفاء المساعد':'إظهار المساعد'}
          title={!s||['SectionTest','Practical'].includes(s.type)?'المساعد غير متاح أثناء الاختبار':'مساعد الشرح'}
          aria-expanded={helpOpen} aria-controls="lab-help-panel"
          disabled={!s||['SectionTest','Practical'].includes(s.type)}
          onClick={()=>{setHelpOpen(v=>!v);setMapOpen(false);setPracticeOpen(false)}}>
          <Bot size={22}/><span>المساعد</span>
        </button>
        <button id="lab-practice-launcher" type="button"
          className={'lx-fab lx-fab-practice'+(practiceOpen?' is-open':'')}
          aria-label={practiceOpen?'إخفاء التمارين':'إظهار التمارين'}
          title="تمارين وأسئلة" aria-expanded={practiceOpen} aria-controls="lab-practice-panel"
          onClick={()=>{setPracticeOpen(v=>!v);setMapOpen(false);setHelpOpen(false)}}>
          <ListChecks size={21}/><span>التمارين</span>
        </button>
        {sectionHasTranslation(s)&&(
          <div className="lx-fab-lang"><ContentLanguageButton language={contentLanguage} onChange={changeContentLanguage}/></div>
        )}
      </nav>

      {/* ═══ شريط تقدّم القراءة العمودي (يمين) ═══ */}
      <aside className="lx-rail" aria-label="تقدّم القراءة">
        <div className="lx-rail-track"><i className="lx-rail-fill" style={{height: readPercent + '%'}}/></div>
        <div className="lx-rail-pips">
          {blocksOf(s).map((b: any) => {
            const on = readIds.includes(b.id);
            return <button key={b.id} type="button" tabIndex={-1}
              className={'lx-pip'+(on?' is-on':'')}
              aria-label={(on?'تمت قراءة: ':'لم تُقرأ: ') + (b.title || 'عنصر')}
              title={b.title || 'عنصر'}
              onClick={()=>document.getElementById('lx-block-' + b.id)?.scrollIntoView({block:'center', behavior:'smooth'})}/>;
          })}
        </div>
        <bdi className="lx-rail-num" dir="ltr">{readPercent}%</bdi>
      </aside>
      <div className={"r6-study-layout lx-layout"+(mapOpen?" map-is-open":"")+(helpOpen?" help-is-open":"")}>
{createPortal(<>
      <section id="lab-map-panel" className="lab-map-panel" hidden={!mapOpen} aria-label="خريطة المختبر">
        <header className="foldout-heading"><div><span className="eyebrow">مسارك داخل المختبر</span><h2>خريطة المختبر</h2><p>تنقّل بين الأقسام؛ تقدمك محفوظ.</p></div><button type="button" className="icon" aria-label="إغلاق خريطة المختبر" onClick={() => { setMapOpen(false); document.querySelector<HTMLButtonElement>('#lab-map-launcher')?.focus(); }}><X size={20}/></button></header>
        <nav className="lab-map-grid r9-panel-scroll" tabIndex={0} aria-label="أقسام المختبر">
          {(() => {
            const lastDone = all.reduce(
              (acc: number, x: any, i: number) => (done.includes(x.id) ? i : acc),
              -1,
            );
            return d.modules.map((m: any) => (
            <div className="tree-module" key={m.id}>
              <div className="module-title">{m.name}</div>
              <div className="lxpath">
              {m.sections.map((x: any) => {
                const isDone = done.includes(x.id);
                const isCurrent = selected === x.id;
                const isLocked = !isDone && !isCurrent && all.findIndex((a:any)=>a.id===x.id) > lastDone + 1;
                const state = isDone ? 'done' : isCurrent ? 'current' : isLocked ? 'locked' : 'next';
                return (
                <button
                  className={"tree-item lxnode is-" + state}
                  key={x.id}
                  data-state={state}
                  disabled={busy}
                  aria-current={isCurrent ? 'step' : undefined}
                  aria-label={(isDone?'مكتمل: ':isCurrent?'الموضع الحالي: ':isLocked?'مقفل: ':'متاح: ') + x.title}
                  onClick={() =>
                    run(async () => {
                      if (attempt && !attempt.submittedAt) await persist();
                      setSelected(x.id);
                    })
                  }
                >
                  <span className="lxnode-mark" aria-hidden="true">
                    {isDone ? <Check size={13} strokeWidth={3}/>
                      : isLocked ? <Lock size={11}/>
                      : x.type === "Task" ? <Flag size={13}/>
                      : x.type === "SectionTest" ? <HelpCircle size={13}/>
                      : <FileText size={13}/>}
                  </span>
                  <span className="lxnode-body">
                    <span className="lxnode-title">{x.title}</span>
                    {isCurrent && <span className="lxnode-here">أنت هنا</span>}
                    {isLocked && <span className="lxnode-lock">يُفتح بعد إكمال القسم السابق</span>}
                  </span>
                </button>
              );})}
              </div>
            </div>
          ));})()}
          {d.finalTest && (
            <button
              className={
                "tree-item " + (selected === d.finalTest.id ? "selected" : "")
              }
              disabled={busy}
              onClick={() =>
                run(async () => {
                  if (attempt && !attempt.submittedAt) await persist();
                  setSelected(d.finalTest.id);
                })
              }
            >
              <HelpCircle size={17} />
              <span>{d.finalTest.title || 'الاختبار النهائي'}</span>
            </button>
          )}
          {r.roomId && !r.finishedAt && (
            <button
              className="finish" data-tour="p-flag"
              disabled={busy}
              onClick={() => {
                if (
                  confirm(
                    "تسليم مبكر وتثبيت النقاط الحالية؟ لن يمكنك متابعة هذا المختبر في الغرفة.",
                  )
                )
                  run(async () => {
                    if (attempt && !attempt.submittedAt) await persist();
                    await api("/play/runs/" + id + "/finish", "POST");
                    q.reload();
                  }, "تم تثبيت النتيجة.");
              }}
            >
              تسليم المختبر مبكرًا
            </button>
          )}
        </nav>
      </section>
      <section id="lab-practice-panel" className="lx-drawer lx-drawer-practice" hidden={!practiceOpen} aria-label="تمارين وأسئلة">
        <header className="lx-drawer-head">
          <div><span className="lx-eyebrow">اختبر فهمك</span><h2>التمارين والأسئلة</h2></div>
          <button type="button" className="lx-drawer-x" aria-label="إغلاق التمارين" onClick={()=>setPracticeOpen(false)}><X size={19}/></button>
        </header>
        <div className="lx-drawer-body">
          {s && !(s.type==='SectionTest'&&attempt&&!attempt.submittedAt) ? (
            <>
              <PracticePanel runId={id} section={s} items={q.data.items || []} videos={q.data.videos || []} finished={!!r.finishedAt} onChange={activityChanged}/>
              <p className="lx-drawer-note">التدريب مستقل عن إقرارات القراءة؛ لا يؤثر على درجة القسم إلا بنقاطه المعلنة.</p>
            </>
          ) : (
            <p className="lx-drawer-note">التمارين غير متاحة أثناء تقديم الاختبار.</p>
          )}
        </div>
      </section>
      <section id="lab-help-panel" className="lab-help-panel" hidden={!helpOpen || !s || ['SectionTest','Practical'].includes(s.type)} aria-label="المساعد والتوضيحات">
        <header className="foldout-heading"><div><span className="eyebrow">عند الحاجة فقط</span><h2>المساعد والتوضيحات</h2></div><button type="button" className="icon" aria-label="إغلاق المساعد" onClick={() => { setHelpOpen(false); document.querySelector<HTMLButtonElement>('#lab-help-launcher')?.focus(); }}><X size={20}/></button></header>
        <div className="r9-panel-scroll" role="region" tabIndex={0} aria-label="محتوى المساعد والتوضيحات">{s && !['SectionTest','Practical'].includes(s.type) && <ClarificationPanel key={s.id} runId={id} section={s} items={q.data.items || []} closed={completed || !!r.finishedAt} onChange={q.reload} assistantEnabled={!!q.data.definition.assistant?.enabled} chatClosed={!!r.finishedAt}/>}</div>
      </section>
</>,document.body)}
      <section className="panel lesson learner-document" aria-label="شرح القسم" data-tour="p-terminal">
          {s ? (
            <>
              <header className="lesson-section-heading" data-tour="p-instructions"><div><span className="eyebrow">القسم <bdi dir="ltr">{all.findIndex((x: any) => x.id === s.id) + 1} / {all.length}</bdi></span><h2 dir={contentText(s.title, s.titleEn, contentLanguage).language === 'en' ? 'ltr' : 'rtl'}>{contentText(s.title, s.titleEn, contentLanguage).text}</h2></div><span className="lesson-badges">{s.type === 'SectionTest' && <AssessmentModeBadge mode={attempt?.monitoring?.restricted ? 'exam' : 'simulation'} />}<span className="badge">{s.points} نقطة</span></span></header>
              {s.type==='SectionTest'&&attempt&&!attempt.submittedAt?<details className="exam-instructions"><summary>تعليمات الاختبار</summary><div className="exam-instructions-body"><BilingualText ar={s.content||''} en={s.contentEn}/>{s.imageAssetId&&<AssetImage id={s.imageAssetId} className="section-image" alt="صورة تعليمات القسم"/>}</div></details>:<div className="r10-section-intro" tabIndex={-1}><BilingualText ar={s.content||''} en={s.contentEn}/>{s.imageAssetId&&<RequiredImage key={s.id+':image'} src={'/api/assets/'+s.imageAssetId+'/content'} className="section-image" alt={'صورة مقدمة القسم — '+s.title} onStatus={state=>{setSectionImageLoaded(state==='loaded');setSectionImageError(state==='error')}}/>}{s.type==='Explanation'&&<ReadingEnd key={s.id} ready={!s.imageAssetId||sectionImageLoaded} onSeen={()=>setPlainSeen(true)}/>}</div>}
              {s.type==='Practical'&&<SimulationLauncher key={s.id} activity={s.simulation} runId={id} sectionId={s.id} activityId={s.id} practical finished={!!r.finishedAt||completed} completed={completed} onChange={activityChanged}/>}
              <RichLesson
                key={s.id}
                runId={id!}
                section={s}
                introSeen={plainSeen&&(!s.imageAssetId||sectionImageLoaded)}
                onReadinessChange={readStatus}
                onMarkRead={markRead}
                readIds={readIds}
                items={q.data.items || []}
                videos={q.data.videos || []}
                finished={!!r.finishedAt}
                onChange={activityChanged}
              />
              {completed && (
                <div className="notice success">
                  <CheckCircle2 size={18} />
                  اكتمل هذا القسم · {r.progress[selected]} نقطة
                </div>
              )}
              {!coreDone &&
                !r.finishedAt &&
                s.type === "Explanation" &&
                !s.blocks?.length && (
                  <button
                    data-plain-reading-save
                    disabled={busy||!plainSeen||sectionImageError}
                    className="primary"
                    onClick={() =>
                      run(async () => {
                        await api(
                          "/play/runs/" +
                            id +
                            "/sections/" +
                            s.id +
                            "/complete",
                          "POST",{confirmed:true},
                        );
                        activityChanged();
                      }, "تم حفظ التقدم.")
                    }
                  >
                    <CheckCircle2 size={18} />
                    حفظ قراءة القسم
                  </button>
                )}
              {s.type === "Task" && !s.flexibleFlags &&
                ["Personalized", "ZipPool", "LinkPool"].includes(s.taskMode) &&
                !r.finishedAt && (
                  <TaskFile runId={id} sid={s.id} disabled={busy} onHint={setTaskHint}/>
                )}
              {s.type === "Task" && s.flexibleFlags && !r.finishedAt && <FlexibleTaskPlayer key={id+":"+s.id} runId={id} section={s} closed={coreDone} onChange={activityChanged}/>}
              {s.type === "Task" && !s.flexibleFlags && !coreDone && !r.finishedAt && (
                <form data-task-entry tabIndex={-1}
                  onSubmit={(e) => {
                    e.preventDefault();
                    run(async () => {
                      const res = await api(
                        "/play/runs/" + id + "/sections/" + s.id + "/flag",
                        "POST",
                        { flag },
                      );
                      if (!res.correct)
                        throw new Error("العلم غير صحيح؛ حاول مجددًا.");
                      activityChanged();
                    }, "إجابة صحيحة!");
                  }}
                >
                  <Field label="أدخل علم التحدي">
                    <input
                      dir="ltr"
                      placeholder={s.flagHint||taskHint||"أدخل الفلاغ — القالب غير محدد"}
                      aria-describedby="flag-format-hint"
                      required
                      value={flag}
                      maxLength={500}
                      onChange={(e) => setFlag(e.target.value)}
                    />
                  </Field>
                  {(s.flagHint||taskHint)&&<p id="flag-format-hint" className="flag-format-hint">قالب شكل الإجابة: <code dir="ltr">{s.flagHint||taskHint}</code><small>لا ترسل النجوم. أدخل الحل بالصيغة التي طلبها مؤلف المهمة.</small></p>}
                  <button className="primary" disabled={busy}>
                    <Flag size={17} />
                    تحقق من العلم
                  </button>
                </form>
              )}
              {s.type === "SectionTest" && s.test?.restricted && !attempt && <div className="notice exam-approval-note" data-approval-hint="section"><p>اختبار مقيّد — يلزم اعتماد المتصفح قبل البدء.</p><button disabled={busy} onClick={()=>run(()=>api('/assessment/approval/request','POST',{runId:id}),'سُجل طلب اعتماد المتصفح.')}>طلب اعتماد هذا المتصفح</button></div>}
              {s.type === "SectionTest" && (() => { const test = s.test || { minutes: 0, count: 0, passPercentage: 0, attempts: 0 }; return (
                <>
                  {!attempt&&<div className="exam-info" data-assessment-entry tabIndex={-1}>
                    <span>
                      <Clock3 size={16} />
                      {test.minutes} دقيقة
                    </span>
                    <span>{test.count} أسئلة</span>
                    <span>النجاح {test.passPercentage}%</span>
                    <span>{test.attempts} محاولات</span>
                  </div>}
                  {!attempt && !coreDone && !r.finishedAt && (
                    <div className="empty">
                      <HelpCircle size={45} />
                      <h3>مستعد لاختبار معرفتك؟</h3>
                      <p>
                        التصحيح بعد التسليم فقط. يبدأ الوقت فور بدء المحاولة
                        ويستمر عند إغلاق الصفحة.
                      </p>
                      {startError && <p role="alert" className="notice">{startError}</p>}
                      <button
                        disabled={busy}
                        className="primary"
                        onClick={() => run(async () => {
                          setStartError("");
                          try {
                            await guide.beforeExam(async () => {
                              const a = await api("/play/runs/" + id + "/sections/" + s.id + "/attempts", "POST");
                              lastAttempt.current = a.id;
                              setAttempt(a);
                              setAnswers(a.answers || {});
                            });
                          } catch (error) {
                            setStartError((error as Error).message || "تعذر بدء الاختبار. أعد المحاولة أو تواصل مع المشرف.");
                          }
                        })}
                      >
                        <Play size={17} />
                        {busy ? "جارٍ بدء الاختبار…" : "بدء الاختبار"}
                      </button>
                    </div>
                  )}
                  {attempt && (
                    <>
                      <div className="attempt-bar" data-assessment-entry tabIndex={-1}>
                        <strong className="attempt-bar-no">المحاولة {attempt.number}</strong>
                        <small className="attempt-bar-save" hidden={!!attempt.monitoring?.held}>{answerStatus}</small>
                        {!attempt.submittedAt && !(attempt as any).enforcedExpiry && (
                          <span className="exam-timer is-free" title="لا يوجد مؤقت إلزامي">
                            <Clock3 size={16} aria-hidden="true" />
                            <span className="exam-timer-label">بلا مؤقت</span>
                          </span>
                        )}
                        {!attempt.submittedAt && (attempt as any).enforcedExpiry ? (
                          <span className={'exam-timer' + (seconds < 60 ? " is-critical" : "")}>
                            <Clock3 size={16} aria-hidden="true" />
                            <span className="exam-timer-label">الوقت المتبقي</span>
                            <b dir="ltr" className="exam-timer-digits">
                              {Math.floor(seconds / 60)}:
                              {String(seconds % 60).padStart(2, "0")}
                            </b>
                          </span>
                        ) : attempt.submittedAt ? (
                          <span
                            className={
                              "badge " +
                              (attempt.passed ? "approved" : "rejected")
                            }
                          >
                            {attempt.passed ? "ناجح" : "لم تنجح"} ·{" "}
                            {attempt.percentage}%
                          </span>
                        ) : null}
                        {!attempt.submittedAt && (attempt as any).enforcedExpiry && (()=>{const total=Math.max(1,Math.round((new Date((attempt as any).enforcedExpiry).getTime()-new Date(attempt.startedAt||attempt.serverTime).getTime())/1000));const pct=Math.max(0,Math.min(100,(seconds/total)*100));return <div className="exam-timer-track" aria-hidden="true"><i style={{width:pct.toFixed(2)+'%'}} className={seconds<60?'is-critical':''}/></div>})()}
                      </div>
                      <AssessmentGuard attempt={attempt} beforeLeave={()=>persist()} onState={monitoring=>{setAttempt((a:any)=>({...a,monitoring}));setLastViolation(monitoring);}}/>
                      <div className="exam-batch-note" hidden={!!attempt.submittedAt||!!attempt.monitoring?.held}>الحفظ تلقائي. راجع إجاباتك ثم سلّم من السؤال الأخير.</div>
                      <ClipboardGuard enabled={!!attempt.monitoring?.blockClipboard&&!attempt.submittedAt} onBlocked={()=>api('/assessment/attempts/'+attempt.id+'/observe','POST',{eventId:crypto.randomUUID(),kind:'Clipboard'}).catch(()=>{})}>
                      {!attempt.monitoring?.held&&attempt.questions?.length>0&&<ExamQuestions attempt={attempt} answers={answers} setAnswers={setAnswers} disabled={!!attempt.submittedAt||!!r.finishedAt||busy} optionsShown={optionsShown} setOptionsShown={setOptionsShown} reviewIds={reviewIds} setReviewIds={setReviewIds} currentId={currentQuestionId} setCurrentId={setCurrentQuestionId} onSubmit={!attempt.submittedAt&&!r.finishedAt?()=>{if(confirm("تأكيد تسليم الإجابات؟"))run(submit,"تم تصحيح المحاولة.")}:undefined}/>}
                      {!attempt.monitoring?.held&&!attempt.submittedAt&&!(attempt.questions?.length>0)&&<div className="assessment-recovery-state" role="status"><strong>تعذّر تحميل أسئلة المحاولة على هذا المتصفح.</strong><p>لم تُنشأ محاولة جديدة. اطلب من المراقب التحقق من ربط المحاولة بالمتصفح الحالي، ثم حدّث بياناتها.</p><button type="button" className="secondary" onClick={q.reload}>إعادة تحميل المحاولة</button></div>}</ClipboardGuard>
                      {!!attempt.submittedAt && (
                        !coreDone &&
                        !attempt.passed &&
                        !r.finishedAt &&
                        attempt.number < test.attempts && (
                          <button
                            className="primary"
                            disabled={busy||!!attempt.monitoring?.held||(retry.seconds>0&&retry.active?.path===`/play/runs/${id}/sections/${s.id}/attempts`)}
                            onClick={() =>
                              run(() => guide.beforeExam(async () => {
                                const a = await api(
                                  "/play/runs/" +
                                    id +
                                    "/sections/" +
                                    s.id +
                                    "/attempts",
                                  "POST",
                                );
                                lastAttempt.current = a.id;
                                setAttempt(a);
                                setAnswers(a.answers || {});
                              }))
                            }
                          >
                            {retry.seconds>0&&retry.active?.path===`/play/runs/${id}/sections/${s.id}/attempts`?`محاولة أخرى بعد ${retry.label}`:'محاولة أخرى'}
                          </button>
                        )
                      )}
                    </>
                  )}
                </>
              ); })()}
              {!(s.type==='SectionTest'&&attempt&&!attempt.submittedAt)&&<>
              <footer className="lx-next">
                <div className="lx-next-info">
                  <span className="lx-eyebrow">{nextSection ? 'التالي في مسارك' : 'نهاية المسار'}</span>
                  <strong>{nextSection ? (nextSection.title || 'القسم التالي') : 'أنهيت أقسام هذا المختبر'}</strong>
                  <small>{readPercent}% من عناصر هذا القسم مقروءة</small>
                </div>
                <FinishAction busy={busy} onClick={continueSection} gate={finishGate } />
              </footer>
              {continueError&&<div className="r10-inline-error" role="alert"><strong>تعذر التحقق من المتابعة</strong><p>{continueError}</p><button type="button" className="secondary" disabled={busy} onClick={continueSection}>إعادة التحقق</button></div>}
              {missing.length>0&&<ContinueRequirements validationId={continueRequest} sectionTitle={s.title} requirements={requirements} refreshing={busy} onRefresh={continueSection}/>}
              </>}

            </>
          ) : (
            <Empty title="اختر قسمًا لبدء التعلّم" />
          )}
        </section>
      </div></div>
      {/* 17.4.52 — حظر الجلسة: نافذة صريحة بدل تجميد الشاشة */}
      {attempt?.monitoring?.decision === 'Denied' && !attempt?.submittedAt && (
        <SessionBannedModal
          reason={banReasonOf(lastViolation || attempt?.monitoring)}
          attemptId={attempt?.id}
          onReturn={() => { window.location.href = '/'; }}
        />
      )}
      </ContentLanguageScope>
  );
}
