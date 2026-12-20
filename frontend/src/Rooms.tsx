import "./room-options.css";
import {TargetPicker} from './TargetPicker';
import {fromAudience,targetPayload,type TargetSelection} from './targeting';
import {useStudentGuide} from './StudentGuide';
import {SimulationStudentReview} from './SimulationStudentReview';
import {lazy,Suspense} from "react";
const Monitoring=lazy(()=>import("./Monitoring").then(m=>({default:m.Monitoring})));
import { useState, useEffect } from "react";
import { useParams, useNavigate, Link } from "react-router-dom";
import {
  Plus,
  DoorOpen,
  Users,
  Clock3,
  ArrowLeft,
  Download,
  Play,
  Square,
  HelpCircle,
  Copy,
} from "lucide-react";
import { api, download } from "./api";
import {
  useCatalog,
  useAuth,
  useData,
  usePagedList,
  useAction,
  useToast,
  Heading,
  Loading,
  ErrorBox,
  Empty,
  Modal,
  Field,
  Badge,
  SearchInput,
  Pager,
  date,
} from "./ui";
export function Rooms() {
  const { user } = useAuth(),
    q = usePagedList("/rooms/paged"),
    [create, setCreate] = useState(false),
    [code, setCode] = useState(""),
    { busy, run } = useAction(),
    nav = useNavigate();
  return (
    <>
      <Heading
        eyebrow="غرف التحدّي"
        title="الغرف التنافسية"
        text="تعلّم جماعي، نتائج مستقلة، ومدة تحددها إدارة الغرفة."
      >
        {user && ["Doctor", "Admin", "SuperAdmin"].includes(user.role) && (
          <button className="primary" onClick={() => setCreate(true)}>
            <Plus size={18} />
            إنشاء غرفة
          </button>
        )}
      </Heading>
      {user?.role === "Student" && (
        <form
          className="join-room"
          onSubmit={(e) => {
            e.preventDefault();
            run(async () => {
              const r = await api("/rooms/join", "POST", { code });
              nav("/rooms/" + r.id);
            });
          }}
        >
          <div className="feature-icon">
            <DoorOpen />
          </div>
          <div>
            <h3>لديك رمز دعوة؟</h3>
            <p>أدخل الرمز المكوّن من 10 أرقام للانضمام.</p>
          </div>
          <input
            aria-label="رمز الغرفة"
            dir="ltr"
            required
            pattern="[0-9]{10}"
            maxLength={10}
            placeholder="0000000000"
            value={code}
            onChange={(e) => setCode(e.target.value)}
          />
          <button disabled={busy} className="primary">
            انضمام <ArrowLeft size={17} />
          </button>
        </form>
      )}
      {q.loading ? (
        <Loading />
      ) : q.error ? (
        <ErrorBox text={q.error} retry={q.reload} />
      ) : !q.data?.length ? (
        <Empty
          title="لا توجد غرف بعد"
          text={
            user?.role === "Student"
              ? "ستظهر هنا الغرف التي انضممت إليها."
              : "أنشئ غرفة، اختر المحتوى والطلاب، ثم شارك رمز الدخول."
          }
        />
      ) : (
        <div className="three-col">
          {q.data.map((r: any) => (
            <section className="panel room-card" key={r.id}>
              <div className="section-title">
                <DoorOpen size={26} className="purple" />
                <Badge value={r.status} />
              </div>
              <h2>{r.name}</h2>
              <p>
                <Clock3 size={15} />
                تنتهي: {date(r.expiresAt)}
              </p>
              <Link className="button secondary full" to={"/rooms/" + r.id}>
                تفاصيل الغرفة <ArrowLeft size={16} />
              </Link>
            </section>
          ))}
        </div>
      )}
      <Pager page={q.page} total={q.total} size={30} onChange={q.setPage} />
      {create && (
        <RoomForm
          onClose={() => setCreate(false)}
          onDone={(id: string) => nav("/rooms/" + id)}
        />
      )}
    </>
  );
}
function RoomForm({
  onClose,
  onDone,
  existing,
}: {
  onClose: () => void;
  onDone: (id: string) => void;
  existing?: any;
}) {
  const labs = useCatalog(),
    [name, setName] = useState(existing?.room.name || ""),
    [top, setTop] = useState(existing?.room.showTopThree ?? true),
    [bindBrowser,setBindBrowser] = useState(existing?.room.bindBrowser ?? false),
    [duration,setDuration] = useState(existing?.room.durationMinutes ?? 120),
    [labOrder,setLabOrder] = useState(existing?.room.labOrder ?? "Free"),
    [labIds, setLabs] = useState<string[]>(
      existing?.labs.map((l: any) => l.id) || [],
    ),
    [target,setTarget]=useState<TargetSelection>(()=>fromAudience({groups:existing?.selectedGroups,students:existing?.members})),
    { busy, run } = useAction();
  return (
    <Modal
      title={existing ? "إعدادات الغرفة" : "غرفة تنافسية جديدة"}
      onClose={onClose}
    >
      <form className="r10-room-form"
        onSubmit={(e) => {
          e.preventDefault();
          run(async () => {
            const x = {
              name,
              showTopThree: top,
              bindBrowser,
              durationMinutes: Number(duration),
              labOrder,
              labIds,
              ...targetPayload(target),
            };
            const r = await api(
              "/rooms" + (existing ? "/" + existing.room.id : ""),
              existing ? "PUT" : "POST",
              x,
            );
            onDone(existing?.room.id || r.id);
          });
        }}
      >
        <div className="r10-room-config"><Field label="اسم الغرفة">
          <input
            required
            minLength={3}
            value={name}
            onChange={(e) => setName(e.target.value)}
          />
        </Field>
        <Field label="مدة الغرفة بالدقائق">
          <input type="number" min={1} max={10080} required value={duration} onChange={e=>setDuration(Number(e.target.value))}/>
        </Field>
        <p className="r10-mini-note">تبدأ المدة عند تشغيل الغرفة؛ من دقيقة حتى 7 أيام.</p>
        <Field label="طريقة المرور على المختبرات">
          <select value={labOrder} onChange={e=>setLabOrder(e.target.value)}>
            <option value="Free">حر (عشوائي باختيار الطالب) — يبدأ بأي مختبر</option>
            <option value="Sequential">بالترتيب — يُنهي السابق أولًا</option>
          </select>
        </Field>
        <label className="check"><input type="checkbox" checked={bindBrowser} onChange={e=>setBindBrowser(e.target.checked)}/> ربط الطالب بمتصفح واحد طوال الغرفة</label>
        <label className="check">
          <input
            type="checkbox"
            checked={top}
            onChange={(e) => setTop(e.target.checked)}
          />
          عرض أفضل ثلاثة للطلاب
        </label>
        <h3>المختبرات المنشورة</h3>
        {labs.error && <ErrorBox text={labs.error} />}
        <div className="checklist">
          {labs.data?.map((l: any) => (
            <label className="check" key={l.id}>
              <input
                type="checkbox"
                checked={labIds.includes(l.id)}
                onChange={(e) =>
                  setLabs(
                    e.target.checked
                      ? [...labIds, l.id]
                      : labIds.filter((id) => id !== l.id),
                  )
                }
              />
              {l.name}
            </label>
          ))}
        </div>
        {labOrder === "Sequential" && labIds.length>0 && <div className="room-lab-order"><h4>ترتيب المختبرات المختارة</h4>{labIds.map((id,index)=><div className="room-order-row" key={id}><span>{index+1}. {labs.data?.find((l:any)=>l.id===id)?.name||existing?.labs?.find((l:any)=>l.id===id)?.name||id}</span><button type="button" className="small secondary" disabled={index===0} aria-label={'تقديم المختبر '+(index+1)} onClick={()=>setLabs(old=>{const next=[...old];[next[index-1],next[index]]=[next[index],next[index-1]];return next})}>↑</button><button type="button" className="small secondary" disabled={index===labIds.length-1} aria-label={'تأخير المختبر '+(index+1)} onClick={()=>setLabs(old=>{const next=[...old];[next[index+1],next[index]]=[next[index],next[index+1]];return next})}>↓</button></div>)}<small>إنهاء المختبر السابق يفتح الذي يليه.</small></div>}
        </div><TargetPicker value={target} onChange={setTarget} disabled={busy} context="الغرفة"/>
        <div className="r10-room-form-footer"><p className="r10-mini-note">حفظ الإعدادات لا يشغّل الغرفة أو مؤقتها.</p><button className="primary" disabled={busy}>
          حفظ الغرفة
        </button></div>
      </form>
    </Modal>
  );
}
export function RoomDetail() {
  const guide=useStudentGuide();
  const { id } = useParams(),
    { user } = useAuth(),
    q = useData("/rooms/" + id),
    manager = user?.role !== "Student",
    myRuns = useData(user?.role === "Student" ? "/play/my-progress" : null),
    results = useData(manager ? "/rooms/" + id + "/results" : null),
    [edit, setEdit] = useState(false),
    [simulationStudent, setSimulationStudent] = useState<any>(null),
    [code, setCode] = useState(""),
    { busy, run } = useAction(),
    nav = useNavigate(),
    toast = useToast();
  useEffect(() => {
    if (q.data?.room.status !== "Active") return;
    const t = setInterval(() => {
      q.reload();
      results.reload();
    }, 12000);
    return () => clearInterval(t);
  }, [id, q.data?.room.status]);
  if (q.loading && !q.data) return <Loading />;
  if (q.error) return <><ErrorBox text={q.error} retry={q.reload} />{q.error.includes("الغرفة مرتبطة بمتصفح آخر")&&<div className="panel"><p>اطلب موافقة مشرف الغرفة لاستخدام متصفح بديل.</p><button disabled={busy} onClick={()=>run(()=>api("/rooms/"+id+"/browser-request","POST"),"أُرسل طلب اعتماد المتصفح للمشرف.")}>طلب اعتماد متصفح بديل</button></div>}</>;
  if (!q.data) return null;
  const { room: r, labs, members, leaderboard } = q.data;
  const completedRun = (lid: string) =>
    myRuns.data?.find(
      (run: any) => run.labId === lid && run.roomId === id && run.finishedAt,
    );
  return (
    <>
      <Heading title={r.name} text={"تنتهي: " + date(r.expiresAt)}>
        <Badge value={r.status} />
        <button
          onClick={() => {
            q.reload();
            results.reload();
          }}
        >
          تحديث النتائج
        </button>
        {manager && r.status === "Draft" && (
          <>
            <button onClick={() => setEdit(true)}>إعدادات الغرفة</button>
            <button
              disabled={busy}
              onClick={() =>
                run(async () => {
                  const t = await api("/rooms/" + id + "/test", "POST");
                  nav("/builder/" + t.id);
                })
              }
            >
              <HelpCircle size={16} />
              بناء اختبار الغرفة
            </button>
            <button
              className="primary"
              disabled={busy}
              onClick={() => {
                if (
                  confirm("سيُقفل إعداد الغرفة وتبدأ مدتها المحددة. تشغيل الآن؟")
                )
                  run(async () => {
                    const x = await api("/rooms/" + id + "/start", "POST");
                    setCode(x.code);
                    q.reload();
                  }, "بدأت الغرفة. احتفظ بالرمز.");
              }}
            >
              <Play size={16} />
              تشغيل الغرفة
            </button>
          </>
        )}
        {manager && r.status === "Active" && (
          <button
            disabled={busy}
            onClick={() => {
              if (confirm("توليد رمز جديد يبطل القديم ولا يمدد الوقت. متابعة؟"))
                run(async () => {
                  const x = await api("/rooms/" + id + "/rotate-code", "POST");
                  setCode(x.code);
                  q.reload();
                });
            }}
          >
            تجديد رمز الدعوة
          </button>
        )}
        {manager && r.status === "Active" && (
          <button
            className="danger"
            disabled={busy}
            onClick={() => {
              if (confirm("إغلاق الغرفة لجميع الطلاب؟"))
                run(async () => {
                  await api("/rooms/" + id + "/close", "POST");
                  q.reload();
                }, "تم الإغلاق.");
            }}
          >
            <Square size={15} />
            إغلاق الغرفة
          </button>
        )}
      </Heading>
      {manager&&q.data.selectedGroups?.length>0&&<section className="r10-room-snapshots" aria-label="المجموعات المحفوظة مع الغرفة"><Users size={18}/><strong>مصدر قائمة المشاركين</strong>{q.data.selectedGroups.map((g:any)=><span key={g.groupId}>{g.name}<small>{g.count} طالبًا · النسخة {g.revision}</small></span>)}<small>نسخة محفوظة؛ التعديل اللاحق للمجموعات لا يغيّرها.</small></section>}
      {code && (
        <div className="room-code">
          <span>رمز الدخول — يُعرض مرة واحدة؛ احتفظ به</span>
          <strong dir="ltr">{code}</strong>
          <button
            onClick={() =>
              run(() => navigator.clipboard.writeText(code), "تم نسخ الرمز.")
            }
          >
            <Copy size={17} />
            نسخ
          </button>
        </div>
      )}
      <div className="two-col">
        <section className="panel">
          <h2>محتوى الغرفة</h2>
          {labs.map((l: any, labIndex: number) => (
            <div className="list-row" key={l.id}>
              <div>
                <h3>{l.name}</h3>
                <small>
                  {l.totalPoints} نقطة · {l.minutes} دقيقة{" "}
                  {l.roomId ? "· اختبار خاص" : ""}
                </small>
              </div>
              {manager ? (
                l.roomId && (
                  <Link to={"/builder/" + l.id} className="button secondary">
                    الباني
                  </Link>
                )
              ) : completedRun(l.id) ? (
                <Link
                  className="button secondary"
                  to={"/results/" + completedRun(l.id).id}
                >
                  ملخص النتيجة
                </Link>
              ) : (
                <button
                  className="primary"
                  disabled={busy || r.status !== "Active" || myRuns.loading || (r.labOrder === "Sequential" && labs.slice(0,labIndex).some((prev:any)=>!completedRun(prev.id)))}
                  title={
                    r.status !== "Active"
                      ? "الغرفة ليست نشطة"
                      : "بدء المختبر في سياق الغرفة"
                  }
                  onClick={() =>
                    run(async () => {
                      const start=async()=>{const res=await api('/play/labs/'+l.id+'/start','POST',{roomId:id});nav('/play/'+res.id)};
                      if(l.kind==='Exam')await guide.beforeExam(start);else await start();
                    })
                  }
                >
                  {r.labOrder === "Sequential" && labs.slice(0,labIndex).some((prev:any)=>!completedRun(prev.id)) ? "أكمل المختبر السابق" : "ابدأ"} <ArrowLeft size={16} />
                </button>
              )}
            </div>
          ))}
          {!labs.length && <p>لم يُضف محتوى بعد.</p>}
        </section>
        <section className="panel">
          <h2>أفضل ثلاثة في الغرفة</h2>
          {!r.showTopThree ? (
            <p>عرض الترتيب غير مفعّل.</p>
          ) : leaderboard?.length ? (
            leaderboard.map((x: any, i: number) => (
              <div className="leader" key={x.username}>
                <span className={"rank rank" + i}>{i + 1}</span>
                {x.backgroundAssetId && <img className="room-leader-avatar" src={"/api/assets/"+x.backgroundAssetId+"/content"} alt="" onError={e=>{e.currentTarget.style.display="none"}}/>}
                <strong>{x.username}</strong>
                <span className="push">{x.points} نقطة</span>
              </div>
            ))
          ) : (
            <Empty title="بانتظار أول نتيجة" />
          )}
        </section>
      </div>
      {manager && <Suspense fallback={<p>تحميل المراقبة…</p>}><Monitoring roomId={id}/></Suspense> }
      {manager && (
        <>
          <Heading title={"المشاركون (" + (members?.length || 0) + ")"} />
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>الطالب</th>
                  <th>المستخدم</th>
                  <th>الرقم الجامعي</th>
                  <th>الانضمام</th>
                  <th>المحاكيات</th>
                </tr>
              </thead>
              <tbody>
                {members?.map((u: any) => (
                  <tr key={u.id}>
                    <td>{u.fullName}</td>
                    <td>{u.username}</td>
                    <td>{u.universityId}</td>
                    <td>{u.joinedAt ? date(u.joinedAt) : "لم ينضم بعد"}</td>
                    <td><button type="button" onClick={()=>setSimulationStudent(u)}>عرض عمل المحاكيات</button></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Heading title="نتائج الغرفة">
            <Link to={"/reports?dataset=student-detail&roomId="+id} className="button primary"><Download size={16}/>تصدير التقارير التفصيلية للطلاب</Link>
            <Link to={"/reports?dataset=results&roomId="+id} className="button secondary">تقرير مرن للغرفة</Link>
            <button
              disabled={busy}
              onClick={() =>
                run(() =>
                  download("/rooms/" + id + "/export", "room-results.csv"),
                )
              }
            >
              <Download size={16} />
              ملخص CSV
            </button>
            {["xlsx", "pdf"].map((format) => (
              <button
                key={format}
                disabled={busy}
                onClick={() =>
                  run(() =>
                    download(
                      "/reports/results?roomId=" + id + "&format=" + format,
                      "room-results." + format,
                    ),
                  )
                }
              >
                <Download size={16} />
                {'ملخص '+format.toUpperCase()}
              </button>
            ))}
          </Heading>
          {results.error ? (
            <ErrorBox text={results.error} />
          ) : (
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>المستخدم</th>
                    <th>المختبر</th>
                    <th>النقاط</th>
                    <th>التسليم</th>
                  </tr>
                </thead>
                <tbody>
                  {results.data?.map((x: any, i: number) => (
                    <tr key={i}>
                      <td>{x.username}</td>
                      <td>{x.lab}</td>
                      <td>{x.points}</td>
                      <td>{date(x.finishedAt)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </>
      )}
      {simulationStudent && id && <SimulationStudentReview roomId={id} student={simulationStudent} onClose={()=>setSimulationStudent(null)}/>}
      {edit && (
        <RoomForm
          existing={q.data}
          onClose={() => setEdit(false)}
          onDone={() => {
            setEdit(false);
            q.reload();
          }}
        />
      )}
    </>
  );
}
