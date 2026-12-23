import { useRef, useState } from 'react';
import {
  Terminal,
  Code2,
  Upload,
  Download,
  CheckCircle2,
  AlertTriangle,
  FileJson,
  Flag,
  Palette,
  ArrowLeft,
  ArrowRight,
  Monitor,
  Layers,
} from 'lucide-react';
import { api, request } from './api';
import { ErrorBox, useAction } from './ui';
import { SimAppearanceEditor } from './SimAppearanceEditor';
import {
  CODE_EXT,
  TERMINAL_EXT,
  normalizeAppearance,
  type SimAppearance,
} from './simThemes';

interface Props {
  spec: any;
  onImported: (item: any, kind: 'terminal' | 'code') => void;
  onLegacyImported: (result: any) => void;
}

function encodeFileBase64(buffer: ArrayBuffer): string {
  const bytes = new Uint8Array(buffer);
  let binary = '';
  for (let i = 0; i < bytes.length; i += 8192) {
    binary += String.fromCharCode(...bytes.subarray(i, i + 8192));
  }
  return btoa(binary);
}

export function UnifiedTransferPanel({ spec, onImported, onLegacyImported }: Props) {
  const { busy, run } = useAction();
  const [wizardKind, setWizardKind] = useState<'terminal' | 'code' | null>(null);
  const [step, setStep] = useState<1 | 2 | 3>(1);
  const [payloadB64, setPayloadB64] = useState('');
  const [fileName, setFileName] = useState('');
  const [preview, setPreview] = useState<any>(null);
  const [appearance, setAppearance] = useState<SimAppearance | null>(null);
  const [revealFlag, setRevealFlag] = useState(false);
  const [importError, setImportError] = useState('');
  const [legacyUpload, setLegacyUpload] = useState<File | null>(null);
  const [legacyMsg, setLegacyMsg] = useState('');

  const termInput = useRef<HTMLInputElement>(null);
  const codeInput = useRef<HTMLInputElement>(null);
  const legacyInput = useRef<HTMLInputElement>(null);

  const specIsCode = spec?.environment?.engine === 'Code';

  function resetWizard() {
    setWizardKind(null);
    setStep(1);
    setPayloadB64('');
    setFileName('');
    setPreview(null);
    setAppearance(null);
    setRevealFlag(false);
    setImportError('');
  }

  async function handleFilePick(kind: 'terminal' | 'code', file: File | null) {
    if (!file) return;
    setImportError('');
    if (file.size > 524288) {
      setImportError('حجم الملف يتجاوز الحد الأقصى المسموح (512 KiB).');
      return;
    }
    const b64 = encodeFileBase64(await file.arrayBuffer());
    await run(async () => {
      try {
        const res = await api('/simulations/unified/validate', 'POST', {
          payload: b64,
          expectedKind: kind,
        });
        setWizardKind(kind);
        setFileName(file.name);
        setPayloadB64(b64);
        setPreview(res);
        setAppearance(normalizeAppearance(res.appearance));
        setRevealFlag(!!res.flagConfig?.revealOnTasksComplete);
        setStep(2);
      } catch (e) {
        setImportError((e as Error).message);
      }
    });
  }

  async function commitImport() {
    if (!wizardKind || !payloadB64) return;
    setImportError('');
    await run(async () => {
      try {
        const res = await api('/simulations/unified/import', 'POST', {
          payload: payloadB64,
          expectedKind: wizardKind,
          appearance,
          mode: 'Training',
          revealFlagOnTasksComplete: revealFlag,
        });
        const savedKind = wizardKind;
        resetWizard();
        onImported(res.item, savedKind);
      } catch (e) {
        setImportError((e as Error).message);
      }
    });
  }

  async function exportCurrentUnified() {
    await run(async () => {
      const response = await request('/simulations/unified/export', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          environment: spec.environment,
          app: spec.app,
          appearance: spec.environment?.appearance || null,
          variables: spec.variables || [],
          flagConfig: spec.flagConfig || { revealOnTasksComplete: false, label: 'فلاغ التحقق', hint: '' },
        }),
      });
      const cd = response.headers.get('content-disposition') || '';
      const match = /filename="?([^";]+)"?/i.exec(cd);
      const fallback = specIsCode ? `simulation${CODE_EXT}` : `simulation${TERMINAL_EXT}`;
      const url = URL.createObjectURL(await response.blob());
      const link = document.createElement('a');
      link.href = url;
      link.download = match?.[1] || fallback;
      link.click();
      setTimeout(() => URL.revokeObjectURL(url), 1000);
    });
  }

  async function downloadSchema(kind: 'terminal' | 'code') {
    await run(async () => {
      const response = await request(`/simulations/schemas/${kind}`);
      const url = URL.createObjectURL(await response.blob());
      const link = document.createElement('a');
      link.href = url;
      link.download = kind === 'code' ? 'code-sim.schema.json' : 'terminal-sim.schema.json';
      link.click();
      setTimeout(() => URL.revokeObjectURL(url), 1000);
    });
  }

  return (
    <div className="sim-unified-transfer">
      <div className="sim-split-transfer-cards">
        {/* Card 1: Terminal / Network Simulators (.rayatterm) */}
        <section className="panel sim-family-card is-terminal" data-transfer-family="terminal">
          <div className="sim-family-card-head">
            <span className="sim-family-badge is-terminal"><Terminal size={14} /> TERMINAL / NETWORK</span>
            <code dir="ltr">{TERMINAL_EXT}</code>
          </div>
          <h2>محاكيات الترمينال والشبكات</h2>
          <p>
            ملف واحد موحّد يجمع البيئة والأوامر والمهام والثيم والمتغيرات وإعدادات الفلاغ
            (Linux / Windows / Router / Custom / ESP32). يرفض تلقائيًا ملفات البرمجة.
          </p>
          <input
            ref={termInput}
            type="file"
            hidden
            accept=".rayatterm,.json"
            onChange={e => {
              const f = e.currentTarget.files?.[0] || null;
              e.currentTarget.value = '';
              handleFilePick('terminal', f);
            }}
          />
          <div className="sim-family-actions">
            <button
              type="button"
              className="primary"
              disabled={busy}
              onClick={() => termInput.current?.click()}
            >
              <Upload size={16} /> استيراد ملف ترمينال ({TERMINAL_EXT})
            </button>
            <button type="button" disabled={busy} onClick={() => downloadSchema('terminal')}>
              <FileJson size={15} /> قالب Schema
            </button>
          </div>
          <div className="sim-example-links">
            <a href="/examples/linux-network-demo.rayatterm" download>
              <Download size={13} /> تنزيل مثال جاهز: linux-network-demo.rayatterm
            </a>
          </div>
        </section>

        {/* Card 2: Programming / Code Simulators (.rayatcode) */}
        <section className="panel sim-family-card is-code" data-transfer-family="code">
          <div className="sim-family-card-head">
            <span className="sim-family-badge is-code"><Code2 size={14} /> CODE SIMULATOR</span>
            <code dir="ltr">{CODE_EXT}</code>
          </div>
          <h2>محاكيات البرمجة</h2>
          <p>
            ملف واحد موحّد يجمع اللغة (Python / C++)، كود البداية، الحل النموذجي المخفي،
            حالات الاختبار، الثيم، وإعدادات الفلاغ. يرفض تلقائيًا ملفات الترمينال.
          </p>
          <input
            ref={codeInput}
            type="file"
            hidden
            accept=".rayatcode,.json"
            onChange={e => {
              const f = e.currentTarget.files?.[0] || null;
              e.currentTarget.value = '';
              handleFilePick('code', f);
            }}
          />
          <div className="sim-family-actions">
            <button
              type="button"
              className="primary"
              disabled={busy}
              onClick={() => codeInput.current?.click()}
            >
              <Upload size={16} /> استيراد ملف برمجة ({CODE_EXT})
            </button>
            <button type="button" disabled={busy} onClick={() => downloadSchema('code')}>
              <FileJson size={15} /> قالب Schema
            </button>
          </div>
          <div className="sim-example-links">
            <a href="/examples/python-sum-demo.rayatcode" download>
              <Download size={13} /> مثال Python: python-sum-demo.rayatcode
            </a>
            <a href="/examples/cpp-sum-demo.rayatcode" download>
              <Download size={13} /> مثال C++: cpp-sum-demo.rayatcode
            </a>
          </div>
        </section>
      </div>

      {importError && <ErrorBox text={importError} />}

      {/* Step-by-Step Import Wizard */}
      {preview && wizardKind && (
        <section className={`panel sim-import-wizard is-${wizardKind}`} data-import-wizard>
          <div className="sim-wizard-header">
            <div>
              <span className={`sim-family-badge is-${wizardKind}`}>
                {wizardKind === 'code' ? <Code2 size={14} /> : <Terminal size={14} />}
                {wizardKind === 'code' ? `برمجة (${CODE_EXT})` : `ترمينال وشبكات (${TERMINAL_EXT})`}
              </span>
              <h3>{preview.name} <small dir="ltr">v{preview.version}</small></h3>
              <p>{fileName} · {preview.engine}{preview.language ? ` · ${preview.language}` : ''} · {preview.tasksCount} مهام</p>
            </div>
            <button type="button" disabled={busy} onClick={resetWizard}>إلغاء الاستيراد</button>
          </div>

          <div className="sim-wizard-steps" role="tablist" aria-label="خطوات الاستيراد">
            <button type="button" className={step === 2 ? 'active' : step > 2 ? 'done' : ''} onClick={() => setStep(2)}>
              <Palette size={15} /> 1. التحقق والثيم والمظهر
            </button>
            <button type="button" className={step === 3 ? 'active' : ''} onClick={() => setStep(3)}>
              <Flag size={15} /> 2. مراجعة المهام والفلاغ والاعتماد
            </button>
          </div>

          <div className="sim-wizard-validation-ok" role="status">
            <CheckCircle2 size={16} />
            <span>تم التحقق من البنية والنوع بنجاح — ملف موحّد مطابق للصيغة المعتمدة.</span>
          </div>

          {preview.warnings?.length > 0 && (
            <div className="sim-wizard-warnings">
              {preview.warnings.map((w: string, i: number) => (
                <p key={i}><AlertTriangle size={14} /> {w}</p>
              ))}
            </div>
          )}

          {step === 2 && appearance && (
            <div className="sim-wizard-body">
              <p className="sim-editor-hint">
                اختر الثيم الذي سيظهر به هذا المحاكي للطلاب (من ثيمات المنصة أو مع تخصيص الخط والألوان).
                ملاحظة: إعدادات الاختبار ومكافحة الغش (الوقت، المحاولات، منع النسخ، رصد المغادرة) تُحدّد لاحقًا عند طرح المحاكي داخل اللاب وليس هنا.
              </p>
              <SimAppearanceEditor
                value={appearance}
                onChange={setAppearance}
                family={wizardKind}
              />
              <div className="sim-wizard-nav">
                <button type="button" className="primary" onClick={() => setStep(3)}>
                  التالي: مراجعة المهام والفلاغ <ArrowLeft size={15} />
                </button>
              </div>
            </div>
          )}

          {step === 3 && (
            <div className="sim-wizard-body">
              <h4>قائمة المهام (Checklist) — {preview.tasksCount} مهام · {preview.totalPoints} نقطة</h4>
              <ul className="sim-wizard-checklist">
                {(preview.goals || []).map((g: any) => (
                  <li key={g.id}>
                    <span className="sim-checkbox-preview" aria-hidden="true">☐</span>
                    <div>
                      <strong>{g.title}</strong>
                      <small>{g.kind}{g.testCasesCount > 0 ? ` · ${g.testCasesCount} حالات اختبار` : ''}{g.points > 0 ? ` · ${g.points} نقطة` : ''}</small>
                    </div>
                  </li>
                ))}
              </ul>

              {preview.variables?.length > 0 && (
                <div className="sim-wizard-vars">
                  <h4>المتغيرات المرفقة</h4>
                  <div>
                    {preview.variables.map((v: any) => (
                      <span key={v.key}><b dir="ltr">{v.key}</b>: {v.value}</span>
                    ))}
                  </div>
                </div>
              )}

              <label className="check sim-flag-toggle">
                <input
                  type="checkbox"
                  checked={revealFlag}
                  onChange={e => setRevealFlag(e.target.checked)}
                />
                <span>
                  إظهار Flag تحقق مخصص للطالب فور إكمال جميع المهام المطلوبة
                  (يُدخله الطالب في حقل التحقق داخل المحاكي قبل التسليم)
                </span>
              </label>

              <div className="sim-wizard-nav">
                <button type="button" onClick={() => setStep(2)}>
                  <ArrowRight size={15} /> السابق: الثيم والمظهر
                </button>
                <button type="button" className="primary" disabled={busy} onClick={commitImport}>
                  <CheckCircle2 size={16} /> اعتماد وحفظ في مكتبة {wizardKind === 'code' ? 'البرمجة' : 'الترمينال'}
                </button>
              </div>
            </div>
          )}
        </section>
      )}

      {/* Single-File Export of current Pair & Preview selection */}
      <section className="panel sim-export-unified-box">
        <div className="sim-editor-section-title">
          <div>
            <span className="sim-kicker">SINGLE-FILE EXPORT</span>
            <h2>تصدير المحاكي الحالي كملف واحد موحّد</h2>
          </div>
          <span className={`sim-family-badge is-${specIsCode ? 'code' : 'terminal'}`}>
            {specIsCode ? CODE_EXT : TERMINAL_EXT}
          </span>
        </div>
        <p>يُصدّر التكوين الحالي في تبويب «الربط والتجربة» شاملًا البيئة والمهام والثيم والمتغيرات في ملف واحد فقط.</p>
        <div className="sim-export-pair">
          <div><Monitor /><span>المساحة</span><strong>{spec.environment?.name}</strong></div>
          <div><Layers /><span>المهام</span><strong>{spec.app?.name}</strong></div>
        </div>
        <button type="button" className="primary" disabled={busy} onClick={exportCurrentUnified}>
          <Download size={16} /> تصدير كملف {specIsCode ? `برمجة (${CODE_EXT})` : `ترمينال (${TERMINAL_EXT})`}
        </button>
      </section>

      {/* Collapsible legacy importer for old 2-file packages */}
      <details className="sim-author-details sim-legacy-transfer">
        <summary>استيراد صيغ الإصدارات السابقة (.rayatsimpkg / .rayatvm / .rayatapp / .rayatsimbundle)</summary>
        <p className="sim-editor-hint">
          مخصص للتوافق مع الملفات القديمة فقط. للملفات الجديدة استخدم بطاقات <code>{TERMINAL_EXT}</code> و<code>{CODE_EXT}</code> أعلاه.
        </p>
        <p className="sim-editor-hint">
          <a href="/examples/router-demo.rayatsimpkg" download>تنزيل مثال لوحة راوتر خارجية قديمة</a>
        </p>
        <input
          ref={legacyInput}
          type="file"
          disabled={busy}
          accept=".rayatvm,.rayatapp,.rayatsimpkg,.rayatsimbundle,.json"
          onChange={e => {
            const f = e.currentTarget.files?.[0] || null;
            setLegacyMsg('');
            if (f && f.size > (f.name.toLowerCase().endsWith('.rayatsimbundle') ? 13 * 1024 * 1024 : 524288)) {
              e.currentTarget.value = '';
              setLegacyUpload(null);
              setLegacyMsg('الملف أكبر من الحد المسموح.');
              return;
            }
            setLegacyUpload(f);
          }}
        />
        <button
          type="button"
          disabled={busy || !legacyUpload}
          onClick={() => run(async () => {
            const bundle = legacyUpload!.name.toLowerCase().endsWith('.rayatsimbundle');
            let result: any;
            if (bundle) {
              const response = await request('/simulations/external/portable', {
                method: 'POST',
                headers: { 'Content-Type': 'application/octet-stream' },
                body: legacyUpload!,
                timeoutMs: 600000,
              });
              result = await response.json();
            } else {
              const b64 = encodeFileBase64(await legacyUpload!.arrayBuffer());
              result = await api('/simulations/packages/import', 'POST', { payload: b64 });
            }
            setLegacyUpload(null);
            if (legacyInput.current) legacyInput.current.value = '';
            onLegacyImported(result);
          })}
        >
          <Upload size={15} /> استيراد ملف قديم
        </button>
        {legacyMsg && <p className="sim-inline-error">{legacyMsg}</p>}
      </details>
    </div>
  );
}
