import { useRef, useState } from 'react';
import {
  Terminal,
  Code2,
  Upload,
  Download,
  CheckCircle2,
  AlertTriangle,
  FileJson,
  Palette,
  ArrowLeft,
  ArrowRight,
  Monitor,
  Layers,
  Bot,
  FileText,
  Trash2,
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
}

function encodeFileBase64(buffer: ArrayBuffer): string {
  const bytes = new Uint8Array(buffer);
  let binary = '';
  for (let i = 0; i < bytes.length; i += 8192) {
    binary += String.fromCharCode(...bytes.subarray(i, i + 8192));
  }
  return btoa(binary);
}

interface SimEmbeddedReference {
  title: string;
  sourceName: string;
  sourceSha256: string;
  pages: Array<{ number: number; text: string }>;
}

function SimReferenceAttachmentBox({
  value,
  onChange,
  heading,
  disabled = false,
}: {
  value: SimEmbeddedReference | null;
  onChange: (next: SimEmbeddedReference | null) => void;
  heading: string;
  disabled?: boolean;
}) {
  const inputRef = useRef<HTMLInputElement>(null);
  const [busy, setBusy] = useState(false);
  const [err, setErr] = useState('');
  const [manualOpen, setManualOpen] = useState(false);
  const [manualTitle, setManualTitle] = useState('');
  const [manualText, setManualText] = useState('');

  async function onPick(file: File | null) {
    if (!file) return;
    setErr('');
    const lower = file.name.toLowerCase();
    if (lower.endsWith('.pdf')) {
      if (file.size > 10 * 1024 * 1024) {
        setErr('الحد الأقصى لحجم ملف PDF هو 10MB.');
        return;
      }
      setBusy(true);
      try {
        const b64 = encodeFileBase64(await file.arrayBuffer());
        const extracted = await api('/simulations/unified/extract-reference', 'POST', {
          fileName: file.name,
          payload: b64,
        });
        onChange(extracted);
      } catch (e) {
        setErr((e as Error).message || 'تعذر استخراج نص PDF.');
      } finally {
        setBusy(false);
      }
      return;
    }
    if (lower.endsWith('.txt') || lower.endsWith('.md')) {
      if (file.size > 400_000) {
        setErr('الملف النصي كبير جدًا للدمج داخل الحزمة (الحد 120,000 محرف).');
        return;
      }
      const text = (await file.text()).trim();
      if (!text) {
        setErr('الملف النصي فارغ.');
        return;
      }
      if (text.length > 120_000) {
        setErr('عدد المحارف يتجاوز 120,000 محرف.');
        return;
      }
      const cleanTitle = file.name.replace(/\.(txt|md)$/i, '').slice(0, 150) || 'مرجع المحاكي';
      onChange({
        title: cleanTitle,
        sourceName: file.name.slice(0, 160),
        sourceSha256: '',
        pages: [{ number: 1, text }],
      });
      return;
    }
    setErr('اختر ملف PDF نصي (.pdf) أو ملف نصي (.txt / .md).');
  }

  function saveManual() {
    setErr('');
    const t = manualTitle.trim();
    const body = manualText.trim();
    if (!t || !body) {
      setErr('أدخل عنوان المرجع ونصه قبل الحفظ.');
      return;
    }
    if (body.length > 120_000) {
      setErr('النص يتجاوز الحد الأقصى المدمج (120,000 محرف).');
      return;
    }
    onChange({
      title: t.slice(0, 150),
      sourceName: 'نص مُدخل يدويًا',
      sourceSha256: '',
      pages: [{ number: 1, text: body }],
    });
    setManualOpen(false);
    setManualTitle('');
    setManualText('');
  }

  const totalChars = value?.pages?.reduce((n, p) => n + (p.text?.length || 0), 0) ?? 0;

  return (
    <div className="sim-ref-attach-box" data-sim-ref-attach>
      <div className="sim-ref-attach-head">
        <strong><Bot size={15} className="sim-inline-icon" /> {heading}</strong>
        <small>يُدمج هذا الملف داخل حزمة المحاكي نفسها؛ داخل اللاب يبقى خيار التفعيل/التعطيل فقط.</small>
      </div>
      <input
        ref={inputRef}
        type="file"
        hidden
        accept=".pdf,.txt,.md,application/pdf,text/plain,text/markdown"
        onChange={e => {
          const f = e.currentTarget.files?.[0] || null;
          e.currentTarget.value = '';
          void onPick(f);
        }}
      />
      {value ? (
        <div className="sim-assistant-linked">
          <FileText size={16} />
          <div>
            <strong>{value.title}</strong>
            <small>{value.sourceName || 'مرجع مدمج'} · {value.pages.length} صفحة · {totalChars.toLocaleString()} محرف</small>
          </div>
          <button type="button" disabled={disabled || busy} onClick={() => inputRef.current?.click()}>استبدال ملف</button>
          <button type="button" className="sim-danger-btn" disabled={disabled || busy} onClick={() => onChange(null)}>
            <Trash2 size={14} /> إزالة
          </button>
        </div>
      ) : (
        <div className="sim-template-buttons">
          <button type="button" disabled={disabled || busy} onClick={() => inputRef.current?.click()}>
            <Upload size={14} /> {busy ? 'جارٍ استخراج النص…' : 'إرفاق ملف مرجع (PDF / TXT / MD)'}
          </button>
          <button type="button" disabled={disabled || busy} onClick={() => setManualOpen(v => !v)}>
            <FileText size={14} /> {manualOpen ? 'إخفاء اللصق اليدوي' : 'لصق نص المرجع يدويًا'}
          </button>
        </div>
      )}
      {manualOpen && (
        <div className="sim-ref-manual-form">
          <input
            type="text"
            maxLength={150}
            placeholder="عنوان المرجع (مثال: ملخص أوامر لينكس)"
            value={manualTitle}
            onChange={e => setManualTitle(e.target.value)}
          />
          <textarea
            rows={4}
            dir="auto"
            maxLength={120000}
            placeholder="الصق نص المرجع هنا…"
            value={manualText}
            onChange={e => setManualText(e.target.value)}
          />
          <button type="button" className="primary" disabled={disabled || busy} onClick={saveManual}>
            إرفاق النص بالحزمة
          </button>
        </div>
      )}
      {err && <p className="sim-inline-error" role="alert">{err}</p>}
    </div>
  );
}

