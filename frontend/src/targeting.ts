export type StudentChoice={id:string;fullName:string;username:string;universityId?:string;academicYear?:number;studyProgram?:string;available?:boolean};
export type GroupChoice={id:string;name:string;count:number;revision:number;ownerName?:string;ownerRole?:string};
export type TargetSelection={groups:GroupChoice[];students:StudentChoice[]};
export const emptyTarget=():TargetSelection=>({groups:[],students:[]});
export function uniqueById<T extends{id:string}>(items:T[]):T[]{return [...new Map(items.map(item=>[item.id,item])).values()]}
export function targetPayload(value:TargetSelection){const groups=uniqueById(value.groups);return{groupIds:groups.map(g=>g.id),studentIds:uniqueById(value.students).map(s=>s.id),groupRevisions:Object.fromEntries(groups.map(g=>[g.id,g.revision]))}}
export function fromAudience(audience:any):TargetSelection{return{groups:(audience?.groups||[]).map((g:any)=>({id:g.groupId,name:g.name,count:g.count,revision:g.revision})),students:(audience?.students||[]).filter((s:any)=>s.selectedDirectly!==false)}}
export function targetingStudentPath(search='',program='',year=''){const p=new URLSearchParams();if(search.trim())p.set('search',search.trim());if(['Bachelor','Diploma'].includes(program))p.set('program',program);if(/^[1-4]$/.test(year))p.set('year',year);return'/targeting/students'+(p.size?'?'+p:'')}
export function finalReplyLabels(message:any,reply:any):string[]{if(!reply)return[];if(message.replyKind==='FreeText')return[reply.text||''];const selected=new Set(reply.selectedOptionIds||[]);return(message.options||[]).filter((o:any)=>selected.has(o.id)).map((o:any)=>o.text)}
