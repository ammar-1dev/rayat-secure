import {Server,Flag,RefreshCw} from 'lucide-react';
import {ErrorBox,Field,Loading,useData} from './ui';
import './environment-center.css';

export const sharedDefaults=()=>({shared:true,choices:[],templateIds:[],minutes:120,distribution:'Balanced',allowReset:false,maxResets:0});
const budget=(s:any)=>Math.max(0,Math.round((Number(s.points||0)-(s.practice||[]).reduce((n:number,p:any)=>n+Number(p.points||0),0))*100)/100);
export function TaskTypeSelector({section:s,edit,disabled=false}:any){
 const managed=s.taskMode==='ManagedEnvironment';
 const change=(mode:string)=>{
  if(!confirm('تغيير النوع يعيد إعداد بدائل هذه المسودة وفلاغاتها فقط، ولا يحذف الملفات أو السجل المنشور. متابعة؟'))return;
  edit((x:any)=>{x.taskMode=mode==='Shared'?'ManagedEnvironment':mode;x.flags=[];x.taskVariants=[];x.templateAssetId=null;x.minimumFlags=0;
   if(mode==='Shared')x.managed=sharedDefaults();
   else if(mode==='ManagedEnvironment'){x.managed={...sharedDefaults(),shared:false,allowReset:true,maxResets:2};x.flags=[{id:crypto.randomUUID(),key:'FLAG1',title:'فلاغ الهدف',question:'',points:budget(x),required:true}];}
  });
 };
 return <div className="catalog-task-type"><Field label="نوع المهمة"><select disabled={disabled} value={managed?'Environment':'Ordinary'} onChange={e=>change(e.target.value==='Environment'?'Shared':'Static')}><option value="Ordinary">مهمة عادية — ملف أو تعليمات وفلاغات</option><option value="Environment">مهمة مواقع ومشينات — بيئة تدريب</option></select></Field>
 {managed?<Field label="طريقة تشغيل البيئة"><select disabled={disabled} value={s.managed?.shared?'Shared':'ManagedEnvironment'} onChange={e=>change(e.target.value)}><option value="Shared">تمارين جاهزة مشتركة — وقت مستقل لكل طالب</option><option value="ManagedEnvironment">نسخ مستقلة — المسار السابق</option></select></Field>:<Field label="مصدر المهمة العادية"><select disabled={disabled} value={s.taskMode||'Static'} onChange={e=>change(e.target.value)}><option value="Static">شرح وفلاغات ثابتة — يمكن إرفاق ملفات في المحتوى</option><option value="ZipPool">ملف ZIP مخصص من مجموعة ملفات</option><option value="LinkPool">رابط خارجي موزع فقط — دون تحكم بمدة الموقع</option>{s.taskMode==='Personalized'&&<option value="Personalized">قالب TXT — مهمة سابقة</option>}</select></Field>}
 </div>;
}
export function CatalogTaskConfiguration({section:s,edit,disabled=false}:any){
 const q=useData<any[]>('/environment-center/exercises'),choices=s.managed?.choices||[];
 const replace=(fn:(x:any)=>void)=>edit((x:any)=>{x.managed??=sharedDefaults();x.managed.shared=true;x.managed.allowReset=false;fn(x)});
 const toggle=(e:any,checked:boolean)=>replace(x=>{x.managed.choices=checked?[...x.managed.choices,{exerciseId:e.id,templateId:e.templateId,title:e.name,description:e.description,version:e.version,flags:e.flags.map((f:any)=>({id:f.id,catalogSourceId:f.id,key:f.key,title:f.title,question:f.question,points:f.points,required:f.required}))}]:x.managed.choices.filter((c:any)=>c.exerciseId!==e.id)});
 const changeFlags=(id:string,fn:(c:any)=>void)=>replace(x=>fn(x.managed.choices.find((c:any)=>c.exerciseId===id)));
 return <section className="catalog-task-config" aria-label="اختيار تمارين وفلاغات جاهزة"><h3><Server size={20}/> بنك المواقع والمشينات</h3><p>اختر بدائل جاهزة. يُثبت هدف واحد لكل طالب عشوائيًا، وتظهر له أسئلته المختارة فقط. نسخة التشغيل مشتركة؛ انتهاء وقته يسحب وصوله ولا يوقف الآخرين.</p>
 <button type="button" disabled={disabled||q.loading} onClick={()=>void q.reload()}><RefreshCw size={16}/> تحديث البنك</button>
 {q.loading?<Loading/>:q.error?<ErrorBox text={q.error} retry={q.reload}/>:<>
 {!q.data?.length&&<p className="env-warning">البنك فارغ. أضف تمرينًا من «مركز البيئات والتمارين» بعد تسجيل الهدف المعتمد.</p>}
 <div className="catalog-options">{q.data?.filter((e:any)=>e.active||choices.some((c:any)=>c.exerciseId===e.id)).map((e:any)=>{const chosen=choices.find((c:any)=>c.exerciseId===e.id);return <article className="env-card" key={e.id}>
  <label className="check"><input disabled={disabled||!e.active&&!chosen} type="checkbox" checked={!!chosen} onChange={v=>toggle(e,v.target.checked)}/><strong>{e.name} — إصدار {e.version}</strong></label>
  {!e.active&&<p className="env-warning">هذا الإصدار لا يقبل تخصيصات جديدة؛ أزل اختياره قبل النشر.</p>}
  {chosen&&<><p className="catalog-description">{e.description}</p><p><Flag size={16}/> المختار <b>{chosen.flags.length} من {e.flags.length}</b> · نقاط البديل <b>{chosen.flags.reduce((n:number,f:any)=>n+Number(f.points||0),0)} / {budget(s)}</b></p>
   {e.flags.map((f:any)=>{const pick=chosen.flags.find((p:any)=>(p.catalogSourceId||p.id)===f.id);return <div className="catalog-flag-choice" key={f.id}><label className="check"><input type="checkbox" disabled={disabled} checked={!!pick} onChange={v=>changeFlags(e.id,c=>{c.flags=v.target.checked?[...c.flags,{id:f.id,catalogSourceId:f.id,key:f.key,title:f.title,question:f.question,points:f.points,required:f.required}]:c.flags.filter((p:any)=>(p.catalogSourceId||p.id)!==f.id)})}/>{f.title} <code>{f.key}</code></label><p>{f.question}</p>{pick&&<div className="form-grid"><Field label={'نقاط '+f.title}><input type="number" disabled={disabled} min={0} step="0.01" value={pick.points} onChange={v=>changeFlags(e.id,c=>{c.flags.find((p:any)=>(p.catalogSourceId||p.id)===f.id).points=Number(v.target.value)})}/></Field><label className="check"><input type="checkbox" disabled={disabled} checked={pick.required!==false} onChange={v=>changeFlags(e.id,c=>{c.flags.find((p:any)=>(p.catalogSourceId||p.id)===f.id).required=v.target.checked})}/> مطلوب لإكمال هذه المهمة</label></div>}</div>})}
   <button type="button" disabled={disabled||!chosen.flags.length} onClick={()=>changeFlags(e.id,c=>{const total=Math.round(budget(s)*100),each=Math.floor(total/c.flags.length);c.flags.forEach((f:any,i:number)=>f.points=(each+(i===c.flags.length-1?total-each*c.flags.length:0))/100)})}>توزيع ميزانية النقاط بالتساوي على المختار</button>
  </>}
 </article>})}</div>
 {!!choices.some((c:any)=>!q.data?.some((e:any)=>e.id===c.exerciseId))&&<p className="env-warning">يوجد إصدار غير موجود في البنك؛ لا يمكن نشره. <button type="button" disabled={disabled} onClick={()=>replace(x=>x.managed.choices=x.managed.choices.filter((c:any)=>q.data?.some((e:any)=>e.id===c.exerciseId)))}>إزالة المفقود من المسودة</button></p>}
 </>}
 <div className="form-grid"><Field label="مدة الطالب بالدقائق من الجاهزية"><input type="number" min={1} max={1440} disabled={disabled} value={s.managed?.minutes??120} onChange={e=>replace(x=>x.managed.minutes=Number(e.target.value))}/></Field><Field label="طريقة اختيار الهدف"><select disabled={disabled} value={s.managed?.distribution||'Balanced'} onChange={e=>replace(x=>x.managed.distribution=e.target.value)}><option value="Balanced">عشوائي متوازن</option><option value="Random">عشوائي</option></select></Field></div>
 <Field label="الحد الأدنى للفلاغات المقبولة" hint="0 = كل المطلوبة. يجب ألا يتجاوز عدد المختار في أي بديل."><input type="number" min={0} max={20} disabled={disabled} value={s.minimumFlags||0} onChange={e=>edit((x:any)=>x.minimumFlags=Number(e.target.value))}/></Field>
 <label className="check"><input type="checkbox" disabled={disabled} checked={!!s.sequentialFlags} onChange={e=>edit((x:any)=>x.sequentialFlags=e.target.checked)}/> تسليم الفلاغات بالترتيب المحدد في البنك</label>
 <p className="env-warning">الاستبعاد من المختبر لا يحذف الفلاغ من الهدف المشترك. لا يسمح للطالب بإعادة ضبط المشين على الآخرين. راجع تكافؤ صعوبة البدائل حتى لو تساوت النقاط.</p>
 </section>;
}
