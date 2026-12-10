import { useEffect, useRef, type RefObject } from 'react';

/** Shared focus/scroll handling for the new welcome and path explorer. */
export function useDialogFocus(ref: RefObject<HTMLElement | null>, onClose: () => void) {
  const close = useRef(onClose); close.current = onClose;
  useEffect(() => {
    const previous = document.activeElement as HTMLElement | null;
    const backgrounds = new Map<HTMLElement, boolean>();
    const lockBackground = () => document.querySelectorAll<HTMLElement>('.app').forEach(app => {
      if (!backgrounds.has(app)) { backgrounds.set(app, app.inert); app.inert = true; }
    });
    lockBackground();
    // PageSession can mount the shell after a successful login while the welcome is already open.
    const observer = new MutationObserver(lockBackground);
    const root = document.getElementById('root');
    if (root) observer.observe(root, { childList: true, subtree: true });
    const overflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    const focusables = () => Array.from(ref.current?.querySelectorAll<HTMLElement>('a[href],button:not(:disabled),input:not(:disabled),select:not(:disabled),[tabindex="0"]') || [])
      .filter(el => el.getClientRects().length > 0 && !el.closest('[hidden]'));
    (focusables()[0] || ref.current)?.focus({ preventScroll: true });
    const key = (e: KeyboardEvent) => {
      if (e.key === 'Escape') { e.preventDefault(); close.current(); }
      if (e.key !== 'Tab') return;
      const list = focusables(), first = list[0], last = list.at(-1);
      if (!list.length) { e.preventDefault(); ref.current?.focus(); }
      else if (e.shiftKey && (document.activeElement === first || !ref.current?.contains(document.activeElement))) { e.preventDefault(); last?.focus(); }
      else if (!e.shiftKey && (document.activeElement === last || !ref.current?.contains(document.activeElement))) { e.preventDefault(); first?.focus(); }
    };
    document.addEventListener('keydown', key);
    return () => {
      document.removeEventListener('keydown', key);
      observer.disconnect();
      backgrounds.forEach((wasInert, app) => { if (app.isConnected) app.inert = wasInert; });
      document.body.style.overflow = overflow;
      requestAnimationFrame(() => {
        if (previous?.isConnected && !previous.closest('[inert]')) previous.focus({preventScroll:true});
        else if (!document.querySelector('[aria-modal="true"]')) document.getElementById('main-content')?.focus({preventScroll:true});
      });
    };
  }, [ref]);
}
