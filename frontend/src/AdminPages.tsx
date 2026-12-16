import { useAutoTour } from "./tours";
import { friendlyDeviceName } from "./deviceLabel.mjs";
import { TOUR_DASHBOARD, TOUR_USERS } from "./tour-data";
import {AccountEdit} from "./AccountEdit";
import {academicLabel} from "./Academic";
import { FormalGauge, FormalBars } from "./Formal";
import { ShapeBackdrop } from "./Brand";
import { AreaChart, SegmentRing, MetricBars } from "./Charts";
import {LabCreateWizard} from "./LabCreateWizard";
import {RegistrationSetupNotice} from "./Policy";
import {AccountCreate} from "./AccountCreate";
import { useEffect, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import {
  Plus,
  Users,
  FlaskConical,
  DoorOpen,
  UserCheck,
  Trophy,
  Eye,
  Edit3,
  Archive,
  Check,
  KeyRound,
} from "lucide-react";
import { api } from "./api";
import {
  useAuth,
  useData,
  usePagedList,
  useAction,
  useToast,
  Heading,
  Field,
  Modal,
  Loading,
  Empty,
  ErrorBox,
  Badge,
  SearchInput,
  Pager,
  date,
  LoadingBlock,
} from "./ui";
export function AdminDashboard() {
  useAutoTour(TOUR_DASHBOARD);
  const q=useData('/manage/stats'),analytics=useData('/manage/analytics');
  const s=q.data||{},a=analytics.data,attempts=Number(a?.summary?.attempts||0),passed=Number(a?.summary?.passed||0);
  return <>
    <RegistrationSetupNotice/>
    <Heading eyebrow="مركز التحكّم" title="لوحة الإدارة" text="نظرة واضحة على التعلّم، المحتوى، والمستخدمين."><Link className="button primary" to="/admin/labs"><Plus size={16}/> إدارة المحتوى</Link></Heading>
    {q.loading?<LoadingBlock lines={3} height={44}/>:q.error?<ErrorBox text={q.error} retry={q.reload}/>:<div className="stats vg-admin-stats" data-tour="stats">{[
      ['students','الطلاب',Users,'حسابات الطلاب المسجّلة'],['pending','بانتظار الموافقة',UserCheck,'طلبات تحتاج مراجعتك'],['labs','المختبرات',FlaskConical,'المحتوى العام غير المؤرشف'],['rooms','الغرف',DoorOpen,'كل الغرف المسجّلة'],
    ].map(([key,text,Icon,note]:any)=><div className="vg-surface" key={key}><ShapeBackdrop kind="lens"/><span><Icon size={15}/>{text}</span><strong dir="ltr">{s[key]??'—'}</strong><small>{note}</small></div>)}</div>}
    {analytics.loading?<LoadingBlock lines={6} height={22}/>:analytics.error?<ErrorBox text={analytics.error} retry={analytics.reload}/>:a&&<div className="vg-admin-overview" data-tour="chart"><AreaChart title="تطوّر الأداء الأسبوعي" labels={(a.trend||[]).map((x:any)=>new Date(x.week).toLocaleDateString('ar-YE',{day:'numeric',month:'short'}))} series={[{label:'متوسط النتائج',values:(a.trend||[]).map((x:any)=>Number(x.average)||0)}]} unit="%" ceiling={100}/><SegmentRing title="نتائج التقييمات" unit="محاولة" items={[{label:'ناجحة',value:passed},{label:'لم تتجاوز حد النجاح',value:Math.max(0,attempts-passed),color:'var(--tone-3)'}]}/></div>}
    <div className="vg-dashboard-secondary"><MetricBars label="حجم المنصة" items={[{label:'الطلاب',value:Number(s.students||0)},{label:'المختبرات',value:Number(s.labs||0)},{label:'الغرف',value:Number(s.rooms||0)},{label:'تجارب عامة مكتملة',value:Number(s.completed||0)}]}/><section className="vg-next-note"><span className="eyebrow">أولوياتك اليوم</span><h2>مساحة أفضل، بخطوة واضحة.</h2><p>راجع الطلبات، وأضف محتوى يصنع فرقًا. المؤشرات هنا تُقرأ من بيانات المنصة الفعلية.</p><div className="actions"><Link className="button secondary" to="/admin/users"><Users size={16}/> الحسابات والموافقات</Link><Link className="button secondary" to="/admin/reports">التقارير <Eye size={16}/></Link></div></section></div>
    <div className="two-col vg-admin-actions"><section className="panel"><span className="eyebrow">المحتوى التعليمي</span><h2>ابنِ تجربة تُحدث فرقًا</h2><p>أنشئ لابات واختبارات، واضبط ميزانية النقاط وشروط النجاح قبل النشر.</p><Link className="button primary" to="/admin/labs">إدارة المختبرات <FlaskConical size={16}/></Link></section><section className="panel"><span className="eyebrow">القرارات التعليمية</span><h2>من المؤشر إلى الخطوة التالية</h2><p>تعرّف على مواضع التعثّر، وادعم طلابك ببيانات المحاولات الفعلية.</p><Link className="button secondary" to="/analytics">التحليلات التفصيلية <Eye size={16}/></Link></section></div>
  </>;
}
export function UsersPage() {
  useAutoTour(TOUR_USERS);
  const { user } = useAuth(),
    [search, setSearch] = useState(""),
    [page, setPage] = useState(1),
    [approval, setApproval] = useState(""),
    [onlineFilter, setOnlineFilter] = useState(""),
    [staff, setStaff] = useState(false),
    [reset, setReset] = useState<any>(null),
    [editing,setEditing]=useState<any>(null),
    { busy, run } = useAction();
  const q = useData(
      "/users?page=" +
        page +
        "&search=" +
        encodeURIComponent(search) +
        (approval ? "&approval=" + approval : "") +
        (onlineFilter ? "&online=" + (onlineFilter === "online") : ""),
    ),
    ident = useData("/users/identity-requests");
  useEffect(() => {
    const timer = window.setInterval(q.reload, 15_000);
    return () => window.clearInterval(timer);
  }, [q.reload]);
  const update = (id: string, data: any) =>
    run(async () => {
      await api("/users/" + id, "PATCH", data);
      q.reload();
    }, "تم تحديث الحساب.");
  return (
    <>
      <Heading
        title="الحسابات والموافقات"
        text="إدارة الوصول ومراجعة بيانات الطلاب."
      >
        {(user?.role === "SuperAdmin" || user?.role === "Admin") && (
          <button className="primary" onClick={() => setStaff(true)}>
            <Plus size={18} />
            إنشاء حساب
          </button>
        )}
      </Heading>
      <div className="toolbar" data-tour="u-search">
        <SearchInput
          value={search}
          onChange={(s) => {
            setSearch(s);
            setPage(1);
          }}
          placeholder="اسم أو رقم جامعي…" data-tour="u-role"
        />
        <select
          aria-label="تصفية الحسابات حسب حالة الموافقة"
          value={approval}
          onChange={(e) => {
            setApproval(e.target.value);
            setPage(1);
          }}
        >
          <option value="">جميع الحالات</option>
          <option value="Pending">بانتظار الموافقة</option>
          <option value="Approved">معتمد</option>
          <option value="Rejected">مرفوض</option>
        </select>
        <select
          aria-label="تصفية الحسابات حسب الاتصال"
          value={onlineFilter}
          onChange={(e) => {
            setOnlineFilter(e.target.value);
            setPage(1);
          }}
        >
          <option value="">كل حالات الاتصال</option>
          <option value="online">المتصلون الآن</option>
          <option value="offline">غير المتصلين</option>
        </select>
      </div>
      <p className="presence-explainer" role="note">
        تتحدّث حالة الاتصال كل 15 ثانية، وقد تتأخر إزالة المنقطع فجأة حتى 90 ثانية. اسم الجهاز تقديري من النظام والمتصفح؛ المتصفح لا يكشف الاسم الشخصي الذي عيّنه صاحبه. نعرض معرّف الجهاز بدل IP لأن عنوان الوسيط قد لا يكون عنوان المستخدم الحقيقي.
      </p>
      {q.loading && !q.data ? (
        <Loading />
      ) : q.error && !q.data ? (
        <ErrorBox text={q.error} retry={q.reload} />
      ) : (
        <>
          {q.loading && <small className="presence-refreshing" role="status">جارٍ تحديث حالات الاتصال…</small>}
          {q.error && <ErrorBox text={'تعذّر تحديث القائمة؛ المعروض آخر بيانات محمّلة. '+q.error} retry={q.reload} />}
          <div className="table-wrap" tabIndex={0} role="region" aria-label="الحسابات والموافقات وحالة الاتصال">
            <table className="vg-users-table">
              <caption className="sr-only">الحسابات والموافقات وإجراءات كل حساب</caption>
              <thead>
                <tr>
                  <th scope="col">المستخدم</th>
                  <th scope="col">الاتصال الآن</th>
                  <th scope="col">الرقم الجامعي</th>
                  <th scope="col">الدور / الحالة</th>
                  <th scope="col">الإجراءات</th>
                </tr>
              </thead>
              <tbody>
                {q.data?.items.length ? q.data.items.map((u: any) => (
                  <tr key={u.id}>
                    <td data-label="المستخدم">
                      <strong>{u.fullName}</strong>
                      <small className="block">@{u.username}</small>{u.email&&<small className="block account-email" dir="ltr">{u.email}</small>}
                    </td>
                    <td data-label="الاتصال الآن">
                      <div className="account-presence">
                        <span className={'account-presence-state'+(u.isOnline?' is-online':'')}>
                          <i aria-hidden="true" />{u.isOnline?'متصل الآن':'غير متصل'}
                        </span>
                        {u.isOnline&&<>
                          <small className="block account-device-name" title="اسم تقريبي من معلومات المتصفح، وليس اسم الجهاز الذي عيّنه مالكه.">الجهاز · {friendlyDeviceName(u.browserAgent)}</small>
                          <small className="block">معرّف المتصفح · <bdi className="account-device-id" dir="ltr" title={u.browserId||''}>{String(u.browserId||'').slice(0,8)}</bdi></small>
                          <small className="block">آخر نبضة · {u.lastSeenAt?new Date(u.lastSeenAt).toLocaleTimeString('ar-YE',{hour:'2-digit',minute:'2-digit',second:'2-digit'}):'—'}</small>
                        </>}
                      </div>
                    </td>
                    <td data-label="الهوية الأكاديمية">{u.universityId || "—"}{u.role === "Student" && <small className="block">{academicLabel(u.studyProgram,u.academicYear)}</small>}</td>
                    <td data-label="الدور والحالة">
                      <Badge value={u.role} /> <Badge value={u.approval} />
                      {!u.active && (
                        <span className="badge rejected">معطل</span>
                      )}
                    </td>
                    <td data-label="إجراءات الحساب">
                      <div className="actions">
                        {u.role === "Student" && u.approval === "Pending" && (
                          <>
                            <button
                              disabled={busy}
                              onClick={() =>
                                update(u.id, { approval: "Approved" })
                              }
                            >
                              قبول
                            </button>
                            <button
                              className="danger-text"
                              disabled={busy}
                              onClick={() =>
                                update(u.id, { approval: "Rejected" })
                              }
                            >
                              رفض
                            </button>
                          </>
                        )}
                        {u.role !== "SuperAdmin" &&
                          (user?.role === "SuperAdmin" ||
                            u.role === "Student") && (
                            <>
                              <button type="button" onClick={()=>setEditing(u)} aria-label={"تعديل بيانات "+u.username}><Edit3 size={16}/> تعديل البيانات</button>
                              <button
                                disabled={busy}
                                onClick={() => {
                                  if (confirm("تأكيد تغيير حالة الحساب؟"))
                                    update(u.id, { active: !u.active });
                                }}
                              >
                                {u.active ? "تعطيل" : "تفعيل"}
                              </button>
                              <button
                                onClick={() => setReset(u)}
                                title="إعادة تعيين كلمة المرور"
                              >
                                <KeyRound size={15} />
                              </button>
                            </>
                          )}
                        {u.role === "Admin" && user?.role === "SuperAdmin" && (
                          <button
                            disabled={busy}
                            onClick={() =>
                              update(u.id, { catalog: !u.catalog })
                            }
                          >
                            {u.catalog
                              ? "سحب صلاحية الكتالوج"
                              : "منح صلاحية الكتالوج"}
                          </button>
                        )}
                      </div>
                    </td>
                  </tr>
                )) : <tr><td colSpan={5} className="presence-empty">{onlineFilter==='online'?'لا يوجد مستخدمون متصلون الآن.':onlineFilter==='offline'?'لا توجد حسابات غير متصلة في هذه الصفحة.':'لا توجد حسابات مطابقة.'}</td></tr>}
              </tbody>
            </table>
          </div>
          <Pager
            total={q.data?.total || 0}
            size={30}
            page={page}
            onChange={setPage}
          />
        </>
      )}
      {ident.data?.length > 0 && (
        <section className="panel">
          <h2>طلبات الهوية الأكاديمية</h2>
          {ident.data.map((r: any) => (
            <div className="list-row" key={r.id}>
              <div>
                <strong>{r.username}</strong>
                <p>
                  {r.universityId} · {academicLabel(r.studyProgram,r.academicYear)}
                </p>
              </div>
              <div className="actions">
                {[true, false].map((v) => (
                  <button
                    key={String(v)}
                    disabled={busy}
                    onClick={() =>
                      run(async () => {
                        await api("/users/identity-requests/" + r.id, "POST", {
                          approve: v,
                        });
                        ident.reload();
                        q.reload();
                      }, "تمت المراجعة.")
                    }
                  >
                    {v ? "موافقة" : "رفض"}
                  </button>
                ))}
              </div>
            </div>
          ))}
        </section>
      )}
      {staff && <AccountCreate isOwner={user?.role==='SuperAdmin'} onClose={()=>setStaff(false)} onCreated={username=>{setStaff(false);setApproval('');setPage(1);setSearch(username);q.reload();}}/>}
      {editing&&<AccountEdit account={editing} onClose={()=>setEditing(null)} onSaved={()=>{setEditing(null);q.reload()}}/>}
      {reset && (
        <Modal
          title={"إعادة تعيين كلمة المرور: " + reset.username}
          onClose={() => setReset(null)}
        >
          <form
            onSubmit={(e) => {
              e.preventDefault();
              const password = String(
                new FormData(e.currentTarget).get("password"),
              );
              run(async () => {
                await api("/users/" + reset.id + "/reset-password", "POST", {
                  password,
                });
                setReset(null);
              }, "تم إبطال الجلسات وإعادة تعيين كلمة المرور.");
            }}
          >
            <Field label="كلمة مرور مؤقتة جديدة">
              <input
                name="password"
                type="password"
                minLength={12}
                required
                autoComplete="new-password"
              />
            </Field>
            <button className="primary" disabled={busy}>
              تأكيد إعادة التعيين
            </button>
          </form>
        </Modal>
      )}
    </>
  );
}
export function LabsPage() {
  const [search, setSearch] = useState(""),
    q = usePagedList("/manage/labs/paged?search=" + encodeURIComponent(search)),
    { user } = useAuth(),
    nav = useNavigate(),
    [create, setCreate] = useState(false),
    { busy, run } = useAction();
  const can = user?.role === "SuperAdmin" || user?.catalog;
  return (
    <>
      <Heading
        title="إدارة المختبرات"
        text="أنشئ، راجع، ثم انشر. المحتوى ثابت بعد أول نشر."
      >
        {can && (
          <button className="primary" onClick={() => setCreate(true)}>
            <Plus size={18} />
            إنشاء لاب
          </button>
        )}
      </Heading>
      <SearchInput value={search} onChange={setSearch} />
      {q.loading ? (
        <Loading />
      ) : q.error ? (
        <ErrorBox text={q.error} retry={q.reload} />
      ) : !q.data?.length ? (
        <Empty title="ابدأ بناء الكتالوج" text="لا توجد لابات حتى الآن." />
      ) : (
        <div className="table-wrap" tabIndex={0} role="region" aria-label="المختبرات وإجراءات الإدارة">
          <table>
            <thead>
              <tr>
                <th scope="col">المختبر</th>
                <th scope="col">النوع</th>
                <th scope="col">الميزانية</th>
                <th scope="col">الحالة</th>
                <th scope="col">الإجراءات</th>
              </tr>
            </thead>
            <tbody>
              {q.data
                .filter((l: any) => l.name.includes(search))
                .map((l: any) => (
                  <tr key={l.id}>
                    <td>
                      <strong>{l.name}</strong>
                      <small className="block">{l.minutes} دقيقة</small>
                    </td>
                    <td>
                      <Badge value={l.kind} />
                    </td>
                    <td>{l.totalPoints} نقطة</td>
                    <td>
                      <span
                        className={
                          "badge " + (l.published ? "approved" : "draft")
                        }
                      >
                        {l.published
                          ? "منشور"
                          : l.firstPublishedAt
                            ? "متوقف"
                            : "مسودة"}
                      </span>
                    </td>
                    <td>
                      {can && (
                        <div className="actions">
                          <Link
                            className="button secondary small"
                            to={"/builder/" + l.id}
                          >
                            <Edit3 size={15} />
                            الباني
                          </Link>
                          <button
                            disabled={busy}
                            onClick={() => {
                              if (
                                confirm(
                                  l.published
                                    ? "إيقاف إتاحة هذا المختبر؟"
                                    : "بعد النشر لن يمكن تعديل المحتوى. هل تريد النشر؟",
                                )
                              )
                                run(async () => {
                                  await api(
                                    "/manage/labs/" + l.id + "/publish",
                                    "POST",
                                    { published: !l.published },
                                  );
                                  q.reload();
                                }, "تم تحديث النشر.");
                            }}
                          >
                            {l.published ? "إيقاف" : "نشر"}
                          </button>
                          <button
                            className="icon danger-text"
                            title="أرشفة"
                            onClick={() => {
                              const name = prompt(
                                "للأرشفة، اكتب اسم المختبر: " + l.name,
                              );
                              if (name)
                                run(async () => {
                                  await api(
                                    "/manage/labs/" +
                                      l.id +
                                      "?name=" +
                                      encodeURIComponent(name),
                                    "DELETE",
                                  );
                                  q.reload();
                                }, "تمت الأرشفة.");
                            }}
                          >
                            <Archive size={17} />
                          </button>
                        </div>
                      )}
                    </td>
                  </tr>
                ))}
            </tbody>
          </table>
        </div>
      )}
      <Pager page={q.page} total={q.total} size={30} onChange={q.setPage} />
      {create && <LabCreateWizard onClose={()=>setCreate(false)} makeSection={newSection}/>}
    </>
  );
}
export function newSection(type = "Explanation", points = 10) {
  return {
    id: crypto.randomUUID(),
    title: type === "SectionTest" ? "اختبار جديد" : "قسم جديد",
    type,
    points,
    content: "",
    flagHash: "",
    taskMode: "ZipPool",
    taskVariants: [],
    test: {
      minutes: 15,
      count: 1,
      attempts: 3,
      cooldownMinutes: 0,
      passPercentage: 70,
      allowAnswerReview: true,
      penalties: [0, 10, 20],
    },
    questions: [],
  };
}
export function CollectionsPage({ kind }: { kind: string }) {
  const q = usePagedList("/manage/collections/" + kind + "/paged"),
    labs = useData("/manage/labs"),
    [edit, setEdit] = useState<any>(null),
    { busy, run } = useAction();
  return (
    <>
      <Heading
        title={({Path:"إدارة مسارات التعلّم",Category:"إدارة الفئات",Specialization:"إدارة التخصصات",AcademicLevel:"إدارة المستويات الدراسية",Difficulty:"إدارة الصعوبة"} as any)[kind]}
        text="ربط متعدد للّابات، دون فرض ترتيب للتعلّم."
      >
        <button
          className="primary"
          onClick={() =>
            setEdit({ name: "", description: "", active: true, labIds: [] })
          }
        >
          <Plus size={18} />
          إضافة
        </button>
      </Heading>
      {q.loading ? (
        <Loading />
      ) : q.error ? (
        <ErrorBox text={q.error} />
      ) : (
        <div className="three-col">
          {q.data?.map((x: any) => (
            <section className="panel" key={x.id}>
              <h2>{x.name}</h2>
              <p>{x.description}</p>
              <p>
                {x.labIds.length} لاب · {x.active ? "مفعّل" : "معطّل"}
              </p>
              <button onClick={() => setEdit({ ...x })}>تعديل</button>
            </section>
          ))}
        </div>
      )}
      <Pager page={q.page} total={q.total} size={30} onChange={q.setPage} />
      {edit && (
        <Modal title="إعدادات المجموعة" onClose={() => setEdit(null)}>
          <form
            onSubmit={(e) => {
              e.preventDefault();
              run(async () => {
                await api(
                  "/manage/collections/" + (edit.id || kind),
                  edit.id ? "PUT" : "POST",
                  edit,
                );
                setEdit(null);
                q.reload();
              }, "تم الحفظ.");
            }}
          >
            <Field label="الاسم">
              <input
                required
                minLength={3}
                value={edit.name}
                onChange={(e) => setEdit({ ...edit, name: e.target.value })}
              />
            </Field>
            <Field label="الوصف">
              <textarea
                value={edit.description}
                onChange={(e) =>
                  setEdit({ ...edit, description: e.target.value })
                }
              />
            </Field>
            <label className="check">
              <input
                type="checkbox"
                checked={edit.active}
                onChange={(e) => setEdit({ ...edit, active: e.target.checked })}
              />
              مفعّل
            </label>
            <h3>المختبرات</h3>
            <div className="checklist">
              {labs.data?.map((l: any) => (
                <label className="check" key={l.id}>
                  <input
                    type="checkbox"
                    checked={edit.labIds.includes(l.id)}
                    onChange={(e) =>
                      setEdit({
                        ...edit,
                        labIds: e.target.checked
                          ? [...edit.labIds, l.id]
                          : edit.labIds.filter((id: string) => id !== l.id),
                      })
                    }
                  />
                  {l.name}
                </label>
              ))}
            </div>
            <button className="primary" disabled={busy}>
              حفظ
            </button>
          </form>
        </Modal>
      )}
    </>
  );
}
export function AchievementManager() {
  const q = useData("/manage/achievements"),
    [edit, setEdit] = useState<any>(null),
    { busy, run } = useAction();
  return (
    <>
      <Heading
        title="تعريف الإنجازات"
        text="تُمنح تلقائيًا عند إكمال المختبر، دون نقاط إضافية."
      >
        <button
          className="primary"
          onClick={() =>
            setEdit({
              name: "",
              description: "",
              rule: "Labs",
              threshold: 1,
              active: true,
            })
          }
        >
          <Plus size={18} />
          إنجاز جديد
        </button>
      </Heading>
      {q.loading ? (
        <Loading />
      ) : q.error ? (
        <ErrorBox text={q.error} />
      ) : (
        <div className="three-col">
          {q.data?.map((a: any) => (
            <section className="panel" key={a.id}>
              <Trophy className="purple" />
              <h2>{a.name}</h2>
              <p>{a.description}</p>
              <p>
                {a.threshold} {a.rule === "Labs" ? "لاب مكتمل" : "نقطة رسمية"} ·{" "}
                {a.active ? "مفعّل" : "معطّل"}
              </p>
              <button onClick={() => setEdit({ ...a })}>تعديل التعريف</button>
            </section>
          ))}
        </div>
      )}
      {edit && (
        <Modal title="تعريف إنجاز" onClose={() => setEdit(null)}>
          <form
            onSubmit={(e) => {
              e.preventDefault();
              run(async () => {
                await api(
                  "/manage/achievements" + (edit.id ? "/" + edit.id : ""),
                  edit.id ? "PUT" : "POST",
                  edit,
                );
                setEdit(null);
                q.reload();
              }, "تم حفظ التعريف.");
            }}
          >
            <Field label="اسم الإنجاز">
              <input
                required
                minLength={3}
                value={edit.name}
                onChange={(e) => setEdit({ ...edit, name: e.target.value })}
              />
            </Field>
            <Field label="الوصف">
              <textarea
                value={edit.description}
                onChange={(e) =>
                  setEdit({ ...edit, description: e.target.value })
                }
              />
            </Field>
            <Field label="معيار المنح">
              <select
                value={edit.rule}
                onChange={(e) => setEdit({ ...edit, rule: e.target.value })}
              >
                <option value="Labs">عدد المختبرات الرسمية المكتملة</option>
                <option value="Points">إجمالي النقاط الرسمية</option>
              </select>
            </Field>
            <Field label="العدد المطلوب">
              <input
                type="number"
                min={1}
                required
                value={edit.threshold}
                onChange={(e) =>
                  setEdit({ ...edit, threshold: Number(e.target.value) })
                }
              />
            </Field>
            <label className="check">
              <input
                type="checkbox"
                checked={edit.active}
                onChange={(e) => setEdit({ ...edit, active: e.target.checked })}
              />
              مفعّل
            </label>
            <button className="primary" disabled={busy}>
              حفظ
            </button>
          </form>
        </Modal>
      )}
    </>
  );
}
export function AuditPage() {
  const [page, setPage] = useState(1),
    q = useData("/manage/audit?page=" + page);
  return (
    <>
      <Heading
        title="سجل التدقيق"
        text="سجل الإجراءات الحساسة — لا يوجد حذف للسجل من التطبيق."
      />
      {q.loading ? (
        <Loading />
      ) : q.error ? (
        <ErrorBox text={q.error} />
      ) : (
        <div className="table-wrap" tabIndex={0} role="region" aria-label="سجل التدقيق">
          <table>
            <thead>
              <tr>
                <th scope="col">الإجراء</th>
                <th scope="col">الوقت</th>
                <th scope="col">معرّف الفاعل</th>
                <th scope="col">المورد</th>
              </tr>
            </thead>
            <tbody>
              {q.data?.map((x: any) => (
                <tr key={x.id}>
                  <td>
                    <code>{x.action}</code>
                  </td>
                  <td>{date(x.createdAt)}</td>
                  <td>
                    <small>{x.actorId || "النظام"}</small>
                  </td>
                  <td>
                    <small>{x.target}</small>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      <div className="pager">
        <button disabled={page === 1} onClick={() => setPage(page - 1)}>
          السابق
        </button>
        <span>{page}</span>
        <button
          disabled={q.data?.length < 50}
          onClick={() => setPage(page + 1)}
        >
          التالي
        </button>
      </div>
    </>
  );
}
