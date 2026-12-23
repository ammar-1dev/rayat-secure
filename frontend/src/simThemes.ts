import type { CSSProperties } from 'react';

export type SimFamily = 'terminal' | 'code' | 'external';

export const TERMINAL_EXT = '.rayatterm';
export const CODE_EXT = '.rayatcode';

export interface SimAppearance {
  theme: string;
  fontFamily: string;
  fontSize: number;
  accentColor: string;
  consoleBackground: string;
  consoleText: string;
}

export interface SimVariable {
  key: string;
  label: string;
  value: string;
  description: string;
}

export interface SimFlagConfig {
  revealOnTasksComplete: boolean;
  label: string;
  hint: string;
}

export interface SimThemeOption {
  id: string;
  family: 'code' | 'terminal';
  nameAr: string;
  nameEn: string;
  tone: 'dark' | 'light';
  bg: string;
  surface: string;
  text: string;
  muted: string;
  border: string;
  console: string;
  consoleText: string;
  accent: string;
}

/** 5 dedicated themes exclusively for Programming / Code simulators (.rayatcode). */
export const SIM_CODE_THEMES: SimThemeOption[] = [
  {
    id: 'code-vscode-dark',
    family: 'code',
    nameAr: 'VS Code داكن',
    nameEn: 'VS Code Dark+',
    tone: 'dark',
    bg: '#181818',
    surface: '#1f1f1f',
    text: '#d4d4d4',
    muted: '#858585',
    border: '#333333',
    console: '#1e1e1e',
    consoleText: '#d4d4d4',
    accent: '#569cd6',
  },
  {
    id: 'code-monokai',
    family: 'code',
    nameAr: 'مونوكاي برو',
    nameEn: 'Monokai Pro',
    tone: 'dark',
    bg: '#221f22',
    surface: '#2d2a2e',
    text: '#fcfcfa',
    muted: '#939293',
    border: '#403e41',
    console: '#19181a',
    consoleText: '#f8f8f2',
    accent: '#a9dc76',
  },
  {
    id: 'code-dracula',
    family: 'code',
    nameAr: 'دراكولا بنفسجي',
    nameEn: 'Dracula',
    tone: 'dark',
    bg: '#21222c',
    surface: '#282a36',
    text: '#f8f8f2',
    muted: '#98a3c7',
    border: '#44475a',
    console: '#191a21',
    consoleText: '#f8f8f2',
    accent: '#bd93f9',
  },
  {
    id: 'code-github-light',
    family: 'code',
    nameAr: 'GitHub فاتح',
    nameEn: 'GitHub Light',
    tone: 'light',
    bg: '#f6f8fa',
    surface: '#ffffff',
    text: '#1f2328',
    muted: '#59636e',
    border: '#d1d9e0',
    console: '#ffffff',
    consoleText: '#1f2328',
    accent: '#0969da',
  },
  {
    id: 'code-nord',
    family: 'code',
    nameAr: 'نورد أزرق هادئ',
    nameEn: 'Nord Frost',
    tone: 'dark',
    bg: '#242933',
    surface: '#2e3440',
    text: '#eceff4',
    muted: '#a5b1c2',
    border: '#434c5e',
    console: '#1e222a',
    consoleText: '#d8dee9',
    accent: '#88c0d0',
  },
];

