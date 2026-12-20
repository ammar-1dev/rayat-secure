export const engineNames:Record<string,string>={Linux:'كالي / لينكس',Windows:'ويندوز',Router:'راوترات',Custom:'مرن · أوامرك',Arduino:'ESP32 · لوحة',Code:'برمجة · محرّر وتنفيذ'};
export const clockNames:Record<string,string>={Wall:'مهلة مستمرة من أول فتح',Active:'رصيد وقت جلسة استخدام'};
export const goalNames:Record<string,string>={FileExists:'وجود ملف / مجلد',FileContains:'ملف يحتوي نصًا',FileEquals:'محتوى ملف مطابق',Permission:'صلاحية ملف',Flag:'تسليم فلاغ المحاولة',RouterAddress:'عنوان واجهة',RouterUp:'واجهة مفعّلة',RouteExists:'مسار ثابت',CommandUsed:'استُخدم أمر',CommandCount:'عدد أوامر منفذة',Compiled:'ترجمة ناجحة',Uploaded:'رفع ناجح',PinState:'حالة منفذ',SketchHas:'السكتش يحتوي',Points:'نقاط كافية',CodeExecutes:'تنفيذ برنامج ناجح',CodeMatches:'تطابق المخرجات مع الحل'};
export function defaultSimulation():any{return {buttonLabel:'افتح اللاب',minutes:20,clockPolicy:'Wall',allowReset:true,maxAttempts:1,environment:{format:1,key:'linux-starter',version:'1.0.0',name:'Kali · مساحة لينكس',description:'نظام ملفات افتراضي للتدريب',engine:'Linux',engineVersion:'1',hostname:'kali',username:'student',startPath:'/home/student',welcome:'RayatSecure × Kali-style educational simulation',accent:'teal',commands:['help','pwd','ls','cd','cat','mkdir','touch','echo','cp','mv','rm','grep','head','tail','wc','find','chmod','whoami','id','uname','hostname','clear','history'],files:[{path:'/home/student/README.txt',content:'Create report.txt containing ready, then locate your flag.',directory:false,permissions:'644'},{path:'/home/student/.vault/flag.txt',content:'{{FLAG}}\n',directory:false,permissions:'644'}],devices:[],links:[]},app:{format:1,key:'linux-first-app',version:'1.0.0',name:'ملفك الأول والتحدي',engine:'Linux',instructions:'أنشئ report.txt داخل /home/student واكتب فيه ready. استكشف مجلد .vault واقرأ ملف الفلاغ ثم سلّمه. استخدم help لمراجعة الأوامر المتاحة.',goals:[{id:crypto.randomUUID(),title:'إنشاء تقرير يحتوي ready',kind:'FileContains',path:'/home/student/report.txt',expected:'ready',device:'',port:''},{id:crypto.randomUUID(),title:'العثور على فلاغ المحاولة وتسليمه',kind:'Flag',path:'',expected:'',device:'',port:''}]}};}
/** New training blocks are flag-free; legacy blocks keep their stored behavior. */
export function defaultTrainingSimulation():any {
 const a=defaultSimulation(); a.flagFreeTraining=true;
 a.environment.files=a.environment.files.filter((f:any)=>!String(f.content).includes('{{FLAG'));
 a.environment.files[0].content='Create report.txt containing ready.';
 a.app.instructions='استخدم الطرفية لإنشاء ملف report.txt داخل /home/student واكتب فيه ready، ثم افحص عملك.';
 a.app.goals=a.app.goals.filter((g:any)=>g.kind!=='Flag'); return a;
}
export type SimBounds={x:number;y:number;w:number;h:number};
export function fitSimulation(b:SimBounds,vw=innerWidth,vh=innerHeight):SimBounds{const gap=vw<600?6:16,minW=Math.min(640,vw-gap*2),minH=Math.min(380,vh-gap*2),w=Math.max(minW,Math.min(b.w,vw-gap*2)),h=Math.max(minH,Math.min(b.h,vh-gap*2));return {w,h,x:Math.max(gap,Math.min(b.x,vw-gap-w)),y:Math.max(gap,Math.min(b.y,vh-gap-h))};}
/** Shared opening size for every simulator, independent of its internal design. */
export function standardSimulationBounds(vw=innerWidth,vh=innerHeight):SimBounds{const w=Math.min(1220,vw-48),h=Math.min(760,vh-66);return fitSimulation({x:(vw-w)/2,y:(vh-h)/2,w,h},vw,vh);}
export function simulationClosed(status:string){return status==='Expired'||status==='Submitted';}
export function remainingSimulation(value:number,received:number,now:number){return Math.max(0,Math.ceil(value-(now-received)/1000));}
export function clockText(total:number){const seconds=Math.max(0,Math.ceil(total));return `${Math.floor(seconds/60).toString().padStart(2,'0')}:${(seconds%60).toString().padStart(2,'0')}`;}
export function pasteKey(e:{key:string;ctrlKey?:boolean;metaKey?:boolean;shiftKey?:boolean}){return ((e.ctrlKey||e.metaKey)&&e.key.toLowerCase()==='v')||(e.shiftKey&&e.key==='Insert');}
/** Structural guard for the local editor only. All capability, goal and size validation is repeated server-side. */
export function simulationDocumentError(d:any,kind:string,engine:string):string{
 const object=(x:any)=>!!x&&typeof x==='object'&&!Array.isArray(x),strings=(x:any,keys:string[])=>object(x)&&keys.every(k=>typeof x[k]==='string'),list=(x:any,max:number,check:(v:any)=>boolean)=>Array.isArray(x)&&x.length<=max&&x.every(check);
 if(!strings(d,['key','version','name','engine'])||d.format!==1||d.engine!==engine)return 'هيكل غير مكتمل، أو إصدار/محرك مختلف عن المحرر.';
 if(kind==='Environment'){
  if(!strings(d,['description','engineVersion','hostname','username','startPath','welcome','accent'])||!list(d.commands,80,v=>typeof v==='string')||!list(d.files,200,f=>strings(f,['path','content','permissions'])&&typeof f.directory==='boolean')||!list(d.devices,16,v=>strings(v,['name'])&&list(v.interfaces,16,p=>strings(p,['name','address'])&&typeof p.up==='boolean')&&list(v.routes,32,r=>strings(r,['destination','nextHop'])))||!list(d.links,32,l=>strings(l,['from','fromPort','to','toPort'])))return 'قوائم البيئة أو حقول الملفات والأجهزة والروابط غير مكتملة.';
 }else if(!strings(d,['instructions'])||!list(d.goals,30,g=>strings(g,['id','title','kind','path','expected','device','port'])))return 'قائمة أهداف التطبيق أو حقولها غير مكتملة.';
 return '';
}
