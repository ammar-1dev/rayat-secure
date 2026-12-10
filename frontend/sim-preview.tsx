import {createRoot} from 'react-dom/client';
import {SimulationWorkspace} from './src/SimulationWorkspace';
import {CyberProvider} from './src/cyber';
import './src/styles.css';
import './src/simulations.css';

// بيانات الجلسة كما يرسلها الخادم الحقيقي (SimulationService.View)
const view = (earned:number, unlocked:boolean, serialOut:string, board:boolean) => ({
  id:'0e3b2a11-1111-4a2a-9b1a-000000000001', preview:false, number:1, status:'Active', revision:4,
  submittedAt:null, percentage:0, passed:false, serverTime:new Date().toISOString(),
  remainingSeconds:1180, deadline:new Date(Date.now()+1180000).toISOString(),
  activity:{
    buttonLabel:'افتح اللاب', minutes:20, clockPolicy:'Wall', allowReset:true, maxAttempts:1,
    environment:{ key:'docker-ops-lab', version:'1.0.0', name:'دوكر · ميناء الحاويات', engine:'Custom',
      engineVersion:'1', view:'CatalogTerminal', accent:'blue',
      commands:['help','pull','images','build','ps','run','logs','exec','inspect','network','volume','tag','port','stats','compose','manifest','finale','clear','history'] },
    app:{ key:'docker-ops-app', version:'1.0.0', name:'مهمة دوكر · من الصورة إلى المُشغّل',
      instructions:'1) help\n2) pull rayat/node:20-alpine\n3) build api 1.0.0\n4) run api:1.0.0\n5) inspect — سلّم أول سر\n6) finale — سلّم الباقي',
      goals:[
        {id:'g1',title:'نزّلت صورة الأساس',flag:false,points:0,complete:true},
        {id:'g2',title:'بنيت صورة api',flag:false,points:0,complete:true},
        {id:'g3',title:'شغّلت الحاوية',flag:false,points:0,complete:true},
        {id:'g4',title:'فحصت التشغيل الكامل',flag:false,points:0,complete:true},
        {id:'g5',title:'السر الأول — المُشغّل',flag:true,points:0,complete:false},
        {id:'g6',title:'السر الأخير — الباب',flag:true,points:0,complete:false},
      ]},
    board: board ? { board:'esp32', unlockPoints:100,
      components:[{id:'LED1',type:'LED',pin:2,label:'LED أحمر',color:'red',on:true,value:'HIGH'},
                  {id:'LED2',type:'LED',pin:4,label:'LED أخضر',color:'green',on:false,value:'LOW'},
                  {id:'BTN1',type:'BUTTON',pin:0,label:'زر',color:'gray',on:false,value:'LOW'}],
      serialFlags:[{key:'FLAG1',title:'فلاغ اللوحة',hint:'اكتب flag',command:'flag'}] } : null,
  },
  prompt:'docker> ', cwd:'/home/student',
  transcript:[
    { input:'help', prompt:'docker> ', output:'الأوامر المتاحة في هذه المحاكاة (16):\n  pull <arg> — تنزيل صورة من السجل\n  build <arg> — بناء صورة من Dockerfile\n  run <arg> — تشغيل حاوية\n  logs <arg> — سجلات الحاوية\n  exec <arg> — تنفيذ أمر داخل حاوية\n  inspect — بيانات التشغيل الكاملة\n  finale — كشف السر الأخير\n\n  clear · history' },
    { input:'pull rayat/node:20-alpine', prompt:'docker> ', output:'Using default tag: latest\nlatest: Pulling from rayat/node:20-alpine\n6e2f1b7c0a3d: Pull complete\n9c1a4d2e5f66: Pull complete\nStatus: Downloaded newer image for rayat/node:20-alpine:latest' },
    { input:'build api 1.0.0', prompt:'docker> ', output:'[+] Building 4.7s (9/9) FINISHED\n => [1/5] FROM rayat/node:20-alpine\n => [2/5] WORKDIR /app\n => [3/5] COPY package.json .\n => [4/5] RUN npm ci --omit=dev\n => [5/5] COPY src ./src\n => exporting to image\nSuccessfully tagged api:1.0.0' },
    { input:'run api:1.0.0', prompt:'docker> ', output:'a7f3c9e1b2d4f6a8b0c2d4e6f8a0b2c4d6e8f0a2b4c6d8e0f2a4b6c8d0e2f4a6\ncontainer api-stack started from api:1.0.0\n  name   = api-stack\n  port   = 8080 -> 3000/tcp\n  health = starting' },
    { input:'inspect', prompt:'docker> ', output:'[\n  {\n    "Name": "/api-stack",\n    "Config": { "Image": "api:1.0.0", "User": "node" },\n    "State": {"Status": "running"},\n    "Operator": {\n      "note": "the runner keeps the key; containers only borrow it",\n      "secret_ref": "RAYAT{9f1e2d3c4b5a69788796a5b4c3d2e1f0}"\n    }\n  }\n]' },
  ],
  earned, unlocked, serialOut, sketch:[], compiled:false, uploaded:false,
  goals:[
    {id:'g1',title:'نزّلت صورة الأساس',flag:false,points:0,complete:true},
    {id:'g2',title:'بنيت صورة api',flag:false,points:0,complete:true},
    {id:'g3',title:'شغّلت الحاوية',flag:false,points:0,complete:true},
    {id:'g4',title:'فحصت التشغيل الكامل',flag:false,points:0,complete:true},
    {id:'g5',title:'السر الأول — المُشغّل',flag:true,points:0,complete:false},
    {id:'g6',title:'السر الأخير — الباب',flag:true,points:0,complete:false},
  ],
  components: board ? [{id:'LED1',type:'LED',pin:2,label:'LED أحمر',color:'red',on:true,value:'HIGH'},
                       {id:'LED2',type:'LED',pin:4,label:'LED أخضر',color:'green',on:false,value:'LOW'}] : [],
  files:[{path:'/home/student/README.txt',name:'README.txt',directory:false,bytes:268},
         {path:'/home/student/Dockerfile',name:'Dockerfile',directory:false,bytes:142}],
  devices:[], links:[], device:'', attempt:null, copyAllowed:true, pasteAllowed:false, leaseGraceSeconds:25,
  suggestions:[], commands:[],
});

const which = (new URLSearchParams(location.search).get('view') || 'docker') + '-v2';
const data = which === 'esp32-v2' ? view(80, false, '', true) : which === 'flag-v2' ? view(0, true, 'RAYAT{9f1e2d3c4b5a69788796a5b4c3d2e1f0}', true) : view(0, false, '', false);

createRoot(document.getElementById('root')!).render(<CyberProvider><SimulationWorkspace initial={data} onChange={()=>{}} onClose={()=>{}}/></CyberProvider>);
