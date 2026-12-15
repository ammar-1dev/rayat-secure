import { Link } from "react-router-dom";
import { AreaChart, MetricBars, SegmentRing } from "./Charts";
import { Heading, Loading, ErrorBox, Empty, useData, useAuth } from "./ui";
import "./studio.css";

function Table({ head, rows }: { head: string[]; rows: any[][] }) {
 return <div className="table-wrap" tabIndex={0} role="region" aria-label={head.join("، ")}><table><caption className="sr-only">{head.join('، ')}</caption><thead><tr>{head.map((h,i)=><th scope="col" key={i}>{h}</th>)}</tr></thead><tbody>{rows.map((row,i)=><tr key={i}>{row.map((cell,j)=><td key={j}>{cell}</td>)}</tr>)}</tbody></table></div>;
}

/** Suggestion #6 — doctor analytics that supports teaching decisions. */
export function DoctorAnalyticsPage() {
  const q = useData<any>("/manage/analytics");
  const d = q.data,{user}=useAuth();
  const admin=user?.role==='Admin'||user?.role==='SuperAdmin';
  const labLink=(x:any)=><Link to={'/labs/'+x.labId}>{x.lab}</Link>;
  return (
    <div className="studio-page">
      <Heading eyebrow="D06" title="لوحة تحليل الدكتور" text="أكثر الأسئلة إخفاقًا، الأقسام الأبطأ، نسبة إكمال كل لاب، الطلاب الذين يحتاجون دعمًا، مقارنة الغرف، وتطور الأداء خلال الفصل. بيانات حقيقية من سجل المحاولات." />
      {q.loading && <Loading />}
      {q.error && <ErrorBox text={q.error} retry={q.reload} />}
      {d && (
        <>
          <div className="studio-kpis">
            <div><b>{d.summary.attempts}</b><span>محاولة مُسلّمة</span></div>
            <div><b>{d.summary.average}%</b><span>متوسط النتيجة</span></div>
            <div><b>{d.summary.passed}</b><span>محاولة ناجحة</span></div>
            <div><b>{d.summary.needSupport}</b><span>طالب يحتاج دعمًا</span></div>
          </div>

          <div className="vg-admin-overview"><AreaChart title="تطوّر الأداء أسبوعيًا" labels={d.trend.map((x:any)=>new Date(x.week).toLocaleDateString('ar-YE',{day:'numeric',month:'short'}))} series={[{label:'متوسط النتائج',values:d.trend.map((x:any)=>x.average)}]} unit="%" ceiling={100}/><SegmentRing title="حالة التقييمات" unit="محاولة" items={[{label:'ناجحة',value:d.summary.passed},{label:'غير مجتازة',value:Math.max(0,d.summary.attempts-d.summary.passed)}]}/></div>
          <MetricBars label="نسبة إكمال المختبرات (%)" items={d.completion.map((x:any)=>({label:x.lab,value:x.rate}))}/>
          <section className="studio-panel"><h2>الأسئلة الأكثر إخفاقًا</h2>
            {d.hardest.length === 0 ? <Empty title="لا توجد بيانات بعد" /> :
              <Table head={["السؤال", "المحاولات", "الصحيحة", "نسبة الخطأ"]} rows={d.hardest.map((x: any) => [x.text?.slice(0, 90) || x.questionId, x.total, x.correct, Math.round(100 * (1 - x.correct / x.total)) + "%"])} />}
          </section>

          <div className="analytics-columns">
            <section className="studio-panel"><h2>الأقسام الأطول زمنًا</h2>
              <Table head={["المختبر", "متوسط الدقائق", "المحاولات"]} rows={d.slowest.map((x: any) => [labLink(x), x.averageMinutes, x.attempts])} />
            </section>
            <section className="studio-panel"><h2>نسبة إكمال المختبرات</h2>
              <Table head={["المختبر", "بدأ", "أكمل", "النسبة"]} rows={d.completion.map((x: any) => [labLink(x), x.started, x.completed, x.rate + "%"])} />
            </section>
          </div>

          <section className="studio-panel"><h2>طلاب يحتاجون دعمًا</h2>
            {d.support.length === 0 ? <Empty title="لا يوجد طالب تحت العتبة حاليًا" /> :
              <Table head={["الطالب", "المتوسط", "محاولات غير ناجحة", "تحذيرات المراقبة"]} rows={d.support.map((x: any) => [x.student, x.average + "%", x.failed, x.warnings])} />}
          </section>

          <div className="analytics-columns">
            <section className="studio-panel"><h2>مقارنة الغرف</h2>
              <Table head={["الغرفة", "المحاولات", "المتوسط", "الناجح"]} rows={d.rooms.map((x: any) => [<Link to={"/rooms/"+x.roomId}>{String(x.roomId).slice(0,8)}</Link>, x.attempts, x.average + "%", x.passed])} />
            </section>
            <section className="studio-panel"><h2>تطور الأداء أسبوعيًا</h2>
              <Table head={["الأسبوع", "المحاولات", "المتوسط"]} rows={d.trend.map((x: any) => [new Date(x.week).toLocaleDateString("ar"), x.attempts, x.average + "%"])} />

            </section>
          </div>
          <div className="notice"><strong>كيف تستخدم هذه المؤشرات؟</strong><p>العينة: {d.summary.attempts} محاولة مسلّمة، حتى {new Date(d.generatedAtUtc).toLocaleString('ar')}. الاتجاه الأسبوعي يعرض الأسابيع التي تحتوي سجلات، لا أسابيع مصطنعة. نسبة الإكمال هنا تعني الرحلات المنتهية من الرحلات التي بدأت؛ لا تقيس وحدها إتقان كل سؤال.</p><p>ابدأ بالأسئلة الأعلى خطأً، وافتح المختبر من جدول الإكمال لمراجعة شرحه. للطالب تحت عتبة 60%، نظّم متابعة تعليمية عبر قنوات الجامعة؛ تنبيه المراقبة ليس حكم غش تلقائيًا.</p></div>
          <div className="studio-quick"><Link to="/rooms">متابعة الغرف التعليمية</Link>{admin&&<Link to="/admin/reports">تقارير PDF و Excel</Link>}{user?.role==='SuperAdmin'&&<Link to="/ops">مركز العمليات</Link>}</div>
        </>
      )}
    </div>
  );
}

