import { useAutoTour } from "./tours";
import { TOUR_SIMULATION } from "./tour-data";
import { useState } from 'react';
import { Link } from 'react-router-dom';
import {
  Plus, Terminal, Monitor, Network, Box, Layers, ArrowLeft, Upload, Download,
  Eye, Copy, ShieldCheck, FlaskConical, Search, CheckCircle2, Power, UsersRound, Code2,
} from 'lucide-react';
import { api, request } from './api';
import { useData, useAction, Heading, ErrorBox, Loading, Modal, useToast } from './ui';
import { useUnsaved } from './InterfaceSafety';
import { SimulationDocumentEditor, SimulationActivityEditor } from './SimulationEditor';
import { ExternalSimulationInspector } from './ExternalSimulationInspector';
import { ExternalDesignPreview } from './ExternalDesignPreview';
import { ExternalLibraryProfileEditor } from './ExternalLibraryProfileEditor';
import { UnifiedTransferPanel } from './UnifiedTransferPanel';
import { SimAppearanceEditor } from './SimAppearanceEditor';
import { defaultSimulation, engineNames } from './simulation';
import { SIM_THEMES, TERMINAL_EXT, CODE_EXT, normalizeFlagConfig } from './simThemes';
import './simulations.css';

type FamilyFilter = 'all' | 'terminal' | 'code' | 'legacy' | 'external';