export function UnifiedTransferPanel({ spec, onImported }: Props) {
  const { busy, run } = useAction();
  const [wizardKind, setWizardKind] = useState<'terminal' | 'code' | null>(null);
  const [step, setStep] = useState<1 | 2 | 3>(1);
  const [payloadB64, setPayloadB64] = useState('');
  const [fileName, setFileName] = useState('');
  const [preview, setPreview] = useState<any>(null);
  const [appearance, setAppearance] = useState<SimAppearance | null>(null);
  const [importRef, setImportRef] = useState<SimEmbeddedReference | null>(null);
  const [importRefChanged, setImportRefChanged] = useState(false);
  const [exportRef, setExportRef] = useState<SimEmbeddedReference | null>(() => spec?.assistantReference || null);
  const [importError, setImportError] = useState('');

  const termInput = useRef<HTMLInputElement>(null);
  const codeInput = useRef<HTMLInputElement>(null);

  const specIsCode = spec?.environment?.engine === 'Code';

  function resetWizard() {
    setWizardKind(null);
    setStep(1);
    setPayloadB64('');
    setFileName('');
    setPreview(null);
    setAppearance(null);
    setImportRef(null);
    setImportRefChanged(false);
    setImportError('');
  }

  async function handleFilePick(kind: 'terminal' | 'code', file: File | null) {
    if (!file) return;
    setImportError('');
    const requiredExt = kind === 'code' ? CODE_EXT : TERMINAL_EXT;
    if (!file.name.toLowerCase().endsWith(requiredExt)) {
      setImportError(`صيغة الملف غير معتمدة في هذا القسم. المطلوب ملف بامتداد ${requiredExt} فقط.`);
      return;
    }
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
        setAppearance(normalizeAppearance(res.appearance, kind));
        setImportRef(res.assistantReference || null);
        setImportRefChanged(false);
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
          assistantReference: importRefChanged && importRef ? importRef : null,
          removeAssistantReference: importRefChanged && !importRef,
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
          variants: spec.variants || [],
          renameIdentifiers: spec.renameIdentifiers || [],
          dynamicReplacements: spec.dynamicReplacements || [],
          assistantReference: exportRef || null,
          passPercentage: spec.passPercentage ?? 100,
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
        {/* Card 1: Terminal / Network Simulators (.rayatterm) — Step-by-Step */}
        <section className="panel sim-family-card is-terminal" data-transfer-family="terminal">
          <div className="sim-family-card-head">
            <span className="sim-family-badge is-terminal"><Terminal size={14} /> ترمينال · خطوة بخطوة</span>
            <code dir="ltr">{TERMINAL_EXT}</code>
          </div>
          <h2>محاكيات الترمينال والشبكات</h2>
          <p>
            صيغة واحدة فقط لمختبرات الأوامر خطوة بخطوة (Linux / Windows / Router / Custom / ESP32):
            تجمع البيئة والأوامر وقائمة المهام المتسلسلة والثيم والمتغيرات وإعدادات الفلاغ.
            يرفض النظام أي ملف غير <code>{TERMINAL_EXT}</code>.
          </p>
          <input
            ref={termInput}
            type="file"
            hidden
            accept=".rayatterm"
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

        {/* Card 2: Programming / Code Simulators (.rayatcode) — Code Comparison & Execution */}
        <section className="panel sim-family-card is-code" data-transfer-family="code">
          <div className="sim-family-card-head">
            <span className="sim-family-badge is-code"><Code2 size={14} /> برمجة · مقارنة وتنفيذ كود</span>
            <code dir="ltr">{CODE_EXT}</code>
          </div>
          <h2>محاكيات البرمجة</h2>
          <p>
            صيغة واحدة فقط لتحديات البرمجة (Python / C++): تجمع كود البداية، الحل النموذجي المخفي
            لمقارنة الكود، حالات الاختبار التلقائية، نسبة الاجتياز، الثيم، وإعدادات الفلاغ.
            يرفض النظام أي ملف غير <code>{CODE_EXT}</code>.
          </p>
          <input
            ref={codeInput}
            type="file"
            hidden
            accept=".rayatcode"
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
            <a href="/examples/cpp-variables-loop-exam.rayatcode" download>
              <Download size={13} /> اختبار C++ (نسخ مخصصة + فلاغ موحد): cpp-variables-loop-exam.rayatcode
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
              <CheckCircle2 size={15} /> 2. مراجعة المهام ومعيار النجاح والاعتماد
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
                إعدادات الاختبار ومكافحة الغش تُحدّد عند طرح المحاكي داخل اللاب وليس هنا.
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
              <h4>
                {wizardKind === 'code' ? 'مهام مقارنة وتنفيذ الكود' : 'قائمة الخطوات المتسلسلة (Checklist)'}
                {' '}— {preview.tasksCount} مهام · {preview.totalPoints} نقطة
              </h4>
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

              <div className="notice">
                <strong>نسبة النجاح المطلوبة: {preview.passPercentage ?? 100}%</strong>
                {' — '}يُضبط خيار <b>«إجباري الإكمال / اختياري»</b> وخيار <b>«السماح بالذكاء الاصطناعي»</b> عند وضع المحاكي داخل اللاب.
                {preview.renameIdentifiers?.length > 0 && <> · أسماء المتغيرات المتغيرة بنفس الطول: <code dir="ltr">{preview.renameIdentifiers.join(', ')}</code></>}
              </div>

              <SimReferenceAttachmentBox
                heading="ملف مرجع الذكاء الاصطناعي المرفق بهذه الحزمة (اختياري)"
                value={importRef}
                disabled={busy}
                onChange={next => {
                  setImportRef(next);
                  setImportRefChanged(true);
                }}
              />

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

      {/* Single-File Export of current preview selection */}
      <section className="panel sim-export-unified-box">
        <div className="sim-editor-section-title">
          <div>
            <span className="sim-kicker">EXPORT · {specIsCode ? 'CODE' : 'TERMINAL'}</span>
            <h2>تصدير المحاكي الحالي بصيغته الموحّدة</h2>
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
        <SimReferenceAttachmentBox
          heading="ملف مرجع الذكاء الاصطناعي المُدمج عند التصدير (اختياري)"
          value={exportRef}
          disabled={busy}
          onChange={setExportRef}
        />
        <button type="button" className="primary" disabled={busy} onClick={exportCurrentUnified}>
          <Download size={16} /> تصدير كملف {specIsCode ? `برمجة (${CODE_EXT})` : `ترمينال (${TERMINAL_EXT})`}
        </button>
      </section>
    </div>
  );
}
