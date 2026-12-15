import {Link} from 'react-router-dom';
import {Heading, useAuth, useData, Loading, ErrorBox} from './ui';
import './studio.css';
export function RoadmapPage(){
 const {user}=useAuth(),owner=user?.role==='SuperAdmin',admin=['Admin','SuperAdmin'].includes(user?.role||'');
 const q=useData<any>(user?'/studio/roadmap':null);
 return <div className="studio-page"><Heading eyebrow="تطور RayatSecure" title="من المعرفة إلى التجربة" text="ما توفره المنصة اليوم، وما يحتاج تجهيزًا إضافيًا قبل إتاحته. لا تعني الواجهة أن خدمة خارجية أو مختبرًا معزولًا يعمل بالفعل."/>
 {q.loading&&user&&<Loading/>}{q.error&&<ErrorBox text={q.error} retry={q.reload}/>}
 <div className="three-col">{[
 ['تعلّم منظم','مسارات ولابات وشروح وتحديات، مع نتائج ومراجعة وتقدّم مرتبط بسجل كل قسم.','/'],
 ['مصادر تعلم','مكتبة موارد تخضع للمراجعة، مع معاينة وتنزيل دون الحاجة إلى تبويبات أخرى.','/library'],
 ['تجربة مرتبطة بدورك','لوحة طالب وأدوات دكتور وإدارة؛ الأوامر المعروضة تتبع الصلاحيات ولا تمنح صلاحيات خادم إضافية.','/profile'],
 ].map(([title,text,to])=><section className="studio-card" key={title}><h2>{title}</h2><p>{text}</p><Link className="button secondary" to={to}>استكشف القسم</Link></section>)}</div>
 {q.data?.note&&<section className="studio-panel"><h2>مستجدات من إدارة المنصة</h2><p className="roadmap-notes">{q.data.note}</p></section>}
 <section className="studio-panel"><h2>قيد التخطيط، وليست خدمات مفعّلة</h2><p><b>مختبرات تشغيل معزولة:</b> تحتاج بيئة منفصلة وحدود موارد وشبكة وإعادة ضبط آمنة. لا تُشغّل أدوات الطلاب على خادم البيانات.</p><p><b>مساعد ذكي:</b> يحتاج مزوّدًا مصرحًا وسياسة خصوصية وميزانية وضوابط تمنع كشف الإجابات والبيانات الحساسة.</p></section>
 <section className="studio-panel"><h2>جودة قبل التوسع</h2><p>تراجع الإدارة الوضوح وسرعة التحميل وحالة التقدّم وصلاحيات الأدوار، وتنفّذ تجربة فعلية مع الطلاب والدكاترة قبل اعتماد إطلاق واسع. التحسين البصري وحده ليس شهادة أمن أو اعتمادًا أكاديميًا.</p></section>
 <div className="studio-quick"><Link to="/">فهرس المختبرات</Link>{user?.role==='Student'&&<><Link to="/student">ملخص تقدّمي</Link><Link to="/skills/matrix">مصفوفة المهارات</Link></>}{(admin||user?.role==='Doctor')&&<Link to="/studio">استوديو المحتوى</Link>}{admin&&<Link to="/studio/quality">فحص الجاهزية</Link>}{owner&&<Link to="/ops">مركز العمليات</Link>}</div></div>;
}
