import "./studio.css";
import {useRetryCountdown} from "./RetryCountdown";
import { AcademicFields, academicLabel } from "./Academic";
import { useUnsaved } from "./InterfaceSafety";
import { useDebounced } from "./useDebounced";
import { FormalAuthArt, FormalGauge, FormalThumb, FormalWelcomeBanner } from "./Formal";
import { ShaderStreaks } from "./scenes";
import {VgProgress} from './VgControls';
import { useCaptcha } from "./Captcha";
import { CatalogFilters, CatalogWelcome } from "./Taxonomy";
import { demoLabs, demoBoard, isDemoJson } from "./demoLabs";
import { CyberLanding } from "./CyberLanding";
import { ProgressOverview } from "./LearningJourney";
import { useEffect, useState, lazy } from "react";
import { ShapeBackdrop } from "./Brand";
import { PolicyLink } from "./Policy";
import { PathExplorer } from "./PathExplorer";
import { AreaChart, SegmentRing, lastSevenDayActivity } from "./Charts";
import { Link, useNavigate, useLocation, useSearchParams } from "react-router-dom";
import {
  Mail, KeyRound, Eye, EyeOff, ArrowDownWideNarrow, Sparkles, LayoutGrid,
  ArrowLeft,
  ArrowUpLeft,
  Clock3,
  FlaskConical,
  Layers3,
  Layers,
  BookOpen,
  Cpu,
  Flame,
  ChevronsUp,
  ShieldCheck,
  Terminal,
  LockKeyhole,
  UserPlus,
  Trophy,
  Target,
  Route as RouteIcon,
  CheckCircle2,
  ShieldCheck as ShieldIcon,
  Zap,
  Radar,
  LayoutDashboard,
  Crosshair,
  Crown,
  Search as SearchIcon,
} from "lucide-react";
import { api, ApiError } from "./api";
const ProfileAppearance=lazy(()=>import("./AdvancedAdmin").then(m=>({default:m.ProfileAppearance})));
import {
  useCatalog,
  useData,
  useAuth,
  useAction,
  useToast,
  Heading,
  Loading,
  PageSkeleton,
  Empty,
  ErrorBox,
  Field,
  Badge,
  SearchInput,
  Pager,
  date,
} from "./ui";
export function LabCard({
  lab,
  onStart,
}: {
  lab: any;
  onStart: (id: string) => void;
}) {
  const {user}=useAuth(),[failedCover,setFailedCover]=useState('');
  const tone = [...String(lab.name || '')].reduce((sum,c)=>sum+c.charCodeAt(0),0) % 4;
  const DefaultIcon = [ShieldCheck, FlaskConical, Layers3, Terminal][tone];
  return (
    <article className="lab-card r8-lab-card ck-card" data-kind={lab.kind}>
      {/* منطقة الصورة المصغّرة: خلفية داكنة + تعتيم + أيقونة متوهجة */}
      <div className={"ck-thumb tone-"+tone} aria-hidden="true">
        {lab.coverAssetId && user && failedCover!==lab.coverAssetId ? (
          <img className="ck-thumb-img" src={"/api/assets/" + lab.coverAssetId + "/content"} alt="" loading="lazy" decoding="async" onError={()=>setFailedCover(lab.coverAssetId)} />
        ) : null}
        <span className="ck-thumb-grid"/>
        <i className="ck-glow"/><i className="ck-glow c2"/>
        <span className="ck-thumb-cat">{lab.kind === "Exam" ? 'اختبارات' : 'تعليمية'}</span>
        <span className="ck-thumb-idx" dir="ltr">{String((lab.id||'').toString().replace(/\D/g,'')||'00').slice(-2).padStart(2,'0')}</span>
        <span className="ck-badge-icon">{lab.kind === "Exam" ? <LockKeyhole size={26}/> : <DefaultIcon size={26}/>}</span>
      </div>
      <div className="ck-card-body">
        <div className="ck-title-row">
          <h3 title={lab.name}>{lab.name}</h3>
          <Badge value={lab.kind} />
        </div>
        <p className="ck-desc">{lab.description || 'سيناريو عملي تفاعلي داخل بيئة معزولة.'}</p>
        {(lab.skills || []).length > 0 && (
          <div className="ck-tags">{lab.skills.slice(0, 3).map((x: string) => <span key={x}>{x}</span>)}</div>
        )}
        <div className="ck-card-meta">
          <span><Clock3 size={14}/>{lab.minutes} د</span>
          <span><Trophy size={14}/>{lab.totalPoints ?? lab.points} نقطة</span>
          <span className="ck-diff">{lab.difficulty || '—'}</span>
        </div>
      </div>
      <div className="ck-card-foot">
        <button type="button" className="ck-ghost" onClick={() => onStart(lab.id)}>
          استكشف المختبر <ArrowLeft size={16} />
        </button>
        <Link className="ck-ws" to={"/workspace/" + lab.id} aria-label={'مساحة العمل — '+lab.name} title="مساحة العمل الموحّدة"><LayoutGrid size={16}/></Link>
      </div>
    </article>
  );
}
/** الصفحة الرئيسية — شاشة افتتاحية فقط، والمختبرات صفحة مستقلة. */
export function LandingRoute({ total = 0 }: { total?: number }) {
  /* الصفحة الرئيسية = الشاشة السيبرانية فقط. لا قسم إضافي بعدها:
     الانتقال إلى المختبرات متاح من زر «الدخول للمختبرات» أعلى الشاشة. */
  return (
    <div className="r8-catalog is-personal home-route">
      <CyberLanding total={total} />
    </div>
  );
}

