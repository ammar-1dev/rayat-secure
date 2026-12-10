export type RetryBudget = { path:string; until:number; message:string };
const key='rayat_retry_deadlines_r6';
let budgets:RetryBudget[]=[];
try { budgets=JSON.parse(sessionStorage.getItem(key)||'[]').filter((x:any)=>typeof x.path==='string'&&Number.isFinite(x.until)&&x.until>Date.now()&&x.until<Date.now()+86400000); } catch { /* no credentials are stored */ }
const listeners=new Set<()=>void>();
export const retryStore={subscribe(fn:()=>void){listeners.add(fn);return()=>{listeners.delete(fn)}},getSnapshot:()=>budgets};
export function retryUntil(path:string){return budgets.find(x=>x.path===path)?.until||0}
export function rememberRetry(path:string,value:any,header:string|null){
 const seconds=Number(value.retryAfterSeconds??header);let duration=Number.isFinite(seconds)?seconds*1000:0;
 if(!duration&&value.retryAt)duration=Date.parse(value.retryAt)-Date.parse(value.serverTime||new Date().toISOString());
 if(!(duration>0))return 0;
 const until=Date.now()+Math.min(86400000,duration);budgets=[...budgets.filter(x=>x.path!==path&&x.until>Date.now()),{path,until,message:value.message||'انتظر انتهاء مدة الحماية قبل المحاولة مجددًا.'}].slice(-30);
 try {sessionStorage.setItem(key,JSON.stringify(budgets))}catch{}
 listeners.forEach(fn=>fn());return until;
}
export function remainingSeconds(until:number,now=Date.now()){return Number.isFinite(until)&&Number.isFinite(now)?Math.max(0,Math.ceil((until-now)/1000)):0}
export function formatRemaining(seconds:number){return Math.floor(seconds/60)+':'+String(seconds%60).padStart(2,'0')}
