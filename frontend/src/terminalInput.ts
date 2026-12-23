// Presentation-only terminal editing. Commands still execute on the server.
export type TerminalHistoryState = { index: number; draft: string };
export const emptyTerminalHistory = (): TerminalHistoryState => ({ index: -1, draft: '' });

export function terminalDraft(value: string): string {
  return value.replace(/[\r\n]+/g, ' ').slice(0, 2000);
}

export function moveTerminalHistory(
  history: readonly string[], state: TerminalHistoryState,
  direction: 'previous' | 'next', current: string,
): { value: string; state: TerminalHistoryState } {
  if (!history.length) return { value: current, state: emptyTerminalHistory() };
  const index = Math.max(-1, Math.min(history.length - 1, state.index));
  if (direction === 'next' && index === -1) return { value: current, state };
  const draft = index === -1 ? current : state.draft;
  const next = direction === 'previous'
    ? Math.min(history.length - 1, index + 1)
    : Math.max(-1, index - 1);
  return {
    value: next === -1 ? draft : history[history.length - 1 - next],
    state: { index: next, draft },
  };
}

export function completeTerminalCommand(value: string, commands: readonly string[]): string {
  if (!value || /\s/.test(value)) return value;
  const matches = [...new Map(commands
    .filter(command => typeof command === 'string' && command.toLowerCase().startsWith(value.toLowerCase()))
    .map(command => [command.toLowerCase(), command])).values()];
  return matches.length === 1 ? matches[0] + ' ' : value;
}

export function terminalEnter(event: { key: string; isComposing?: boolean; keyCode?: number }): boolean {
  return event.key === 'Enter' && !event.isComposing && event.keyCode !== 229;
}

export function completeTerminalPath(value: string, paths: readonly { path: string; directory?: boolean }[], cwd: string): string {
  const match = /^(.*\s)(\S*)$/.exec(value);
  if (!match) return value;
  const [, prefix, partial] = match;
  if (!partial && !prefix.trim()) return value;
  const isWin = cwd.includes('\\');
  const norm = (s: string) => isWin ? s.replace(/\\/g, '/').replace(/^[A-Za-z]:/, '').toLowerCase() : s;
  const cwdNorm = norm(cwd).replace(/\/+$/, '') || '/';
  const partialNorm = isWin ? partial.replace(/\\/g, '/') : partial;
  const lastSlash = partialNorm.lastIndexOf('/');
  const dirPart = lastSlash >= 0 ? partialNorm.slice(0, lastSlash + 1) : '';
  const namePart = lastSlash >= 0 ? partialNorm.slice(lastSlash + 1) : partialNorm;
  const dirNorm = lastSlash >= 0
    ? (partialNorm.startsWith('/') ? partialNorm.slice(0, lastSlash) || '/' : `${cwdNorm === '/' ? '' : cwdNorm}/${partialNorm.slice(0, lastSlash)}`)
    : cwdNorm;
  const basePrefix = dirNorm === '/' ? '/' : dirNorm + '/';
  const entries = paths
    .map(p => ({ raw: norm(p.path), dir: !!p.directory }))
    .filter(p => p.raw !== dirNorm && p.raw.startsWith(basePrefix) && !p.raw.slice(basePrefix.length).includes('/'))
    .map(p => ({ name: p.raw.slice(basePrefix.length), dir: p.dir }))
    .filter(e => e.name.toLowerCase().startsWith(namePart.toLowerCase()));
  if (entries.length !== 1) return value;
  return `${prefix}${dirPart}${entries[0].name}${entries[0].dir ? '/' : ''}`;
}

export function terminalWindowTitle(engine: string, name: string): string {
  const title = engine === 'Windows' ? 'Windows Terminal' : engine === 'Router' ? 'Router Console' : 'Terminal';
  return `${title} — ${name}`;
}

/** Reserve a usable first line; long prompts go above, never truncate the path. */
export function terminalPromptLayout(promptWidth: number, availableWidth: number, fontSize: number) {
  const stacked = promptWidth + 8 + Math.max(48, fontSize * 4.8) > availableWidth;
  return { stacked, indent: stacked ? 0 : Math.ceil(promptWidth) + 8 };
}