/** صفحة المختبرات — الكتالوج كما كان، منفصلًا عن الصفحة الرئيسية. */
export function LabCatalog() {
  const location = useLocation(), [params, setParams] = useSearchParams();
  const { user } = useAuth(), navigate = useNavigate(), { busy, run } = useAction();
  const search = params.get('search') || '', sort = params.get('sort') || 'recent', kind = params.get('kind') || '';
  const page = Math.min(100000, Math.max(1, Math.floor(Number(params.get('page')) || 1)));
  const dimensions = ['collection','specialization','academicLevel','difficulty'];
  const filters = Object.fromEntries(dimensions.map(key => [key, params.get(key) || '']));
  const update = (changes: Record<string,string>, reset = true) => setParams(old => {
    const next = new URLSearchParams(old);
    for (const [key,value] of Object.entries(changes)) value ? next.set(key,value) : next.delete(key);
    if (reset) next.delete('page'); next.delete('focus'); return next;
  }, { replace: true, preventScrollReset: true });
  const setSearch = (value:string) => update({search:value});
  const setSort = (value:string) => update({sort:value});
  const setKind = (value:string) => update({kind:value});
  const setPage = (value:number) => update({page:String(value)},false);
  const setFilters = (values:Record<string,string>) => update(Object.fromEntries(dimensions.map(key=>[key,values[key]||''])));
  const debounced = useDebounced(search, 300);
  const query = new URLSearchParams(Object.entries({search:debounced,sort,kind,page:String(page),...filters}).filter(([,value])=>value!==''));
  const q = useData('/labs?' + query), board = useData('/leaderboard');
  // عرض تجريبي: عند تعذّر الوصول للـAPI تظهر بيانات نموذجية بدل رسالة خطأ خام
  const labDemo = q.data ? null : demoLabs('/labs?' + query, isDemoJson(q.error));
  const boardDemo = board.data ? null : (isDemoJson(board.error) ? demoBoard() : null);
  const labData: any = q.data || labDemo;
  const boardData: any = board.data || boardDemo;
  const filtered = !!(search || kind || Object.values(filters).some(Boolean));
  const start = (id: string) => navigate("/labs/" + id);
  useEffect(() => {
    if (new URLSearchParams(location.search).get('focus') === 'search') {
      const timer = setTimeout(() => document.querySelector<HTMLInputElement>('#catalog .search input')?.focus(), 80);
      return () => clearTimeout(timer);
    }
  }, [location.search]);
  const PAGE_SIZE = 8;
  const sortedItems = (labData?.items || []).filter((x: any) => !kind || x.kind === kind);
  // ترقيم الصفحات محليًا عندما تكون البيانات تجريبية (يُحتسب سيرفر للبيانات الحقيقية)
  const paged = labDemo ? sortedItems.slice((page - 1) * PAGE_SIZE, page * PAGE_SIZE) : sortedItems;
  const totalCount = labDemo ? sortedItems.length : (labData?.total ?? 0);

  return (
    <div className={'r8-catalog cockpit'+(user?' is-personal':'')}>
      <div className="ck-stage" aria-hidden="true"><i className="ck-grid"/><i className="ck-orb a"/><i className="ck-orb b"/></div>
      <section id="catalog" className="ck-shell">
        <i className="ck-corner tr" aria-hidden="true"/><i className="ck-corner bl" aria-hidden="true"/>

        {/* ═══ 17.4.35 · Command Bar موحّد (عنوان + بحث + فلاتر) + قاعة المشاهير يمينًا ═══ */}
        <header className="ck-cmd ck-cmd2 ck-topglass">
          <i className="ck-hud tl" aria-hidden="true"/><i className="ck-hud tr" aria-hidden="true"/>
          <i className="ck-hud bl" aria-hidden="true"/><i className="ck-hud br" aria-hidden="true"/>
          <section className="ck-cmdbar ck-cmdbar-split" aria-label="شريط القيادة — العنوان ثم البحث والفلاتر">
            <div className="ck-cmdbar-head">
              <div className="ck-cmd-title">
                <span className="ck-eyebrow"><ShieldIcon size={10}/> SECURE PERIMETER</span>
                <h1>اكتشف المختبرات</h1>
                <p className="ck-cmd-sub">اكتشف مختبرات سيبرانية تفاعلية — تحديات وسيناريوهات هجوم وبيئات تدريب آمنة.</p>
                <div className="ck-cmd-stats">
                  <span className="ck-mini"><b>{(labData?.total ?? 0)}</b> لاب</span>
                  {labDemo||boardDemo?<span className="ck-mini demo">عرض تجريبي</span>:null}
                  <span className="ck-cmd-count"><Crosshair size={11}/> <b>{totalCount}</b> نتيجة</span>
                </div>
              </div>
            </div>

            <div className="ck-cmdbar-row2">
            <label className="ck-pillsearch">
              <SearchInput value={search} onChange={setSearch} placeholder="ابحث عن لاب…"/>
            </label>

            <div className="ck-cmdbar-filters">
              <div className="ck-cmd-cats" role="group" aria-label="التصنيف">
                {([["","الكل",<LayoutGrid size={11}/>],["Mixed","لابات تعليمية",<BookOpen size={11}/>],["Exam","اختبارات",<FlaskConical size={11}/>]] as [string,string,import("react").ReactElement][]).map(([v,l,ic])=>
                  <button type="button" key={v} className={"ck-pill2"+(kind===v?" on":"")} aria-pressed={kind===v} onClick={()=>setKind(v)}>{ic as any}<span>{l}</span></button>)}
              </div>
              <span className="ck-filter-sep" aria-hidden="true"/>
              <div className="ck-fb-pills" role="group" aria-label="الصعوبة">
                {([["","كل المستويات",<Layers size={11}/>],["مبتدئ","مبتدئ",<ShieldCheck size={11}/>],["متوسط","متوسط",<Cpu size={11}/>],["متقدم","متقدم",<Flame size={11}/>]] as [string,string,import("react").ReactElement][]).map(([v,l,ic])=>
                  <button type="button" key={v as string} className={"ck-pill2 sm"+(filters.difficulty===v?" on":"")} aria-pressed={filters.difficulty===v} onClick={()=>update({difficulty:v as string})}>{ic as any}<span>{l}</span></button>)}
              </div>
              <label className="ck-fb-sort ck-sub-sort" aria-label="الترتيب">
                <ArrowDownWideNarrow size={13}/>
                <select value={sort} onChange={e=>setSort(e.target.value)}>
                  <option value="recent">الأحدث</option><option value="name">الاسم</option>
                  <option value="minutes">الأقصر وقتًا</option><option value="points">الأعلى نقاطًا</option>
                </select>
              </label>
              <button type="button" className="ck-cmd-reset" onClick={()=>setParams({},{replace:true,preventScrollReset:true})}>مسح</button>
            </div>
            </div>
          </section>

          <section className="ck-lead ck-fame" aria-label="قاعة المشاهير — منصة تتويج أفضل 5">
            <span className="ck-fame-fx" aria-hidden="true">
              {[[4,0,9,'c'],[13,2.1,11,'g'],[21,4.4,8,'c'],[30,1.2,12,'g'],[38,3.3,9,'c'],[47,5.1,10,'g'],[55,0.6,8,'c'],[63,2.7,11,'g'],[71,4.8,9,'c'],[79,1.8,12,'g'],[87,3.9,10,'c'],[94,5.6,9,'g']].map(([x,d,t,k],i)=>(
                <i key={i} className={"pfx "+k} style={{left:x+"%",animationDelay:d+"s",animationDuration:t+"s"}}/>
              ))}
            </span>
            <header className="ck-lead-head">
              <span className="lh"><Trophy size={12}/> <b>قاعة المشاهير</b></span>
              <span>أفضل 5</span>
            </header>

            {/* منصة التتويج: 2 يسارًا · 1 وسطًا أعلى · 3 يمينًا */}
            <div className="ck-podium2">
              {[1,2,3].map((rank) => {
                const r = (boardData||[])[rank-1]; if(!r) return null;
                return (
                  <div key={r.username} className={"ck-step rk"+rank}>
                    
                    <span className={"ck-step-crown c"+rank} aria-hidden="true">
                      <ChevronsUp size={rank===1?13:10}/>
                    </span>
                    {rank===1
                      ? (
                        <span className="ck-avwrap">
                          <i className="ck-radar" aria-hidden="true"/>
                          <i className="ck-er" aria-hidden="true"/>
                          <span className="ck-step-av">{String(r.username||'?').slice(0,2).toUpperCase()}</span>
                          <i className="ck-scanv" aria-hidden="true"/>
                        </span>
                      )
                      : <span className="ck-step-av">{String(r.username||'?').slice(0,2).toUpperCase()}</span>}
                    <b className="ck-step-name" title={r.username}>{r.username}</b>
                    <span className="ck-ptsrow">
                      <strong className="ck-step-pts">{r.points}</strong>
                      <small className="ck-ptlbl">pts</small>
                      <i className="ck-live" aria-hidden="true"/>
                    </span>
                  </div>
                );
              })}
            </div>

            {/* 4 و5 — قائمة مضغوطة */}
            <ol className="ck-lead-list ck-lead-mini">
              {(boardData||[]).slice(3,5).map((r: any, i: number) => (
                <li key={r.username} className="ck-lead-row">
                  <i className="ck-lead-pos">{i+4}</i>
                  <span className="ck-lead-av">{String(r.username||'?').slice(0,2).toUpperCase()}</span>
                  <b className="ck-lead-name">{r.username}</b>
                  <strong className="ck-lead-pts">{r.points}</strong>
                </li>
              ))}
            </ol>
          </section>
        </header>

        {/* ═══ شبكة 8 بطاقات (4×2) ═══ */}
        <div className="ck-main">
          {q.loading ? (
            <div className="ck-cards-skeleton" aria-busy="true">
              <PageSkeleton />
            </div>
          ) : q.error && !labDemo ? (
            <ErrorBox text={q.error} retry={q.reload} />
          ) : labData?.items.length ? (
            <>
              <div className={"lab-grid ck-cards " + (busy ? "working" : "")}>
                {paged.map((l: any) => (
                  <LabCard key={l.id} lab={l} onStart={start} />
                ))}
              </div>
              <nav className="ck-pager" dir="ltr" aria-label="ترقيم الصفحات">
                <button type="button" className="ck-pg-arrow" onClick={()=>setPage(Math.max(1,page-1))} disabled={page<=1} aria-label="السابق"><ArrowLeft size={15}/></button>
                {Array.from({length: Math.max(1, Math.ceil(totalCount / PAGE_SIZE))}).slice(0,7).map((_,i)=>(
                  <button type="button" key={i} className={"ck-pg"+(page===i+1?" on":"")} aria-current={page===i+1?'page':undefined} onClick={()=>setPage(i+1)}>{i+1}</button>
                ))}
                <button type="button" className="ck-pg-arrow" onClick={()=>setPage(Math.min(Math.max(1,Math.ceil(totalCount/PAGE_SIZE)),page+1))} disabled={page>=Math.ceil(totalCount/PAGE_SIZE)} aria-label="التالي"><ArrowLeft size={15} style={{transform:'rotate(180deg)'}}/></button>
              </nav>
              <p className="ck-pg-note">صفحة {page} من {Math.max(1,Math.ceil(totalCount/PAGE_SIZE))} · {totalCount} لاب</p>
            </>
          ) : (
            <Empty title={filtered ? 'لا توجد نتائج مطابقة' : 'مساحة لتحديات جديدة'} text={filtered ? 'جرّب كلمات أبسط أو امسح البحث والفلاتر، فهذه ليست مشكلة نشر.' : 'لم تُنشر لابات بعد. سيظهر المحتوى هنا عندما تعتمده الإدارة.'}>
              {filtered && <button type="button" className="secondary" onClick={() => setParams({},{replace:true})}>مسح البحث والفلاتر</button>}
            </Empty>
          )}
        </div>
      </section>
    </div>
  );
}
/* قوة كلمة المرور: 0 = فارغة، 1 ضعيفة … 4 قوية جدًا */
function pwdLevel(v: string) {
  if (!v) return 0;
  let score = 0;
  if (v.length >= 6) score++;
  if (v.length >= 10) score++;
  if (/[A-Z]/.test(v) && /[a-z]/.test(v)) score++;
  if (/\d/.test(v) || /[^A-Za-z0-9]/.test(v)) score++;
  return Math.min(4, Math.max(1, score));
}

