import { Palette, RotateCcw } from 'lucide-react';
import {
  SIM_FONT_OPTIONS,
  SIM_THEMES,
  defaultAppearance,
  normalizeAppearance,
  type SimAppearance,
} from './simThemes';

interface Props {
  value?: Partial<SimAppearance> | null;
  onChange: (next: SimAppearance) => void;
  disabled?: boolean;
  family?: 'terminal' | 'code';
  compact?: boolean;
}

export function SimAppearanceEditor({
  value,
  onChange,
  disabled = false,
  family = 'terminal',
  compact = false,
}: Props) {
  const ap = normalizeAppearance(value);
  const selectedTheme = SIM_THEMES.find(t => t.id === ap.theme);
  const fontCss = SIM_FONT_OPTIONS.find(f => f.id === ap.fontFamily)?.css || SIM_FONT_OPTIONS[0].css;
  const previewBg = ap.consoleBackground || selectedTheme?.console || '#09121b';
  const previewText = ap.consoleText || selectedTheme?.consoleText || '#d2e4ea';
  const previewAccent = ap.accentColor || selectedTheme?.accent || '#10bb9b';
  const previewSurface = selectedTheme?.surface || '#142330';
  const previewUiText = selectedTheme?.text || '#deebf1';

  function update(patch: Partial<SimAppearance>) {
    if (disabled) return;
    onChange({ ...ap, ...patch });
  }

  return (
    <div className={`sim-appearance-editor${compact ? ' is-compact' : ''}`}>
      <div className="sim-appearance-head">
        <span><Palette size={15} /> تخصيص المظهر والثيم</span>
        <button
          type="button"
          className="sim-appearance-reset"
          disabled={disabled}
          onClick={() => onChange(defaultAppearance())}
        >
          <RotateCcw size={13} /> افتراضي المنصة
        </button>
      </div>

      <div className="sim-theme-grid" role="radiogroup" aria-label="ثيم المحاكي">
        <button
          type="button"
          role="radio"
          aria-checked={ap.theme === ''}
          disabled={disabled}
          className={`sim-theme-card${ap.theme === '' ? ' active' : ''}`}
          onClick={() => update({ theme: '' })}
        >
          <span className="sim-theme-swatch is-auto" aria-hidden="true">
            <i />
            <b />
          </span>
          <strong>تلقائي (حسب المنصة)</strong>
          <small>فاتح / داكن ديناميكي</small>
        </button>

        {SIM_THEMES.map(t => (
          <button
            type="button"
            role="radio"
            key={t.id}
            aria-checked={ap.theme === t.id}
            disabled={disabled}
            className={`sim-theme-card${ap.theme === t.id ? ' active' : ''}`}
            onClick={() => update({ theme: t.id })}
          >
            <span
              className="sim-theme-swatch"
              style={{
                background: t.console,
                borderColor: t.border,
              }}
              aria-hidden="true"
            >
              <i style={{ background: t.surface, borderColor: t.border }} />
              <b style={{ background: t.accent }} />
            </span>
            <strong>{t.nameAr}</strong>
            <small>{t.tone === 'dark' ? 'داكن' : 'فاتح'} · {t.nameEn}</small>
          </button>
        ))}
      </div>

      <div className="sim-appearance-controls">
        <label className="field">
          <span>نوع الخط</span>
          <select
            disabled={disabled}
            value={ap.fontFamily}
            onChange={e => update({ fontFamily: e.target.value })}
          >
            {SIM_FONT_OPTIONS.map(f => (
              <option key={f.id} value={f.id}>{f.label}</option>
            ))}
          </select>
        </label>

        <label className="field">
          <span>حجم الخط ({ap.fontSize}px)</span>
          <input
            type="range"
            min={12}
            max={20}
            step={1}
            disabled={disabled}
            value={ap.fontSize}
            onChange={e => update({ fontSize: Number(e.target.value) })}
          />
        </label>

        <label className="field sim-color-field">
          <span>اللون الأساسي</span>
          <div>
            <input
              type="color"
              disabled={disabled}
              value={ap.accentColor || previewAccent}
              onChange={e => update({ accentColor: e.target.value })}
            />
            {ap.accentColor && (
              <button type="button" disabled={disabled} onClick={() => update({ accentColor: '' })}>مسح</button>
            )}
          </div>
        </label>

        <label className="field sim-color-field">
          <span>خلفية المحاكي</span>
          <div>
            <input
              type="color"
              disabled={disabled}
              value={ap.consoleBackground || previewBg}
              onChange={e => update({ consoleBackground: e.target.value })}
            />
            {ap.consoleBackground && (
              <button type="button" disabled={disabled} onClick={() => update({ consoleBackground: '' })}>مسح</button>
            )}
          </div>
        </label>

        <label className="field sim-color-field">
          <span>لون نص المحاكي</span>
          <div>
            <input
              type="color"
              disabled={disabled}
              value={ap.consoleText || previewText}
              onChange={e => update({ consoleText: e.target.value })}
            />
            {ap.consoleText && (
              <button type="button" disabled={disabled} onClick={() => update({ consoleText: '' })}>مسح</button>
            )}
          </div>
        </label>
      </div>

      <div
        className="sim-appearance-preview"
        aria-label="معاينة مصغرة لمظهر المحاكي"
        style={{
          background: selectedTheme?.bg || '#101b26',
          borderColor: selectedTheme?.border || '#263b4a',
        }}
      >
        <div
          className="sim-preview-console"
          dir="ltr"
          style={{
            background: previewBg,
            color: previewText,
            fontFamily: fontCss,
            fontSize: `${Math.min(ap.fontSize, 15)}px`,
          }}
        >
          {family === 'code' ? (
            <>
              <span style={{ color: previewAccent }}>def solve(a, b):</span>
              {'\n'}    return a + b
            </>
          ) : (
            <>
              <span style={{ color: previewAccent }}>student@rayat:~$</span> ls -la
              {'\n'}README.txt  work/
            </>
          )}
        </div>
        <div
          className="sim-preview-side"
          dir="rtl"
          style={{ background: previewSurface, color: previewUiText }}
        >
          <strong style={{ color: previewAccent }}>
            {family === 'code' ? 'مهام البرمجة' : 'مهام الترمينال'}
          </strong>
          <span>☑ خطوة 1 مكتملة</span>
          <span>☐ خطوة 2 مطلوبة</span>
        </div>
      </div>
    </div>
  );
}
