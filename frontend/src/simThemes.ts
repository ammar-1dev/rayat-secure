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

export const SIM_THEMES: SimThemeOption[] = [
  {
    id: 'dark-slate',
    nameAr: 'داكن تقني',
    nameEn: 'Rayat Dark',
    tone: 'dark',
    bg: '#101b26',
    surface: '#142330',
    text: '#deebf1',
    muted: '#8fa7b5',
    border: '#263b4a',
    console: '#09121b',
    consoleText: '#d2e4ea',
    accent: '#10bb9b',
  },
  {
    id: 'clean-light',
    nameAr: 'فاتح ناصع',
    nameEn: 'Clean Light',
    tone: 'light',
    bg: '#f6f9fb',
    surface: '#ffffff',
    text: '#162b36',
    muted: '#526d7a',
    border: '#d6e2e7',
    console: '#101c26',
    consoleText: '#e2eef3',
    accent: '#08917d',
  },
  {
    id: 'midnight-cyber',
    nameAr: 'منتصف الليل السيبراني',
    nameEn: 'Midnight Cyber',
    tone: 'dark',
    bg: '#0a1020',
    surface: '#111a30',
    text: '#e4edff',
    muted: '#8ea2c8',
    border: '#243459',
    console: '#060b16',
    consoleText: '#b9f6e6',
    accent: '#22d3ee',
  },
  {
    id: 'matrix-terminal',
    nameAr: 'طرفية كلاسيكية',
    nameEn: 'Matrix Terminal',
    tone: 'dark',
    bg: '#070e09',
    surface: '#0c170f',
    text: '#d7f8df',
    muted: '#76aa84',
    border: '#1b3d25',
    console: '#040905',
    consoleText: '#65f593',
    accent: '#22c55e',
  },
  {
    id: 'solarized-dark',
    nameAr: 'سولارايزد داكن',
    nameEn: 'Solarized Dark',
    tone: 'dark',
    bg: '#002b36',
    surface: '#073642',
    text: '#eee8d5',
    muted: '#93a1a1',
    border: '#194b57',
    console: '#00212b',
    consoleText: '#cfe0e2',
    accent: '#2aa198',
  },
  {
    id: 'warm-paper',
    nameAr: 'ورقي دافئ',
    nameEn: 'Warm Paper',
    tone: 'light',
    bg: '#f6f1e7',
    surface: '#fffdf8',
    text: '#2d261e',
    muted: '#6e6253',
    border: '#dfd4c0',
    console: '#24201b',
    consoleText: '#f0e8da',
    accent: '#b45309',
  },
];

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

export function normalizeAppearance(raw?: Partial<SimAppearance> | null): SimAppearance {
  const fontSize = Number(raw?.fontSize);
  return {
    theme: typeof raw?.theme === 'string' && SIM_THEMES.some(t => t.id === raw.theme) ? raw.theme : '',
    fontFamily: typeof raw?.fontFamily === 'string' && SIM_FONT_OPTIONS.some(f => f.id === raw.fontFamily) ? raw.fontFamily : 'mono',
    fontSize: Number.isFinite(fontSize) && fontSize >= 12 && fontSize <= 20 ? Math.round(fontSize) : 13,
    accentColor: typeof raw?.accentColor === 'string' && /^#[0-9a-fA-F]{6}$/.test(raw.accentColor) ? raw.accentColor : '',
    consoleBackground: typeof raw?.consoleBackground === 'string' && /^#[0-9a-fA-F]{6}$/.test(raw.consoleBackground) ? raw.consoleBackground : '',
    consoleText: typeof raw?.consoleText === 'string' && /^#[0-9a-fA-F]{6}$/.test(raw.consoleText) ? raw.consoleText : '',
  };
}

export function resolveSimAppearance(raw?: Partial<SimAppearance> | null, globalTheme = 'dark') {
  const ap = normalizeAppearance(raw);
  const chosen = ap.theme ? SIM_THEMES.find(t => t.id === ap.theme) : undefined;
  const themeId = chosen?.id || (globalTheme === 'light' ? 'clean-light' : 'dark-slate');
  const tone = chosen?.tone || (globalTheme === 'light' ? 'light' : 'dark');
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

export function validateAppearanceClient(raw?: Partial<SimAppearance> | null): string {
  if (!raw) return '';
  if (raw.theme && !SIM_THEMES.some(t => t.id === raw.theme)) return 'معرّف الثيم غير معتمد.';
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
