import {Crown, Trophy, ShieldCheck, ArrowLeft} from 'lucide-react';

type Leader = {username: string; points: number};
type TopFiveProps = {entries: Leader[] | null; loading: boolean; error: boolean};

function displayName(name: string, rank: number) {
  return /^demo_[a-z0-9]+$/i.test(name) ? `مستخدم تجريبي ${rank}` : name;
}
function LeaderCard({entry, rank}: {entry: Leader; rank: number}) {
  const name = displayName(entry.username, rank);
  return <li className={`top5-entry top5-rank-${rank}`}>
    <div className="top5-place"><span>{rank > 3 ? <b className="top5-badge">{rank}</b> : <>المركز <b>{rank}</b></>}</span>{rank === 1 ? <span className="top5-insignia" aria-hidden="true"><ShieldCheck className="top5-shield" size={16}/><Crown size={20}/></span> : rank < 4 ? <Trophy aria-hidden="true" size={17}/> : null}</div>
    <div className="top5-person"><span className="top5-orbit">{rank === 1 && <svg className="top5-radar" viewBox="0 0 100 100" aria-hidden="true"><circle cx="50" cy="50" r="44" fill="none" stroke="currentColor" strokeWidth="1.5" strokeDasharray="5 7"/><circle cx="50" cy="50" r="36" fill="none" stroke="currentColor" strokeWidth=".8" strokeDasharray="2 5"/></svg>}<span className="top5-avatar" aria-hidden="true">{name.startsWith('مستخدم تجريبي') ? 'RS' : String(name || '?').slice(0,2).toUpperCase()}</span></span><bdi className="top5-name">{name}</bdi></div>
    <div className="top5-score"><i className="top5-score-dot" aria-hidden="true"/><strong>{Number(entry.points).toLocaleString('ar')}</strong><span>نقطة</span></div>
  </li>;
}
export function TopFive({entries, loading, error}: TopFiveProps) {
  const list = (entries || []).slice(0,5);
  return <section className="top5-board" aria-labelledby="top5-heading">
    <span className="top5-floor" aria-hidden="true"/>
    <header className="top5-header"><div><span className="top5-eyebrow"><Trophy size={15} aria-hidden="true"/> تصنيف المختبرات</span><h2 id="top5-heading" lang="en" dir="ltr">TOP <span>5</span></h2><p>الأعلى نقاطًا في المختبرات المكتملة</p></div><span className="top5-live"><i/> الترتيب المباشر</span></header>
    {loading && !entries ? <p className="top5-status" role="status">جارٍ تحميل الترتيب…</p> : error && !entries ? <p className="top5-status" role="status">تعذر تحميل الترتيب حاليًا.</p> : list.length === 0 ? <p className="top5-status">لا توجد نتائج مكتملة بعد.</p> : <>
      <ol className="top5-podium">{list.slice(0,3).map((entry,i)=><LeaderCard key={entry.username} entry={entry} rank={i+1}/>)}</ol>
      {list.length>3 && <ol className="top5-others" start={4}>{list.slice(3,5).map((entry,i)=><LeaderCard key={entry.username} entry={entry} rank={i+4}/>)}</ol>}
    </>}
  </section>;
}
export function ChallengesCard({available,onExplore}:{available:boolean;onExplore:()=>void}) {
  return <section className="challenge-promo" aria-labelledby="challenge-promo-title">
    <span className="challenge-icon"><ShieldCheck size={23} aria-hidden="true"/></span><div className="challenge-copy"><span className="challenge-kicker">NEXT CHALLENGE</span><h2 id="challenge-promo-title">تحديات جديدة قادمة قريبًا</h2><p>استعد لاختبار مهاراتك في المختبرات التفاعلية.</p></div>
    <button type="button" className="challenge-action" disabled={!available} onClick={onExplore}>{available?'استكشف المختبرات المتاحة':'لا توجد مختبرات متاحة الآن'} <ArrowLeft size={16} aria-hidden="true"/></button>
  </section>;
}
