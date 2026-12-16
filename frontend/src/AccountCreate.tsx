import {AcademicFields} from './Academic';
import {useState} from 'react';
import {api} from './api';
import {Field,Modal,ErrorBox,useToast} from './ui';

export function AccountCreate({isOwner,onClose,onCreated}:{isOwner:boolean;onClose:()=>void;onCreated:(username:string)=>void}){
 const [role,setRole]=useState('Student'),[busy,setBusy]=useState(false),[error,setError]=useState('');const toast=useToast();
 return <Modal title="إنشاء حساب جديد" onClose={()=>{if(!busy)onClose();}}><form onSubmit={async e=>{
  e.preventDefault();if(busy)return;setError('');const d=Object.fromEntries(new FormData(e.currentTarget));
  if(d.password!==d.confirmPassword){setError('تأكيد كلمة المرور غير مطابق.');return;}
  setBusy(true);try{const result=await api('/users/accounts','POST',{...d,role,...(role==='Student'?{academicYear:Number(d.academicYear)}:{universityId:null,academicYear:null})});toast('تم إنشاء الحساب واعتماده. يجب تغيير كلمة المرور المؤقتة عند أول دخول.');onCreated(result.username);}catch(e){setError((e as Error).message);}finally{setBusy(false);}
 }}>
 <p>{isOwner?'يمكنك إنشاء طالب أو مشرف أو دكتور.':'يمكنك إنشاء طالب أو دكتور. إنشاء المشرفين متاح للمالك فقط.'}</p>
 <fieldset disabled={busy} style={{border:0,padding:0,margin:0,minWidth:0}}>
 <Field label="الدور"><select name="role" value={role} onChange={e=>{setRole(e.target.value);setError('');}}><option value="Student">طالب</option><option value="Doctor">دكتور</option>{isOwner&&<option value="Admin">مشرف</option>}</select></Field>
 <Field label="البريد الإلكتروني"><input name="email" type="email" required maxLength={254} dir="ltr" autoComplete="email"/></Field>
 <Field label="الاسم الكامل"><input name="fullName" required minLength={3} maxLength={160}/></Field>
 <Field label="اسم المستخدم" hint="3 محارف بالضبط: أحرف إنجليزية وأرقام وشرطة سفلية."><input name="username" required pattern="[a-zA-Z0-9_]{3}" dir="ltr" autoComplete="off"/></Field>
 {role==='Student'&&<div className="form-row"><Field label="الرقم الأكاديمي"><input name="universityId" required minLength={2} maxLength={64} dir="ltr"/></Field><AcademicFields/></div>}
 <Field label="كلمة مرور مؤقتة" hint="12–128 محرفًا، مع حرف كبير وصغير ورقم. سلّمها لصاحب الحساب عبر وسيلة آمنة."><input name="password" type="password" required minLength={12} maxLength={128} dir="ltr" autoComplete="new-password"/></Field>
 <Field label="تأكيد كلمة المرور المؤقتة"><input name="confirmPassword" type="password" required minLength={12} maxLength={128} dir="ltr" autoComplete="new-password"/></Field>
 <p className="notice">الحساب معتمد مباشرة، ويُلزم صاحبه بتغيير كلمة المرور عند أول دخول.{role==='Student'&&' يوافق الطالب بنفسه على السياسات قبل الدراسة؛ إنشاؤك للحساب لا يسجل موافقة بالنيابة عنه.'}</p>
 {error&&<ErrorBox text={error}/>}
 <button className="primary full" disabled={busy}>{busy?'جارٍ إنشاء الحساب…':'إنشاء الحساب'}</button>
 </fieldset></form></Modal>;
}
