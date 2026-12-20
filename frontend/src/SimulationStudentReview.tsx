import {useState} from 'react';
import {Modal,useData,Loading,ErrorBox,date} from './ui';
import './simulations.css';

export function SimulationStudentReview({roomId,student,onClose}:{roomId:string;student:{id:string;fullName:string};onClose:()=>void}){
 const [page,setPage]=useState(1),[eventPage,setEventPage]=useState(1),[selected,setSelected]=useState<string|null>(null);
 const base=`/simulations/review/rooms/${roomId}/students/${student.id}/sessions`;
 const list=useData(`${base}?page=${page}`),detail=useData(selected?`${base}/${selected}`:null),events=useData(selected?`${base}/${selected}/events?page=${eventPage}`:null);
 return <Modal title={'عمل الطالب في المحاكيات · '+student.fullName} onClose={onClose} trackChanges={false}>
  <div className="sim-student-review" dir="rtl"><p className="notice">للمخوّلين بالغرفة فقط. السجل يعرض البيانات المحفوظة المتاحة؛ قد تتضمن الملفات محتوى أوليًا وفلاغات.</p>
   {list.error&&<ErrorBox text={list.error} retry={list.reload}/>} {list.loading&&!list.data&&<Loading/>}
   {list.data&&<><p>{list.data.total} جلسة · الصفحة {page}</p>{!list.data.items.length?<p>لا توجد جلسات محاكاة مسجلة لهذا الطالب في الغرفة.</p>:<ul>{list.data.items.map((s:any)=><li key={s.id}><button type="button" onClick={()=>{setEventPage(1);setSelected(s.id)}}>{s.lab} · المحاولة {s.number} · {s.percentage}%</button> <small>{date(s.createdAt)} · {s.status}</small></li>)}</ul>}<div className="sim-external-actions"><button type="button" disabled={page<=1} onClick={()=>{setPage(p=>p-1);setSelected(null)}}>السابق</button><button type="button" disabled={page*20>=list.data.total} onClick={()=>{setPage(p=>p+1);setSelected(null)}}>التالي</button></div></>}
   {detail.error&&<ErrorBox text={detail.error} retry={detail.reload}/>} {detail.loading&&selected&&<Loading/>}
   {selected&&detail.data?.id===selected&&<section><h3>{detail.data.app} · {detail.data.lab}</h3><p>{detail.data.environment} · {detail.data.percentage}% · {['Submitted','Expired'].includes(detail.data.status)?detail.data.passed?'ناجح':'لم ينجح':'لم تُسلّم'}{detail.data.points!=null?' · '+detail.data.points+' نقطة':''}</p><p>إنشاء الجلسة: {date(detail.data.createdAt)} · التسليم: {detail.data.submittedAt?date(detail.data.submittedAt):'لم يُسجل'}</p><p className="notice">{detail.data.notes}</p>
    <h4>الأهداف المسجلة</h4><ul>{detail.data.goals.map((g:any,i:number)=><li key={i}>{g.complete?'✓':'○'} {g.title}</li>)}</ul>
    {detail.data.externalValues&&<><h4>الحقول المحفوظة</h4>{Object.entries(detail.data.externalValues).map(([key,value])=><div key={key}><strong><bdi>{key}</bdi></strong><pre>{String(value)}</pre></div>)}</>}
    <h4>سجل الخطوات المؤرّخ</h4>{events.error&&<ErrorBox text={events.error} retry={events.reload}/>} {events.loading&&!events.data&&<Loading/>}{events.data?.sessionId===selected&&events.data.page===eventPage&&<><p className="notice">{events.data.note} · {events.data.total} خطوة</p>{!events.data.items.length?<p>لا توجد خطوات مؤرخة محفوظة لهذه الجلسة.</p>:events.data.items.map((e:any)=><div key={e.sequence}><small>{date(e.createdAt)} · {e.kind}</small><pre>{e.input+(e.output?'\n'+e.output:'')}</pre></div>)}<div className="sim-external-actions"><button type="button" disabled={eventPage<=1} onClick={()=>setEventPage(p=>p-1)}>الخطوات السابقة</button><button type="button" disabled={eventPage*50>=events.data.total} onClick={()=>setEventPage(p=>p+1)}>الخطوات التالية</button></div></>}
    <h4>سجل الأوامر والمخرجات المحفوظ</h4>{!detail.data.transcript.length?<p>لا يوجد سجل محفوظ.</p>:detail.data.transcript.map((entry:any,i:number)=><pre key={i}>{(entry.prompt||'')+(entry.input||'')+'\n'+(entry.output||'')}</pre>)}
    {detail.data.sketch?.length>0&&<><h4>الكود المحفوظ</h4><pre>{detail.data.sketch.join('\n')}</pre></>}
    <h4>الملفات في الحالة الحالية</h4>{!detail.data.files.length?<p>لا توجد ملفات نصية محفوظة.</p>:detail.data.files.map((f:any)=><details key={f.path}><summary><bdi>{f.path}</bdi> · {f.permissions}</summary><pre>{f.content}</pre></details>)}
    {detail.data.devices?.length>0&&<><h4>حالة الأجهزة</h4><pre>{JSON.stringify(detail.data.devices,null,2)}</pre></>}
   </section>}
  </div>
 </Modal>;
}
