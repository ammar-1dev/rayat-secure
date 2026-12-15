import { useEffect, useRef, useState, type PointerEvent } from 'react';
import { ArrowLeft, ChevronsLeft } from 'lucide-react';
import { slideProgress, shouldCompleteSlide } from './geometry';
/** RTL physical gesture: drag the right-hand grip left. Partial gestures spring back, never skip accidentally. */
export function SlideSkip({ onSkip }: { onSkip: () => void }) {
  const track = useRef<HTMLDivElement>(null), pointer = useRef<{id:number; start:number; width:number} | null>(null);
  const [distance, setDistance] = useState(0), [dragging, setDragging] = useState(false), [hintVisible, setHintVisible] = useState(true);
  const progress = useRef(0), maxDistance = Math.max(1, (track.current?.clientWidth || 320) - 62);
  useEffect(()=>{if(!window.matchMedia('(max-width: 768px)').matches)return;const timer=window.setTimeout(()=>setHintVisible(false),3000);return()=>window.clearTimeout(timer)},[]);
  const reset = () => { pointer.current = null; progress.current = 0; setDistance(0); setDragging(false); };
  const down = (e: PointerEvent<HTMLButtonElement>) => {
    if (e.button !== 0) return;
    const width = Math.max(1, (track.current?.clientWidth || 320) - 62);
    pointer.current = {id:e.pointerId,start:e.clientX,width}; progress.current=0; setDragging(true); setHintVisible(false);
    e.currentTarget.setPointerCapture(e.pointerId); e.preventDefault();
  };
  const move = (e: PointerEvent<HTMLButtonElement>) => {
    const p = pointer.current; if (!p || p.id !== e.pointerId) return;
    const value = slideProgress(p.start, e.clientX, p.width); progress.current=value; setDistance(value*p.width);
  };
  const release = (e: PointerEvent<HTMLButtonElement>) => {
    const p = pointer.current; if (!p || p.id !== e.pointerId) return;
    const complete = shouldCompleteSlide(progress.current); reset();
    if (e.currentTarget.hasPointerCapture(e.pointerId)) e.currentTarget.releasePointerCapture(e.pointerId);
    if (complete) onSkip();
  };
  return <div className="vg-slide-skip" aria-label="تخطي الترحيبية">
    <div ref={track} className={'vg-slide-track ' + (dragging ? 'dragging' : '')} style={{'--slide-pct':distance/maxDistance,'--slide-distance':distance+'px'} as React.CSSProperties}>
      <span className="vg-slide-fill" aria-hidden="true"/>
      <ChevronsLeft className="vg-slide-destination" size={22} aria-hidden="true"/>
      <span id="welcome-slide-label" className={'vg-slide-label'+(hintVisible?'':' is-hidden')} aria-hidden={!hintVisible}>اسحب لليسار لتخطي الترحيبية</span>
      <button type="button" className="vg-slide-thumb" aria-label="مقبض تخطي الترحيبية: اسحب لليسار، أو اضغط Enter للتخطي" aria-describedby="welcome-slide-help" onPointerDown={down} onPointerMove={move} onPointerUp={release} onPointerCancel={reset} onLostPointerCapture={reset} onKeyDown={e => { if (['Enter',' ','End'].includes(e.key)) { e.preventDefault(); onSkip(); } }}><ArrowLeft size={24}/></button>
    </div>
    <span id="welcome-slide-help" className="sr-only">اسحب المقبض من اليمين إلى نهاية الشريط اليسرى ثم اتركه. السحب الجزئي لا يتخطى. من لوحة المفاتيح استخدم Enter أو Space أو End على المقبض، أو Escape.</span>
  </div>;
}
