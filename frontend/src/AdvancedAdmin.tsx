import { useAutoTour } from "./tours";
import { TOUR_REPORTS } from "./tour-data";
import {useUnsaved} from './InterfaceSafety';
import { useEffect, useState } from "react";
import {
  Plus,
  Trophy,
  Download,
  Image,
  HardDrive,
  CheckCircle2,
  Trash2,
} from "lucide-react";
import { api, download } from "./api";
import {
  useAuth,
  useData,
  usePagedList,
  useAction,
  Heading,
  Field,
  Loading,
  ErrorBox,
  Empty,
  Modal,
  useToast,
  Pager,
} from "./ui";
import { AssetPicker } from "./RichBuilder";
export function ProfileAppearance() {
  const { user, setUser } = useAuth(),
    backgrounds = useData("/backgrounds"),
    [name, setName] = useState(user?.fullName || ""),
    [avatar, setAvatar] = useState(user?.avatarAssetId || ""),
    [background, setBackground] = useState(user?.backgroundId || ""),
    { busy, run } = useAction();
  const isStudent=user?.role==='Student',locked=isStudent&&user?.approval==='Approved';
  const bg = backgrounds.data?.find((b: any) => b.id === background);
  useUnsaved(name!==(user?.fullName||'')||avatar!==(user?.avatarAssetId||'')||background!==(user?.backgroundId||''),'مظهر الحساب');
  return (
    <section className="panel appearance">
      <Heading title={isStudent?'خلفية الملف الشخصي':'مظهر الحساب'} text={isStudent?'اختر خلفية لصورتك الشخصية من القائمة المعتمدة. لا يتغير مظهر بقية المنصة.':'صور خاصة وخلفيات معتمدة من الإدارة.'} />
      {backgrounds.loading&&<Loading/>}{backgrounds.error&&<ErrorBox text={backgrounds.error} retry={backgrounds.reload}/>}
      {bg && <img className="profile-cover" src={bg.url} alt={bg.name} />}
      {!locked&&<Field label="الاسم المعروض">
        <input
          value={name}
          minLength={3}
          maxLength={160}
          onChange={(e) => setName(e.target.value)}
        />
      </Field>}
      {avatar && (
        <img
          className="profile-avatar-image"
          src={"/api/assets/" + avatar + "/content"}
          alt="صورتي"
        />
      )}
      {!isStudent&&<AssetPicker
        purpose="Avatar"
        value={avatar}
        onSelect={(a) => setAvatar(a.id)}
      />}
      {!isStudent&&avatar && (
        <button onClick={() => setAvatar("")}>إزالة الصورة من حسابي</button>
      )}
      <Field label="الخلفية المعتمدة">
        <select
          value={background}
          onChange={(e) => setBackground(e.target.value)}
        >
          <option value="">بدون خلفية</option>
          {backgrounds.data
            ?.filter((b: any) => b.active)
            .map((b: any) => (
              <option key={b.id} value={b.id}>
                {b.name}
              </option>
            ))}
        </select>
      </Field>
      {isStudent&&!backgrounds.loading&&!backgrounds.error&&!backgrounds.data?.some((b:any)=>b.active)&&<p className="muted">المظهر الافتراضي متاح الآن. ستظهر هنا الخلفيات عندما تضيفها الإدارة وتعتمدها.</p>}
      <button
        className="primary"
        disabled={busy||backgrounds.loading||!!backgrounds.error}
        onClick={() =>
          run(async () => {
            setUser(await api(locked?"/profile/background":"/profile", "PATCH", locked?{backgroundId:background||null}:{fullName:name,avatarAssetId:avatar||null,backgroundId:background||null}));
          }, isStudent?"تم حفظ الخلفية المعتمدة دون تغيير بياناتك.":"تم حفظ بيانات المظهر.")
        }
      >
        {isStudent?'حفظ الخلفية':'حفظ المظهر'}
      </button>
    </section>
  );
}
export function BackgroundManager() {
  const {user,setUser}=useAuth(), toast=useToast();
  const [deleting,setDeleting]=useState<any>(null);
  const q = useData("/backgrounds"),
    [edit, setEdit] = useState<any>(null),
    { busy, run } = useAction();
  return (
    <>
      <Heading
        title="الخلفيات المعتمدة"
        text="يختار الطلاب خلفياتهم من هذه القائمة فقط."
      >
        <button
          className="primary"
          onClick={() =>
            setEdit({ name: "", assetId: "", active: true, order: 0 })
          }
        >
          <Plus size={17} />
          خلفية جديدة
        </button>
      </Heading>
      {q.error && <ErrorBox text={q.error} />}
      <div className="three-col">
        {q.data?.map((b: any) => (
          <section className="panel" key={b.id}>
            <img className="profile-cover" src={b.url} alt={b.name} />
            <h3>{b.name}</h3>
            <p>{b.active ? "متاحة" : "معطّلة"}</p>
            <div className="actions"><button onClick={() => setEdit({ ...b })}>تعديل</button><button type="button" className="danger-text" disabled={busy} onClick={()=>setDeleting(b)}><Trash2 size={16}/> حذف الخلفية</button></div>
          </section>
        ))}
      </div>
      {deleting && <Modal title="حذف الخلفية المعتمدة" onClose={()=>{if(!busy)setDeleting(null)}}><p>هل تريد حذف «{deleting.name}» من قائمة الخلفيات؟ سيعود كل حساب يستخدمها إلى المظهر الافتراضي دون مساس ببياناته.</p><p className="muted">ملف الصورة الأصلي يبقى في مكتبة الملفات لإمكان إعادة استخدامه. يمكنك حذفه من المكتبة لاحقًا إن لم يكن مستخدمًا.</p><div className="actions"><button type="button" className="danger" disabled={busy} onClick={()=>run(async()=>{await api('/manage/backgrounds/'+deleting.id,'DELETE');if(user&&user.backgroundId===deleting.id)setUser({...user,backgroundId:undefined});setDeleting(null);q.reload();toast('تم حذف الخلفية وإعادة الحسابات المرتبطة إلى المظهر الافتراضي.');})}>{busy?'جارٍ الحذف…':'تأكيد حذف الخلفية'}</button><button type="button" disabled={busy} onClick={()=>setDeleting(null)}>إلغاء</button></div></Modal>}
      {edit && (
        <Modal title="إعداد الخلفية" onClose={() => setEdit(null)}>
          <form
            onSubmit={(e) => {
              e.preventDefault();
              run(async () => {
                await api(
                  "/manage/backgrounds" + (edit.id ? "/" + edit.id : ""),
                  edit.id ? "PUT" : "POST",
                  edit,
                );
                setEdit(null);
                q.reload();
              }, "تم الحفظ.");
            }}
          >
            <Field label="اسم الخلفية">
              <input
                required
                minLength={2}
                value={edit.name}
                onChange={(e) => setEdit({ ...edit, name: e.target.value })}
              />
            </Field>
            <AssetPicker
              purpose="Background"
              value={edit.assetId}
              onSelect={(a) => setEdit({ ...edit, assetId: a.id })}
            />
            <Field label="الترتيب">
              <input
                type="number"
                value={edit.order}
                onChange={(e) =>
                  setEdit({ ...edit, order: Number(e.target.value) })
                }
              />
            </Field>
            <label className="check">
              <input
                type="checkbox"
                checked={edit.active}
                onChange={(e) => setEdit({ ...edit, active: e.target.checked })}
              />
              متاحة للطلاب
            </label>
            <button className="primary" disabled={busy || !edit.assetId}>
              حفظ
            </button>
          </form>
        </Modal>
      )}
    </>
  );
}
export function AchievementManagerV2() {
  const q = usePagedList("/manage/achievements/paged"),
    jobs = useData("/manage/achievements/jobs"),
    [edit, setEdit] = useState<any>(null),
    { busy, run } = useAction();
  const resources = useData(
    edit && edit.scope !== "Platform"
      ? edit.scope === "Lab"
        ? "/manage/labs"
        : edit.scope === "Room"
          ? "/rooms"
          : "/manage/collections/" + edit.scope
      : null,
  );
  useEffect(() => {
    if (!(Array.isArray(jobs.data)?jobs.data:(jobs.data?.items||[])).some((j: any) => ["Pending", "Running"].includes(j.status)))
      return;
    const t = setInterval(jobs.reload, 3000);
    return () => clearInterval(t);
  }, [jobs.data]);
  return (
    <>
      <Heading
        title="الإنجازات وشروط المنح"
        text="منح خادمي، مع نطاقات المنصة والمختبر والمسار والغرفة والفئة."
      >
        <button
          disabled={busy}
          onClick={() =>
            run(async () => {
              await api("/manage/achievements/recalculate", "POST");
              jobs.reload();
            }, "أُضيفت مهمة مراجعة الإنجازات السابقة.")
          }
        >
          إعادة تقييم السجل السابق
        </button>
        <button
          className="primary"
          onClick={() =>
            setEdit({
              name: "",
              description: "",
              rule: "Labs",
              scope: "Platform",
              scopeId: null,
              badgeAssetId: null,
              threshold: 1,
              active: true,
            })
          }
        >
          <Plus size={17} />
          إنجاز جديد
        </button>
      </Heading>
      {jobs.data?.[0] && (
        <div className="notice">
          آخر مراجعة: {jobs.data[0].status} · {jobs.data[0].processed} /{" "}
          {jobs.data[0].total} طالب
        </div>
      )}
      {q.loading ? (
        <Loading />
      ) : q.error ? (
        <ErrorBox text={q.error} />
      ) : (
        <div className="three-col">
          {q.data?.map((a: any) => (
            <section className="panel achievement" key={a.id}>
              {a.badgeAssetId ? (
                <img
                  className="badge-image"
                  src={"/api/assets/" + a.badgeAssetId + "/content"}
                  alt={a.name}
                />
              ) : (
                <Trophy className="purple" />
              )}
              <h2>{a.name}</h2>
              <p>{a.description}</p>
              <p>
                {scopeNames[a.scope]} ·{" "}
                {a.rule === "Completion"
                  ? "اكتمال جميع لابات النطاق"
                  : a.threshold +
                    " " +
                    (a.rule === "Labs" ? "لاب مكتمل" : "نقطة")}{" "}
                · {a.active ? "مفعّل" : "معطّل"}
              </p>
              <button onClick={() => setEdit({ ...a })}>تعديل</button>
            </section>
          ))}
        </div>
      )}
      <Pager page={q.page} total={q.total} size={30} onChange={q.setPage} />
      {edit && (
        <Modal title="تعريف الإنجاز" onClose={() => setEdit(null)}>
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
              }, "تم حفظ التعريف. لإعادة تقييم الماضي استخدم الزر المخصص.");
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
            <Field label="وصف الإنجاز">
              <textarea
                value={edit.description}
                onChange={(e) =>
                  setEdit({ ...edit, description: e.target.value })
                }
              />
            </Field>
            <Field label="نطاق الإنجاز">
              <select
                value={edit.scope}
                onChange={(e) =>
                  setEdit((old:any)=>({...old,scope:e.target.value,scopeId:null,rule:old.rule||"Labs"}))
                }
              >
                {Object.entries(scopeNames).map(([k, v]) => (
                  <option key={k} value={k}>
                    {v}
                  </option>
                ))}
              </select>
            </Field>
            {edit.scope !== "Platform" && (
              <Field label="المورد المرتبط">
                <select
                  required
                  value={edit.scopeId || ""}
                  onChange={(e) =>
                    setEdit({ ...edit, scopeId: e.target.value })
                  }
                >
                  <option value="">{resources.loading?"جارٍ تحميل الخيارات…":"اختر المورد المرتبط"}</option>
                  {(Array.isArray(resources.data)?resources.data:resources.data?.items||[]).map((r: any) => (
                    <option key={r.id} value={r.id}>
                      {r.name}
                    </option>
                  ))}
                </select>
              </Field>
            )}
            {resources.error&&<ErrorBox text={resources.error} retry={resources.reload}/>}
            {edit.scope==="Lab"&&<small>نطاق لاب واحد: إكمال هذا المختبر مرة واحدة، أو تحقيق نقاط فيه. لا يشمل بقية المختبرات.</small>}
            <Field label="شرط المنح">
              <select
                value={edit.rule}
                onChange={(e) => setEdit({ ...edit, rule: e.target.value })}
              >
                <option value="Labs">عدد المختبرات المكتملة</option>
                <option value="Points">مجموع النقاط</option>
                {edit.scope !== "Platform" && (
                  <option value="Completion">اكتمال جميع لابات النطاق</option>
                )}
              </select>
            </Field>
            {edit.rule !== "Completion" && (
              <Field label="الحد المطلوب">
                <input
                  type="number"
                  required
                  min={1}
                  value={edit.threshold}
                  onChange={(e) =>
                    setEdit({ ...edit, threshold: Number(e.target.value) })
                  }
                />
              </Field>
            )}
            <h3>صورة الشارة (اختيارية)</h3>
            <AssetPicker
              purpose="Badge"
              value={edit.badgeAssetId || ""}
              onSelect={(a) => setEdit({ ...edit, badgeAssetId: a.id })}
            />
            <label className="check">
              <input
                type="checkbox"
                checked={edit.active}
                onChange={(e) => setEdit({ ...edit, active: e.target.checked })}
              />
              مفعّل
            </label>
            <button className="primary" disabled={busy}>
              حفظ التعريف
            </button>
          </form>
        </Modal>
      )}
    </>
  );
}
const scopeNames: Record<string, string> = {
  Platform: "المنصة",
  Lab: "لاب",
  Path: "مسار",
  Room: "غرفة",
  Category: "فئة",
};
export function Reports() {
  useAutoTour(TOUR_REPORTS);
  const q = useData("/reports/analytics"),
    [from, setFrom] = useState(""),
    [to, setTo] = useState(""),
    { busy, run } = useAction();
  return (
    <>
      <Heading
        title="التقارير والتحليلات"
        text="تصدير التعلم العام منفصل عن الغرف؛ تحليلات الأسئلة والملفات تجميعية."
      />
      {q.error && <ErrorBox text={q.error} />}
      <div className="stats" data-tour="r-type">
        <div>
          <span>محاولات مُسلّمة</span>
          <strong>{q.data?.attempts ?? "—"}</strong>
          <CheckCircle2 />
        </div>
        <div>
          <span>متوسط النسبة الخام</span>
          <strong>{q.data?.averagePercentage?.toFixed(1) ?? "—"}%</strong>
        </div>
        <div>
          <span>ملفات مقبولة</span>
          <strong>{q.data?.assets ?? "—"}</strong>
          <HardDrive />
        </div>
        <div>
          <span>مساحة الملفات</span>
          <strong>
            {((q.data?.storageBytes || 0) / 1048576).toFixed(1)}
            <small> MB</small>
          </strong>
        </div>
      </div>
      <section className="panel">
        <h2>تصدير نتائج التعلم العام</h2>
        <div className="form-row">
          <Field label="من (UTC)">
            <input
              type="date"
              value={from}
              onChange={(e) => setFrom(e.target.value)}
            />
          </Field>
          <Field label="إلى (UTC)">
            <input
              type="date"
              value={to}
              onChange={(e) => setTo(e.target.value)}
            />
          </Field>
        </div>
        <div className="actions">
          {["xlsx", "pdf", "csv"].map((format) => (
            <button
              key={format}
              className="primary"
              disabled={busy}
              onClick={() =>
                run(() =>
                  download(
                    "/reports/results?format=" +
                      format +
                      (from ? "&from=" + from + "T00:00:00Z" : "") +
                      (to ? "&to=" + to + "T23:59:59.999Z" : ""),
                    "cyberlabs-results." + format,
                  ),
                )
              }
            >
              <Download size={17} />
              {format.toUpperCase()}
            </button>
          ))}
        </div>
        <small>
          حتى 5000 سجل في التصدير الواحد. ضيّق التاريخ للتقارير الأكبر.
        </small>
      </section>
      <Heading
        title="الأسئلة الأكثر صعوبة"
        text="من المحاولات المصححة؛ لا تُعرض هذه البيانات للطلاب."
      />
      <div className="table-wrap" tabIndex={0} role="region" aria-label="الأسئلة الأكثر صعوبة">
        <table>
          <thead>
            <tr>
              <th scope="col">السؤال</th>
              <th scope="col">الإجابات</th>
              <th scope="col">الصحيحة</th>
              <th scope="col">نسبة الصحة</th>
            </tr>
          </thead>
          <tbody>
            {q.data?.hardest.map((x: any) => (
              <tr key={x.questionId}>
                <td>{x.text}</td>
                <td>{x.total}</td>
                <td>{x.correct}</td>
                <td>{((100 * x.correct) / x.total).toFixed(1)}%</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <Heading title="توزيع ملفات التحديات" />
      <div className="table-wrap" tabIndex={0} role="region" aria-label="توزيع ملفات التحديات">
        <table>
          <thead>
            <tr>
              <th scope="col">معرّف المختبر</th>
              <th scope="col">معرّف القسم</th>
              <th scope="col">ملفات مخصصة موزعة</th>
            </tr>
          </thead>
          <tbody>
            {q.data?.tasks.map((x: any) => (
              <tr key={x.labId + x.sectionId}>
                <td>
                  <code>{x.labId}</code>
                </td>
                <td>
                  <code>{x.sectionId}</code>
                </td>
                <td>{x.assigned}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  );
}
