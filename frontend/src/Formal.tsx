/** RayatSecure approved identity adapter. Export names stay stable for the existing platform. */
import { useId, type ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { ParticleNet, GlobeField } from './scenes';
import { ArrowLeft, GraduationCap, FlaskConical, Trophy, Route } from 'lucide-react';
import { CoreArtwork, ShapeBackdrop } from './Brand';
import { MetricBars } from './Charts';
export function FormalMonolith({ compact=false }: {compact?:boolean;tone?:'dark'|'light'}) { return <CoreArtwork compact={compact}/>; }
/** Navigation is now a single, merged top header in Navigation.tsx. */
export function FormalNav() { return null; }
export function FormalStat({label,value,note}:{label:string;value:string|number;note?:string}) {return <div className="formal-stat vg-surface"><ShapeBackdrop kind="lens"/><span>{label}</span><b dir="ltr">{value}</b>{note&&<small>{note}</small>}</div>}
export function FormalStatRow({children}:{children:ReactNode}) {return <div className="formal-stat-row">{children}</div>}
export function FormalGauge({value,label,sub}:{value:number;label:string;sub?:string}) {
  const pct=Math.max(0,Math.min(100,Math.round(Number.isFinite(value)?value:0))),r=52,c=2*Math.PI*r;
  const id='gauge'+useId().replace(/[^a-zA-Z0-9]/g,'');
  return <div className="formal-gauge" role="group" aria-label={label+': '+pct+'%'}><svg viewBox="0 0 140 140" aria-hidden="true"><defs><linearGradient id={id}><stop stopColor="var(--gauge-a)"/><stop offset="1" stopColor="var(--gauge-b)"/></linearGradient></defs><circle cx="70" cy="70" r="60" className="vg-ring-guide"/><circle cx="70" cy="70" r={r} className="vg-ring-track" strokeWidth="6"/><circle cx="70" cy="70" r={r} fill="none" stroke={`url(#${id})`} strokeWidth="6" strokeLinecap="round" strokeDasharray={`${c*pct/100} ${c}`} transform="rotate(-90 70 70)"/></svg><b dir="ltr">{pct}%</b><span>{label}</span>{sub&&<small>{sub}</small>}</div>;
}
export const FormalBars=MetricBars;
export function FormalWelcomeBanner({name}:{name?:string}) {
  return <section className="formal-welcome vg-surface" aria-label="خطوتك القادمة واضحة"><ShapeBackdrop kind="wing"/><div className="formal-welcome-copy"><span className="eyebrow">خطوتك القادمة واضحة</span><h2>{name?`أهلًا ${name}، جاهز لتحدٍّ جديد؟`:'أهلًا بك، جاهز لتحدٍّ جديد؟'}</h2><p>ابنِ معرفة أعمق، واختبر مهارتك. تقدّمك محفوظ في كل خطوة.</p><div className="actions"><Link to="/paths" className="button primary">واصل التعلّم <ArrowLeft size={16}/></Link><Link to="/" className="button secondary">استكشف المختبرات</Link></div></div><div className="formal-welcome-art"><CoreArtwork compact/><GlobeField className="vg-welcome-globe" height={260}/></div></section>;
}
export function FormalGuide() {
  const steps=[['01','البيانات الأساسية','الاسم والتخصص والمستوى'],['02','هيكل الدرس','الوحدات وتوزيع العناصر'],['03','المحتوى','الشروح والفيديو والأسئلة'],['04','المراجعة','الجاهزية ثم الإصدار']];
  return <section className="formal-guide" aria-label="دليل مزوّد المحتوى"><div className="formal-guide-head"><span className="eyebrow">دليل المزوّد</span><h3>من الفكرة إلى لاب منشور</h3></div><div className="formal-guide-steps">{steps.map(([n,title,sub])=><div key={n}><i>{n}</i><b>{title}</b><small>{sub}</small></div>)}</div></section>;
}
export function FormalThumb({tone=0}:{tone?:number}) { const colors=['var(--tone-1)','var(--tone-2)','var(--tone-3)','var(--tone-4)'];return <svg className="formal-thumb" viewBox="0 0 320 180" aria-hidden="true"><ellipse cx="160" cy="144" rx="95" ry="19" fill={colors[tone%4]} opacity=".04"/><g fill="none" stroke={colors[tone%4]}><path d="M90 55 157 34 229 55 229 132 160 152 90 132Z" opacity=".35"/><path d="M157 34 157 114 90 132M157 114 229 132" opacity=".35"/><path d="M113 70 143 60V99L113 110ZM173 60 207 70V110L173 99Z" strokeWidth="1.5"/><path d="M152 137 160 141 169 137" strokeWidth="2"/></g></svg>}
export function FormalAuthArt({title,text}:{title:string;text:string}) {
  return <div className="formal-auth-art"><ParticleNet className="vg-auth-net" height={860}/><span className="formal-auth-eyebrow">معرفة عميقة. تجربة عملية.</span><h1>تعلّم بفهم.<br/>طبّق بثقة.<br/><em>وابنِ مسارك.</em></h1><p>{text||title}</p><div className="actions"><Link to="/paths" className="button primary"><Route size={16}/> اكتشف المسارات</Link></div><div className="vg-auth-features">{[[GraduationCap,'تعلّم جامعي','معرفة تؤسّس لمستقبلك'],[FlaskConical,'مختبرات عملية','تجارب تصقل مهارتك'],[Trophy,'تقدّم واضح','خطوات تُبنى على إنجازك']].map(([Icon,a,b],i)=>{const I=Icon as typeof Trophy;return <div key={i}><I size={21}/><strong>{a as string}</strong><small>{b as string}</small></div>})}</div></div>;
}