/** 5 dedicated themes exclusively for Terminal & Network simulators (.rayatterm). */
export const SIM_TERMINAL_THEMES: SimThemeOption[] = [
  {
    id: 'term-ubuntu-purple',
    family: 'terminal',
    nameAr: 'أوبونتو الكلاسيكي',
    nameEn: 'Ubuntu Terminal',
    tone: 'dark',
    bg: '#22061a',
    surface: '#300a24',
    text: '#f6edf3',
    muted: '#c09eb4',
    border: '#542344',
    console: '#1b0414',
    consoleText: '#eeeeec',
    accent: '#e95420',
  },
  {
    id: 'term-kali-cyber',
    family: 'terminal',
    nameAr: 'كالي سيبراني',
    nameEn: 'Kali Cyber',
    tone: 'dark',
    bg: '#0a1220',
    surface: '#101b2e',
    text: '#e2eeff',
    muted: '#8ca3c4',
    border: '#223656',
    console: '#060b14',
    consoleText: '#b8f2ff',
    accent: '#22d3ee',
  },
  {
    id: 'term-matrix-green',
    family: 'terminal',
    nameAr: 'ماتريكس أخضر',
    nameEn: 'Matrix Hacker',
    tone: 'dark',
    bg: '#060f08',
    surface: '#0b190f',
    text: '#d7f9e0',
    muted: '#6eab80',
    border: '#1c4227',
    console: '#030804',
    consoleText: '#5ef28f',
    accent: '#22c55e',
  },
  {
    id: 'term-solarized-dark',
    family: 'terminal',
    nameAr: 'سولارايزد داكن',
    nameEn: 'Solarized Shell',
    tone: 'dark',
    bg: '#002b36',
    surface: '#073642',
    text: '#eee8d5',
    muted: '#93a1a1',
    border: '#1c4d59',
    console: '#001f27',
    consoleText: '#d3e2e4',
    accent: '#2aa198',
  },
  {
    id: 'term-powershell-blue',
    family: 'terminal',
    nameAr: 'باور شيل أزرق',
    nameEn: 'PowerShell Blue',
    tone: 'dark',
    bg: '#011b40',
    surface: '#012456',
    text: '#eef4ff',
    muted: '#9bb7e0',
    border: '#1c457d',
    console: '#011635',
    consoleText: '#f0f4ff',
    accent: '#facc15',
  },
];

export const SIM_THEMES: SimThemeOption[] = [...SIM_CODE_THEMES, ...SIM_TERMINAL_THEMES];

export function themesForFamily(family: 'code' | 'terminal'): SimThemeOption[] {
  return family === 'code' ? SIM_CODE_THEMES : SIM_TERMINAL_THEMES;
}

export const SIM_FONT_OPTIONS: { id: string; label: string; css: string }[] = [
  { id: 'mono', label: 'أحادي المسافة (Monospace)', css: "ui-monospace, SFMono-Regular, Menlo, Consolas, 'Liberation Mono', monospace" },
  { id: 'code', label: 'برمجي واضح (Code Mono)', css: "Consolas, 'Cascadia Mono', 'Fira Code', ui-monospace, monospace" },
  { id: 'system', label: 'خط النظام الافتراضي', css: "system-ui, -apple-system, 'Segoe UI', Roboto, sans-serif" },
  { id: 'arabic', label: 'خط عربي واضح', css: "var(--vg-font-ar, system-ui), 'Segoe UI', Tahoma, sans-serif" },
  { id: 'serif', label: 'خط كلاسيكي (Serif)', css: "Georgia, 'Times New Roman', serif" },
];

export function defaultAppearance(): SimAppearance {
  return {
    theme: '',
    fontFamily: 'mono',
    fontSize: 13,
    accentColor: '',
    consoleBackground: '',
    consoleText: '',
  };
}

export function normalizeAppearance(raw?: Partial<SimAppearance> | null, family?: 'code' | 'terminal'): SimAppearance {
  const pool = family ? themesForFamily(family) : SIM_THEMES;
  const fontSize = Number(raw?.fontSize);
  return {
    theme: typeof raw?.theme === 'string' && pool.some(t => t.id === raw.theme) ? raw.theme : '',
    fontFamily: typeof raw?.fontFamily === 'string' && SIM_FONT_OPTIONS.some(f => f.id === raw.fontFamily) ? raw.fontFamily : (family === 'code' ? 'code' : 'mono'),
    fontSize: Number.isFinite(fontSize) && fontSize >= 12 && fontSize <= 20 ? Math.round(fontSize) : 13,
    accentColor: typeof raw?.accentColor === 'string' && /^#[0-9a-fA-F]{6}$/.test(raw.accentColor) ? raw.accentColor : '',
    consoleBackground: typeof raw?.consoleBackground === 'string' && /^#[0-9a-fA-F]{6}$/.test(raw.consoleBackground) ? raw.consoleBackground : '',
    consoleText: typeof raw?.consoleText === 'string' && /^#[0-9a-fA-F]{6}$/.test(raw.consoleText) ? raw.consoleText : '',
  };
}

