import {useEffect,useState} from 'react';
import {Link} from 'react-router-dom';
import {Plus,Trash2,Code2,Save,Layers,Terminal,Network,Monitor,Download,Bot,FileText} from 'lucide-react';
import {api,request} from './api';
import {useData,Field,ErrorBox,useAction} from './ui';
import {useUnsaved} from './InterfaceSafety';
import {SimulationLauncher} from './SimulationWorkspace';
import {SimAppearanceEditor} from './SimAppearanceEditor';
import {ReferenceComposer,LEARNING_REFERENCE} from './LocalLearning';
import {engineNames,goalNames,defaultSimulation,simulationDocumentError} from './simulation';
import {TERMINAL_EXT,CODE_EXT} from './simThemes';
import './simulations.css';
function cppReference(){return "#include <bits/stdc++.h>\nusing namespace std;\n\nint main(){\n    ios::sync_with_stdio(false);\n    cin.tie(nullptr);\n    int a = 0, b = 0;\n    cin >> a >> b;\n    cout << a + b << '\\n';\n    return 0;\n}\n";}
function pythonReference(){return "import sys\n\n\ndef main():\n    data = sys.stdin.read().strip().split()\n    if len(data) < 2:\n        print(0)\n        return\n    print(int(data[0]) + int(data[1]))\n\n\nmain()\n";}
export function SimulationDocumentEditor({kind,document:doc,onChange,disabled=false,commands=[],onPendingChange=()=>{}}:any){
 const [advanced,setAdvanced]=useState(false),[json,setJson]=useState(''),[jsonError,setJsonError]=useState(''),[jsonBaseline,setJsonBaseline]=useState('');const rawDirty=advanced&&json!==jsonBaseline;
 useEffect(()=>{onPendingChange(rawDirty);return()=>onPendingChange(false);},[rawDirty]);
 useUnsaved(rawDirty,'تعديل JSON لإضافة المحاكاة');
 function edit(fn:(draft:any)=>void){if(disabled)return;const next=structuredClone(doc);fn(next);onChange(next);}
 const env=kind==='Environment';
 return <fieldset className="sim-document-editor" disabled={disabled}>
  <div className="form-row"><Field label="الاسم الظاهر"><input value={doc.name} maxLength={120} onChange={e=>edit(d=>d.name=e.target.value)}/></Field><Field label="الإصدار" hint="غيّره عند تحديث إضافة محفوظة؛ الأنشطة السابقة تحتفظ بنسختها."><input dir="ltr" value={doc.version} maxLength={32} onChange={e=>edit(d=>d.version=e.target.value)}/></Field></div>
  <Field label="معرّف الإضافة" hint="حروف إنجليزية صغيرة وأرقام وشرطة،2–64 محرفًا."><input dir="ltr" value={doc.key} maxLength={64} onChange={e=>edit(d=>d.key=e.target.value)}/></Field>
  {env?<>
   <Field label="وصف البيئة"><textarea value={doc.description} maxLength={4000} onChange={e=>edit(d=>d.description=e.target.value)}/></Field>
   <div className="form-row"><Field label="اسم المضيف"><input dir="ltr" value={doc.hostname} maxLength={32} onChange={e=>edit(d=>d.hostname=e.target.value)}/></Field><Field label="اسم المستخدم"><input dir="ltr" value={doc.username} maxLength={32} onChange={e=>edit(d=>d.username=e.target.value)}/></Field></div>
   <div className="form-row"><Field label="مسار البداية الافتراضي"><input dir="ltr" value={doc.startPath} maxLength={240} onChange={e=>edit(d=>d.startPath=e.target.value)}/></Field><Field label="لون مساحة العمل"><select value={doc.accent} onChange={e=>edit(d=>d.accent=e.target.value)}><option value="teal">زمردي تقني</option><option value="blue">أزرق</option><option value="violet">بنفسجي</option><option value="amber">كهرماني</option></select></Field></div>
   <Field label="رسالة فتح الطرفية"><textarea value={doc.welcome} maxLength={4000} onChange={e=>edit(d=>d.welcome=e.target.value)}/></Field>
   <SimAppearanceEditor value={doc.appearance} disabled={disabled} family={doc.engine==='Code'?'code':'terminal'} onChange={ap=>edit(d=>d.appearance=ap)}/>
   {doc.engine==='Code'&&<>
    <div className="form-row"><Field label="لغة البرمجة" hint="يُتجمَّع الكود ويُشغَّل ضد حالات الاختبار على الخادم."><select value={doc.language||'cpp'} onChange={e=>edit(d=>{d.language=e.target.value;if(e.target.value==='python'){d.reference=d.reference||pythonReference();}else{d.reference=d.reference||cppReference();}})}><option value="cpp">C++ (C++17)</option><option value="python">Python 3</option></select></Field><Field label="لغة العرض"><select value={doc.engineVersion||'1'} disabled><option value="1">1</option></select></Field></div>
    <Field label="الحل النموذجي (مخبّأ عن الطالب)" hint="يُستخدم لهدف «تطابق المخرجات». لا يُرسل للطالب. يحلّ البرنامج كاملاً."><textarea dir="ltr" className="sim-file-content" aria-label="الحل النموذجي" value={doc.reference||''} maxLength={4000} spellCheck={false} onChange={e=>edit(d=>d.reference=e.target.value)}/></Field>
   </>}
   <details className="sim-author-details"><summary>الأوامر المدعومة في هذه البيئة · {doc.commands.length}</summary><div className="sim-template-buttons" style={{marginBottom:8}}><button type="button" onClick={()=>edit(d=>d.commands=[...commands])}>تفعيل كل الأوامر القياسية (تشمل nano/vi/vim/tree/grep…)</button></div><div className="sim-command-choices">{commands.map((c:string)=><label key={c}><input type="checkbox" checked={doc.commands.includes(c)} onChange={e=>edit(d=>d.commands=e.target.checked?[...d.commands,c]:d.commands.filter((x:string)=>x!==c))}/><code>{c}</code></label>)}</div><small>إضافة اسم أمر غير موجود في المحرك لا تمنحه قدرة تنفيذ جديدة. لا Shell أو شبكة حقيقية.</small></details>
   {doc.engine==='Custom'&&<>
    <div className="sim-editor-section-title"><h3>أوامر المحاكاة · {doc.catalog?.length||0}</h3><button type="button" onClick={()=>edit(d=>{d.catalog??=[];d.catalog.push({name:'cmd'+(d.catalog.length+1),description:'',output:'',arity:0,argPattern:'',track:true});})}><Plus size={14}/> أمر</button></div>
    <p className="sim-editor-hint">كل أمر بيانات فقط: اسم + خرج ثابت. استخدم <code>{'{arg1}'}</code> للاستبدال. أي عدد تريده من الأوامر (حتى 200).</p>
    {(doc.catalog||[]).map((c:any,i:number)=><div className="sim-editor-subcard" key={i}><div className="sim-file-edit-head"><input dir="ltr" aria-label={'اسم الأمر '+(i+1)} value={c.name} maxLength={64} placeholder="scan" onChange={e=>edit(d=>d.catalog[i].name=e.target.value)}/><button type="button" aria-label={'حذف الأمر '+(i+1)} onClick={()=>edit(d=>d.catalog.splice(i,1))}><Trash2 size={15}/></button></div><div className="form-row"><Field label="الوصف (help)"><input value={c.description} maxLength={200} onChange={e=>edit(d=>d.catalog[i].description=e.target.value)}/></Field><Field label="عدد المعاملات"><input type="number" min={0} max={8} value={c.arity} onChange={e=>edit(d=>d.catalog[i].arity=Number(e.target.value))}/></Field></div><Field label="صيغة المعاملات (regex اختياري)" hint="مثال: ^[0-9.]{1,15}$"><input dir="ltr" value={c.argPattern} maxLength={200} onChange={e=>edit(d=>d.catalog[i].argPattern=e.target.value)}/></Field><textarea dir="ltr" className="sim-file-content" aria-label={'خرج الأمر '+(i+1)} value={c.output} maxLength={16000} placeholder="Scanning {arg1}...&#10;22/tcp open" onChange={e=>edit(d=>d.catalog[i].output=e.target.value)}/></div>)}
    <div className="sim-editor-section-title"><h3>فلاغات المحاكاة · {doc.flags?.length||0}</h3><button type="button" onClick={()=>edit(d=>{d.flags??=[];d.flags.push({key:'FLAG'+(d.flags.length+1),title:'فلاغ '+(d.flags.length+1),hint:'',filePath:'/.vault/flag'+(d.flags.length+1)+'.txt'});})}><Plus size={14}/> فلاغ</button></div>
    <p className="sim-editor-hint">اترك القائمة فارغة لمحاكاة بلا فلاغات (مراقبة فقط). كل فلاغ يُحقن بقيمة فريدة لكل محاولة.</p>
    {(doc.flags||[]).map((f:any,i:number)=><div className="sim-editor-subcard" key={i}><div className="sim-file-edit-head"><input dir="ltr" aria-label={'مفتاح الفلاغ '+(i+1)} value={f.key} maxLength={32} onChange={e=>edit(d=>d.flags[i].key=e.target.value.toUpperCase())}/><button type="button" aria-label={'حذف الفلاغ '+(i+1)} onClick={()=>edit(d=>d.flags.splice(i,1))}><Trash2 size={15}/></button></div><div className="form-row"><Field label="العنوان"><input value={f.title} maxLength={160} onChange={e=>edit(d=>d.flags[i].title=e.target.value)}/></Field><Field label="التلميح"><input value={f.hint} maxLength={400} onChange={e=>edit(d=>d.flags[i].hint=e.target.value)}/></Field></div><Field label="مكان زرع الفلاغ (مسار افتراضي)" hint="مثال /.vault/flag1.txt"><input dir="ltr" value={f.filePath} maxLength={240} onChange={e=>edit(d=>d.flags[i].filePath=e.target.value)}/></Field></div>)}
   </>}
   {doc.engine==='Router'?<>
    <div className="sim-editor-section-title"><h3>أجهزة الشبكة الافتراضية</h3><button type="button" onClick={()=>edit(d=>d.devices.push({name:'R'+(d.devices.length+1),interfaces:[{name:'GigabitEthernet0/0',address:'',up:false}],routes:[]}))}><Plus size={14}/> جهاز</button></div>
    {doc.devices.map((device:any,i:number)=><div className="sim-editor-subcard" key={i}><div className="form-row"><Field label="اسم الجهاز"><input dir="ltr" value={device.name} onChange={e=>edit(d=>{const old=d.devices[i].name;d.devices[i].name=e.target.value;d.links=d.links.map((l:any)=>({...l,from:l.from===old?e.target.value:l.from,to:l.to===old?e.target.value:l.to}));})}/></Field><button type="button" className="danger-text" onClick={()=>edit(d=>{d.links=d.links.filter((l:any)=>l.from!==d.devices[i].name&&l.to!==d.devices[i].name);d.devices.splice(i,1);})}><Trash2 size={15}/> حذف الجهاز</button></div>
     {device.interfaces.map((port:any,j:number)=><div className="sim-port-row" key={j}><input dir="ltr" aria-label={'واجهة '+device.name+' '+(j+1)} value={port.name} placeholder="GigabitEthernet0/0" onChange={e=>edit(d=>d.devices[i].interfaces[j].name=e.target.value)}/><input dir="ltr" aria-label={'عنوان '+device.name+' '+(j+1)} value={port.address} placeholder="10.10.10.1/24" onChange={e=>edit(d=>d.devices[i].interfaces[j].address=e.target.value)}/><label className="check"><input type="checkbox" checked={port.up} onChange={e=>edit(d=>d.devices[i].interfaces[j].up=e.target.checked)}/> UP</label><button type="button" aria-label="حذف الواجهة" onClick={()=>edit(d=>d.devices[i].interfaces.splice(j,1))}><Trash2 size={14}/></button></div>)}
     <button type="button" onClick={()=>edit(d=>d.devices[i].interfaces.push({name:'GigabitEthernet0/'+d.devices[i].interfaces.length,address:'',up:false}))}>+ واجهة</button>
    </div>)}
    <div className="sim-editor-section-title"><h3>روابط الأجهزة</h3><button type="button" onClick={()=>edit(d=>d.links.push({from:d.devices[0]?.name||'',fromPort:d.devices[0]?.interfaces[0]?.name||'',to:d.devices[1]?.name||'',toPort:d.devices[1]?.interfaces[0]?.name||''}))}>+ رابط</button></div>
    {doc.links.map((link:any,i:number)=><div className="sim-link-row" key={i}>{[['from','fromPort','من'],['to','toPort','إلى']].map(([key,pk,label])=><div key={key}><label>{label}</label><select aria-label={label+' جهاز'} value={link[key]} onChange={e=>edit(d=>{d.links[i][key]=e.target.value;d.links[i][pk]=d.devices.find((x:any)=>x.name===e.target.value)?.interfaces[0]?.name||'';})}>{doc.devices.map((d:any)=><option key={d.name}>{d.name}</option>)}</select><select aria-label={label+' واجهة'} value={link[pk]} onChange={e=>edit(d=>d.links[i][pk]=e.target.value)}>{doc.devices.find((d:any)=>d.name===link[key])?.interfaces.map((p:any)=><option key={p.name}>{p.name}</option>)}</select></div>)}<button type="button" aria-label="حذف الرابط" onClick={()=>edit(d=>d.links.splice(i,1))}><Trash2 size={14}/></button></div>)}
   </>:<>
    <div className="sim-editor-section-title"><h3>الملفات والمجلدات الابتدائية</h3><button type="button" onClick={()=>edit(d=>d.files.push({path:doc.engine==='Windows'?'C:\\Users\\Student\\new.txt':'/home/student/new.txt',content:'',directory:false,permissions:'644'}))}><Plus size={14}/> ملف / مجلد</button></div>
    <p className="sim-editor-hint">اكتب <code>{'{{FLAG}}'}</code> في محتوى ملف ليُستبدل بفلاغ مختلف لكل جلسة. كل المسارات افتراضية داخل المحاكي.</p>
    {doc.files.map((file:any,i:number)=><div className="sim-editor-subcard" key={i}><div className="sim-file-edit-head"><input dir="ltr" aria-label={'مسار الملف '+(i+1)} value={file.path} maxLength={240} onChange={e=>edit(d=>d.files[i].path=e.target.value)}/><button type="button" aria-label={'حذف الملف '+(i+1)} onClick={()=>edit(d=>d.files.splice(i,1))}><Trash2 size={15}/></button></div><div className="form-row"><label className="check"><input type="checkbox" checked={file.directory} onChange={e=>edit(d=>{d.files[i].directory=e.target.checked;d.files[i].permissions=e.target.checked?'755':'644';})}/> مجلد</label>{doc.engine==='Linux'&&<Field label="الصلاحيات"><input dir="ltr" value={file.permissions} maxLength={3} onChange={e=>edit(d=>d.files[i].permissions=e.target.value)}/></Field>}</div>{!file.directory&&<textarea dir="auto" className="sim-file-content" aria-label={'محتوى الملف '+(i+1)} value={file.content} maxLength={32768} spellCheck={false} onChange={e=>edit(d=>d.files[i].content=e.target.value)}/>}</div>)}
   </>}
  </>:<>
   <Field label="تعليمات التطبيق للطالب" hint="نص واضح يظهر بجانب المحاكي؛ لا تضع الإجابة أو الفلاغ هنا."><textarea rows={6} value={doc.instructions} maxLength={12000} onChange={e=>edit(d=>d.instructions=e.target.value)}/></Field>
   {doc.engine==='Code'&&<Field label="كود البداية (يظهر للطالب في المحرّر)" hint="هيكل ابتدائي يبدأ منه الطالب. الطالب يكتب البرنامج الكامل."><textarea dir="ltr" className="sim-file-content" aria-label="كود البداية" value={doc.code||''} maxLength={4000} spellCheck={false} onChange={e=>edit(d=>d.code=e.target.value)}/></Field>}
   <div className="sim-editor-section-title"><h3>الأهداف والتحقق الخادمي</h3><button type="button" onClick={()=>edit(d=>d.goals.push({id:crypto.randomUUID(),title:'هدف جديد',kind:doc.engine==='Router'?'RouterUp':doc.engine==='Custom'?'Flag':doc.engine==='Code'?'CodeMatches':'FileExists',path:'',expected:'',device:'',port:'',testCases:[],minimumPercent:80}))}><Plus size={14}/> هدف</button></div>
   {doc.goals.map((goal:any,i:number)=><div className="sim-editor-subcard" key={goal.id}><div className="sim-file-edit-head"><input aria-label={'عنوان الهدف '+(i+1)} value={goal.title} maxLength={200} onChange={e=>edit(d=>d.goals[i].title=e.target.value)}/><button type="button" aria-label="حذف الهدف" onClick={()=>edit(d=>d.goals.splice(i,1))}><Trash2 size={15}/></button></div><Field label="نوع التحقق"><select value={goal.kind} onChange={e=>edit(d=>d.goals[i].kind=e.target.value)}>{Object.entries(goalNames).filter(([key])=>doc.engine==='Router'?['RouterAddress','RouterUp','RouteExists'].includes(key):!key.startsWith('Router')&&key!=='RouteExists'&&(doc.engine==='Linux'||key!=='Permission')&&(!['CommandUsed','CommandCount'].includes(key)||doc.engine==='Custom')&&(doc.engine==='Custom'?['Flag','CommandUsed','CommandCount'].includes(key):!['CommandUsed','CommandCount'].includes(key))).map(([key,label])=><option value={key} key={key}>{label}</option>)}</select></Field>
    {goal.kind==='Flag'?<p className="sim-editor-hint">يولّد الخادم فلاغًا مختلفًا لكل جلسة، ولا تعتمد على قيمة ثابتة مشتركة. ضعه في ملفات البيئة باستخدام {'{{FLAG}}'}.</p>:<>
     {doc.engine==='Code'&&goal.kind==='CodeExecutes'&&<div className="sim-code-goal-tests">
      <p className="sim-editor-hint">يُتجمَّع الكود ويُشغَّل ضد كل حالة. النجاح = تطابق المخرجات.</p>
      <button type="button" onClick={()=>edit(d=>d.goals[i].testCases=[...(d.goals[i].testCases||[]),{input:'',expected:''}])}><Plus size={13}/> حالة اختبار</button>
      {(goal.testCases||[]).map((t:any,j:number)=><div className="sim-test-case-row" key={j}><input dir="ltr" aria-label={'مدخلة الحالة '+(j+1)} value={t.input} maxLength={2000} placeholder="مدخلة stdin (مثال: 3 5)" onChange={e=>edit(d=>d.goals[i].testCases[j].input=e.target.value)}/><input dir="ltr" aria-label={'المخرج المتوقع '+(j+1)} value={t.expected} maxLength={4000} placeholder="المخرج المتوقع (مثال: 8)" onChange={e=>edit(d=>d.goals[i].testCases[j].expected=e.target.value)}/><button type="button" aria-label="حذف الحالة" onClick={()=>edit(d=>d.goals[i].testCases.splice(j,1))}><Trash2 size={14}/></button></div>)}
     </div>}
     {doc.engine==='Code'&&goal.kind==='CodeMatches'&&<Field label="نسبة التطابق المطلوبة بالمحارف (%)" hint="مقارنة نصية مباشرة بالمحارف مع الحل النموذجي (مثال: 100 حرف ونسبة 80% ⇒ خطأ 20 حرفًا = ناجح)."><input type="number" min={0} max={100} step={0.01} value={goal.minimumPercent??80} onChange={e=>edit(d=>d.goals[i].minimumPercent=Number(e.target.value))}/></Field>}
     {doc.engine==='Router'&&<div className="form-row"><Field label="الجهاز"><input dir="ltr" value={goal.device} onChange={e=>edit(d=>d.goals[i].device=e.target.value)}/></Field>{goal.kind!=='RouteExists'&&<Field label="الواجهة"><input dir="ltr" value={goal.port} onChange={e=>edit(d=>d.goals[i].port=e.target.value)}/></Field>}</div>}
     {(!goal.kind.startsWith('Router'))&&<Field label={goal.kind==='RouteExists'?'الشبكة الهدف CIDR':'مسار الملف / المجلد'}><input dir="ltr" value={goal.path} maxLength={240} onChange={e=>edit(d=>d.goals[i].path=e.target.value)}/></Field>}
     {!['FileExists','RouterUp'].includes(goal.kind)&&<Field label={goal.kind==='RouteExists'?'عنوان القفزة التالية':goal.kind==='RouterAddress'?'العنوان والقناع CIDR':'القيمة المطلوبة (خاصة بالمؤلف)'}><textarea dir="auto" value={goal.expected} maxLength={4000} onChange={e=>edit(d=>d.goals[i].expected=e.target.value)}/></Field>}
    </>}
   </div>)}
  </>}
  <button type="button" className="sim-json-toggle" onClick={()=>{if(rawDirty&&!confirm('تجاهل تغييرات JSON غير المطبقة؟'))return;setAdvanced(!advanced);setJson(JSON.stringify(doc,null,2));setJsonBaseline(JSON.stringify(doc,null,2));setJsonError('');}}><Code2 size={15}/> {advanced?'إغلاق التحرير المتقدم':'الهيكل المتقدم JSON'}</button>
  {advanced&&<div className="sim-json-editor"><p>تعديل بيانات فقط؛ لا سكربتات أو برامج تنفيذية. طبّق JSON أولًا ثم احفظ الإضافة.</p><textarea dir="ltr" aria-label="JSON الإضافة" maxLength={524288} spellCheck={false} rows={16} value={json} onChange={e=>setJson(e.target.value)}/><button type="button" onClick={()=>{try{const d=JSON.parse(json);const issue=simulationDocumentError(d,kind,doc.engine);if(issue)throw new Error(issue);onChange(d);setJson(JSON.stringify(d,null,2));setJsonBaseline(JSON.stringify(d,null,2));setJsonError('');}catch(e){setJsonError((e as Error).message);}}}>تطبيق JSON على المحرر</button>{jsonError&&<ErrorBox text={jsonError}/>}</div>}
 </fieldset>;
}
function SimAssistantConfig({labId,activity,assessment,edit,disabled}:any){
 const [composer,setComposer]=useState<any>(null);
 const [err,setErr]=useState('');
 const docs=useData(labId?`/manage/labs/${labId}/local-learning/documents`:null);
 const ref=activity.externalAssistantReference;
 const enabled=!!activity.externalAssistantEnabled;
 async function openVersion(){
  if(!labId||!ref)return;
  setErr('');
  try{
   const p=await api(`/manage/labs/${labId}/local-learning/documents/${ref.assetId}`);
   setComposer({link:ref,pages:p.pages||[{number:1,text:''}],pdf:ref.sourcePdfAssetId?{id:ref.sourcePdfAssetId,name:p.sourceName}:null});
  }catch(e){setErr((e as Error).message||'تعذر فتح المرجع.');}
 }
 return <div className="sim-assistant-config" data-sim-assistant-config>
  <div className="sim-assistant-config-head">
   <label className="check sim-flag-toggle">
    <input type="checkbox" disabled={disabled} checked={enabled} onChange={e=>edit((d:any)=>{d.externalAssistantEnabled=e.target.checked;})}/>
    <span><Bot size={15} className="sim-inline-icon"/> <strong>السماح بالذكاء الاصطناعي (مساعد المرجع داخل المحاكي)</strong> — عند تفعيله يظهر للطالب زر للسؤال والاستفسار بالاستناد فقط إلى الملف المرفق{assessment?' أثناء هذا التقييم':''}</span>
   </label>
  </div>
  {enabled&&!ref&&<p className="sim-assistant-warn" role="alert">اربط ملف مرجع تعليمي (PDF أو نصًا) أدناه حتى يعمل مساعد المحاكي ويُقبل حفظ اللاب.</p>}
  {labId?<div className="sim-assistant-ref-row">
   {ref?<div className="sim-assistant-linked">
    <FileText size={16}/>
    <div>
     <strong>{ref.title}</strong>
     <small>{ref.sourcePdfAssetId?'ملف PDF معتمد':'مرجع نصي معتمد'} · إصدار {String(ref.assetId||'').slice(0,8)}</small>
    </div>
    <button type="button" disabled={disabled} onClick={openVersion}>معاينة / تحديث</button>
    <button type="button" className="sim-danger-btn" disabled={disabled} onClick={()=>{if(confirm('إزالة ربط ملف المرجع من هذا المحاكي؟ (يبقى الملف محفوظًا في اللاب)'))edit((d:any)=>{d.externalAssistantReference=null;d.externalAssistantEnabled=false;});}}><Trash2 size={14}/> إزالة</button>
   </div>:<span className="sim-editor-hint">لم يُربط ملف مرجع لهذا المحاكي بعد.</span>}
   <div className="sim-template-buttons">
    <button type="button" disabled={disabled} onClick={()=>setComposer({})}><Plus size={14}/> رفع ملف مرجع (PDF أو نص)</button>
    {(docs.data?.items||[]).length>0&&<select aria-label="اختر مرجعًا من اللاب" disabled={disabled} value="" onChange={e=>{const chosen=docs.data?.items?.find((x:any)=>x.assetId===e.target.value);if(!chosen)return;edit((d:any)=>{d.externalAssistantReference={assetId:chosen.assetId,sourcePdfAssetId:null,title:chosen.title,purpose:LEARNING_REFERENCE};d.externalAssistantEnabled=true;});}}>
     <option value="">أو اختر مرجعًا معتمدًا من اللاب…</option>
     {(docs.data?.items||[]).map((x:any)=><option key={x.assetId} value={x.assetId}>{x.title}</option>)}
    </select>}
   </div>
  </div>:<p className="sim-editor-hint">لحماية المراجع وربطها بمخزن اللاب، اربط ملف PDF أو النص عند إدراج المحاكي داخل اللاب.</p>}
  {err&&<ErrorBox text={err}/>}
  {composer&&labId&&<ReferenceComposer labId={labId} initial={composer} disabled={disabled} requirePdf={false} onClose={()=>setComposer(null)} onSave={(link:any)=>{edit((d:any)=>{d.externalAssistantReference=link;d.externalAssistantEnabled=true;});docs.reload();setComposer(null);}}/>}
 </div>;
}
function SimDynamicRulesEditor({activity,edit,disabled}:any){
 const isCode=activity.environment?.engine==='Code';
 const isRouter=activity.environment?.engine==='Router';
 const rules:Array<{target:string;kind:string;options:string[]}>=activity.dynamicReplacements||[];
 const [samples,setSamples]=useState<Array<Record<string,string>>|null>(null);
 const [previewError,setPreviewError]=useState('');
 const [previewBusy,setPreviewBusy]=useState(false);

 function addRule(kind:string){
  const placeholder=kind==='ip'?'10.10.10.1':kind==='filename'?'report.txt':kind==='identifier'?'nodesCount':'token';
  edit((d:any)=>{d.dynamicReplacements=[...(d.dynamicReplacements||[]),{target:'',kind,options:[]}];});
  void placeholder;
  setSamples(null);
 }
 async function preview(){
  setPreviewBusy(true);setPreviewError('');
  try{
   const res=await api('/simulations/dynamic-preview','POST',{rules,renameIdentifiers:isCode?(activity.renameIdentifiers||[]):[]});
   setSamples(res?.samples||[]);
  }catch(e){setPreviewError((e as Error).message);setSamples(null);}
  finally{setPreviewBusy(false);}
 }
 return <div className="sim-dynamic-rules" data-sim-dynamic-rules>
  <div className="sim-editor-section-title">
   <div>
    <h4>تبديل تلقائي مختلف لكل طالب (متغيرات · ملفات · IP · بدائل)</h4>
    <p className="sim-editor-hint">{isCode?'أضف أسماء المتغيرات في الكود والشرح؛ يُستبدل كل اسم تلقائيًا عند كل طالب بمعرّف إنجليزي مفهوم بنفس عدد الأحرف تمامًا (أو من بدائلك المحددة).':isRouter?'أضف عناوين IP لتتغير تلقائيًا لكل طالب مع الحفاظ على نفس الشبكة الفرعية (/24) حتى يبقى ping والمسارات سليمة 100%.':'أضف أسماء ملفات/مجلدات أو عناوين IP أو كلمات؛ تُستبدل تلقائيًا لكل طالب داخل الملفات والمجلدات والأهداف والتعليمات معًا.'}</p>
   </div>
   <button type="button" disabled={disabled||previewBusy||(rules.length===0&&(!isCode||!(activity.renameIdentifiers||[]).length))} onClick={preview}>{previewBusy?'جارٍ التوليد…':'معاينة مثال لطالبين'}</button>
  </div>
  <div className="sim-template-buttons sim-dynamic-add-bar">
   {isCode&&<button type="button" disabled={disabled} onClick={()=>addRule('identifier')}><Plus size={14}/> متغير برمجي (بنفس الطول)</button>}
   {!isCode&&!isRouter&&<button type="button" disabled={disabled} onClick={()=>addRule('filename')}><Plus size={14}/> اسم ملف / مجلد</button>}
   {!isCode&&<button type="button" disabled={disabled} onClick={()=>addRule('ip')}><Plus size={14}/> عنوان IPv4</button>}
   <button type="button" disabled={disabled} onClick={()=>addRule('options')}><Plus size={14}/> كلمة / بدائل مخصصة</button>
  </div>
  {isCode&&<Field label="قائمة سريعة لأسماء متغيرات (بنفس عدد الأحرف)" hint="توافق مباشر مع ملفات .rayatcode: افصلها بفاصلة أو سطر جديد (مثال: nodesCount, latencyMs, grade, isSecure)."><textarea dir="ltr" rows={2} value={(activity.renameIdentifiers||[]).join(', ')} placeholder="nodesCount, latencyMs, grade, isSecure" onChange={e=>{setSamples(null);edit((d:any)=>{d.renameIdentifiers=e.target.value.split(/[,\n\s]+/).map((s:string)=>s.trim()).filter(Boolean);});}}/></Field>}
  {rules.map((r,i)=><div className="sim-dynamic-row" key={i}>
   <input dir="ltr" aria-label={'النص الأصلي '+(i+1)} value={r.target||''} maxLength={64} placeholder={r.kind==='ip'?'10.10.10.1':r.kind==='filename'?'report.txt':r.kind==='identifier'?'nodesCount':'كلمة أصلية'} onChange={e=>{setSamples(null);edit((d:any)=>{d.dynamicReplacements[i].target=e.target.value;});}}/>
   <select aria-label={'نوع التبديل '+(i+1)} value={r.kind||'identifier'} onChange={e=>{setSamples(null);edit((d:any)=>{d.dynamicReplacements[i].kind=e.target.value;});}}>
    <option value="identifier">متغير (بنفس الطول)</option>
    <option value="filename">اسم ملف (يحفظ الامتداد)</option>
    <option value="ip">عنوان IPv4</option>
    <option value="options">نص / بدائل محددة</option>
   </select>
   <input dir="ltr" aria-label={'بدائل اختيارية '+(i+1)} value={(r.options||[]).join(', ')} placeholder={r.kind==='options'?'مطلوب: بديل1, بديل2, بديل3':'اختياري (اتركه فارغًا للتوليد التلقائي)'} onChange={e=>{setSamples(null);edit((d:any)=>{d.dynamicReplacements[i].options=e.target.value.split(',').map((s:string)=>s.trim()).filter(Boolean);});}}/>
   <button type="button" aria-label={'حذف القاعدة '+(i+1)} disabled={disabled} onClick={()=>{setSamples(null);edit((d:any)=>{d.dynamicReplacements.splice(i,1);});}}><Trash2 size={15}/></button>
  </div>)}
  {previewError&&<ErrorBox text={previewError}/>}
  {samples&&samples.length>0&&<div className="sim-dynamic-preview" role="status">
   {samples.map((m,idx)=><div key={idx}><strong>طالب {idx+1}:</strong><ul>{Object.entries(m).map(([k,v])=><li key={k}><code dir="ltr">{k}</code> ← <code dir="ltr">{v}</code></li>)}</ul></div>)}
  </div>}
 </div>;
}
export function SimulationActivityEditor({value,onChange,disabled=false,assessment=false,labId,libraryPreview=false}:any){
 const templates=useData('/simulations/templates'),library=useData('/simulations/library'),{busy,run}=useAction(),[editing,setEditing]=useState(''),[saved,setSaved]=useState(''),[documentDirty,setDocumentDirty]=useState(false);
 const a=value||defaultSimulation();const commands=templates.data?.engines.find((e:any)=>e.key===a.environment?.engine)?.commands||a.environment?.commands||[];
 function edit(fn:(d:any)=>void){if(disabled)return;const next=structuredClone(a);fn(next);onChange(next);setSaved('');}
 return <div className="sim-activity-editor">
  <div className="sim-activity-editor-title"><Layers size={21}/><div><h3>{libraryPreview?'المعاينة وتخصيص المظهر':'المحاكي ومهامه'}</h3><p>{libraryPreview?'اختر محاكيًا من المكتبة وخصّص مظهره ومعاينته؛ تُضبط إعدادات الاختبار والحماية عند إدراجه داخل اللاب.':'صمّم مساحة التطبيق كالطرفية، ثم حدّد المهام وإعدادات التشغيل والحماية الخاصة بهذا اللاب.'}</p></div><Link to="/studio/simulations">مركز المحاكيات</Link></div>
  {a.flagFreeTraining&&<p className="notice">هذا تدريب بلا فلاغات. استخدم مهام الأوامر أو الملفات، وأزل أي أهداف فلاغ أو مواضع حقن من القوالب قبل الحفظ.</p>}
  {(templates.error||library.error)&&<ErrorBox text={templates.error||library.error} retry={()=>{templates.reload();library.reload();}}/>}
  <fieldset disabled={disabled||busy}>
   <Field label="محاكاة خارجية من مكتبتي" hint="نسخة مستقلة في مسودة النشاط. تشغيل الطلاب والنشر معطّلان حتى اكتمال العزل."><select aria-label="محاكاة خارجية من مكتبتي" value="" onChange={event=>{const row=library.data?.items.find((p:any)=>p.id===event.target.value&&p.kind==='External'&&p.active);if(!row)return;if(value&&!confirm('إرفاق نسخة من المحاكاة الخارجية في هذا النشاط؟'))return;setEditing('');setDocumentDirty(false);run(async()=>{const attached=labId?await api(`/simulations/external/${row.id}/attach/labs/${labId}`,'POST',{assessment:!!assessment}):{document:row.document,reference:null};edit(d=>{d.external=structuredClone(attached.document);d.externalAssistantReference=attached.reference;d.externalAssistantEnabled=false;if(!assessment)d.flagFreeTraining=true;});});}}><option value="">{a.external?`${a.external.name} · ${a.external.version}`:'اختر محاكيًا خارجيًا…'}</option>{(library.data?.items||[]).filter((p:any)=>p.kind==='External'&&p.active&&(!p.profile||p.profile.usage===(assessment?'Assessment':'Training'))).map((p:any)=><option key={p.id} value={p.id}>{p.name} · {p.version}</option>)}</select></Field>
   {a.external?<div className="notice"><strong>مسودة محاكاة خارجية: {a.external.name}</strong><p>تضم هذه النسخة {a.external.fields?.length||0} حقلًا و{a.external.rules?.length||0} هدفًا. لا يمكن نشرها أو تشغيلها للطلاب قبل اكتمال العزل الآمن. استخدم مركز المحاكيات لمعاينة المؤلف ببيانات تجريبية فقط.</p><button type="button" onClick={()=>{if(confirm('إزالة المحاكاة الخارجية من النشاط والعودة للمحاكاة المدمجة؟'))edit(d=>{d.external=null;d.externalAssistantReference=null;d.externalAssistantEnabled=false;});}}>العودة للمحاكاة المدمجة</button></div>:<>
   <div className="sim-template-buttons">{(templates.data?.engines||[]).map((e:any)=><button type="button" key={e.key} onClick={()=>{if(value&&!confirm('استبدال البيئة والتطبيق بقالب البداية؟ تبقى إعدادات الوقت.'))return;edit(d=>{d.external=null;d.environment=structuredClone(e.template.environment);d.app=structuredClone(e.template.app);});}}>{e.key==='Router'?<Network size={17}/>:e.key==='Windows'?<Monitor size={17}/>:<Terminal size={17}/>} قالب {engineNames[e.key]}</button>)}</div>
   <div className="form-row sim-unified-pickers">
    <Field label={`محاكي ترمينال (${TERMINAL_EXT})`} hint="نسخة كاملة: ملفات + أوامر + مهام + ثيم.">
     <select aria-label="اختر محاكي ترمينال" value="" onChange={event=>{const row=library.data?.items.find((p:any)=>p.id===event.target.value&&p.kind==='Terminal'&&p.active);if(!row)return;if(value&&!confirm('استبدال المحاكي الحالي بحزمة الترمينال المختارة؟'))return;edit(d=>{const doc=structuredClone(row.document);d.external=null;d.environment=doc.environment;d.app=doc.app;d.variables=doc.variables||[];d.variants=doc.variants||[];d.dynamicReplacements=doc.dynamicReplacements||[];d.passPercentage=doc.passPercentage??100;});}}>
      <option value="">{a.environment?.engine!=='Code'?`${a.app?.name||a.environment?.name||'ترمينال'} · ${a.app?.version||'1.0.0'}`:'اختر محاكي ترمينال…'}</option>
      {(library.data?.items||[]).filter((p:any)=>p.kind==='Terminal'&&p.active).map((p:any)=><option key={p.id} value={p.id}>{p.name} · {engineNames[p.engine]||p.engine} · v{p.version}</option>)}
     </select>
    </Field>
    <Field label={`محاكي برمجة (${CODE_EXT})`} hint="مقارنة نصية بالمحارف + تغيير أسماء المتغيرات بنفس الطول لكل طالب.">
     <select aria-label="اختر محاكي برمجة" value="" onChange={event=>{const row=library.data?.items.find((p:any)=>p.id===event.target.value&&p.kind==='Code'&&p.active);if(!row)return;if(value&&!confirm('استبدال المحاكي الحالي بحزمة البرمجة المختارة؟'))return;edit(d=>{const doc=structuredClone(row.document);d.external=null;d.environment=doc.environment;d.app=doc.app;d.variables=doc.variables||[];d.variants=doc.variants||[];d.renameIdentifiers=doc.renameIdentifiers||[];d.dynamicReplacements=doc.dynamicReplacements||[];d.passPercentage=doc.passPercentage??80;});}}>
      <option value="">{a.environment?.engine==='Code'?`${a.app?.name||'برمجة'} · ${a.app?.version||'1.0.0'}`:'اختر محاكي برمجة…'}</option>
      {(library.data?.items||[]).filter((p:any)=>p.kind==='Code'&&p.active).map((p:any)=><option key={p.id} value={p.id}>{p.name} · {p.document?.environment?.language||'Code'} · v{p.version}</option>)}
     </select>
    </Field>
   </div>
   {a.environment.engine!==a.app.engine&&<ErrorBox text="المحرك مختلف بين البيئة والتطبيق؛ اختر محاكيًا متوافقًا أو قالبًا كاملًا."/>}</>}
   {!a.external&&<SimAppearanceEditor value={a.environment?.appearance} compact disabled={disabled||busy} family={a.environment?.engine==='Code'?'code':'terminal'} onChange={ap=>edit(d=>{d.environment.appearance=ap;})}/>}
   {libraryPreview?<p className="notice sim-preview-only-note">إعدادات التشغيل والاختبار (إجباري الإكمال، الذكاء الاصطناعي وملف المرجع، نسبة النجاح، تغيير أسماء المتغيرات، المدة، المحاولات، منع النسخ/اللصق، ربط المتصفح، والمراقبة) تظهر وتُضبط <strong>عند إدراج المحاكي داخل اللاب</strong>.</p>:<div className="sim-lab-controls" data-sim-lab-controls>
    <h3>إعدادات التشغيل والتقييم داخل اللاب</h3>
    {!a.external&&<div className="form-row">
     <label className="check sim-flag-toggle"><input type="checkbox" checked={!!a.requireCompletion} onChange={e=>edit(d=>{d.requireCompletion=e.target.checked;})}/><span><strong>إجباري الإكمال</strong> — يُمنع التسليم قبل بلوغ نسبة النجاح (وعند تعطيله يمكن التسليم فورًا)</span></label>
     <Field label="نسبة النجاح المطلوبة (%)" hint="مثال: 80 ⇒ خطأ 20 حرفًا من 100 يعتبر ناجحًا."><input type="number" min={1} max={100} step={0.5} value={a.passPercentage??(a.environment?.engine==='Code'?80:100)} onChange={e=>edit(d=>{d.passPercentage=Number(e.target.value);})}/></Field>
    </div>}
    {!a.external&&<SimAssistantConfig labId={labId} activity={a} assessment={assessment} edit={edit} disabled={disabled||busy}/>}
    {!a.external&&<SimDynamicRulesEditor activity={a} edit={edit} disabled={disabled||busy}/>}
    {a.external&&labId&&<div className="notice" data-sim-pdf-reference><strong>مرجع مساعد المحاكي</strong>{a.externalAssistantReference?<><p>المرجع المعتمد: {a.externalAssistantReference.title}. هذه نسخة خاصة بالنشاط من مرجع المكتبة.</p><label className="check"><input type="checkbox" checked={!!a.externalAssistantEnabled} onChange={e=>edit(d=>d.externalAssistantEnabled=e.target.checked)}/> السماح بمساعد المرجع {assessment?'أثناء هذا التقييم':'في هذا التدريب'} فقط</label></>:<p>لا يوجد مرجع معتمد مع نسخة المحاكي هذه. لإضافته، عد إلى مكتبة المحاكيات وأعد استدعاء المحاكي.</p>}</div>}
    <div className="form-row"><Field label="نص زر الفتح"><input value={a.buttonLabel} maxLength={80} onChange={e=>edit(d=>d.buttonLabel=e.target.value)}/></Field><Field label="المدة بالدقائق"><input type="number" min={1} max={1440} value={a.minutes} onChange={e=>edit(d=>d.minutes=Number(e.target.value))}/></Field></div>
    {a.external&&!assessment&&<Field label="نسبة نجاح التدريب (%)" hint="تُحتسب نسبة الأهداف المكتملة على الخادم. تتحقق نقاط التدريب عند بلوغ النسبة المطلوبة."><input type="number" min={1} max={100} step={0.01} value={a.externalTrainingPassPercentage??100} onChange={e=>edit(d=>d.externalTrainingPassPercentage=Number(e.target.value))}/></Field>}
    <Field label="سياسة الوقت"><select value={a.clockPolicy} onChange={e=>edit(d=>d.clockPolicy=e.target.value)}><option value="Wall">مهلة مستمرة من أول فتح، حتى عند الإغلاق</option><option value="Active">رصيد وقت جلسة استخدام، يتوقف بعد إغلاقها المعتمد</option></select></Field>
    <p className="sim-editor-hint">{a.clockPolicy==='Wall'?'إغلاق الصفحة أو إعادة فتحها لا يغيّر موعد الانتهاء.':'يُحسب وقت الجلسة المفتوحة، لا وقت الكتابة أو الانتباه. الانقطاع غير الصريح يُحتسب حتى انتهاء مهلة25 ثانية.'}{assessment?' يوجد أيضًا موعد تقييم ثابت لا يتوقف بأي سياسة.':' موعد الغرفة، إن وجد، حد أعلى لا يمكن تجاوزه.'}</p>
    <div className="form-row"><label className="check"><input type="checkbox" checked={a.allowReset} onChange={e=>edit(d=>d.allowReset=e.target.checked)}/> السماح بإعادة الملفات دون إعادة الوقت</label>{!assessment&&<Field label="عدد المحاولات"><input type="number" min={1} max={10} value={a.maxAttempts} onChange={e=>edit(d=>{const n=Math.max(1,Math.min(10,Number(e.target.value)));d.maxAttempts=n;if((d.penalties||[]).length)d.penalties=Array.from({length:n},(_,i)=>Math.min(90,d.penalties[i]??i*10));})}/></Field>}</div>
    {!assessment&&<div className="sim-lab-security-controls">
     <h4>ضوابط الحماية والنسخ والمتصفح والمراجعة</h4>
     <div className="form-row">
      <Field label="انتظار المحاولة التالية بالدقائق"><input type="number" min={0} max={1440} value={a.cooldownMinutes??0} onChange={e=>edit(d=>d.cooldownMinutes=Number(e.target.value))}/></Field>
      <Field label="خصومات المحاولات (%)"><div className="penalties">{Array.from({length:Math.max(1,Math.min(10,Number(a.maxAttempts||1)))},(_,i)=><label key={i}><span>{i+1}</span><input type="number" min={0} max={90} value={(a.penalties||[])[i]??0} onChange={e=>edit(d=>{const count=Math.max(1,Math.min(10,Number(d.maxAttempts||1)));const arr=Array.from({length:count},(_,idx)=>d.penalties?.[idx]??0);arr[i]=Math.max(0,Math.min(90,Number(e.target.value)));d.penalties=arr;})}/></label>)}</div></Field>
     </div>
     <label className="check"><input type="checkbox" checked={!!a.blockClipboard} onChange={e=>edit(d=>d.blockClipboard=e.target.checked)}/> منع النسخ والقص واللصق أثناء التطبيق</label>
     <label className="check"><input type="checkbox" checked={!!a.bindBrowser} onChange={e=>edit(d=>d.bindBrowser=e.target.checked)}/> ربط المحاولة بالمتصفح الذي يبدأها</label>
     <label className="check"><input type="checkbox" checked={!!a.restricted} onChange={e=>edit(d=>d.restricted=e.target.checked)}/> تفعيل اعتماد المتصفح ومراقبة المغادرة دون إيقاف الوقت</label>
     <label className="check"><input type="checkbox" checked={a.allowAnswerReview!==false} onChange={e=>edit(d=>d.allowAnswerReview=e.target.checked)}/> السماح بمراجعة تفاصيل المحاولة بعد التسليم</label>
     <label className="check"><input type="checkbox" checked={!!a.awardFlagOnSuccess} onChange={e=>edit(d=>d.awardFlagOnSuccess=e.target.checked)}/> منح فلاغ خاص للطالب بعد نجاحه (بادئة المنصة)</label>
    </div>}
   </div>}
   {!a.external&&<div className="sim-template-buttons">{[['Environment','تصميم مساحة التطبيق والأوامر'],['App','تصميم المهمة والتحقق']].map(([key,label])=><button type="button" key={key} onClick={()=>{if(documentDirty&&!confirm('تجاهل تغييرات JSON غير المطبقة؟'))return;setDocumentDirty(false);setEditing(editing===key?'':key);}}>{label}</button>)}<button type="button" disabled={busy} onClick={()=>run(async()=>{const response=await request('/simulations/unified/export',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({environment:a.environment,app:a.app,appearance:a.environment?.appearance||null,variables:a.variables||[],variants:a.variants||[],renameIdentifiers:a.renameIdentifiers||[],dynamicReplacements:a.dynamicReplacements||[],passPercentage:a.passPercentage??100})});const cd=response.headers.get('content-disposition')||'';const match=/filename="?([^";]+)"?/i.exec(cd);const fallback=a.environment?.engine==='Code'?`simulation${CODE_EXT}`:`simulation${TERMINAL_EXT}`;const url=URL.createObjectURL(await response.blob());const link=document.createElement('a');link.href=url;link.download=match?.[1]||fallback;link.click();setTimeout(()=>URL.revokeObjectURL(url),1000);})}><Download size={15}/> تصدير نسخة مطابقة ({a.environment?.engine==='Code'?CODE_EXT:TERMINAL_EXT})</button></div>}
  </fieldset>

  {editing&&!a.external&&<div className="sim-embedded-editor"><SimulationDocumentEditor kind={editing} document={editing==='Environment'?a.environment:a.app} commands={commands} disabled={disabled} onPendingChange={setDocumentDirty} onChange={(document:any)=>edit(d=>d[editing==='Environment'?'environment':'app']=document)}/><button type="button" disabled={busy||disabled||documentDirty} onClick={()=>run(async()=>{await api('/simulations/library','POST',{kind:editing,document:editing==='Environment'?a.environment:a.app});setSaved('حُفظت نسخة مستقلة في المكتبة. النشاط يحتفظ بنسخته المرفقة.');library.reload();})}><Save size={15}/> حفظ نسخة في المكتبة</button>{saved&&<p className="notice success">{saved}</p>}</div>}
  {value&&!a.external&&<SimulationLauncher activity={a} previewSpec={a}/>}
 </div>;
}
export function PracticalSectionEditor({section:s,edit,disabled=false,labId}:any){
 return <div className="sim-practical-editor"><SimulationActivityEditor value={s.simulation} disabled={disabled} labId={labId} assessment onChange={(v:any)=>edit((d:any)=>d.simulation=v)}/><fieldset disabled={disabled}><h3>ضوابط التقييم العملي</h3><p className="notice">لا يبدأ الموعد إلا عند فتح الطالب. المراقبة والوقت والتحقق خادمية. تطبق الخيارات التالية على هذه المحاولة العملية فقط؛ منع الحافظة يعتمد على إمكانات المتصفح.</p><div className="form-grid">{[['minutes','موعد التقييم الأعلى بالدقائق',1440],['attempts','عدد المحاولات',10],['cooldownMinutes','انتظار المحاولة التالية بالدقائق',1440],['passPercentage','نسبة النجاح من الأهداف',100]].map(([key,label,max])=><Field key={key} label={label as string}><input type="number" min={key==='cooldownMinutes'?0:1} max={max as number} value={s.test[key]} onChange={e=>edit((d:any)=>{d.test[key]=Number(e.target.value);if(key==='attempts')d.test.penalties=Array.from({length:Math.max(1,Math.min(10,Number(e.target.value)))},(_,i)=>Math.min(90,i*10));})}/></Field>)}</div><label className="check"><input type="checkbox" checked={!!s.test.bindBrowser} onChange={e=>edit((d:any)=>d.test.bindBrowser=e.target.checked)}/> ربط المحاولة بالمتصفح الذي يبدأها</label><label className="check"><input type="checkbox" checked={!!s.test.awardFlagOnSuccess} onChange={e=>edit((d:any)=>d.test.awardFlagOnSuccess=e.target.checked)}/> منح فلاغ خاص للطالب بعد نجاحه (بادئة المنصة)</label><label className="check"><input type="checkbox" checked={s.test.allowAnswerReview!==false} onChange={e=>edit((d:any)=>d.test.allowAnswerReview=e.target.checked)}/> السماح بمراجعة تفاصيل المحاولة بعد التسليم</label><label className="check"><input type="checkbox" checked={!!s.test.blockClipboard} onChange={e=>edit((d:any)=>d.test.blockClipboard=e.target.checked)}/> منع النسخ والقص واللصق أثناء الاختبار</label><label className="check"><input type="checkbox" checked={s.test.restricted} onChange={e=>edit((d:any)=>d.test.restricted=e.target.checked)}/> تفعيل اعتماد المتصفح ومراقبة المغادرة دون إيقاف الوقت</label><Field label="خصومات المحاولات (%)"><div className="penalties">{s.test.penalties.map((n:number,i:number)=><label key={i}><span>{i+1}</span><input type="number" min={0} max={90} value={n} onChange={e=>edit((d:any)=>d.test.penalties[i]=Number(e.target.value))}/></label>)}</div></Field></fieldset></div>;
}