export function Login() {
  const loginRetry=useRetryCountdown("/auth/login");
  const captcha = useCaptcha("Login");
  const [username, setUsername] = useState(""), [password, setPassword] = useState(""),
    [showPassword, setShowPassword] = useState(false), [error, setError] = useState(""),
    [pwdFocus, setPwdFocus] = useState(false),
    [busy, setBusy] = useState(false),[credentialInvalid,setCredentialInvalid]=useState(false), { login } = useAuth(), nav = useNavigate();
  return <div className="auth-layout login-stage">
    <div className="vg-login-depth" aria-hidden="true">
      <i className="vg-depth-grid"/>
      <i className="vg-depth-orb vg-depth-orb-teal"/>
      <i className="vg-depth-orb vg-depth-orb-navy"/>
      <i className="vg-depth-bracket vg-depth-bracket-tl"/>
      <i className="vg-depth-bracket vg-depth-bracket-br"/>
      <svg className="vg-depth-hex" viewBox="0 0 140 156" fill="none" aria-hidden="true">
        <defs>
          <linearGradient id="vgHexFade" x1="8" y1="10" x2="132" y2="146" gradientUnits="userSpaceOnUse">
            <stop stopColor="var(--art-cta)" stopOpacity=".42"/>
            <stop offset=".55" stopColor="var(--art-cta)" stopOpacity=".16"/>
            <stop offset="1" stopColor="var(--art-cta)" stopOpacity="0"/>
          </linearGradient>
        </defs>
        <path d="M70 6 128 39v66l-58 33-58-33V39l26-15" stroke="url(#vgHexFade)" strokeWidth="1"/>
        <path d="M70 25l41 23v46l-41 23-41-23V48l18-10" stroke="url(#vgHexFade)" strokeWidth=".6" strokeDasharray="3 7" opacity=".7"/>
        <circle cx="70" cy="6" r="1.6" fill="var(--art-cta)" fillOpacity=".5"/>
        <circle cx="128" cy="105" r="1.6" fill="var(--art-cta)" fillOpacity=".3"/>
      </svg>
    </div>
    <FormalAuthArt title="تعلّم بفهم. طبّق بثقة. وابنِ مسارك." text="من التعلّم الجامعي إلى المختبر العملي؛ اجمع المعرفة والتطبيق في مساحة واحدة، واندفع بشغفك."/>
    <div className="auth-frame">
    <form className="auth-form vg-surface" dir="rtl" onSubmit={async e=>{
      e.preventDefault(); if(busy||loginRetry.seconds>0)return; setBusy(true); setError('');setCredentialInvalid(false);
      try { const proof=captcha.proof(); let u; try {u=await login(username,password,proof)} finally {captcha.reset()}
        nav(u.mustChangePassword?'/account/change-password':u.role==='Student'?'/student':u.role==='Doctor'?'/rooms':'/admin');
      } catch(e) {setError(e instanceof ApiError&&e.status===429&&e.retryAt>Date.now()?'':(e as Error).message);setCredentialInvalid(e instanceof ApiError&&e.code==='INVALID_CREDENTIALS')} finally {setBusy(false)}
    }}><ShapeBackdrop kind="shell"/>
      <span className="eyebrow">RAYATSECURE / LEARNING SPACE</span><h2>أهلًا بعودتك</h2><p>ادخل مساحتك، وأكمل من حيث توقّفت.</p>
      {error&&!loginRetry.seconds&&<div id="login-error"><ErrorBox text={error}/></div>}
      <div className="field vg-access-field"><label htmlFor="vg-login-username">اسم المستخدم أو الرقم الأكاديمي</label><div><Mail size={17}/><input id="vg-login-username" aria-label="اسم المستخدم أو الرقم الأكاديمي" autoComplete="username" required dir="ltr" value={username} onChange={e=>setUsername(e.target.value)} aria-invalid={credentialInvalid} aria-describedby={loginRetry.seconds?'login-retry-note':error?'login-error':undefined} placeholder="student.name"/><i className="vg-writing-signal" aria-hidden="true"/></div></div>
      <div className={'field vg-access-field'+(pwdFocus?' is-focus':'')}><label htmlFor="vg-login-password">كلمة المرور</label><div><KeyRound size={17}/><input id="vg-login-password" aria-label="كلمة المرور" autoComplete="current-password" required type={showPassword?'text':'password'} dir="ltr" value={password} onChange={e=>setPassword(e.target.value)} onFocus={()=>setPwdFocus(true)} onBlur={()=>setPwdFocus(false)} aria-invalid={credentialInvalid} aria-describedby={loginRetry.seconds?'login-retry-note':error?'login-error':undefined} placeholder="••••••••••"/><button className="icon" type="button" onClick={()=>setShowPassword(v=>!v)} aria-label={showPassword?'إخفاء كلمة المرور':'إظهار كلمة المرور'} aria-pressed={showPassword}>{showPassword?<EyeOff size={17}/>:<Eye size={17}/>}</button></div></div>
      <div className="login-options">
        <label className="login-remember"><input type="checkbox" defaultChecked/> <span>تذكرني</span></label>
        <PolicyLink returnLabel="العودة إلى الدخول" className="login-forgot">نسيت كلمة المرور؟</PolicyLink>
      </div>
      {captcha.view}
      <button className={'primary full login-submit'+(loginRetry.seconds?' is-counting':'')} aria-label={loginRetry.seconds?`تسجيل الدخول متاح بعد ${loginRetry.label}`:'تسجيل الدخول'} disabled={busy||loginRetry.seconds>0}>{loginRetry.seconds?<><Clock3 size={18}/><span>إعادة المحاولة بعد</span><bdi dir="ltr" role="timer" aria-live="off">{loginRetry.label}</bdi></>:<>{busy?'جارٍ الدخول…':'ادخل مساحتك'}<ArrowLeft size={18}/></>}</button>
      {loginRetry.seconds>0&&<small id="login-retry-note" className="login-retry-note" role="status">انتظر انتهاء العداد داخل الزر. لن نعيد إرسال كلمة المرور تلقائيًا.</small>}
      <p className="center vg-auth-register">هذه أول زيارة لك؟ <Link to="/register">أنشئ حسابك</Link></p><div className="vg-auth-secure"><ShieldCheck size={13}/><PolicyLink returnLabel="العودة إلى تسجيل الدخول">بيئة تعليمية مسؤولة — نحترم بيانات هويتك</PolicyLink></div>
      <i className="auth-corner auth-corner-tr" aria-hidden="true"/>
      <i className="auth-corner auth-corner-bl" aria-hidden="true"/>
    </form>
    </div>
  </div>;
}
/* تحقق موحّد يطابق قواعد الخادم المعلنة في الحقول نفسها */
const regRules: Record<string, (v: string) => string> = {
  email: (v) => (v && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(v) ? "أدخل بريدًا إلكترونيًا صحيحًا مثل name@example.com." : ""),
  fullName: (v) => (v.trim().length >= 3 ? "" : "الاسم الكامل 3 محارف على الأقل."),
  universityId: (v) => (v.trim().length >= 2 ? "" : "الرقم الجامعي مطلوب (محرفان على الأقل)."),
  username: (v) => (/^[a-zA-Z0-9_]{3,32}$/.test(v) ? "" : "3–32 محرفًا: أحرف إنجليزية وأرقام وشرطة سفلية فقط."),
  password: (v) => (v.length >= 12 && /[A-Z]/.test(v) && /[a-z]/.test(v) && /\d/.test(v) ? "" : "12+ محرفًا بحرف كبير وصغير ورقم."),
};
export function Register() {
  const captcha = useCaptcha("Register");
  const [touch, setTouch] = useState<Record<string, boolean>>({});
  const [vals, setVals] = useState<Record<string, string>>({});
  const fieldState = (name: string): { state: "invalid" | "valid" | ""; message?: string } => {
    if (name === "confirmPassword") {
      if (!touch[name]) return { state: "" };
      return vals.confirmPassword === vals.password
        ? { state: "valid" }
        : { state: "invalid", message: "تأكيد كلمة المرور غير مطابق." };
    }
    if (!touch[name]) return { state: "" };
    const msg = regRules[name]?.(vals[name] || "") || "";
    return msg ? { state: "invalid", message: msg } : { state: "valid" };
  };
  const mark = (name: string) => (e: { target: { name?: string; value?: string } }) =>
    setVals((old) => ({ ...old, [name]: e.target.value ?? "" }));
  const blur = (name: string) => () => setTouch((old) => ({ ...old, [name]: true }));
  const nav = useNavigate(),
    [busy, setBusy] = useState(false),
    [error, setError] = useState(""),
    [done, setDone] = useState(false),
    policy = useData("/policy"),
    [agree, setAgree] = useState(false), [showPasswords,setShowPasswords]=useState(false),[dirty,setDirty]=useState(false);
  useUnsaved(dirty&&!done,'نموذج إنشاء الحساب');
  useEffect(() => {
    setAgree(false);
  }, [policy.data?.version, policy.data?.published]);
  useEffect(() => {
    const check = () => policy.reload();
    window.addEventListener("focus", check);
    return () => window.removeEventListener("focus", check);
  }, [policy.reload]);
  if (done)
    return (
      <Empty
        title="تم إنشاء حسابك بنجاح"
        text="طلبك الآن لدى الإدارة. يمكنك تسجيل الدخول لمتابعة حالة الموافقة."
      >
        <Link className="button" to="/login">
          تسجيل الدخول
        </Link>
      </Empty>
    );
  return (
    <div className="formal-register-layout">
      <FormalAuthArt
        title="ابدأ رحلتك مع أكاديمية RayatSecure"
        text="حساب واحد يفتح لك المسارات والمختبرات وسجل تقدّمك. الطلب يخضع لاعتماد الإدارة."
      />
      <div className="formal-register-form vg-surface"><ShapeBackdrop kind="shell"/>
      <Heading
        title="انضم إلى مساحة التعلّم"
        text="حساب طالب جديد — يخضع لموافقة الإدارة."
      />
      <form
        className="panel"
        onChange={()=>setDirty(true)}
        onSubmit={async (e) => {
          e.preventDefault();
          if (busy) return;
          setError("");
          if (policy.loading) {
            setError("جارٍ التحقق من إتاحة التسجيل. انتظر قليلًا ثم حاول.");
            return;
          }
          if (policy.error) {
            policy.reload();
            setError(
              "تعذّر إتمام طلب التسجيل حاليًا. حاول الإرسال مجددًا بعد لحظات.",
            );
            return;
          }
          if (!policy.data?.published) {
            setError(
              "لم يفتح مالك المنصة التسجيل بعد: يجب اعتماد بيانات الجهة والسياسات من حساب المالك أولًا. ليست المشكلة في بيانات الطالب.",
            );
            return;
          }
          if (!agree) {
            setError("اقرأ السياسات ثم ضع علامة الموافقة قبل إنشاء الحساب.");
            return;
          }
          const d = Object.fromEntries(new FormData(e.currentTarget));
          if (d.password !== d.confirmPassword) {
            setError("تأكيد كلمة المرور غير مطابق.");
            (e.currentTarget.elements.namedItem("confirmPassword") as HTMLInputElement)?.focus();
            return;
          }
          setBusy(true);
          try {
            const proof = captcha.proof();
            try {
              await api("/auth/register", "POST", {
                ...d,
                academicYear: Number(d.academicYear),
                policyVersion: policy.data.version,
                acceptPolicy: true,
                captcha: proof,
              });
            } finally {
              captcha.reset();
            }
            setDone(true);
          } catch (e) {
            setError((e as Error).message);
            if (
              e instanceof ApiError &&
              ["POLICY_NOT_READY", "POLICY_ACCEPTANCE_REQUIRED"].includes(
                e.code,
              )
            ) {
              setAgree(false);
              policy.reload();
            }
          } finally {
            setBusy(false);
          }
        }}
      >
        <div className="r9-register-pair">
        <Field label="البريد الإلكتروني" hint="للتواصل؛ لا يُعدّ تحققًا من ملكيته." {...fieldState("email")}><input name="email" type="email" required maxLength={254} dir="ltr" autoComplete="email" onBlur={blur("email")} onChange={mark("email")}/></Field>
        <Field label="الاسم الكامل" {...fieldState("fullName")}>
          <input name="fullName" required minLength={3} maxLength={160} onBlur={blur("fullName")} onChange={mark("fullName")} />
        </Field>
        </div>
        <div className="form-row">
          <Field label="الرقم الجامعي" {...fieldState("universityId")}>
            <input
              name="universityId"
              dir="ltr"
              required
              minLength={2}
              maxLength={64}
              onBlur={blur("universityId")} onChange={mark("universityId")}
            />
          </Field>
          <AcademicFields/>
        </div>
        <Field
          label="اسم المستخدم"
          hint="3–32 محرفًا: أحرف إنجليزية وأرقام وشرطة سفلية."
          {...fieldState("username")}
        >
          <input
            name="username"
            required
            pattern="[a-zA-Z0-9_]{3,32}"
            dir="ltr"
            autoComplete="username"
            onBlur={blur("username")} onChange={mark("username")}
          />
        </Field>
        <div className="r9-register-pair">
        <Field
          label="كلمة المرور"
          hint="12+ محرفًا: حرف كبير وصغير ورقم."
          {...fieldState("password")}
        >
          <input
            name="password"
            required
            type={showPasswords?"text":"password"}
            minLength={12}
            maxLength={128}
            dir="ltr"
            autoComplete="new-password"
            onBlur={blur("password")} onChange={mark("password")}
          />
        </Field>
        <Field label="تأكيد كلمة المرور" {...fieldState("confirmPassword")}>
          <input
            name="confirmPassword"
            aria-invalid={error==="تأكيد كلمة المرور غير مطابق."||fieldState("confirmPassword").state==="invalid"}
            aria-describedby={error?"register-error":undefined}
            onChange={(e)=>{mark("confirmPassword")(e);if(error==="تأكيد كلمة المرور غير مطابق.")setError("")}}
            onBlur={blur("confirmPassword")}
            required
            type={showPasswords?"text":"password"}
            dir="ltr"
            autoComplete="new-password"
          />
        </Field>
        </div>
        <button type="button" className="text-button vg-password-toggle" aria-pressed={showPasswords} onClick={()=>setShowPasswords(v=>!v)}>{showPasswords?<EyeOff size={17}/>:<Eye size={17}/>} {showPasswords?"إخفاء كلمتي المرور":"إظهار كلمتي المرور"}</button>
        <p>
          <PolicyLink onClose={policy.reload} returnLabel="العودة إلى التسجيل">
            اقرأ شروط الاستخدام وسياسة الخصوصية
          </PolicyLink>
        </p>
        <label className="check">
          <input
            type="checkbox"
            checked={agree}
            disabled={
              busy ||
              policy.loading ||
              !!policy.error ||
              !policy.data?.published
            }
            onChange={(e) => setAgree(e.target.checked)}
          />
          قرأت السياسات وأوافق على النسخة الحالية.
        </label>
        {!agree && policy.data?.published && (
          <p>اقرأ السياسات ثم وافق قبل إنشاء الحساب.</p>
        )}
        {error && <div id="register-error"><ErrorBox text={error}/></div>}
        {captcha.view}
        <button className="primary full" disabled={busy}>
          {busy ? "جارٍ إنشاء الحساب…" : "إنشاء الحساب"}
        </button>
        <button
          type="button"
          className="text-button"
          onClick={() => nav("/login")}
        >
          لدي حساب بالفعل
        </button>
      </form>
      <i className="auth-corner auth-corner-tr" aria-hidden="true"/>
      <i className="auth-corner auth-corner-bl" aria-hidden="true"/>
      </div>
    </div>
  );
}
export function Password() {
  const retry=useRetryCountdown("/auth/password");
  const { user, logout } = useAuth(),
    { busy, run } = useAction(),
    nav = useNavigate();
  if (!user)
    return (
      <Empty title="سجّل الدخول أولًا">
        <Link to="/login">الدخول</Link>
      </Empty>
    );
  return (
    <div className="narrow">
      <Heading
        title="تغيير كلمة المرور"
        text={
          user.mustChangePassword
            ? "يجب تغيير كلمة المرور المؤقتة قبل استخدام المنصة."
            : "سيتم إبطال جميع جلساتك بعد التغيير."
        }
      />
      <form
        className="panel"
        onSubmit={(e) => {
          e.preventDefault();
          const d = Object.fromEntries(new FormData(e.currentTarget));
          run(async () => {
            await api("/auth/password", "POST", d);
            await logout();
            nav("/login");
          }, "تم تغيير كلمة المرور.");
        }}
      >
        <Field label="كلمة المرور الحالية">
          <input
            type="password"
            name="currentPassword"
            autoComplete="current-password"
            required
          />
        </Field>
        <Field label="كلمة المرور الجديدة">
          <input
            type="password"
            name="newPassword"
            autoComplete="new-password"
            minLength={12}
            required
          />
        </Field>
        <button disabled={busy||retry.seconds>0} className="primary">
          {retry.seconds ? `متبقي ${retry.label}` : "حفظ كلمة المرور"}
        </button>
      </form>
    </div>
  );
}
export function Profile() {
  const { user } = useAuth(),
    { busy, run } = useAction(),[identityDirty,setIdentityDirty]=useState(false);
  useUnsaved(identityDirty,'طلب تحديث الهوية الأكاديمية');
  return (
    <>
      <Heading title="ملفي الشخصي" text="بيانات الحساب والهوية الأكاديمية." />
      <div className="two-col">
        <section className="panel">
          <div className="profile-large">
            <span className="avatar">
              {user?.avatarAssetId ? (
                <img
                  src={"/api/assets/" + user.avatarAssetId + "/content"}
                  alt="صورتي"
                />
              ) : (
                user?.fullName[0]
              )}
            </span>
            <div>
              <h2>{user?.fullName}</h2>
              <span dir="ltr">@{user?.username}</span>
            </div>
          </div>
          <dl>
            <dt>نوع الحساب</dt>
            <dd>
              <Badge value={user!.role} />
            </dd>
            <dt>الحالة</dt>
            <dd>
              <Badge value={user!.approval} />
            </dd>
            {user?.role === "Student" && (
              <>
                <dt>الرقم الجامعي</dt>
                <dd>{user.universityId}</dd>
                <dt>السنة الجامعية</dt>
                <dd>{academicLabel(user.studyProgram,user.academicYear)}{user.academicIdentityNeedsReview && <p className="notice">تواصل مع الإدارة لتصحيح المستوى المسجل؛ لا تتغير بياناتك تلقائيًا.</p>}</dd>
              </>
            )}
          </dl>
          <div className="actions">
            <Link className="button secondary" to="/account/sessions">
              جلسات حسابي
            </Link>
            <Link className="button secondary" to="/account/change-password">
              تغيير كلمة المرور
            </Link>
          </div>
        </section>
        {user?.role === "Student" && user.approval!=="Approved" && (
          <form
            className="panel"
            onChange={()=>setIdentityDirty(true)}
            onSubmit={(e) => {
              e.preventDefault();
              const d = Object.fromEntries(new FormData(e.currentTarget));
              run(
                async () => {
                  await api("/users/identity-requests", "POST", {
                    ...d,
                    academicYear: Number(d.academicYear),
                  });setIdentityDirty(false);},
                "تم إرسال الطلب للإدارة.",
              );
            }}
          >
            <h2>تحديث الهوية الأكاديمية</h2>
            <p>لن تتغير البيانات قبل موافقة الإدارة.</p>
            <Field label="الرقم الجامعي الجديد">
              <input
                name="universityId"
                defaultValue={user.universityId}
                required
              />
            </Field>
            <AcademicFields program={user.studyProgram} year={user.academicYear}/>
            <button className="primary" disabled={busy}>
              إرسال للمراجعة
            </button>
          </form>
        )}
        {user?.role==='Student'&&user.approval==='Approved'&&<section className="panel student-identity-locked" role="note"><ShieldCheck size={28}/><h2>بياناتك معتمدة ومحفوظة</h2><p>الاسم واسم المستخدم والبريد والهوية الأكاديمية وصورة الحساب للعرض فقط بعد الاعتماد. لتصحيحها تواصل مع الإدارة.</p><p>يمكنك اختيار خلفية من المنصة، وتغيير كلمة المرور أو إدارة جلساتك من إجراءات الأمان.</p></section>}
      </div>
      <ProfileAppearance />
    </>
  );
}
export function StudentDashboard() {
  const { user } = useAuth(), q = useData('/play/my-progress');
  const runs=(q.data||[]).filter((r:any)=>!r.roomId),done=runs.filter((r:any)=>r.finishedAt),active=runs.filter((r:any)=>!r.finishedAt);
  const completion=runs.length?Math.round(done.length/runs.length*100):0;
  const points=done.reduce((sum:number,r:any)=>sum+(Number(r.points)||0),0),next=active[0];
  const activity=lastSevenDayActivity(runs);
  return <>
    <FormalWelcomeBanner name={user?.fullName?.split(' ')[0]}/>
    <Heading eyebrow="رحلتك التعليمية" title="ملخص تقدّمك" text="أين تبدأ الآن؟ خطوتك التالية أمامك، وتقدّمك محفوظ."/>
    {q.loading?<Loading/>:q.error?<ErrorBox text={q.error} retry={q.reload}/>:<>
      <div className="vg-learning-overview"><section className="vg-continue-lens vg-surface"><ShapeBackdrop kind="lens-long"/><div className="section-title"><h3>من حيث توقّفت</h3><Link className="button secondary small" to={next?'/play/'+next.id:'/'}>{next?'متابعة':'استكشف'} <ArrowLeft size={14}/></Link></div><div className="vg-continue-content"><div><span className="vg-data-tag">{next?'مسارك الحالي':'خطوتك القادمة'}</span><h2>{next?.name||'كل مهارة تبدأ بتجربة'}</h2><p>{next?'ارجع إلى مختبرك، وأكمل التعلّم من آخر خطوة محفوظة.':'اختر مختبرًا يناسبك وابدأ بناء رصيدك من المعرفة.'}</p></div><FormalGauge value={completion} label="مكتمل"/></div><small>{done.length} تجربة عامة مكتملة من {runs.length}</small></section><AreaChart title="نشاط التعلّم" labels={activity.labels} series={activity.series}/></div>
      <div className="stats vg-learner-stats">{[
        ['التجارب المكتملة',completion+'%',RouteIcon,'من التجارب التي بدأتها، لا جميع المنهج'],
        ['مختبرات مكتملة',done.length,FlaskConical,'خطوات أتقنتها بالفعل'],
        ['النقاط الرسمية',points,Trophy,'رصيد التجارب المنتهية'],
        ['قيد التعلّم',active.length,Target,'تجارب بانتظار خطوتك التالية'],
      ].map(([label,value,Icon,note],i)=>{const I=Icon as typeof Trophy;return <div className="vg-surface" key={i}><ShapeBackdrop kind="lens"/><span><I size={15}/>{label as string}</span><strong dir="ltr">{value as string}</strong><small>{note as string}</small></div>})}</div>

      <div className="vg-dashboard-secondary"><SegmentRing title="رحلتك بالأرقام" items={[{label:'مكتملة',value:done.length},{label:'قيد التعلّم',value:active.length},{label:'داخل الغرف',value:(q.data||[]).filter((r:any)=>r.roomId).length}]}/><section className="vg-next-note vg-next-note-r17"><ShaderStreaks className="vg-next-streaks" height={260}/><span className="eyebrow">التعلّم يصنع الفرق</span><Sparkles size={26}/><h2>اجعل المعرفة تجربة.</h2><p>وسّع أفقك بمورد من المكتبة، أو استكشف مسارًا يربط مهاراتك ببعضها.</p><div className="actions"><Link className="button secondary" to="/library">افتح المكتبة <ArrowLeft size={16}/></Link><Link className="button secondary" to="/paths">اختر مسارك</Link></div></section></div>
    </>}
    <Heading title="رحلة التعلّم" text="المختبرات المسجّلة، ونتائجك، وخطوتك التالية."/>
    <ProgressOverview q={q}/>
  </>;
}
export function Paths() { return <PathExplorer/>; }
export function Achievements() {
  const q = useData("/my-achievements");
  return (
    <>
      <Heading
        eyebrow="إنجازاتك"
        title="إنجازاتي"
        text="شارات تثبت مهاراتك، دون إضافة نقاط إلى رصيدك."
      />
      {q.loading ? (
        <Loading />
      ) : q.error ? (
        <ErrorBox text={q.error} />
      ) : !q.data?.length ? (
        <Empty
          title="أول شارة في انتظارك"
          text="أكمل المختبرات لتكتسب الإنجازات المحددة من الإدارة."
        />
      ) : (
        <div className="three-col">
          {q.data.map((a: any) => (
            <div className="panel achievement" key={a.id}>
              <div className="medal">
                {a.badgeAssetId ? (
                  <img
                    className="badge-image"
                    src={"/api/assets/" + a.badgeAssetId + "/content"}
                    alt={a.name}
                  />
                ) : (
                  <Trophy size={36} />
                )}
              </div>
              <h2>{a.name}</h2>
              <p>{a.description}</p>
              <small>{date(a.createdAt)}</small>
            </div>
          ))}
        </div>
      )}
    </>
  );
}
