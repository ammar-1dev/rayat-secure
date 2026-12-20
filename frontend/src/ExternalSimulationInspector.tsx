import {useRef,useState} from 'react';
import {api} from './api';
import {Modal} from './ui';

type Field={id:string;kind:'text'|'code';maxLength:number};
type Goal={id:string;title:string};
type Preview={id:string;revision:number;document:{name:string;fields:Field[];goals:Goal[]};values:Record<string,string>;grade:{percentage:number;goals:{id:string;complete:boolean;similarityPercent?:number|null;differingStudentLines?:number[]|null;additionalDifferences?:boolean}[]}};
type SaveRequest={revision:number;requestId:string;changes:Record<string,string>};
/** Author-only data inspector. It never renders the package HTML or runs its scripts. */
export function ExternalSimulationInspector({initial,onClose}:{initial:Preview;onClose:()=>void}){
 const [preview,setPreview]=useState(initial),[values,setValues]=useState({...initial.values}),[busy,setBusy]=useState(false),[error,setError]=useState('');
 const pending=useRef<SaveRequest|null>(null);
 const dirty=preview.document.fields.some(f=>values[f.id]!==preview.values[f.id]);
 async function save(){
  if(busy)return;setBusy(true);setError('');
  const request=pending.current??{revision:preview.revision,requestId:crypto.randomUUID(),changes:{...values}};pending.current=request;
  try{const next=await api<Preview>(`/simulations/external/previews/${preview.id}/save`,'POST',request);setPreview(next);setValues({...next.values});pending.current=null;}
  catch(e){setError((e as Error).message+' يمكنك إعادة إرسال الطلب نفسه أو استرجاع البيانات المحفوظة.');}
  finally{setBusy(false);}
 }
 async function readCode(field:Field,file:File,input:HTMLInputElement){
  if(busy)return;setBusy(true);setError('');
  try{
   if(file.size>field.maxLength*4)throw new Error('حجم الملف أكبر من الحد المسموح للحقل.');
   let text:string;try{text=new TextDecoder('utf-8',{fatal:true}).decode(await file.arrayBuffer());}catch{throw new Error('احفظ ملف الكود بترميز UTF-8 صالح.');}
   if(text.length>field.maxLength||text.includes('\0'))throw new Error('محتوى الملف يتجاوز حد الحقل أو يتضمن محرفًا غير صالح.');
   setValues(v=>({...v,[field.id]:text}));
  }catch(e){setError((e as Error).message);}finally{input.value='';setBusy(false);}
 }
 async function restore(){
  if(busy)return;if((dirty||pending.current)&&!confirm('سيتم استبدال التعديلات المعروضة بآخر نسخة محفوظة. متابعة؟'))return;
  setBusy(true);setError('');try{const next=await api<Preview>(`/simulations/external/previews/${preview.id}`);setPreview(next);setValues({...next.values});pending.current=null;}catch(e){setError((e as Error).message);}finally{setBusy(false);}
 }
 function close(){if(busy)return;if((dirty||pending.current)&&!confirm('قد تكون لديك تعديلات غير محفوظة. إغلاق فحص الحقول؟'))return;onClose();}
 return <Modal title={'فحص الحقول · '+preview.document.name} onClose={close} trackChanges={false}>
  <div className="sim-external-inspector" dir="rtl"><p className="notice">فحص للمؤلف فقط؛ لا يعرض تصميم المحاكي ولا يشغّل كود الحزمة، ولا يسجل نتائج طالب.</p>
   <p>أدخل قيمًا تجريبية ثم احفظها لرؤية نتائج التحقق من الخادم.</p>
   {preview.document.fields.map(f=><div className="sim-external-field" key={f.id}><label htmlFor={'external-field-'+f.id}><bdi>{f.id}</bdi> · {f.kind==='code'?'كود':'نص'} · الحد {f.maxLength} محرف</label><textarea id={'external-field-'+f.id} aria-label={'حقل '+f.id} dir="auto" rows={f.kind==='code'?6:3} maxLength={f.maxLength} disabled={busy||!!pending.current} value={values[f.id]??''} onChange={e=>setValues(v=>({...v,[f.id]:e.target.value}))}/>{f.kind==='code'&&<label>اختيار ملف كود نصي (UTF-8)<input type="file" aria-label={'ملف الكود '+f.id} disabled={busy||!!pending.current} onChange={e=>{const input=e.currentTarget,file=input.files?.[0];if(file)void readCode(f,file,input);}}/></label>}</div>)}
   {error&&<p role="alert" className="sim-inline-error">{error}</p>}
   <div className="sim-external-actions"><button type="button" className="primary" disabled={busy||(!dirty&&!pending.current)} onClick={save}>{pending.current?'إعادة محاولة الحفظ':'حفظ وفحص'}</button><button type="button" disabled={busy} onClick={restore}>استرجاع المحفوظ</button></div>
   <section aria-label="نتائج فحص المؤلف"><h3>نتيجة آخر نسخة محفوظة · {preview.grade.percentage}%</h3><ul>{preview.document.goals.map(g=>{const result=preview.grade.goals.find(r=>r.id===g.id);return <li key={g.id}>{result?.complete?'✓':'○'} {g.title}{result?.similarityPercent!=null&&<small> · تشابه نصي {result.similarityPercent}%{result.differingStudentLines?.length?' · أسطر مختلفة تقريبًا: '+result.differingStudentLines.join('، '):''}{result.additionalDifferences?'، وغيرها':''}</small>}</li>})}</ul><small>اختلاف الأسطر مؤشر نصي تقريبي، وليس تشخيصًا برمجيًا أو اختبار تشغيل.</small></section>
  </div>
 </Modal>;
}
