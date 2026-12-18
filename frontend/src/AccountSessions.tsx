import { useState } from "react";
import { api } from "./api";
import { Heading, Field, Loading, ErrorBox, useData, useAction, Modal, date } from "./ui";
import "./security056.css";
export default function AccountSessions() {
  const [page,setPage]=useState(1), q=useData(`/auth/sessions/history?page=${page}`),
    {busy,run}=useAction(),[chosen,setChosen]=useState(""),[password,setPassword]=useState("");
  if(q.loading && !q.data)return <Loading/>;
  if(q.error)return <ErrorBox text={q.error} retry={q.reload}/>;
  const data=q.data;
  return <>
    <Heading eyebrow="أمان الحساب" title="جلسات حسابي" text="سجل مرات تسجيل الدخول المحفوظة لهذا الحساب."/>
    <div className="panel">
      <p>عدد مرات الدخول المسجلة: <strong>{data?.total ?? 0}</strong>. يظهر كل دخول مرة واحدة، حتى لو جُددت الجلسة. معرف المتصفح خاص بالمتصفح المسجل في المنصة، وليس رقم جهازك.</p>
      <p>يشمل السجل البيانات المتوفرة فقط، وقد لا يتوفر معرف المتصفح لبعض الجلسات القديمة. لا يعرض كلمات المرور أو رموز الدخول السرية.</p>
      {data?.items?.length===0 && <p role="status">لا توجد جلسات محفوظة لعرضها.</p>}
      <div className="session-list">{data?.items?.map((s:any)=><article className="session-item" key={s.family}>
        <div className="session-details">
          <strong>{s.current?"هذه جلستك الحالية":s.active?"جلسة نشطة أخرى":"جلسة سابقة"}</strong>
          <small>وقت تسجيل الدخول: {date(s.signedInAt)}</small>
          <small>آخر تجديد: {date(s.lastRenewedAt)}</small>
          <small>وقت انتهاء الصلاحية: {date(s.expiresAt)}</small>
          <small>معرّف الجلسة: <bdi dir="ltr">{s.family}</bdi></small>
          <small>معرّف المتصفح: <bdi dir="ltr">{s.browserId||"غير متوفر"}</bdi></small>
          <small>الحالة: {s.current?"الحالية":s.active?"نشطة":s.status==='expired'?"انتهت صلاحيتها":"مغلقة"}</small>
        </div>
        {s.current?<span className="badge approved">الحالية</span>:s.active?<button onClick={()=>{setPassword("");setChosen(s.family)}}>إنهاء هذه الجلسة</button>:null}
      </article>)}</div>
      {(data?.pages??1)>1&&<div className="actions session-pagination"><button type="button" disabled={page<=1||q.loading} onClick={()=>setPage(p=>p-1)}>السابق</button><span>صفحة {data.page} من {data.pages}</span><button type="button" disabled={page>=data.pages||q.loading} onClick={()=>setPage(p=>p+1)}>التالي</button></div>}
    </div>
    {chosen&&<Modal title="إنهاء جلسة أخرى" onClose={()=>{setChosen("");setPassword("")}}><p>سيُرفض الوصول من تلك الجلسة عند الطلب التالي. لن تُحذف نتائج أو ملفات.</p><form onSubmit={e=>{e.preventDefault();run(async()=>{try{await api("/auth/sessions/"+chosen+"/revoke","POST",{currentPassword:password,newPassword:""});setChosen("");q.reload()}finally{setPassword("")}},"أُبطلت الجلسة المحددة.")}}><Field label="كلمة المرور الحالية"><input type="password" required autoComplete="current-password" value={password} onChange={e=>setPassword(e.target.value)}/></Field><button className="primary" disabled={busy}>تأكيد إنهاء الجلسة</button></form></Modal>}
  </>;
}