export function resolveSimAppearance(raw?: Partial<SimAppearance> | null, globalTheme = 'dark', family?: 'code' | 'terminal') {
  const ap = normalizeAppearance(raw, family);
  const chosen = ap.theme ? SIM_THEMES.find(t => t.id === ap.theme) : undefined;
  const fallbackTheme = family === 'code'
    ? (globalTheme === 'light' ? 'code-github-light' : 'code-vscode-dark')
    : 'term-kali-cyber';
  const fallbackObj = SIM_THEMES.find(t => t.id === fallbackTheme)!;
  const themeId = chosen?.id || fallbackObj.id;
  const tone = chosen?.tone || fallbackObj.tone;
  const fontCss = SIM_FONT_OPTIONS.find(f => f.id === ap.fontFamily)?.css || SIM_FONT_OPTIONS[0].css;
  const style: CSSProperties & Record<string, string> = {
    '--sim-font-family': fontCss,
    '--sim-font-size': `${ap.fontSize}px`,
  };
  if (ap.accentColor) {
    style['--sim-accent'] = ap.accentColor;
    style['--sim-accent-soft'] = `${ap.accentColor}1f`;
  }
  if (ap.consoleBackground) style['--sim-console'] = ap.consoleBackground;
  if (ap.consoleText) style['--sim-console-text'] = ap.consoleText;
  return { themeId, tone, appearance: ap, style };
}

export function simFamilyOf(engineOrKind?: string | null): SimFamily {
  if (!engineOrKind) return 'terminal';
  const v = engineOrKind.toLowerCase();
  if (v === 'code' || v === 'programming' || v === 'rayatcode' || v === '.rayatcode') return 'code';
  if (v === 'external') return 'external';
  return 'terminal';
}

export function simFamilyLabel(family: SimFamily): string {
  if (family === 'code') return 'محاكي برمجة (.rayatcode)';
  if (family === 'external') return 'تصميم خارجي';
  return 'محاكي ترمينال وشبكات (.rayatterm)';
}

export function validateAppearanceClient(raw?: Partial<SimAppearance> | null, family?: 'code' | 'terminal'): string {
  if (!raw) return '';
  const pool = family ? themesForFamily(family) : SIM_THEMES;
  if (raw.theme && !pool.some(t => t.id === raw.theme)) {
    return family === 'code'
      ? 'اختر أحد ثيمات البرمجة الخمسة المعتمدة.'
      : family === 'terminal'
        ? 'اختر أحد ثيمات الترمينال الخمسة المعتمدة.'
        : 'معرّف الثيم غير معتمد.';
  }
  if (raw.fontFamily && !SIM_FONT_OPTIONS.some(f => f.id === raw.fontFamily)) return 'نوع الخط غير معتمد.';
  if (raw.fontSize !== undefined && (raw.fontSize < 12 || raw.fontSize > 20)) return 'حجم الخط من 12 إلى 20 بكسل.';
  const hex = (v?: string) => !v || /^#[0-9a-fA-F]{6}$/.test(v);
  if (!hex(raw.accentColor) || !hex(raw.consoleBackground) || !hex(raw.consoleText)) return 'الألوان يجب أن تكون بصيغة #RRGGBB.';
  return '';
}

export function normalizeFlagConfig(raw?: Partial<SimFlagConfig> | null): SimFlagConfig {
  return {
    revealOnTasksComplete: !!raw?.revealOnTasksComplete,
    label: typeof raw?.label === 'string' && raw.label.trim() ? raw.label.trim().slice(0, 80) : 'فلاغ التحقق',
    hint: typeof raw?.hint === 'string' ? raw.hint.slice(0, 400) : '',
  };
}
