/** Independent overlays share these locks so closing one cannot unlock (or strand) another. */
const inertLocks = new WeakMap<HTMLElement, { count: number; original: boolean }>();
export function lockInert(element: HTMLElement | null): () => void {
  if (!element) return () => {};
  let state = inertLocks.get(element);
  if (!state) { state = { count: 0, original: element.inert }; inertLocks.set(element, state); }
  state.count++; element.inert = true;
  let released = false;
  return () => {
    if (released) return;
    released = true;
    const current = inertLocks.get(element);
    if (!current) return;
    if (--current.count === 0) { element.inert = current.original; inertLocks.delete(element); }
  };
}
let scrollCount = 0, originalOverflow = '';
export function lockBodyScroll(): () => void {
  if (scrollCount++ === 0) { originalOverflow = document.body.style.overflow; document.body.style.overflow = 'hidden'; }
  let released = false;
  return () => { if (released) return; released = true; if (--scrollCount === 0) document.body.style.overflow = originalOverflow; };
}
