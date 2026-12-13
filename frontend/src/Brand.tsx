import { useEffect, useId, useRef, useState } from 'react';
import { shapePaths, type ShapeKind } from './geometry';
import { useCyber } from './cyber';

export function BrandMark({ className = '' }: { className?: string }) {
  const id = 'brand' + useId().replace(/[^a-zA-Z0-9]/g, '');
  // Rayat mark — four chevrons around one centre. Colours come from the
  // platform palette (--vg-accent / --vg-blue) so the mark always matches the
  // surrounding UI instead of carrying a hard-coded duotone of its own.
  const a = ['M 188.5061 272.5061 L 376.0000 85.0122 L 563.4939 272.5061 L 604.5061 231.4939 L 376.0000 2.9878 L 147.4939 231.4939 Z',
             'M 3.4939 376.5061 L 232.0000 605.0122 L 460.5061 376.5061 L 419.4939 335.4939 L 232.0000 522.9878 L 44.5061 335.4939 Z'];
  const b = ['M 335.4939 188.5061 L 522.9878 376.0000 L 335.4939 563.4939 L 376.5061 604.5061 L 605.0122 376.0000 L 376.5061 147.4939 Z',
             'M 231.4939 3.4939 L 2.9878 232.0000 L 231.4939 460.5061 L 272.5061 419.4939 L 85.0122 232.0000 L 272.5061 44.5061 Z'];
  return <svg className={'vg-brand-mark ' + className} viewBox="0 0 608 608" fill="none" aria-hidden="true">
    <defs>
      <linearGradient id={id+'g'} gradientUnits="userSpaceOnUse" x1="0" y1="0" x2="0" y2="608">
        <stop stopColor="var(--mark-a-1, var(--u-pass))"/><stop offset="1" stopColor="var(--mark-a-2, var(--u-cyan-3))"/>
      </linearGradient>
      <linearGradient id={id+'t'} gradientUnits="userSpaceOnUse" x1="0" y1="0" x2="0" y2="608">
        <stop stopColor="var(--mark-b-1, var(--u-cyan))"/><stop offset="1" stopColor="var(--mark-b-2, var(--u-cyan-2))"/>
      </linearGradient>
    </defs>
    <g fill={`url(#${id}g)`}>{a.map((d,i)=><path key={'a'+i} d={d}/>)}</g>
    <g fill={`url(#${id}t)`}>{b.map((d,i)=><path key={'b'+i} d={d}/>)}</g>
  </svg>;
}

/** SVG is a backdrop only. Unlike clip-path on a card, it cannot cut off Arabic text or focus rings. */
export function ShapeBackdrop({ kind = 'wing' }: { kind?: ShapeKind }) {
  const ref = useRef<SVGSVGElement>(null);
  const [size, setSize] = useState({ w: 400, h: 240 });
  const id = 'shape' + useId().replace(/[^a-zA-Z0-9]/g, '');
  useEffect(() => {
    const host = ref.current?.parentElement;
    if (!host) return;
    const measure = () => setSize(old => {
      const w = Math.round(host.clientWidth), h = Math.round(host.clientHeight);
      return w > 0 && h > 0 && (old.w !== w || old.h !== h) ? {w,h} : old;
    });
    measure(); const ro = new ResizeObserver(measure); ro.observe(host); return () => ro.disconnect();
  }, []);
  const p = shapePaths(kind, size.w, size.h);
  return <svg ref={ref} className="vg-shape-backdrop" viewBox={`0 0 ${p.width} ${p.height}`} preserveAspectRatio="none" aria-hidden="true" data-shape={kind}>
    <defs><linearGradient id={id} x1="0" y1="0" x2="1" y2="1"><stop className="vg-shape-stop-a"/><stop offset="1" className="vg-shape-stop-b"/></linearGradient></defs>
    <path d={p.body} fill={`url(#${id})`}/><path className="vg-shape-edge" d={p.edge} fill="none" strokeWidth="1.05" vectorEffect="non-scaling-stroke"/>
  </svg>;
}

export function CoreArtwork({ compact = false }: { compact?: boolean }) {
  const { theme } = useCyber();
  return <div className={'vg-core-art ' + (compact ? 'compact' : '')} aria-hidden="true"><img src={theme === 'light' ? '/brand/rayat-core-light.webp' : '/brand/rayat-core.webp'} srcSet={theme === 'light' ? '/brand/rayat-core-light-480.webp 480w, /brand/rayat-core-light.webp 1568w' : '/brand/rayat-core-480.webp 480w, /brand/rayat-core.webp 1568w'} sizes={compact ? '(max-width:640px) 160px, 310px' : '(max-width:640px) 180px, 430px'} width={1568} height={1003} alt="" decoding="async" fetchPriority="low"/><i className="vg-core-glint"/></div>;
}
