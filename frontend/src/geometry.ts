/** Approved RayatSecure functional geometry. Decoration never clips live controls or text. */
export type ShapeKind = 'facet' | 'wing' | 'shell' | 'lens' | 'lens-long' | 'ticket';
export function shapePaths(kind: ShapeKind, width: number, height: number) {
  const w = Math.max(40, Number.isFinite(width) ? width : 400);
  const h = Math.max(30, Number.isFinite(height) ? height : 240);
  const q = Math.min(29, w * .055, h * .15), r = Math.min(29, h * .16);
  let body = '', edge = '';
  if(kind==='facet'){
    const c=Math.min(19,w*.055,h*.07);
    body=`M${c} 1H${w-c}L${w-1} ${c}V${h-c}L${w-c} ${h-1}H${c}L1 ${h-c}V${c}Z`;
    edge=`M${c+6} 1H${Math.min(w-c,w*.48)}M${w-1} ${c+5}V${Math.min(h-c,h*.4)}M1 ${h-c-5}V${h-c}L${c} ${h-1}H${Math.min(w*.34,c+70)}`;
  } else if (kind === 'wing' || kind === 'shell') {
    const c = Math.min(kind === 'shell' ? 38 : 31, w * .08, h * .16);
    const l = Math.min(49, w * .095, h * .21);
    body = `M${q} 1H${w-c}L${w-1} ${c}V${h-q}Q${w-1} ${h-1} ${w-q} ${h-1}H${l}L1 ${h-l}V${q}Q1 1 ${q} 1Z`;
    edge = `M${q+7} 1H${w-c}L${w-1} ${c}M1 ${h-l-14}V${h-l}L${l} ${h-1}H${Math.min(w*.37,l+66)}`;
  } else if (kind === 'lens-long') {
    body = `M${w*.10} 3C${w*.35} ${-h*.016} ${w*.82} ${-h*.004} ${w*.94} ${h*.10}Q${w*1.005} ${h*.19} ${w-1} ${h*.48}Q${w*.994} ${h*.86} ${w*.91} ${h*.96}C${w*.72} ${h*1.014} ${w*.27} ${h*1.012} ${w*.10} ${h*.94}Q1 ${h*.83} 1 ${h*.53}Q-1 ${h*.16} ${w*.10} 3Z`;
    edge = `M${w*.17} 2Q${w*.58} ${-h*.018} ${w*.90} ${h*.075}`;
  } else if (kind === 'lens') {
    body = `M${w*.19} ${h*.055}C${w*.41} ${-h*.008} ${w*.82} ${h*.035} ${w*.93} ${h*.25}C${w*.995} ${h*.40} ${w*.99} ${h*.73} ${w*.86} ${h*.88}C${w*.65} ${h*1.005} ${w*.27} ${h*.99} ${w*.09} ${h*.80}C${w*.005} ${h*.70} ${w*.005} ${h*.35} ${w*.12} ${h*.15}Z`;
    edge = `M${w*.2} ${h*.055}Q${w*.55} ${-h*.01} ${w*.84} ${h*.14}`;
  } else {
    const n = Math.min(9,w*.02,h*.05), cy = h*.5;
    body = `M${r} 1H${w-r}Q${w-1} 1 ${w-1} ${r}V${cy-n}C${w-1-n*2} ${cy-n} ${w-1-n*2} ${cy+n} ${w-1} ${cy+n}V${h-r}Q${w-1} ${h-1} ${w-r} ${h-1}H${r}Q1 ${h-1} 1 ${h-r}V${cy+n}C${n*2} ${cy+n} ${n*2} ${cy-n} 1 ${cy-n}V${r}Q1 1 ${r} 1Z`;
    edge = `M${r+5} 1H${w-r-5}M${r} ${h-1}H${w*.35}`;
  }
  return { body, edge, width: w, height: h };
}
export function reorderIds(ids: string[], from: string, to: string) {
  const a = ids.indexOf(from), b = ids.indexOf(to);
  if (a < 0 || b < 0 || a === b) return ids;
  const next = [...ids]; next.splice(a, 1); next.splice(b, 0, from); return next;
}
export function reconcileOrder(saved: string[], available: string[]) {
  return [...new Set([...saved.filter(id => available.includes(id)), ...available])];
}
export function finiteCount(n: unknown) { return typeof n === 'number' && Number.isFinite(n) ? Math.max(0, n) : 0; }

/** Shared contrast math for custom brand accents. WCAG relative luminance, not HSL brightness. */
export function luminance(hex: string) {
  if(/^#[a-f0-9]{3}$/i.test(hex))hex='#'+[...hex.slice(1)].map(c=>c+c).join('');
  const rgb = /^#[a-f0-9]{6}$/i.test(hex) ? [1,3,5].map(i=>parseInt(hex.slice(i,i+2),16)/255) : [0,0,0];
  const v=rgb.map(c=>c<=.04045?c/12.92:((c+.055)/1.055)**2.4);
  return .2126*v[0]+.7152*v[1]+.0722*v[2];
}
export function contrastRatio(a:string,b:string) {const x=luminance(a),y=luminance(b);return (Math.max(x,y)+.05)/(Math.min(x,y)+.05);}
export function contrastText(accent:string) {return contrastRatio(accent,'#07121a')>=contrastRatio(accent,'#ffffff')?'#07121a':'#ffffff';}
export function themedAccent(hex:string,light:boolean) {
  const rgb=/^#[a-f0-9]{6}$/i.test(hex)?[1,3,5].map(i=>parseInt(hex.slice(i,i+2),16)):[20,125,117];
  const bg=light?'#deedf3':'#25445b',target=light?0:255,minContrast=light?5.5:4.6;
  for(let n=0;n<100;n++){const color='#'+rgb.map(c=>Math.round(c).toString(16).padStart(2,'0')).join('');if(contrastRatio(color,bg)>=minContrast)return color;for(let i=0;i<3;i++)rgb[i]+=(target-rgb[i])*.075;}
  return light?'#126e68':'#8ee9da';
}

export function slideProgress(start:number,current:number,width:number){if(![start,current,width].every(Number.isFinite)||width<=0)return 0;return Math.max(0,Math.min(1,(start-current)/width));}
export function shouldCompleteSlide(progress:number){return Number.isFinite(progress)&&progress>=.86;}
