import { CheckCircle2, AlertTriangle, ArrowLeft } from "lucide-react";
const cents = (v: any) => Math.round((Number(v) || 0) * 100);
const sum = (xs: any[], f: (x: any) => any) =>
  xs.reduce((n, x) => n + cents(f(x)), 0) / 100;
export function sectionBudget(s: any, candidate?: any) {
  const items: any[] = (s.practice || []).map((p: any) => ({
    id: p.id,
    label: "تدريب: " + p.text,
    points: p.points,
  }));
  for (const b of s.blocks || []) {
    items.push({
      id: b.id,
      label: "كتلة: " + (b.title || b.kind),
      points: b.points,
    });
    for (const cp of b.checkpoints || [])
      items.push({
        id: cp.id,
        label: `${b.title || "فيديو"} / سؤال فيديو عند ${cp.seconds}ث: ${cp.question.text}`,
        points: cp.points,
      });
  }
  if (!s.blocks?.length){
    const flags=s.type==='Task'?(s.managed?.shared?(candidate||s.managed.choices?.[0])?.flags:s.flags?.length?s.flags:s.taskVariants?.find((v:any)=>v.flags?.length)?.flags):null;
    if(flags?.length)items.unshift(...flags.map((f:any)=>({id:f.id,label:'فلاغ: '+f.title,points:f.points})));
    else items.unshift({id:s.id,label:'النشاط الأساسي',points:Math.max(0,(cents(s.points)-cents(sum(s.practice||[],(p:any)=>p.points)))/100)});
  }
  return {
    allowed: Number(s.points) || 0,
    used: sum(items, (p: any) => p.points),
    items,
  };
}
export const sectionBudgets=(s:any)=>s.managed?.shared&&s.managed.choices?.length?s.managed.choices.map((c:any)=>({...sectionBudget(s,c),candidateId:c.exerciseId,candidateTitle:c.title})): [sectionBudget(s)];
function BudgetNumbers({ allowed, used }: any) {
  const delta = (cents(allowed) - cents(used)) / 100;
  return (
    <div className="budget-numbers">
      <span>
        المسموح <b>{allowed}</b>
      </span>
      <span>
        الموزع <b>{used}</b>
      </span>
      <span className={delta < 0 ? "danger-text" : delta > 0 ? "" : "green"}>
        {delta < 0 ? "التجاوز" : "المتبقي"} <b>{Math.abs(delta)}</b>
      </span>
    </div>
  );
}
export function SectionBudget({ section: s }: any) {
  return <>{sectionBudgets(s).map((b:any,i:number)=><CandidateBudget key={b.candidateId||i} section={s} budget={b}/>)}</>;
}
function CandidateBudget({section:s,budget:b}:any){
  const
    over = cents(b.used) > cents(b.allowed);
  return (
    <section
      className={"budget-panel " + (over ? "over" : "")}
      aria-label={"ميزانية " + s.title}
    >
      <h3>
        {over ? <AlertTriangle size={19} /> : <CheckCircle2 size={19} />}{" "}
        ميزانية القسم: {s.title}{b.candidateTitle?' / البديل: '+b.candidateTitle:''}
      </h3>
      <BudgetNumbers {...b} />
      <p>
        {over
          ? "خفّض نقاط العناصر التالية أو ارفع ميزانية القسم والوحدة والمختبر. يمكن حفظ المسودة، لكن النشر ممنوع حتى تصحيح التوزيع."
          : b.used < b.allowed
            ? "وزع المتبقي قبل النشر. الحفظ يحفظ المسودة ولا يعني أنها جاهزة للنشر."
            : "توزيع القسم متوازن."}
      </p>
      <div className="budget-items">
        {b.items.map((p:any) => (
          <div key={p.id}>
            <span>{p.label}</span>
            <strong>{p.points} نقطة</strong>
          </div>
        ))}
      </div>
    </section>
  );
}
export function BudgetOverview({ lab, definition: d, onSelect }: any) {
  const rows: any[] = [
    {
      id: "lab",
      title: "ميزانية المختبر",
      allowed: lab.totalPoints,
      used: sum(
        [...d.modules, ...(d.finalTest ? [d.finalTest] : [])],
        (m: any) => m.points,
      ),
    },
  ];
  for (const m of d.modules) {
    rows.push({
      id: m.id,
      title: "الوحدة: " + m.name,
      allowed: m.points,
      used: sum(m.sections, (s: any) => s.points),
    });
    for (const s of m.sections)for(const [i,b] of sectionBudgets(s).entries())
      rows.push({
        id: s.id+':'+i,
        sectionId: s.id,
        title: m.name + " ← " + s.title+(b.candidateTitle?' / '+b.candidateTitle:''),
        ...b,
      });
  }
  if (d.finalTest)
    rows.push({
      id: d.finalTest.id,
      sectionId: d.finalTest.id,
      title: "الاختبار النهائي",
      ...sectionBudget(d.finalTest),
    });
  const bad = rows.filter((r) => cents(r.allowed) !== cents(r.used));
  return (
    <details className="budget-overview" open={bad.length > 0 || undefined}>
      <summary>
        {bad.length ? (
          <>
            <AlertTriangle size={18} /> توزيع النقاط يحتاج مراجعة في{" "}
            {bad.length} موضع
          </>
        ) : (
          <>
            <CheckCircle2 size={18} /> ميزانية النقاط متوازنة
          </>
        )}
        <small>المسموح • الموزع • المتبقي</small>
      </summary>
      <div>
        {rows.map((r) => (
          <div
            className={"budget-row " + (r.used > r.allowed ? "over" : "")}
            key={r.id}
          >
            <div>
              <strong>{r.title}</strong>
              <BudgetNumbers allowed={r.allowed} used={r.used} />
            </div>
            {r.sectionId && (
              <button
                type="button"
                onClick={() => {
                  onSelect(r.sectionId);
                  setTimeout(
                    () =>
                      document
                        .getElementById("selected-section-budget")
                        ?.scrollIntoView({
                          behavior: "smooth",
                          block: "start",
                        }),
                    0,
                  );
                }}
              >
                تفاصيل القسم <ArrowLeft size={15} />
              </button>
            )}
          </div>
        ))}
      </div>
    </details>
  );
}