export default function SimulationCenter() {
  useAutoTour(TOUR_SIMULATION);
  const q = useData('/simulations/library');
  const templates = useData('/simulations/templates');
  const [tab, setTab] = useState('Library');
  const [filter, setFilter] = useState<FamilyFilter>('all');
  const [search, setSearch] = useState('');
  const [editing, setEditing] = useState<any>(null);
  const [doc, setDoc] = useState<any>(null);
  const [editSubTab, setEditSubTab] = useState<'env' | 'app' | 'theme'>('env');
  const [baseline, setBaseline] = useState('');
  const [jsonDirty, setJsonDirty] = useState(false);
  const [mode, setMode] = useState('Training');
  const [spec, setSpec] = useState<any>(defaultSimulation);
  const [message, setMessage] = useState('');
  const [importedExternal, setImportedExternal] = useState(false);
  const { busy, run } = useAction();
  const toast = useToast();
  const [externalPreview, setExternalPreview] = useState<any>(null);
  const [externalDesign, setExternalDesign] = useState<any>(null);
  const [externalProfile, setExternalProfile] = useState<any>(null);

  const dirty = !!doc && JSON.stringify(doc) !== baseline;
  useUnsaved(dirty, 'بيئة/تطبيق المحاكاة');

  const items = q.data?.items || [];
  const matches = (p: any) => !search || `${p.name || ''} ${p.engine || ''} ${p.kind || ''}`.toLowerCase().includes(search.trim().toLowerCase());
  const byKind = (kind: string) => items.filter((p: any) => p.kind === kind && matches(p));

  function createUnified(family: 'terminal' | 'code', engine = 'Linux') {
    const template = templates.data?.engines.find((e: any) => e.key === engine)?.template;
    if (!template) return;
    const act = structuredClone(template);
    const suffix = crypto.randomUUID().slice(0, 6);
    act.environment.key += '-' + suffix;
    act.app.key += '-' + suffix;
    act.flagConfig = { revealOnTasksComplete: false, label: 'فلاغ التحقق', hint: '' };
    act.variables = [];
    setEditing({ kind: family === 'code' ? 'Code' : 'Terminal', id: null, engine, canEdit: true });
    setEditSubTab(family === 'code' ? 'app' : 'env');
    setMode('Training');
    setDoc(act);
    setBaseline(JSON.stringify(act));
    setMessage('');
  }

  function createLegacy(kind: string, engine = 'Linux') {
    const template = templates.data?.engines.find((e: any) => e.key === engine)?.template;
    if (!template) return;
    const d = structuredClone(kind === 'Environment' ? template.environment : template.app);
    d.key += '-' + crypto.randomUUID().slice(0, 6);
    d.name = kind === 'Environment' ? 'بيئتي · ' + engineNames[engine] : 'تطبيقي · ' + engineNames[engine];
    setEditing({ kind, id: null, engine, canEdit: true });
    setDoc(d);
    setBaseline(JSON.stringify(d));
    setMessage('');
  }

  function editRow(row: any, clone = false) {
    const d = structuredClone(row.document);
    if (row.kind === 'Terminal' || row.kind === 'Code') {
      if (clone) {
        const suffix = crypto.randomUUID().slice(0, 4);
        d.environment.key += '-' + suffix;
        d.app.key += '-' + suffix;
        d.app.name += ' · نسخة';
        d.environment.name += ' · نسخة';
      }
      setSpec(structuredClone(d));
      setEditSubTab(row.kind === 'Code' ? 'app' : 'env');
    } else {
      if (row.kind === 'Environment') setSpec((s: any) => ({ ...s, environment: structuredClone(row.document) }));
      else setSpec((s: any) => ({ ...s, app: structuredClone(row.document) }));
      if (clone) {
        d.key += '-' + crypto.randomUUID().slice(0, 4);
        d.name += ' · نسخة';
      }
    }
    setMode(row.mode || 'Training');
    setEditing(clone ? { ...row, id: null, revision: 0, canEdit: true } : row);
    setDoc(d);
    setBaseline(JSON.stringify(d));
    setMessage('');
  }

  function closeEditor() {
    if ((dirty || jsonDirty) && !confirm('تجاهل تعديلات الإضافة غير المحفوظة؟')) return;
    setEditing(null);
    setDoc(null);
  }

  async function externalSession(id: string, newOne = false) {
    const list = newOne ? null : await api(`/simulations/external/${id}/previews`);
    const recent = list?.items?.[0];
    return recent ? await api(`/simulations/external/previews/${recent.id}`) : await api(`/simulations/external/${id}/preview`, 'POST', {});
  }

  async function exportUnifiedRow(row: any) {
    await run(async () => {
      const response = await request(`/simulations/library/${row.id}/export`);
      const cd = response.headers.get('content-disposition') || '';
      const match = /filename="?([^";]+)"?/i.exec(cd);
      const fallback = row.kind === 'Code' ? `simulation${CODE_EXT}` : `simulation${TERMINAL_EXT}`;
      const url = URL.createObjectURL(await response.blob());
      const a = document.createElement('a');
      a.href = url;
      a.download = match?.[1] || fallback;
      a.click();
      setTimeout(() => URL.revokeObjectURL(url), 1000);
      toast(`تم تصدير ${a.download} كملف واحد موحّد.`);
    });
  }

  function renderUnifiedCard(p: any) {
    const isCode = p.kind === 'Code';
    const act = p.document;
    const ap = act?.environment?.appearance;
    const themeObj = SIM_THEMES.find(t => t.id === ap?.theme);
    const goalsCount = act?.app?.goals?.length || 0;
    const lang = act?.environment?.language;
    return (
      <article className={`sim-package-card is-family-${isCode ? 'code' : 'terminal'}${!p.active ? ' is-disabled' : ''}`} key={p.id}>
        <header>
          <span className="sim-package-icon">
            {isCode ? <Code2 /> : p.engine === 'Router' ? <Network /> : p.engine === 'Windows' ? <Monitor /> : <Terminal />}
          </span>
          <span className={`sim-family-badge is-${isCode ? 'code' : 'terminal'}`}>
            {isCode ? CODE_EXT : TERMINAL_EXT}
          </span>
        </header>
        <span className="sim-kicker">{isCode ? 'CODE SIMULATOR' : 'TERMINAL / NETWORK LAB'}</span>
        <h3>{p.name}</h3>
        <p>
          {p.shared ? 'مشاركة مع المؤلفين' : 'مكتبة خاصة'} · {engineNames[p.engine] || p.engine}
          {isCode && lang ? ` (${lang})` : ''} · <bdi>v{p.version}</bdi>
        </p>
        <div className="sim-package-facts">
          <span>{goalsCount} مهام</span>
          <span className="sim-theme-pill">
            <i style={{ background: themeObj?.accent || '#10bb9b' }} />
            {themeObj ? themeObj.nameAr : 'ثيم تلقائي'}
          </span>
          <span className={`sim-package-status ${p.active ? 'active' : ''}`}>{p.active ? 'متاحة' : 'معطّلة'}</span>
        </div>
        <footer>
          <button type="button" onClick={() => editRow(p)}><Eye size={15} />{p.canEdit ? 'تعديل' : 'عرض'}</button>
          <button type="button" disabled={busy} title={`تصدير ملف موحّد (${isCode ? CODE_EXT : TERMINAL_EXT})`} aria-label={'تصدير ' + p.name} onClick={() => exportUnifiedRow(p)}><Download size={15} /></button>
          <button type="button" aria-label={'نسخ ' + p.name} title="إنشاء نسخة مستقلة" onClick={() => editRow(p, true)}><Copy size={15} /></button>
          {p.canEdit && <button type="button" disabled={busy} aria-label={p.shared ? 'إلغاء مشاركة ' + p.name : 'مشاركة ' + p.name} title={p.shared ? 'إيقاف مشاركة المؤلفين' : 'مشاركة مع المؤلفين المخوّلين'} onClick={() => {
            if (!p.shared && !confirm('ستتاح بيانات هذا المحاكي وقواعد التحقق للمؤلفين المخوّلين. متابعة؟')) return;
            run(async () => { await api('/simulations/library/' + p.id + '/sharing', 'POST', { published: !p.shared }); q.reload(); });
          }}><UsersRound size={15} /></button>}
          {p.canEdit && <button type="button" disabled={busy} title={p.active ? 'تعطيل' : 'تفعيل'} aria-label={p.active ? 'تعطيل ' + p.name : 'تفعيل ' + p.name} onClick={() => run(async () => { await api('/simulations/library/' + p.id + '/active', 'POST', { published: !p.active }); q.reload(); })}><Power size={15} /></button>}
        </footer>
      </article>
    );
  }

  const isUnifiedEditing = editing && (editing.kind === 'Terminal' || editing.kind === 'Code');
  const terminalItems = byKind('Terminal');
  const codeItems = byKind('Code');

  return (
    <div className="sim-center" dir="rtl">
      <Heading eyebrow="RAYATSECURE · SIMULATION STUDIO" title="ابنِ بيئة. صمّم تجربة." text="فصل واضح بين محاكيات الترمينال والشبكات (.rayatterm) ومحاكيات البرمجة (.rayatcode) مع ثيمات متعددة واستيراد/تصدير بملف واحد.">
        <Link className="button" to="/studio"><ArrowLeft size={16} /> استوديو المحتوى</Link>
      </Heading>

      <section className="sim-studio-hero" data-tour="sim-hero">
        <div>
          <span className="sim-kicker">UNIFIED SINGLE-FILE FORMATS</span>
          <h2>ترمينال منفصل، برمجة منفصلة<span>.</span></h2>
          <p>لكل نوع ملف واحد موحّد بإصدار واضح وثيمات قابلة للاختيار والتخصيص. إعدادات الاختبار ومكافحة الغش تُحدّد عند طرح المحاكي داخل اللاب.</p>
          <div className="sim-hero-chips">
            <span><Terminal size={15} /> الترمينال: {TERMINAL_EXT}</span>
            <span><Code2 size={15} /> البرمجة: {CODE_EXT}</span>
            <span><ShieldCheck size={15} /> تحقق وفلاغ خادمي</span>
          </div>
        </div>
        <div className="sim-hero-diagram" aria-hidden="true">
          <div><Terminal /><span>TERMINAL</span><b>{TERMINAL_EXT}</b></div>
          <i>|</i>
          <div className="active"><Code2 /><span>CODE</span><b>{CODE_EXT}</b></div>
          <i>→</i>
          <div><FlaskConical /><span>LAB READY</span><b>طرح في اللاب</b></div>
        </div>
      </section>

      <nav className="sim-center-tabs sim-center-steps" aria-label="مركز إضافات المحاكاة" data-tour="sim-tabs">
        {[
          ['Library', 'مكتبة المحاكيات', 'ترمينال وبرمجة وتصاميم', Box],
          ['Test', 'الربط والتجربة', 'خصّص الثيم والمهام واختبر', FlaskConical],
          ['Transfer', 'الاستيراد والتصدير', `${TERMINAL_EXT} و ${CODE_EXT}`, Upload],
        ].map(([id, label, description, Icon]: any) => (
          <button type="button" key={id} aria-label={label} aria-current={tab === id ? 'page' : undefined} className={tab === id ? 'active' : ''} onClick={() => { setTab(id); setMessage(''); }}>
            <span className="sim-step-icon"><Icon size={20} /></span>
            <span className="sim-step-text"><b>{label}</b><small>{description}</small></span>
          </button>
        ))}
      </nav>

      {(q.error || templates.error) && <ErrorBox text={q.error || templates.error} retry={() => { q.reload(); templates.reload(); }} />}
      {q.loading && !q.data && <Loading />}

      {tab === 'Library' && (
        <div className="sim-unified-library">
          <div className="sim-library-intro">
            <div>
              <span className="sim-kicker">YOUR LIBRARY</span>
              <h2>مكتبة مفصولة وواضحة</h2>
              <p>أنشئ أو استورد محاكيات الترمينال والشبكات لحالها، ومحاكيات البرمجة لحالها.</p>
            </div>
            <div className="sim-library-search">
              <Search size={17} />
              <input aria-label="بحث في إضافات المحاكاة" placeholder="ابحث بالاسم أو المحرك…" value={search} onChange={e => setSearch(e.target.value)} />
            </div>
          </div>

          <div className="sim-filter-chips" role="tablist" aria-label="تصفية حسب نوع المحاكي">
            {[
              ['all', `الكل (${items.length})`],
              ['terminal', `ترمينال وشبكات (${items.filter((p: any) => p.kind === 'Terminal').length})`],
              ['code', `برمجة (${items.filter((p: any) => p.kind === 'Code').length})`],
              ['legacy', `قديمة: بيئة/تطبيق (${items.filter((p: any) => p.kind === 'Environment' || p.kind === 'App').length})`],
              ['external', `تصاميم خارجية (${items.filter((p: any) => p.kind === 'External').length})`],
            ].map(([id, label]) => (
              <button key={id} type="button" role="tab" aria-selected={filter === id} className={filter === id ? 'active' : ''} onClick={() => setFilter(id as FamilyFilter)}>
                {label}
              </button>
            ))}
          </div>

          {(filter === 'all' || filter === 'terminal') && (
            <section className="sim-library-section is-terminal" data-library-section="terminal">
              <div className="sim-library-section-head">
                <div>
                  <span className="sim-library-section-label">TERMINAL / NETWORK · {TERMINAL_EXT}</span>
                  <h3>محاكيات الترمينال والشبكات <span>{terminalItems.length}</span></h3>
                  <p>Linux وWindows وRouter وCustom وESP32 — ملف واحد موحّد يشمل البيئة والمهام والثيم.</p>
                </div>
              </div>
              <div className="sim-template-buttons" data-tour="sim-add">
                {(templates.data?.engines || []).filter((e: any) => e.key !== 'Code').map((e: any) => (
                  <button className={e.key === 'Linux' ? 'primary' : ''} key={e.key} disabled={busy} onClick={() => createUnified('terminal', e.key)}>
                    <Plus size={15} /> {engineNames[e.key]}
                  </button>
                ))}
                <button type="button" onClick={() => setTab('Transfer')}><Upload size={15} /> استيراد {TERMINAL_EXT}</button>
              </div>
              {!terminalItems.length ? (
                <section className="sim-library-empty">
                  <span><Terminal size={22} /></span>
                  <h2>لا توجد محاكيات ترمينال موحّدة بعد</h2>
                  <p>أنشئ محاكيًا جديدًا أعلاه أو استورد ملف <code>{TERMINAL_EXT}</code> من تبويب الاستيراد.</p>
                </section>
              ) : (
                <div className="sim-package-grid">{terminalItems.map(renderUnifiedCard)}</div>
              )}
            </section>
          )}

          {(filter === 'all' || filter === 'code') && (
            <section className="sim-library-section is-code" data-library-section="code">
              <div className="sim-library-section-head">
                <div>
                  <span className="sim-library-section-label">CODE SIMULATOR · {CODE_EXT}</span>
                  <h3>محاكيات البرمجة <span>{codeItems.length}</span></h3>
                  <p>محرر كود مع تجميع وتنفيذ تلقائي (Python / C++) وحالات اختبار — ملف واحد موحّد منفصل عن الترمينال.</p>
                </div>
              </div>
              <div className="sim-template-buttons">
                <button className="primary" type="button" disabled={busy} onClick={() => createUnified('code', 'Code')}>
                  <Plus size={15} /> محاكي برمجة جديد
                </button>
                <button type="button" onClick={() => setTab('Transfer')}><Upload size={15} /> استيراد {CODE_EXT}</button>
              </div>
              {!codeItems.length ? (
                <section className="sim-library-empty">
                  <span><Code2 size={22} /></span>
                  <h2>لا توجد محاكيات برمجة موحّدة بعد</h2>
                  <p>أنشئ تحديًا برمجيًا أعلاه أو استورد ملف <code>{CODE_EXT}</code> من تبويب الاستيراد.</p>
                </section>
              ) : (
                <div className="sim-package-grid">{codeItems.map(renderUnifiedCard)}</div>
              )}
            </section>
          )}

          {(filter === 'all' || filter === 'legacy') && (
            <details className="sim-library-section sim-legacy-library" open={filter === 'legacy'}>
              <summary className="sim-legacy-summary">
                <strong>المكتبة القديمة (Environment / App المنفصلة)</strong>
                <span>{items.filter((p: any) => p.kind === 'Environment' || p.kind === 'App').length}</span>
              </summary>
              {(['Environment', 'App'] as const).map(kind => (
                <div className="sim-legacy-sub" key={kind}>
                  <div className="sim-library-section-head">
                    <h3>{kind === 'Environment' ? 'البيئات' : 'التطبيقات'} <span>{items.filter((p: any) => p.kind === kind).length}</span></h3>
                  </div>
                  <div className="sim-template-buttons">
                    {(templates.data?.engines || []).map((e: any) => (
                      <button key={e.key} disabled={busy} onClick={() => createLegacy(kind, e.key)}>
                        <Plus size={15} /> {kind === 'Environment' ? 'بيئة' : 'تطبيق'} {engineNames[e.key]}
                      </button>
                    ))}
                  </div>
                  {byKind(kind).length > 0 && (
                    <div className="sim-package-grid">
                      {byKind(kind).map((p: any) => (
                        <article className={`sim-package-card accent-${p.document.accent || 'teal'}${!p.active ? ' is-disabled' : ''}`} key={p.id}>
                          <header>
                            <span className="sim-package-icon">{p.engine === 'Router' ? <Network /> : p.engine === 'Windows' ? <Monitor /> : <Terminal />}</span>
                            <span className={`sim-package-status ${p.active ? 'active' : ''}`}>{p.active ? 'متاحة' : 'معطّلة'}</span>
                          </header>
                          <span className="sim-kicker">{p.kind === 'Environment' ? 'LEGACY ENVIRONMENT' : 'LEGACY APPLICATION'}</span>
                          <h3>{p.name}</h3>
                          <p>{p.shared ? 'مشاركة' : 'خاصة'} · {engineNames[p.engine]} · <bdi>v{p.version}</bdi></p>
                          <footer>
                            <button type="button" onClick={() => editRow(p)}><Eye size={15} />{p.canEdit ? 'تعديل' : 'عرض'}</button>
                            <button type="button" aria-label={'نسخ ' + p.name} onClick={() => editRow(p, true)}><Copy size={15} /></button>
                          </footer>
                        </article>
                      ))}
                    </div>
                  )}
                </div>
              ))}
            </details>
          )}

          {(filter === 'all' || filter === 'external') && (
            <section id="external-simulations" className="sim-library-section sim-library-external">
              <div className="sim-editor-section-title">
                <div>
                  <span className="sim-kicker">EXTERNAL SIMULATIONS</span>
                  <h3>المحاكيات المصممة خارجيًا <span>{items.filter((p: any) => p.kind === 'External').length}</span></h3>
                </div>
              </div>
              <p className="notice">يمكن إرفاق نسخة في مسودة النشاط فقط؛ نشرها وتشغيلها للطلاب غير متاحين حتى اكتمال العزل والتحقق.</p>
              {!byKind('External').length ? (
                <div className="sim-external-empty">
                  <p>{search ? 'لا توجد تصاميم خارجية مطابقة للبحث.' : 'لا توجد تصاميم خارجية محفوظة بعد.'}</p>
                  <button type="button" onClick={() => setTab('Transfer')}><Upload size={16} /> استيراد تصميم خارجي</button>
                </div>
              ) : (
                <div className="sim-package-grid">
                  {byKind('External').map((p: any) => (
                    <article className="sim-package-card" key={p.id}>
                      <h3>{p.name}</h3>
                      <p>الإصدار <bdi>{p.version}</bdi> · {p.shared ? 'مشاركة مع المؤلفين' : 'مكتبة خاصة'}</p>
                      <div className="sim-external-actions">
                        {p.canEdit && <button type="button" onClick={() => setExternalProfile(p)}>البيانات والمرجع</button>}
                        <button type="button" disabled={busy || !p.active} onClick={() => { if (confirm('ستشغّل المعاينة تصميم الحزمة في إطار معزول داخل متصفحك. متابعة؟')) run(async () => setExternalDesign(await externalSession(p.id))); }}>معاينة التصميم</button>
                        <button type="button" disabled={busy || !p.active} onClick={() => run(async () => setExternalPreview(await externalSession(p.id)))}>استئناف الفحص</button>
                        <button type="button" disabled={busy} onClick={() => run(async () => {
                          const response = await request(`/simulations/external/${p.id}/portable`, { timeoutMs: 600000 });
                          const url = URL.createObjectURL(await response.blob()), a = document.createElement('a');
                          a.href = url; a.download = 'external-simulation.rayatsimbundle'; a.click(); setTimeout(() => URL.revokeObjectURL(url), 1000);
                        })}><Download size={15} /> تنزيل الحزمة</button>
                      </div>
                    </article>
                  ))}
                </div>
              )}
            </section>
          )}
        </div>
      )}

      {tab === 'Test' && (
        <section className="panel sim-test-panel">
          <div className="sim-editor-section-title">
            <div>
              <span className="sim-kicker">PAIR & PREVIEW</span>
              <h2>التخصيص والمعاينة الحية</h2>
            </div>
            <span className="sim-safe-badge"><ShieldCheck size={15} /> لا نتائج طالب حقيقية</span>
          </div>
          <p>اختر محاكي ترمينال أو برمجة من مكتبتك، خصّص الثيم والخط والألوان، وجرّب المعاينة فورًا قبل طرحه في اللاب.</p>
          <SimulationActivityEditor value={spec} onChange={setSpec} />
        </section>
      )}

      {tab === 'Transfer' && (
        <UnifiedTransferPanel
          spec={spec}
          onImported={(_item, kind) => {
            q.reload();
            setImportedExternal(false);
            setSearch('');
            setFilter(kind);
            setMessage(kind === 'code'
              ? `تم استيراد محاكي البرمجة (${CODE_EXT}) بنجاح وإضافته إلى قسم البرمجة.`
              : `تم استيراد محاكي الترمينال (${TERMINAL_EXT}) بنجاح وإضافته إلى قسم الترمينال والشبكات.`);
            toast('تم الاستيراد بنجاح.');
          }}
          onLegacyImported={result => {
            q.reload();
            const external = result.items.some((p: any) => p.kind === 'External');
            if (external) setExternalProfile({ ...result.items.find((p: any) => p.kind === 'External'), stagedReference: result.stagedReference });
            setImportedExternal(external);
            setSearch('');
            setMessage(external
              ? 'أُدرجت مسودة المحاكي الخارجي في المكتبة.'
              : `أُدرجت ${result.items.length} إضافة قديمة بعد التحقق.`);
          }}
        />
      )}

      {message && (
        <div className="sim-import-result">
          <p className="notice success" role="status"><CheckCircle2 size={17} />{message}</p>
          {tab === 'Transfer' && (
            <button type="button" onClick={() => {
              setTab('Library');
              setMessage('');
              if (importedExternal) requestAnimationFrame(() => document.getElementById('external-simulations')?.scrollIntoView({ block: 'start' }));
            }}>
              {importedExternal ? 'عرض التصميم في المكتبة' : 'فتح مكتبة المحاكيات'} <ArrowLeft size={16} />
            </button>
          )}
        </div>
      )}

      <aside className="sim-studio-footnote">
        <ShieldCheck size={18} />
        <p>
          <strong>فصل صريح بين المحتوى وإعدادات الاختبار.</strong>
          استورد المحاكي بالثيم والمهام الخاصة به، وعند إدراجه داخل اللاب اختر إن كان تدريبًا أو اختبارًا مقيّدًا بكل ضوابط منع الغش.
        </p>
      </aside>

      {externalProfile && <ExternalLibraryProfileEditor row={externalProfile} onClose={() => setExternalProfile(null)} onSaved={() => { setExternalProfile(null); q.reload(); toast('حُفظت بيانات المحاكي.'); }} />}
      {externalDesign && <ExternalDesignPreview initial={externalDesign} onClose={() => setExternalDesign(null)} />}
      {externalPreview && <ExternalSimulationInspector initial={externalPreview} onClose={() => setExternalPreview(null)} />}

      {editing && doc && (
        <Modal
          trackChanges={false}
          title={isUnifiedEditing
            ? `${editing.id ? 'تعديل' : 'إنشاء'} ${editing.kind === 'Code' ? `محاكي برمجة (${CODE_EXT})` : `محاكي ترمينال (${TERMINAL_EXT})`}`
            : (editing.id ? 'إضافة محفوظة' : 'إنشاء إضافة') + ' · ' + engineNames[doc.engine]}
          onClose={closeEditor}
        >
          <div className="sim-library-editor">
            <div className="sim-editor-savebar">
              <span className={`sim-family-badge is-${editing.kind === 'Code' ? 'code' : 'terminal'}`}>
                {isUnifiedEditing ? (editing.kind === 'Code' ? CODE_EXT : TERMINAL_EXT) : editing.kind}
                {' · '}{dirty ? 'غير محفوظ' : 'محفوظ'}
              </span>
              <label className="sim-mode-select">
                <span>النمط الافتراضي</span>
                <select aria-label="النمط الافتراضي" value={mode} onChange={e => setMode(e.target.value)}>
                  <option value="Training">تدريب Training</option>
                  <option value="Test">اختبار Test</option>
                </select>
              </label>
              <button
                className="primary"
                disabled={busy || !editing.canEdit || jsonDirty}
                onClick={() => run(async () => {
                  const row = await api('/simulations/library' + (editing.id ? '/' + editing.id : ''), editing.id ? 'PUT' : 'POST', {
                    kind: editing.kind,
                    document: doc,
                    revision: editing.revision || 0,
                    mode,
                  });
                  setEditing(row);
                  setDoc(row.document);
                  setBaseline(JSON.stringify(row.document));
                  q.reload();
                  toast('حُفظ المحاكي بنجاح.');
                })}
              >
                {busy ? 'جارٍ الحفظ…' : 'حفظ'}
              </button>
            </div>

            {isUnifiedEditing ? (
              <>
                <div className="sim-modal-tabs" role="tablist">
                  <button type="button" role="tab" aria-selected={editSubTab === 'env'} className={editSubTab === 'env' ? 'active' : ''} onClick={() => setEditSubTab('env')}>
                    {editing.kind === 'Code' ? 'إعدادات اللغة والحل' : 'البيئة والأوامر'}
                  </button>
                  <button type="button" role="tab" aria-selected={editSubTab === 'app'} className={editSubTab === 'app' ? 'active' : ''} onClick={() => setEditSubTab('app')}>
                    {editing.kind === 'Code' ? 'الكود وحالات الاختبار' : 'المهام والأهداف'}
                  </button>
                  <button type="button" role="tab" aria-selected={editSubTab === 'theme'} className={editSubTab === 'theme' ? 'active' : ''} onClick={() => setEditSubTab('theme')}>
                    الثيم والفلاغ
                  </button>
                </div>

                {editSubTab === 'env' && (
                  <SimulationDocumentEditor
                    key={'env-' + (editing.id || editing.engine)}
                    kind="Environment"
                    document={doc.environment}
                    disabled={!editing.canEdit}
                    onPendingChange={setJsonDirty}
                    commands={templates.data?.engines.find((e: any) => e.key === doc.environment.engine)?.commands || []}
                    onChange={(envDoc: any) => setDoc((prev: any) => ({ ...prev, environment: envDoc }))}
                  />
                )}
                {editSubTab === 'app' && (
                  <SimulationDocumentEditor
                    key={'app-' + (editing.id || editing.engine)}
                    kind="App"
                    document={doc.app}
                    disabled={!editing.canEdit}
                    onPendingChange={setJsonDirty}
                    commands={templates.data?.engines.find((e: any) => e.key === doc.app.engine)?.commands || []}
                    onChange={(appDoc: any) => setDoc((prev: any) => ({ ...prev, app: appDoc }))}
                  />
                )}
                {editSubTab === 'theme' && (
                  <div className="sim-theme-flag-tab">
                    <SimAppearanceEditor
                      value={doc.environment?.appearance}
                      disabled={!editing.canEdit}
                      family={editing.kind === 'Code' ? 'code' : 'terminal'}
                      onChange={ap => setDoc((prev: any) => ({ ...prev, environment: { ...prev.environment, appearance: ap } }))}
                    />
                    <label className="check sim-flag-toggle">
                      <input
                        type="checkbox"
                        disabled={!editing.canEdit}
                        checked={!!normalizeFlagConfig(doc.flagConfig).revealOnTasksComplete}
                        onChange={e => setDoc((prev: any) => ({
                          ...prev,
                          flagConfig: { ...normalizeFlagConfig(prev.flagConfig), revealOnTasksComplete: e.target.checked },
                        }))}
                      />
                      <span>إظهار Flag تحقق مخصص للطالب فور إكمال جميع المهام المطلوبة</span>
                    </label>
                  </div>
                )}
                <div className="sim-editor-preview-action">
                  <button type="button" disabled={busy || jsonDirty} onClick={() => {
                    if (dirty && !confirm('ستجرب النسخة الحالية دون حفظها. متابعة؟')) return;
                    setSpec(structuredClone(doc));
                    setTab('Test');
                    setEditing(null);
                    setDoc(null);
                  }}>
                    <FlaskConical size={16} /> تجربة ومعاينة هذه النسخة
                  </button>
                </div>
              </>
            ) : (
              <>
                <SimulationDocumentEditor
                  key={editing.id || editing.kind + editing.engine}
                  kind={editing.kind}
                  document={doc}
                  disabled={!editing.canEdit}
                  onPendingChange={setJsonDirty}
                  commands={templates.data?.engines.find((e: any) => e.key === doc.engine)?.commands || []}
                  onChange={setDoc}
                />
                <div className="sim-editor-preview-action">
                  <button type="button" disabled={busy || jsonDirty} onClick={() => {
                    if (dirty && !confirm('ستجرب النسخة الحالية دون حفظها. متابعة؟')) return;
                    const t = templates.data?.engines.find((e: any) => e.key === doc.engine)?.template || defaultSimulation();
                    setSpec({ ...structuredClone(t), [editing.kind === 'Environment' ? 'environment' : 'app']: structuredClone(doc) });
                    setTab('Test');
                    setEditing(null);
                    setDoc(null);
                  }}>
                    <FlaskConical size={16} /> الربط والتجربة بهذه النسخة
                  </button>
                </div>
              </>
            )}
          </div>
        </Modal>
      )}
    </div>
  );
}
