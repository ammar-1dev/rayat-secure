import {useState} from 'react';
import {api} from './api';
import {ReferenceComposer} from './LocalLearning';
import {Field,Modal,useAction} from './ui';

/** Library metadata only; runtime controls remain in the lab activity. */
export function ExternalLibraryProfileEditor({row,onClose,onSaved}:any){
 const [profile,setProfile]=useState<any>(()=>structuredClone(row.profile||{name:row.name,description:'',usage:'Training',reference:null}));
 const [composer,setComposer]=useState(!!row.stagedReference),{busy,run}=useAction();
 return <Modal title="البيانات الأساسية للمحاكي" onClose={onClose}>
  <div className="sim-library-editor" dir="rtl">
   <p className="notice">أدخل البيانات مرة في المكتبة. إعدادات الوقت والمراقبة وربط المتصفح تضبط لكل نشاط داخل اللاب.</p>
   <fieldset disabled={busy}>
    <Field label="اسم المحاكي"><input maxLength={120} value={profile.name} onChange={e=>setProfile((p:any)=>({...p,name:e.target.value}))}/></Field>
    <Field label="الوصف"><textarea rows={3} maxLength={4000} value={profile.description} onChange={e=>setProfile((p:any)=>({...p,description:e.target.value}))}/></Field>
    <Field label="نوع المحاكي"><select value={profile.usage} onChange={e=>setProfile((p:any)=>({...p,usage:e.target.value}))}><option value="Training">تدريب</option><option value="Assessment">اختبار</option></select></Field>
    <div className="notice"><strong>مرجع المساعد الاختياري</strong><p>ارفع PDF نصيًا وراجع النص واعتمده. المساعد بحث محلي في المرجع وليس نموذجًا توليديًا.</p>{profile.reference&&<p>المرجع: {profile.reference.title}</p>}<button type="button" onClick={()=>setComposer(true)}>{profile.reference?'استبدال المرجع':'إرفاق PDF ومراجعة النص'}</button>{profile.reference&&<button type="button" onClick={()=>setProfile((p:any)=>({...p,reference:null}))}>إزالة المرجع من المحاكي</button>}</div>
    <div className="actions"><button type="button" className="primary" disabled={profile.name.trim().length<2||busy} onClick={()=>run(async()=>{const saved=await api(`/simulations/library/${row.id}/profile`,'PUT',{profile,revision:row.revision,publish:true});onSaved(saved);})}>حفظ واعتماد المحاكي</button><button type="button" onClick={onClose}>إغلاق</button></div>
   </fieldset>
   <small>حفظ البيانات لا ينشر اللاب ولا يفعّل تشغيل الطلاب للمحاكيات الخارجية.</small>
  </div>
  {composer&&<ReferenceComposer simulationId={row.id} initial={row.stagedReference?{staged:true,link:{title:row.stagedReference.title,purpose:'LearningReference'},pdf:row.stagedReference.pdf,pages:row.stagedReference.pages}:{}} requirePdf onClose={()=>setComposer(false)} onSave={(reference:any)=>{setProfile((p:any)=>({...p,reference}));setComposer(false)}}/>}
 </Modal>
}
