import { useEffect, useRef } from 'react';
import { useLocation } from 'react-router-dom';
import { useCyber } from './cyber';

export function AmbientScene({ access = false, calm = false }: { access?: boolean; calm?: boolean }) {
  const ref=useRef<HTMLDivElement>(null),{motion}=useCyber();
  useEffect(()=>{
    if(!access||calm||motion==='reduced'||!matchMedia('(pointer:fine)').matches)return;
    let frame=0,x=0,y=0;
    const move=(e:PointerEvent)=>{x=(e.clientX/innerWidth-.5)*10;y=(e.clientY/innerHeight-.5)*8;if(!frame)frame=requestAnimationFrame(()=>{ref.current?.style.setProperty('--parallax-x',x+'px');ref.current?.style.setProperty('--parallax-y',y+'px');frame=0})};
    window.addEventListener('pointermove',move,{passive:true});return()=>{window.removeEventListener('pointermove',move);cancelAnimationFrame(frame)};
  },[access,calm,motion]);
  return <div ref={ref} className={'vg-ambient '+(access?'access':'')+(calm?' calm':'')} aria-hidden="true"><div className="vg-ambient-network"/><div className="vg-ambient-light"/></div>;
}
/** Context feedback supplements (never replaces) the native cursor and text selection. */
export function PointerHalo({calm=false}:{calm?:boolean}) {
  const ref=useRef<HTMLDivElement>(null),{motion}=useCyber();
  useEffect(()=>{
    if(motion==='reduced'||!matchMedia('(hover:hover) and (pointer:fine)').matches)return;
    const el=ref.current;if(!el)return;
    let x=-100,y=-100,px=x,py=y,raf=0,shown=false;
    const draw=()=>{px+=(x-px)*.32;py+=(y-py)*.32;el.style.transform=`translate3d(${px}px,${py}px,0)`;if(shown&&Math.hypot(x-px,y-py)>.1)raf=requestAnimationFrame(draw);else raf=0};
    const leave=()=>{shown=false;el.style.opacity='0'};
    const move=(e:PointerEvent)=>{
      const target=e.target instanceof Element?e.target:null;if(!target){leave();return}
      const control=target.closest('a[href],button,summary,[role="button"],label:has(input[type="checkbox"]),label:has(input[type="radio"])');
      const field=target.closest('input:not([type="checkbox"]):not([type="radio"]),textarea,select,[contenteditable="true"]');
      const reading=!control&&target.closest('.rich-text,.bilingual-text,.prose,.r10-guide-body p');
      if(field||reading||document.querySelector('.r8-assessment-active')||document.getSelection()?.type==='Range'){leave();return}
      let context=control?.matches(':disabled,[aria-disabled="true"]')?'blocked':target.closest('[draggable="true"],[data-cursor="drag"]')?'drag':target.closest('video,.video-center-play')?'media':control?.matches('a[href]')?'link':control?'action':target.closest('.lab-card,.path-card,.r10-group-card,.curriculum-module,.vg-surface')?'shape':'ambient';
      if(calm&&context==='ambient'){leave();return}
      x=e.clientX;y=e.clientY;el.dataset.context=context;el.dataset.hover=control?'true':'false';el.style.opacity=context==='ambient'?'.34':'.85';shown=true;if(!raf)raf=requestAnimationFrame(draw);
    };
    const press=()=>{el.dataset.pressed='true'},release=()=>{el.dataset.pressed='false'};
    document.addEventListener('pointermove',move,{passive:true});document.addEventListener('pointerleave',leave);window.addEventListener('blur',leave);document.addEventListener('pointerdown',press,{passive:true});document.addEventListener('pointerup',release,{passive:true});
    return()=>{document.removeEventListener('pointermove',move);document.removeEventListener('pointerleave',leave);window.removeEventListener('blur',leave);document.removeEventListener('pointerdown',press);document.removeEventListener('pointerup',release);cancelAnimationFrame(raf);leave()};
  },[motion,calm]);
  return <div ref={ref} className="vg-pointer-halo" aria-hidden="true"><i/></div>;
}

export function RouteFocus() {
  const {pathname}=useLocation(),first=useRef(true),{motion}=useCyber();
  useEffect(()=>{if(first.current){first.current=false;return}window.scrollTo({top:0,behavior:'instant'});if(motion!=='reduced')document.getElementById('main-content')?.animate([{opacity:.55,transform:'translateY(5px)'},{opacity:1,transform:'translateY(0)'}],{duration:240,easing:'ease-out'});const timer=setTimeout(()=>{if(!document.querySelector('[aria-modal="true"]'))document.getElementById('main-content')?.focus({preventScroll:true})},20);return()=>clearTimeout(timer)},[pathname]);
  return null;
}
