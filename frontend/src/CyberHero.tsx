import { Link } from 'react-router-dom';
import { ArrowLeft, ShieldCheck, FlaskConical, GraduationCap, Route, BookOpen, Sparkles, ChevronDown } from 'lucide-react';
import { useAuth, useData } from './ui';
import { ShieldField, GlobeField } from './scenes';
export function CyberHero({total}:{total:number}) {
  const {user}=useAuth(),specialties=useData('/collections/Specialization');
  return <>
    <section className="vg-hero hero vg-surface vg-hero-r17" aria-labelledby="formal-hero-title">
      {/* طبقة مجسّم ثلاثي الأبعاد في الخلفية — غير تفاعلية، مع شفافية عالية */}
      <div className="vg-hero-scene" aria-hidden="true">
        <ShieldField height={520} className="vg-hero-scene-main"/>
        <GlobeField height={460} className="vg-hero-scene-globe"/>
      </div>
      <div className="hero-copy">
        <span className="eyebrow vg-eyebrow-live"><i className="status-dot"/> مساحتك للتعلّم والتحدّي <b className="vg-energy-pill"><Sparkles size={12}/>R17</b></span>
        <h1 id="formal-hero-title">معرفة تُعمّق فهمك.<br/><em>وتجربة تصنع مهارتك.</em></h1>
        <p>من التعلّم الجامعي إلى المختبر العملي؛ اجمع المعرفة والتطبيق في مساحة واحدة، وواصل رحلتك من حيث أنت.</p>
        <div className="actions">
          <Link className="button primary vg-glow-btn" to={user?.role==='Student'?'/student':user?'/paths':'/register'}>ابدأ خطوتك التالية <ArrowLeft size={17}/></Link>
          <a className="button secondary" href="#catalog">استكشف المختبرات</a>
        </div>
        <div className="vg-hero-metrics">
          <span className="vg-metric-chip"><b dir="ltr">{total}</b> مختبر منشور</span>
          <span className="vg-metric-chip"><b dir="ltr">{specialties.error?'—':specialties.data?.length??'—'}</b> تخصص تعليمي</span>
          <span className="vg-stat-safe"><ShieldCheck size={15}/> تعلّم مسؤول</span>
        </div>
      </div>
      <a className="vg-hero-cue" href="#catalog" aria-label="انتقل للمحتوى"><ChevronDown size={18}/></a>
      <span className="vg-hero-foot">LEARN. PRACTICE. EVOLVE.</span>
      <span className="vg-hero-coord" aria-hidden="true">31°54′N · 35°12′E · SECURE·CHANNEL</span>
    </section>
    <div className="formal-feature-row">{[[GraduationCap,'التعلّم الجامعي','معرفة منظّمة تتصل بما تدرسه.'],[FlaskConical,'تجربة عملية','طبّق المهارة في مختبرات تعليمية.'],[Route,'مسارات مترابطة','اختر خطوتك التالية بثقة.'],[BookOpen,'مكتبة المعرفة','موارد معتمدة تدعم تعلّمك.']].map(([Icon,title,text],i)=>{const I=Icon as typeof BookOpen;return <article className="formal-feature vg-feature-r17" key={i}><span className="vg-feature-icon"><I size={21}/></span><div><h3>{title as string}</h3><p>{text as string}</p></div><small className="vg-feature-index">0{i+1}</small></article>})}</div>
  </>;
}
