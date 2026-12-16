import {useState} from 'react';
import {AcademicFields} from './Academic';
import {api} from './api';
import {Field,Modal,ErrorBox,useToast} from './ui';
export function AccountEdit({account,onClose,onSaved}:{account:any;onClose:()=>void;onSaved:()=>void}){
 const[busy,setBusy]=useState(false),[error,setError]=useState(''),[username,setUsername]=useState<string>(account.username||'');const toast=useToast();
 return <Modal title={'تعديل بيانات الحساب: '+account.username} onClose={()=>{if(!busy)onClose()}}><form onSubmit={async e=>{
  e.preventDefault();if(busy)return;const d=Object.fromEntries(new FormData(e.currentTarget));setBusy(true);setError('');
  try{await api('/users/'+account.id,'PATCH',{fullName:d.fullName,username:d.username,email:d.email,...(account.role==='Student'?{universityId:d.universityId,academicYear:Number(d.academicYear),studyProgram:d.studyProgram}:{})});toast('حُفظت البيانات وأُبطلت جلسات الحساب لحمايته.');onSaved()}catch(e){setError((e as Error).message)}finally{setBusy(false)}
 }}><p>البريد مطلوب لحفظ تعديل البيانات. يبقى الدور والدرجات والمحاولات كما هي؛ لا تُغيّر كلمة المرور من هذا النموذج.</p><fieldset disabled={busy} className="account-edit-fields">
 <Field label="الاسم الكامل"><input name="fullName" required minLength={3} maxLength={160} defaultValue={account.fullName}/></Field>
 <Field label="اسم المستخدم" hint="عند تغيير الاسم: 3 محارف بالضبط، أحرف إنجليزية أو أرقام أو شرطة سفلية."><input name="username" required pattern={username.trim().toLowerCase()===String(account.username||'').trim().toLowerCase()?undefined:"[a-zA-Z0-9_]{3}"} dir="ltr" value={username} onChange={e=>setUsername(e.target.value)}/></Field>
 <Field label="البريد الإلكتروني" hint="لا تظهر هذه البيانات لدليل الطلاب الذي يستخدمه الدكتور؛ لا توجد رسالة تحقق أو استرداد بالبريد في هذه المراجعة."><input name="email" required type="email" maxLength={254} dir="ltr" defaultValue={account.email||''}/></Field>
 {account.role==='Student'&&<><Field label="الرقم الجامعي"><input name="universityId" required minLength={2} maxLength={64} dir="ltr" defaultValue={account.universityId||''}/></Field><AcademicFields program={account.studyProgram} year={account.academicYear}/></>}
 {error&&<ErrorBox text={error}/>}<button className="primary" disabled={busy}>{busy?'جارٍ الحفظ…':'حفظ بيانات الحساب'}</button></fieldset></form></Modal>;
}
