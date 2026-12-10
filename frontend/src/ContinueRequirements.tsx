import {useEffect,useRef} from 'react';
import {ArrowUpLeft,CheckCircle2,ClipboardCheck,FileText,ImageOff,MapPin,Play,ShieldCheck,TriangleAlert} from 'lucide-react';
import type {Requirement} from './continuation';

export function goToRequirement(requirement:Requirement,reviewId?:string){
 const find=(selector:string)=>document.querySelector<HTMLElement>(selector),safe=(v:string)=>CSS.escape(v);
 let target:HTMLElement|null=null;
 if(!reviewId&&requirement.target==='review')reviewId=requirement.reviewItems?.[0]?.id;
 if(reviewId)target=find('[data-review-item-id="'+safe(reviewId)+'"]');
 if(!target&&requirement.target==='intro')target=find('.r10-section-intro .r10-image-error')||find('.r10-section-intro>.reading-end')||find('.r10-section-intro');
 if(!target&&requirement.target==='save')target=find('.reading-completion')||find('[data-plain-reading-save]');
 if(!target&&requirement.target==='practice')target=find('[data-practice-id="'+safe(requirement.id)+'"]');
 if(!target&&requirement.target==='task')target=find('.task-content')||find('[data-task-entry]');
 if(!target&&requirement.target==='assessment')target=find('[data-assessment-entry]');
 if(!target&&requirement.blockId){const block=find('[data-block-id="'+safe(requirement.blockId)+'"]');target=requirement.target==='end'?block?.querySelector<HTMLElement>(':scope>.reading-end')||block:block;}
 if(!target)target=find('.lesson-section-heading');
 if(!target)return;
 const marker=target.classList.contains('reading-end')?target.parentElement:target;
 marker?.setAttribute('data-requirement-focus','true');
 target.scrollIntoView({block:'center',behavior:matchMedia('(prefers-reduced-motion:reduce)').matches?'instant':'smooth'});
 const focus=target.classList.contains('reading-end')?marker:target;
 if(focus){if(!focus.matches('button,input,a,select,textarea,[tabindex]'))focus.setAttribute('tabindex','-1');focus.focus({preventScroll:true});}
 setTimeout(()=>marker?.removeAttribute('data-requirement-focus'),2400);
}
export function ContinueRequirements({requirements,sectionTitle,refreshing=false,onRefresh,validationId}:{requirements:Requirement[];sectionTitle:string;refreshing?:boolean;onRefresh:()=>void;validationId:number}){
 const ref=useRef<HTMLDivElement>(null);
 useEffect(()=>{ref.current?.focus({preventScroll:true});ref.current?.scrollIntoView({block:'start',behavior:matchMedia('(prefers-reduced-motion:reduce)').matches?'instant':'smooth'})},[validationId]);
 return <section ref={ref} tabIndex={-1} className={'r10-requirements'+(!requirements.length?' is-ready':'')} aria-labelledby="r10-requirements-title"><header><span className="r10-requirements-icon">{requirements.length?<ClipboardCheck size={24}/>:<CheckCircle2 size={24}/>}</span><div><span className="eyebrow">{sectionTitle}</span><h3 id="r10-requirements-title">{requirements.length?'بقيت خطوات محددة للمتابعة':'المتطلبات الظاهرة محفوظة'}</h3><p role="status">{requirements.length?<>{requirements.length} متطلبًا · اختر عنصرًا للوصول إلى موضعه. فتح الشرح لا يحفظ إقرار قراءته.</>:'اضغط متابعة للتحقق من الخادم والانتقال.'}</p></div></header>{requirements.length>0&&<ol className="r10-requirement-list" tabIndex={0} aria-label="المتطلبات المتبقية وأزرار الوصول إليها">{requirements.map((r,index)=>{const Icon=r.kind==='video'||r.kind==='checkpoint'?Play:r.kind==='assessment'?ShieldCheck:r.kind==='practice'?ClipboardCheck:r.reason.includes('تعذر')?ImageOff:FileText;return <li key={r.id} className={'r10-requirement r10-requirement-'+r.kind}><span className="r10-requirement-number" aria-hidden="true">{String(index+1).padStart(2,'0')}</span><Icon size={18} aria-hidden="true"/><div><h4>{r.title}</h4><span className="r10-requirement-location"><MapPin size={12}/>{r.location}</span><p>{r.reason}</p>{r.reviewItems&&<div className="r10-pending-reviews" aria-label="عناصر المراجعة المتبقية">{r.reviewItems.map(item=><button key={item.id} type="button" onClick={()=>goToRequirement(r,item.id)}>{item.title}<ArrowUpLeft size={13}/></button>)}</div>}</div><button type="button" className="secondary r10-requirement-jump" onClick={()=>goToRequirement(r)} aria-label={r.action+' — '+r.title}>{r.action}<ArrowUpLeft size={15}/></button></li>})}</ol>}<footer><span><TriangleAlert size={14}/>حالة القراءة في هذه الصفحة للتوضيح؛ الخادم يعتمد الحفظ والمراجعات.</span><button type="button" className="text-button" disabled={refreshing} onClick={onRefresh}>{refreshing?'جارٍ التحقق…':'تحقق مجددًا'}</button></footer></section>
}
