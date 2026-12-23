import { useAutoTour } from "./tours";
import { TOUR_SIMULATION } from "./tour-data";
import { useState } from 'react';
import { Link } from 'react-router-dom';
import {
  Plus, Terminal, Monitor, Network, Box, ArrowLeft, Upload, Download,
  Eye, Copy, ShieldCheck, FlaskConical, Search, CheckCircle2, Power, UsersRound, Code2, Trash2,
} from 'lucide-react';
import { api, request } from './api';
import { useData, useAction, Heading, ErrorBox, Loading, Modal, useToast } from './ui';
import { useUnsaved } from './InterfaceSafety';
import { SimulationDocumentEditor, SimulationActivityEditor } from './SimulationEditor';
import { UnifiedTransferPanel } from './UnifiedTransferPanel';
import { SimAppearanceEditor } from './SimAppearanceEditor';
import { defaultSimulation, engineNames } from './simulation';
import { SIM_THEMES, TERMINAL_EXT, CODE_EXT } from './simThemes';
import './simulations.css';

type FamilyFilter = 'all' | 'terminal' | 'code';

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
  const { busy, run } = useAction();
  const toast = useToast();

  const dirty = !!doc && JSON.stringify(doc) !== baseline;
  useUnsaved(dirty, 'إعدادات المحاكي');

  const items = (q.data?.items || []).filter((p: any) => p.kind === 'Terminal' || p.kind === 'Code');
  const matches = (p: any) => !search || `${p.name || ''} ${p.engine || ''} ${p.kind || ''}`.toLowerCase().includes(search.trim().toLowerCase());
  const byKind = (kind: 'Terminal' | 'Code') => items.filter((p: any) => p.kind === kind && matches(p));

  function createUnified(family: 'terminal' | 'code', engine = 'Linux') {
    const template = templates.data?.engines.find((e: any) => e.key === engine)?.template;
    if (!template) return;
    const act = structuredClone(template);
    const suffix = crypto.randomUUID().slice(0, 6);
    act.environment.key += '-' + suffix;
    act.app.key += '-' + suffix;
    act.passPercentage = family === 'code' ? 80 : 100;
    act.variables = [];
    setEditing({ kind: family === 'code' ? 'Code' : 'Terminal', id: null, engine, canEdit: true });
    setEditSubTab(family === 'code' ? 'app' : 'env');
    setMode('Training');
    setDoc(act);
    setBaseline(JSON.stringify(act));
    setMessage('');
  }

  function editRow(row: any, clone = false) {
    const d = structuredClone(row.document);
    if (clone) {
      const suffix = crypto.randomUUID().slice(0, 4);
      d.environment.key += '-' + suffix;
      d.app.key += '-' + suffix;
      d.app.name += ' · نسخة';
      d.environment.name += ' · نسخة';
    }
    setSpec(structuredClone(d));
    setEditSubTab(row.kind === 'Code' ? 'app' : 'env');
    setMode(row.mode || 'Training');
    setEditing(clone ? { ...row, id: null, revision: 0, canEdit: true } : row);
    setDoc(d);
    setBaseline(JSON.stringify(d));
    setMessage('');
  }

  function closeEditor() {
    if ((dirty || jsonDirty) && !confirm('تجاهل تعديلات المحاكي غير المحفوظة؟')) return;
    setEditing(null);
    setDoc(null);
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
      toast(`تم تصدير ${a.download}.`);
    });
  }

  async function deleteRow(row: any) {
    if (!confirm(`حذف المحاكي «${row.name}» نهائيًا من المكتبة؟\n(النسخ المُدرجة مسبقًا داخل اللابات تبقى محفوظة ولا تتأثر)`)) return;
    await run(async () => {
      await api(`/simulations/library/${row.id}`, 'DELETE');
      if (editing?.id === row.id) {
        setEditing(null);
        setDoc(null);
      }
      q.reload();
      toast('تم حذف المحاكي من المكتبة.');
    });
  }

  function renderCard(p: any) {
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
        <span className="sim-kicker">{isCode ? 'CODE · مقارنة وتنفيذ' : 'TERMINAL · خطوة بخطوة'}</span>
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
          <button type="button" disabled={busy} title={`تصدير ملف (${isCode ? CODE_EXT : TERMINAL_EXT})`} aria-label={'تصدير ' + p.name} onClick={() => exportUnifiedRow(p)}><Download size={15} /></button>
          <button type="button" aria-label={'نسخ ' + p.name} title="إنشاء نسخة مستقلة" onClick={() => editRow(p, true)}><Copy size={15} /></button>
          {p.canEdit && <button type="button" disabled={busy} aria-label={p.shared ? 'إلغاء مشاركة ' + p.name : 'مشاركة ' + p.name} title={p.shared ? 'إيقاف مشاركة المؤلفين' : 'مشاركة مع المؤلفين المخوّلين'} onClick={() => {
            if (!p.shared && !confirm('ستتاح بيانات هذا المحاكي وقواعد التحقق للمؤلفين المخوّلين. متابعة؟')) return;
            run(async () => { await api('/simulations/library/' + p.id + '/sharing', 'POST', { published: !p.shared }); q.reload(); });
          }}><UsersRound size={15} /></button>}
          {p.canEdit && <button type="button" disabled={busy} title={p.active ? 'تعطيل' : 'تفعيل'} aria-label={p.active ? 'تعطيل ' + p.name : 'تفعيل ' + p.name} onClick={() => run(async () => { await api('/simulations/library/' + p.id + '/active', 'POST', { published: !p.active }); q.reload(); })}><Power size={15} /></button>}
          {p.canEdit && <button type="button" className="sim-danger-icon" disabled={busy} title="حذف من المكتبة" aria-label={'حذف ' + p.name} onClick={() => deleteRow(p)}><Trash2 size={15} /></button>}
        </footer>
      </article>
    );
  }

  const terminalItems = byKind('Terminal');
  const codeItems = byKind('Code');

  return (
    <div className="sim-center" dir="rtl">
      <Heading eyebrow="RAYATSECURE · SIMULATION STUDIO" title="صيغتان فقط. وضوح كامل." text="الترمينال والشبكات خطوة بخطوة بصيغة (.rayatterm)، والبرمجة مقارنة وتنفيذ كود بصيغة (.rayatcode).">
        <Link className="button" to="/studio"><ArrowLeft size={16} /> استوديو المحتوى</Link>
      </Heading>

      <section className="sim-studio-hero" data-tour="sim-hero">
        <div>
          <span className="sim-kicker">TWO FORMATS ONLY</span>
          <h2>ترمينال خطوة بخطوة، برمجة مقارنة كود<span>.</span></h2>
          <p>أُلغيت جميع الصيغ القديمة بالكامل. المنصة تعتمد صيغتين فقط مع 5 ثيمات مخصّصة للبرمجة و5 ثيمات مخصّصة للترمينال تُختار فور الاستيراد، وإعدادات الاختبار ومنع الغش تُضبط عند طرح المحاكي داخل اللاب.</p>
          <div className="sim-hero-chips">
            <span><Terminal size={15} /> الترمينال: {TERMINAL_EXT}</span>
            <span><Code2 size={15} /> البرمجة: {CODE_EXT}</span>
            <span><ShieldCheck size={15} /> تحقق وفلاغ خادمي</span>
          </div>
        </div>
        <div className="sim-hero-diagram" aria-hidden="true">
          <div><Terminal /><span>STEP BY STEP</span><b>{TERMINAL_EXT}</b></div>
          <i>|</i>
          <div className="active"><Code2 /><span>CODE COMPARE</span><b>{CODE_EXT}</b></div>
          <i>→</i>
          <div><FlaskConical /><span>LAB READY</span><b>طرح في اللاب</b></div>
        </div>
      </section>

      <nav className="sim-center-tabs sim-center-steps" aria-label="مركز المحاكيات" data-tour="sim-tabs">
        {[
          ['Library', 'مكتبة المحاكيات', 'ترمينال وبرمجة فقط', Box],
          ['Test', 'التخصيص والمعاينة', 'عدّل الثيم والمهام واختبر', FlaskConical],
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
              <h2>مكتبة بصيغتين معتمدتين فقط</h2>
              <p>أنشئ أو استورد محاكيات الترمينال خطوة بخطوة لحالها، ومحاكيات البرمجة مقارنة وتنفيذ كود لحالها.</p>
            </div>
            <div className="sim-library-search">
              <Search size={17} />
              <input aria-label="بحث في المحاكيات" placeholder="ابحث بالاسم أو المحرك…" value={search} onChange={e => setSearch(e.target.value)} />
            </div>
          </div>

          <div className="sim-filter-chips" role="tablist" aria-label="تصفية حسب نوع المحاكي">
            {[
              ['all', `الكل (${items.length})`],
              ['terminal', `ترمينال — خطوة بخطوة (${items.filter((p: any) => p.kind === 'Terminal').length})`],
              ['code', `برمجة — مقارنة كود (${items.filter((p: any) => p.kind === 'Code').length})`],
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
                  <span className="sim-library-section-label">TERMINAL / NETWORK · خطوة بخطوة · {TERMINAL_EXT}</span>
                  <h3>محاكيات الترمينال والشبكات <span>{terminalItems.length}</span></h3>
                  <p>Linux وWindows وRouter وCustom وESP32 — مهام متسلسلة خطوة بخطوة مع تحقق وفلاغ.</p>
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
                  <h2>لا توجد محاكيات ترمينال بعد</h2>
                  <p>أنشئ محاكيًا جديدًا أعلاه أو استورد ملف <code>{TERMINAL_EXT}</code> من تبويب الاستيراد والتصدير.</p>
                </section>
              ) : (
                <div className="sim-package-grid">{terminalItems.map(renderCard)}</div>
              )}
            </section>
          )}

          {(filter === 'all' || filter === 'code') && (
            <section className="sim-library-section is-code" data-library-section="code">
              <div className="sim-library-section-head">
                <div>
                  <span className="sim-library-section-label">CODE SIMULATOR · مقارنة وتنفيذ كود · {CODE_EXT}</span>
                  <h3>محاكيات البرمجة <span>{codeItems.length}</span></h3>
                  <p>Python وC++ — مقارنة بالحل النموذجي وتنفيذ حالات اختبار فعلية مع نسبة نجاح وفلاغ.</p>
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
                  <h2>لا توجد محاكيات برمجة بعد</h2>
                  <p>أنشئ تحديًا برمجيًا أعلاه أو استورد ملف <code>{CODE_EXT}</code> من تبويب الاستيراد والتصدير.</p>
                </section>
              ) : (
                <div className="sim-package-grid">{codeItems.map(renderCard)}</div>
              )}
            </section>
          )}
        </div>
      )}

      {tab === 'Test' && (
        <section className="panel sim-test-panel">
          <div className="sim-editor-section-title">
            <div>
              <span className="sim-kicker">PREVIEW & APPEARANCE</span>
              <h2>التخصيص والمعاينة الحية</h2>
            </div>
            <span className="sim-safe-badge"><ShieldCheck size={15} /> لا نتائج طالب حقيقية</span>
          </div>
          <p>اختر محاكي ترمينال أو برمجة من مكتبتك، خصّص الثيم والخط والألوان، وجرّب المعاينة فورًا قبل طرحه في اللاب.</p>
          <SimulationActivityEditor value={spec} onChange={setSpec} libraryPreview />
        </section>
      )}

      {tab === 'Transfer' && (
        <UnifiedTransferPanel
          spec={spec}
          onImported={(_item, kind) => {
            q.reload();
            setSearch('');
            setFilter(kind);
            setMessage(kind === 'code'
              ? `تم استيراد محاكي البرمجة (${CODE_EXT}) بنجاح وإضافته إلى قسم البرمجة.`
              : `تم استيراد محاكي الترمينال (${TERMINAL_EXT}) بنجاح وإضافته إلى قسم الترمينال.`);
            toast('تم الاستيراد بنجاح.');
          }}
        />
      )}

      {message && (
        <div className="sim-import-result">
          <p className="notice success" role="status"><CheckCircle2 size={17} />{message}</p>
          {tab === 'Transfer' && (
            <button type="button" onClick={() => { setTab('Library'); setMessage(''); }}>
              فتح مكتبة المحاكيات <ArrowLeft size={16} />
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

      {editing && doc && (
        <Modal
          trackChanges={false}
          title={`${editing.id ? 'تعديل' : 'إنشاء'} ${editing.kind === 'Code' ? `محاكي برمجة (${CODE_EXT})` : `محاكي ترمينال (${TERMINAL_EXT})`}`}
          onClose={closeEditor}
        >
          <div className="sim-library-editor">
            <div className="sim-editor-savebar">
              <span className={`sim-family-badge is-${editing.kind === 'Code' ? 'code' : 'terminal'}`}>
                {editing.kind === 'Code' ? CODE_EXT : TERMINAL_EXT}
                {' · '}{dirty ? 'غير محفوظ' : 'محفوظ'}
              </span>
              <label className="sim-mode-select">
                <span>النمط الافتراضي</span>
                <select aria-label="النمط الافتراضي" value={mode} onChange={e => setMode(e.target.value)}>
                  <option value="Training">تدريب Training</option>
                  <option value="Test">اختبار Test</option>
                </select>
              </label>
              {editing.id && editing.canEdit && (
                <button type="button" className="sim-danger-btn" disabled={busy} onClick={() => deleteRow(editing)}>
                  <Trash2 size={15} /> حذف
                </button>
              )}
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

            <div className="sim-modal-tabs" role="tablist">
              <button type="button" role="tab" aria-selected={editSubTab === 'env'} className={editSubTab === 'env' ? 'active' : ''} onClick={() => setEditSubTab('env')}>
                {editing.kind === 'Code' ? 'إعدادات اللغة والحل النموذجي' : 'البيئة والأوامر'}
              </button>
              <button type="button" role="tab" aria-selected={editSubTab === 'app'} className={editSubTab === 'app' ? 'active' : ''} onClick={() => setEditSubTab('app')}>
                {editing.kind === 'Code' ? 'الكود ومقارنة/اختبار الحالات' : 'المهام خطوة بخطوة'}
              </button>
              <button type="button" role="tab" aria-selected={editSubTab === 'theme'} className={editSubTab === 'theme' ? 'active' : ''} onClick={() => setEditSubTab('theme')}>
                الثيم والمظهر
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
                <p className="notice sim-preview-only-note">تُضبط إعدادات الإكمال الإجباري، نسبة النجاح، تغيير أسماء المتغيرات، المدة، المحاولات، ومنع النسخ/اللصق وربط المتصفح عند إدراج هذا المحاكي داخل اللاب.</p>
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
          </div>
        </Modal>
      )}
    </div>
  );
}