/** Suggestion #10 — platform operations centre built on the audit trail. */
export function OpsCenterPage() {
  const q = useData<any>("/manage/ops");
  const d = q.data;
  return (
    <div className="studio-page">
      <Heading eyebrow="D10 / العمليات" title="مركز عمليات ومراقبة المنصة" text="حالة الخادم والخدمات، استهلاك CPU/RAM، الجلسات النشطة، أخطاء التطبيق، محاولات الدخول الفاشلة، حدود المعدل، حالة سلسلة التدقيق وآخر عيّنات الضغط. بلا أسرار أو كلمات مرور." />
      {q.loading && <Loading />}
      {q.error && <ErrorBox text={q.error} retry={q.reload} />}
      {d && (
        <>
          <div className={"quality-verdict " + (d.health.auditChainValid && d.health.database ? "ok" : "bad")}>
            <b>{d.health.auditChainValid && d.health.database ? "✅ الحالة العامة سليمة" : "⚠ راجع المؤشرات أدناه"}</b>
            <span>قاعدة البيانات: {d.health.database ? "متصلة" : "غير متصلة"} · سلسلة التدقيق: {d.health.auditChainValid ? "سليمة" : "مكسورة"} ({d.health.auditEvents} حدث / {d.health.auditFiles} ملف)</span>
          </div>
          <div className="studio-kpis">
            <div><b>{d.resources.workingMiB} MiB</b><span>ذاكرة العمل</span></div>
            <div><b>{Math.round(d.resources.pressure * 100)}%</b><span>ضغط الميزانية</span></div>
            <div><b>{Math.round(d.resources.cpuFraction * 100)}%</b><span>CPU</span></div>
            <div><b>{d.activeSessions}</b><span>جلسات نشطة</span></div>
            <div><b>{d.loginFailuresLast24h}</b><span>دخول فاشل / 24س</span></div>
            <div><b>{d.serverErrorsLast24h}</b><span>خطأ خادم / 24س</span></div>
          </div>
          <div className="analytics-columns">
            <section className="studio-panel"><h2>الأحداث حسب التصنيف</h2>
              <Table head={["التصنيف", "العدد"]} rows={Object.entries(d.categories).sort((a: any, b: any) => b[1] - a[1]).map(([k, v]: any) => [k, v])} />
            </section>
            <section className="studio-panel"><h2>أكثر العمليات</h2>
              <Table head={["العملية", "العدد"]} rows={Object.entries(d.actions).sort((a: any, b: any) => b[1] - a[1]).slice(0, 14).map(([k, v]: any) => [k, v])} />
            </section>
          </div>
          <section className="studio-panel"><h2>عيّنات الضغط المستمرة</h2>
            {d.pressureSamples.length === 0 ? <Empty title="لا توجد عيّنات بعد" /> :
              <Table head={["الوقت", "الذاكرة MiB", "الضغط", "CPU"]} rows={d.pressureSamples.map((x: any) => [new Date(x.at).toLocaleTimeString("ar"), x.workingMiB, x.pressure, x.cpuFraction])} />}
          </section>
          <div className="studio-quick"><Link to="/owner/audit">سجل التدقيق الكامل والتحقق</Link><Link to="/admin/monitoring">مراقبة الاختبارات</Link><Link to="/owner/backups">النسخ الاحتياطي</Link></div>
        </>
      )}
    </div>
  );
}
