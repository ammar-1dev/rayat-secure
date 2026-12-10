// Presentation only. Server-owned pass/fail, points, attempts and deadlines are never recomputed here.
export function resultPresentation(passed: unknown) {
  return passed === true
    ? {tone: 'passed', title: 'نجحت في هذه المحاولة', short: 'ناجح', icon: 'check'} as const
    : {tone: 'failed', title: 'لم تنجح في هذه المحاولة', short: 'لم تنجح', icon: 'cross'} as const;
}
export function visualPercent(value: unknown): number {
  const n = typeof value === 'number' ? value : typeof value === 'string' ? Number(value) : 0;
  return Number.isFinite(n) ? Math.max(0, Math.min(100, n)) : 0;
}
export function answeredPercent(answered: number, count: number): number {
  return count > 0 ? visualPercent(answered / count * 100) : 0;
}
