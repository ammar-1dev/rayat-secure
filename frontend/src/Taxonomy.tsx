import {useState,lazy,Suspense} from 'react';
import {SlidersHorizontal, X} from 'lucide-react';
import { CyberLanding } from "./CyberLanding";
import {useData,Heading,Loading} from './ui';
const CollectionsPage=lazy(()=>import('./AdminPages').then(m=>({default:m.CollectionsPage}))); 
const dimensions=[['Category','الفئة','collection'],['Specialization','التخصص','specialization'],['AcademicLevel','المستوى الدراسي','academicLevel'],['Difficulty','الصعوبة','difficulty']];
export function CatalogFilters({value,onChange}:any){const count=Object.values(value).filter(Boolean).length;return <details className="vg-filter-popover"><summary aria-label="تصفية فهرس المختبرات"><SlidersHorizontal size={18}/><span>تصفية</span>{count>0&&<b>{count}</b>}</summary><section className="catalog-filters" aria-label="تصفية فهرس المختبرات">{dimensions.map(([kind,label,key])=><DimensionFilter key={key} kind={kind} label={label} value={value[key]||''} onChange={(v:string)=>onChange({...value,[key]:v})}/>)}<button className="secondary small" onClick={()=>onChange({})}><X size={14}/> مسح الفلاتر</button></section></details>}
function DimensionFilter({kind,label,value,onChange}:any){const q=useData('/collections/'+kind);return <label>{label}<select aria-label={label} value={value} disabled={q.loading} onChange={e=>onChange(e.target.value)}><option value="">{q.loading?'جارٍ التحميل…':'الكل'}</option>{q.data?.map((x:any)=><option key={x.id} value={x.id}>{x.name}</option>)}</select>{q.error&&<small role="alert">تعذر تحميل {label}</small>}</label>}
export function TaxonomyManager(){const [kind,setKind]=useState('Specialization');return <><Heading title="تنظيم فهرس المختبرات" text="الفئة والتخصص والمستوى الدراسي والصعوبة أبعاد مستقلة. أضف أسماءك واربط المختبرات بكل بعد؛ لا عدد ثابت للمستويات."/><div className="tabs">{dimensions.map(([k,label])=><button className={kind===k?'selected':''} key={k} onClick={()=>setKind(k)}>{label}</button>)}</div><Suspense fallback={<Loading/>}><CollectionsPage key={kind} kind={kind}/></Suspense></>}
/* RayatSecure 0.9c — مدخل المنصة (VgHero) بنفس بيانات الخادم، دون أي تغيير في المنطق. */
export function CatalogWelcome({total}:any){
  return <span className="sr-only">عدد المختبرات: {total ?? 0}</span>;
}
