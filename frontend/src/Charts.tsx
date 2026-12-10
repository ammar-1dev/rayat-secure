import { useId, useState } from 'react';
import { finiteCount } from './geometry';
export type ChartSeries = { label: string; values: number[]; color?: string };
const colors = ['var(--chart-a)', 'var(--chart-b)', 'var(--chart-c)', 'var(--chart-d)'];
const safeId = (id: string) => id.replace(/[^a-zA-Z0-9]/g, '');
export function smoothLine(points: { x: number; y: number }[]) {
  return points.map((p,i) => i ? `C${(points[i-1].x+p.x)/2} ${points[i-1].y} ${(points[i-1].x+p.x)/2} ${p.y} ${p.x} ${p.y}` : `M${p.x} ${p.y}`).join(' ');
}
/** Bounded cubic curves, real values, an accessible data table, and a shared focus/hover readout. */
export function AreaChart({ title, labels, series, unit = 'تجربة', ceiling }: { title: string; labels: string[]; series: ChartSeries[]; unit?: string; ceiling?: number }) {
  const uid = 'chart'+safeId(useId());
  const [active, setActive] = useState<number | null>(null), [hidden, setHidden] = useState<string[]>([]);
  const visible = series.filter(s=>!hidden.includes(s.label));
  const rawMax = Math.max(1, ...series.flatMap(s=>s.values.map(finiteCount)));
  const max = ceiling || Math.max(3, Math.ceil(rawMax / 3) * 3);
  const w=640,h=210,left=42,right=16,top=18,bottom=174;
  const x=(i:number)=>left+(labels.length > 1 ? i/(labels.length-1) : .5)*(w-left-right);
  const y=(v:number)=>bottom-Math.min(max,finiteCount(v))/max*(bottom-top);
  return <section className="vg-chart" aria-label={title}>
    <div className="vg-chart-head"><div><h3>{title}</h3><small>{unit} · بيانات السجل الفعلي</small></div><span className="vg-data-tag">بيانات حقيقية</span></div>
    <div className="vg-chart-legend">{series.map((s,i)=><button key={s.label} aria-pressed={!hidden.includes(s.label)} onClick={()=>setHidden(old=>old.includes(s.label)?old.filter(n=>n!==s.label):[...old,s.label])}><i style={{background:s.color||colors[i%colors.length]}}/>{s.label}</button>)}</div>
    <div className="vg-chart-plot" onMouseLeave={()=>setActive(null)}>
      <svg viewBox={`0 0 ${w} ${h}`} role="group" aria-labelledby={uid+'title '+uid+'desc'}>
        <title id={uid+'title'}>{title}</title><desc id={uid+'desc'}>اتجاه البيانات حسب الفترة. القيم التفصيلية متاحة في الجدول أسفل الرسم.</desc>
        <defs>{series.map((s,i)=><linearGradient id={uid+i} key={s.label} x1="0" y1="0" x2="0" y2="1"><stop stopColor={s.color||colors[i%colors.length]} stopOpacity=".42"/><stop offset="1" stopColor={s.color||colors[i%colors.length]} stopOpacity=".025"/></linearGradient>)}</defs>
        {[0,1,2,3].map(i=>{const v=max*i/3;const yy=y(v);return <g key={i}><path d={`M${left} ${yy}H${w-right}`} className="vg-chart-grid"/><text x={left-10} y={yy+4} textAnchor="end" className="vg-axis">{Number(v.toFixed(1))}</text></g>})}
        {series.map((s,i)=>{if(hidden.includes(s.label))return null;const pts=labels.map((_,j)=>({x:x(j),y:y(s.values[j]||0)}));const d=smoothLine(pts);if(!pts.length)return null;return <g key={s.label} className="vg-chart-series"><path d={`${d} L${pts.at(-1)!.x} ${bottom} L${pts[0].x} ${bottom}Z`} fill={`url(#${uid+i})`}/><path d={d} fill="none" stroke={s.color||colors[i%colors.length]} strokeWidth="2.4" strokeLinecap="round" strokeLinejoin="round"/>{pts.map((p,j)=><circle key={j} cx={p.x} cy={p.y} r={active===j?4.5:2.7} fill="var(--surface)" stroke={s.color||colors[i%colors.length]} strokeWidth="1.6"/>)}</g>})}
        {active!==null&&<path d={`M${x(active)} ${top}V${bottom}`} className="vg-chart-crosshair"/>}
        {labels.map((l,i)=><g key={i}><text x={x(i)} y={198} textAnchor="middle" className="vg-axis">{l}</text><rect x={x(i)-(w-left-right)/Math.max(2,labels.length-1)/2} y={top} width={(w-left-right)/Math.max(2,labels.length-1)} height={bottom-top} fill="transparent" role="button" tabIndex={0} aria-label={l+'، '+series.map(s=>s.label+': '+finiteCount(s.values[i])+' '+unit).join('، ')} onKeyDown={e=>{if(["Enter"," "].includes(e.key)){e.preventDefault();setActive(i)}}} onFocus={()=>setActive(i)} onBlur={()=>setActive(null)} onMouseEnter={()=>setActive(i)}/></g>)}
      </svg>
      {active!==null&&<div className="vg-chart-tooltip" role="status"><strong>{labels[active]}</strong>{visible.map((s,i)=><span key={s.label}><i style={{background:s.color||colors[i%colors.length]}}/>{s.label}<b dir="ltr">{finiteCount(s.values[active])} {unit==='%'?'%':''}</b></span>)}</div>}
    </div>
    {!labels.length&&<small className="vg-chart-empty-note">لا توجد سجلات للفترة بعد. سيظهر الاتجاه مع أول نشاط.</small>}
    <details className="vg-chart-table"><summary>عرض بيانات الرسم</summary><div className="table-wrap" tabIndex={0} role="region" aria-label={"جدول بيانات "+title}><table><caption className="sr-only">{title}</caption><thead><tr><th scope="col">الفترة</th>{series.map(s=><th scope="col" key={s.label}>{s.label} ({unit})</th>)}</tr></thead><tbody>{labels.map((l,i)=><tr key={i}><th scope="row">{l}</th>{series.map(s=><td key={s.label}>{finiteCount(s.values[i])}</td>)}</tr>)}</tbody></table></div></details>
  </section>;
}
export function SegmentRing({ title, items, unit = 'تجربة' }: { title: string; items: { label: string; value: number; color?: string }[]; unit?: string }) {
  const total=items.reduce((sum,it)=>sum+finiteCount(it.value),0), r=64,c=2*Math.PI*r;
  let offset=0;
  return <section className="vg-ring-chart" aria-label={title}><h3>{title}</h3><div className="vg-ring-layout"><div className="vg-ring-visual"><svg viewBox="0 0 170 170" role="img" aria-label={title+': '+total+' '+unit}><circle cx="85" cy="85" r="76" className="vg-ring-guide"/><circle cx="85" cy="85" r={r} className="vg-ring-track"/>{items.map((it,i)=>{const value=finiteCount(it.value);if(!value)return null;const length=total?value/total*c:0,gap=length?Math.min(9,length*.18):0;const start=offset;offset+=length;return <circle key={it.label} className="vg-ring-segment" cx="85" cy="85" r={r} fill="none" stroke={it.color||colors[i%colors.length]} strokeWidth="11" strokeLinecap="round" strokeDasharray={`${Math.max(0,length-gap)} ${c}`} strokeDashoffset={-start} transform="rotate(-90 85 85)" opacity={value?1:0}><title>{it.label}: {value}</title></circle>})}</svg><div><b dir="ltr">{total}</b><small>{unit}</small></div></div><ul>{items.map((it,i)=><li key={it.label}><i style={{background:it.color||colors[i%colors.length]}}/><span>{it.label}</span><strong>{finiteCount(it.value)}</strong><small>{total?Math.round(finiteCount(it.value)/total*100):0}%</small></li>)}</ul></div>{!total&&<small className="vg-chart-empty-note">لا توجد سجلات بعد؛ ستظهر النسب مع أول تجربة.</small>}</section>;
}
export function MetricBars({ items, label = 'توزيع المؤشرات' }: { items: { label: string; value: number }[]; label?: string }) {
  const max=Math.max(1,...items.map(i=>finiteCount(i.value)));
  return <section className="vg-metric-bars" aria-label={label}><h3>{label}</h3><div>{items.map((it,i)=><div className="vg-metric-bar" key={it.label}><span>{it.label}</span><div><i style={{width:Math.max(0,finiteCount(it.value)/max*100)+'%',background:colors[i%colors.length]}}/></div><b dir="ltr">{finiteCount(it.value)}</b></div>)}</div></section>;
}
export function lastSevenDayActivity(runs: any[], now = new Date()) {
  const days=Array.from({length:7},(_,i)=>{const d=new Date(now);d.setHours(0,0,0,0);d.setDate(d.getDate()-6+i);return d});
  const sameDay=(value:unknown,day:Date)=>{if(typeof value!=='string')return false;const d=new Date(value);return Number.isFinite(d.getTime())&&d.getFullYear()===day.getFullYear()&&d.getMonth()===day.getMonth()&&d.getDate()===day.getDate()};
  return { labels:days.map(d=>d.toLocaleDateString('ar-YE',{weekday:'short'})), series:[
    {label:'بدأت',values:days.map(day=>runs.filter(r=>sameDay(r.createdAt,day)).length),color:colors[1]},
    {label:'اكتملت',values:days.map(day=>runs.filter(r=>sameDay(r.finishedAt,day)).length),color:colors[0]},
  ] };
}
