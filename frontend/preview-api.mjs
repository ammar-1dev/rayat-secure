/* RayatSecure — خادم بيانات للمعاينة والتصوير. يوفّر نفس عقود /api التي تطلبها الواجهة. */
import http from 'node:http';

const NOW = new Date('2026-11-30T09:00:00Z').toISOString();
const uid = () => crypto.randomUUID();
const iso = (d = 0) => new Date(Date.now() + d).toISOString();

const users = [
  { id: uid(), username: 'admin',  fullName: 'مدير المنصة',      email: 'admin@rayat.sa',  role: 'SuperAdmin', active: true, approval: 'Approved', mustChangePassword: false, createdAt: NOW, lastLoginAt: iso(-3600e3) },
  { id: uid(), username: 'trainer',fullName: 'سارة القحطاني',     email: 'sara@rayat.sa',   role: 'Instructor', active: true, approval: 'Approved', mustChangePassword: false, createdAt: NOW, lastLoginAt: iso(-7200e3) },
  { id: uid(), username: 'ali',    fullName: 'علي الحربي',        email: 'ali@rayat.sa',    role: 'Student',    active: true, approval: 'Approved', mustChangePassword: false, createdAt: NOW, lastLoginAt: iso(-86400e3) },
  { id: uid(), username: 'noura',  fullName: 'نورة العمري',       email: 'noura@rayat.sa',  role: 'Student',    active: true, approval: 'Approved', mustChangePassword: false, createdAt: NOW, lastLoginAt: iso(-172800e3) },
  { id: uid(), username: 'omar',   fullName: 'عمر الشمري',        email: 'omar@rayat.sa',   role: 'Student',    active: false,approval: 'Pending', mustChangePassword: false,createdAt: NOW, lastLoginAt: null },
];

const simEnv = {
  format: 1, key: 'docker-ops-lab', version: '1.0.0', name: 'دوكر · ميناء الحاويات',
  description: 'مختبر دوكر افتراضي بالكامل. تبني صورة، تشغّل حاوية، تقرأ سجلاتها، تفحص شبكتها.',
  engine: 'Custom', engineVersion: '1', hostname: 'docker', username: 'student', startPath: '/home/student',
  welcome: 'ميناء الحاويات — مختبر دوكر الافتراضي. اكتب help لعرض الأوامر.',
  accent: 'blue',
  commands: ['help','pull','images','build','ps','run','logs','exec','inspect','network','volume','tag','port','stats','compose','manifest','finale','clear','history'],
  files: [
    { path: '/home/student/README.txt', content: 'مختبر دوكر\n1) pull\n2) build\n3) run\n', directory: false, permissions: '644' },
    { path: '/home/student/Dockerfile', content: 'FROM rayat/node:20-alpine\nWORKDIR /app\n', directory: false, permissions: '644' },
  ],
  devices: [], links: [],
  catalog: [
    { name:'pull',     arity:1, description:'تنزيل صورة من السجل', output:'Pulling from {arg1}\nPull complete.\n' },
    { name:'images',   arity:0, description:'عرض الصور المحلية',   output:'REPOSITORY   TAG        SIZE\nrayat/node    20-alpine  112MB\n' },
    { name:'build',    arity:2, description:'بناء صورة',            output:'[+] Building FINISHED\nSuccessfully tagged {arg1}:{arg2}\n' },
    { name:'ps',       arity:0, description:'الحاويات العاملة',      output:'CONTAINER ID   IMAGE      STATUS\na7f3c9e1b2d4   api:1.0.0  Up 2 minutes\n' },
    { name:'run',      arity:1, description:'تشغيل حاوية',           output:'container api-stack started from {arg1}\n' },
    { name:'logs',     arity:1, description:'السجلات',               output:'[{arg1}] listening on 3000\n', },
    { name:'exec',     arity:2, description:'تنفيذ في حاوية',        output:'uid=1000(node)\n' },
    { name:'inspect',  arity:0, description:'بيانات التشغيل',        output:'{"Operator":{"secret_ref":"{{FLAG1}}"}}\n' },
    { name:'network',  arity:0, description:'الشبكات',               output:'NETWORK   DRIVER\nbridge    bridge\n' },
    { name:'volume',   arity:0, description:'التخزين',               output:'DRIVER   VOLUME\nafters   rayat-state\n' },
    { name:'tag',      arity:2, description:'وسم صورة',              output:'tagged {arg1} as {arg2}\n' },
    { name:'port',     arity:1, description:'المنافذ',               output:'{arg1}: 3000/tcp -> 0.0.0.0:8080\n' },
    { name:'stats',    arity:0, description:'الموارد',               output:'api-stack  1.42%  38.2MiB\n' },
    { name:'compose',  arity:1, description:'حزمة الخدمات',          output:'[+] Running 3/3\n' },
    { name:'manifest', arity:0, description:'البيان',                output:'MANIFEST\nimage api:1.0.0\n' },
    { name:'finale',   arity:0, description:'الباب الأخير',          output:'{{FLAG2}}\n' },
  ],
  flags: [
    { key:'FLAG1', title:'سر المُشغّل', hint:'inspect', filePath:'/home/user/.vault/operator.flag', serialCommand:'flag' },
    { key:'FLAG2', title:'الباب الأخير', hint:'finale', filePath:'/home/user/.vault/finale.flag', serialCommand:'flag' },
  ],
  unlockPoints: 0, components: [], board: '',
};

const simApp = {
  format: 1, key: 'docker-ops-app', version: '1.0.0', name: 'مهمة دوكر · من الصورة إلى المُشغّل',
  engine: 'Custom',
  instructions: '1) help\n2) pull rayat/node:20-alpine\n3) build api 1.0.0\n4) run api:1.0.0\n5) inspect — سلّم أول سر\n6) finale — سلّم الباقي',
  goals: [
    { id: uid(), title:'نزّلت صورة الأساس', kind:'CommandUsed', path:'', expected:'pull', device:'', port:'', flag:'', points:0 },
    { id: uid(), title:'بنيت صورة api',     kind:'CommandUsed', path:'', expected:'build', device:'', port:'', flag:'', points:0 },
    { id: uid(), title:'شغّلت الحاوية',     kind:'CommandUsed', path:'', expected:'run',   device:'', port:'', flag:'', points:0 },
    { id: uid(), title:'السر الأول',        kind:'Flag',        path:'', expected:'',      device:'', port:'', flag:'FLAG1', points:0 },
    { id: uid(), title:'السر الأخير',       kind:'Flag',        path:'', expected:'',      device:'', port:'', flag:'FLAG2', points:0 },
  ],
};

const arduinoEnv = {
  ...structuredClone(simEnv),
  key: 'esp32-board', name: 'لوحة ESP32', engine: 'Custom', accent: 'teal',
  hostname: 'esp32', board: 'esp32', unlockPoints: 100,
  description: 'لوحة ESP32 افتراضية: أوامر تُحتسب نقاطاً، والفلاغ يُفتح عند 100 نقطة.',
  components: [
    { id:'LED1', type:'LED', pin:2,  label:'LED أحمر', color:'red',  on:false, value:'LOW' },
    { id:'LED2', type:'LED', pin:4,  label:'LED أخضر', color:'green',on:false, value:'LOW' },
    { id:'BTN1', type:'BUTTON', pin:0, label:'زر', color:'gray', on:false, value:'LOW' },
  ],
  catalog: [
    { name:'use',          arity:1, description:'استورد مكتبة', output:'Library {arg1} loaded.\n' },
    { name:'pinmode',      arity:2, description:'اضبط منفذاً',  output:'D{arg1} set to {arg2}.\n' },
    { name:'digitalwrite', arity:2, description:'اكتب على منفذ',output:'D{arg1} -> {arg2}\n' },
    { name:'delay',        arity:1, description:'انتظار',       output:'Waiting {arg1} ms.\n' },
    { name:'serialbegin',  arity:1, description:'ابدأ الشاشة',  output:'Serial at {arg1} baud.\n' },
    { name:'serialprint',  arity:1, description:'اطبع',         output:'> {arg1}\n' },
    { name:'compile',      arity:0, description:'ترجم',         output:'Compiling... no errors.\n' },
    { name:'upload',       arity:0, description:'ارفع',         output:'Upload complete.\n' },
  ],
  flags: [{ key:'FLAG1', title:'فلاغ اللوحة', hint:'اكتب flag', filePath:'/home/user/.vault/board.flag', serialCommand:'flag' }],
};

const defaultSimulation = { environment: simEnv, app: simApp, buttonLabel:'افتح اللاب', minutes:20, clockPolicy:'Wall', allowReset:true, maxAttempts:1 };

const simEnvironments = [
  { id: uid(), ownerId: users[0].id, kind:'Environment', name: simEnv.name, engine:'Custom', version:'1.0.0', revision:3, active:true, shared:true, document: simEnv, canEdit:true, createdAt: iso(-86400e3) },
  { id: uid(), ownerId: users[0].id, kind:'Environment', name: arduinoEnv.name, engine:'Custom', version:'1.0.0', revision:2, active:true, shared:false, document: arduinoEnv, canEdit:true, createdAt: iso(-43200e3) },
  { id: uid(), ownerId: users[0].id, kind:'Environment', name:'لينكس · محطة العمل', engine:'Linux', version:'1.0.0', revision:5, active:true, shared:true, document:{ format:1,key:'linux-lab',version:'1.0.0',name:'لينكس · محطة العمل',description:'طرفية لينكس تعليمية',engine:'Linux',engineVersion:'1',hostname:'lab',username:'student',startPath:'/home/student',welcome:'مرحباً',accent:'violet',commands:['help','pwd','ls','cd','cat','echo','grep','chmod'],files:[{path:'/home/student/README.txt',content:'اقرأ',directory:false,permissions:'644'}],devices:[],links:[],catalog:[],flags:[],unlockPoints:0,components:[],board:'' }, canEdit:true, createdAt: iso(-172800e3) },
];

const simApps = [
  { id: uid(), ownerId: users[0].id, kind:'App', name: simApp.name, engine:'Custom', version:'1.0.0', revision:1, active:true, shared:true, document: simApp, canEdit:true },
  { id: uid(), ownerId: users[0].id, kind:'App', name:'مهمة ESP32 · من الأمر إلى الفلاغ', engine:'Custom', version:'1.0.0', revision:1, active:true, shared:false, document:{ format:1,key:'esp32-app',version:'1.0.0',name:'مهمة ESP32',engine:'Custom',instructions:'اكتب الأوامر حتى 100 نقطة',goals:[{id:uid(),title:'أشعل LED',kind:'PinState',path:'2',expected:'HIGH',device:'',port:'',flag:'',points:10},{id:uid(),title:'الفلاغ',kind:'Flag',path:'',expected:'',device:'',port:'',flag:'FLAG1',points:0}] }, canEdit:true },
];

const labs = [
  { id: uid(), code:'LNX-101', kind:'Lab', title:'أساسيات سطر الأوامر',        category:'Linux',    difficulty:'مبتدئ', minutes:45, description:'التنقل بين المجلدات وقراءة الملفات في طرفية لينكس.', published:true,  active:true,  createdAt: iso(-604800e3), sections:[{id:uid(),title:'الوحدة الأولى',blocks:[]}], visual:'terminal' },
  { id: uid(), code:'NET-204', kind:'Lab', title:'فحص الشبكة واكتشاف المنافذ', category:'Networking',difficulty:'متوسط', minutes:60, description:'استخدام nmap وفهم المنافذ المفتوحة.', published:true,  active:true,  createdAt: iso(-518400e3), sections:[{id:uid(),title:'الوحدة الأولى',blocks:[]}], visual:'network' },
  { id: uid(), code:'WEB-310', kind:'Lab', title:'حقن SQL في تطبيق ويب',        category:'Web',      difficulty:'متقدم', minutes:75, description:'اكتشاف ثغرة حقن SQL واستغلالها في بيئة معزولة.', published:true, active:true, createdAt: iso(-432000e3), sections:[{id:uid(),title:'الوحدة الأولى',blocks:[]}], visual:'shield' },
  { id: uid(), code:'CRY-220', kind:'Lab', title:'سلامة البيانات وحمايتها',    category:'Security',   difficulty:'متوسط', minutes:50, description:'مفاهيم حماية البيانات وسلامتها في الأنظمة.', published:true, active:true, createdAt: iso(-345600e3), sections:[{id:uid(),title:'الوحدة الأولى',blocks:[]}], visual:'key' },
  { id: uid(), code:'DKR-150', kind:'Lab', title:'حاويات دوكر الآمنة',          category:'DevOps',   difficulty:'مبتدئ', minutes:40, description:'بناء صورة وتشغيل حاوية بصلاحيات محدودة.', published:false, active:true, createdAt: iso(-259200e3), sections:[{id:uid(),title:'الوحدة الأولى',blocks:[]}], visual:'container' },
  { id: uid(), code:'FOR-401', kind:'Lab', title:'تحليل الأدلة الجنائية',        category:'Forensics',difficulty:'متقدم', minutes:90, description:'جمع وتحليل الأدلة من صورة قرص.', published:true, active:false, createdAt: iso(-172800e3), sections:[{id:uid(),title:'الوحدة الأولى',blocks:[]}], visual:'disk' },
];

const stats = {
  users: users.length, students: users.filter(u=>u.role==='Student').length,
  instructors: users.filter(u=>u.role==='Instructor').length,
  labs: labs.length, published: labs.filter(l=>l.published).length,
  sessions: 128, completed: 94, activeSessions: 7, simulations: simEnvironments.length + simApps.length,
  averageScore: 82.4, totalMinutes: 4820, certificates: 23, groups: 3,
};

const analytics = {
  enrollments:[{label:'سبتمبر',value:41},{label:'أكتوبر',value:57},{label:'نوفمبر',value:63},{label:'ديسمبر',value:48}],
  completion:[{label:'أكملوا',value:94},{label:'متوقفون',value:34}],
  scores:[{label:'0-20',value:3},{label:'21-40',value:8},{label:'41-60',value:18},{label:'61-80',value:42},{label:'81-100',value:57}],
  topLabs:[{title:'أساسيات سطر الأوامر',attempts:64,rate:91},{title:'فحص الشبكة',attempts:48,rate:79},{title:'حقن SQL',attempts:31,rate:64}],
  categories:[{label:'Linux',value:64},{label:'Networking',value:48},{label:'Web',value:31},{label:'Crypto',value:22},{label:'DevOps',value:14}],
  weekly:[{label:'الأحد',value:12},{label:'الاثنين',value:19},{label:'الثلاثاء',value:24},{label:'الأربعاء',value:17},{label:'الخميس',value:21},{label:'الجمعة',value:6},{label:'السبت',value:9}],
};

const groups = [
  { id: uid(), name:'المجموعة الأولى — أمن الشبكات', members: 12, courses: 3, createdAt: NOW, permissions:{ canSubmit:true, canViewGrades:true, canDownload:false } },
  { id: uid(), name:'المجموعة الثانية — اختبار الاختراق', members: 9, courses: 4, createdAt: NOW, permissions:{ canSubmit:true, canViewGrades:true, canDownload:true } },
  { id: uid(), name:'المجموعة الثالثة — الأدلة الجنائية', members: 7, courses: 2, createdAt: NOW, permissions:{ canSubmit:false, canViewGrades:true, canDownload:false } },
];

const notifications = { items: [
  { id: uid(), title:'تذكير بموعد التقييم العملي', body:'يبدأ التقييم العملي يوم الخميس 8:00 مساءً.', status:'sent', recipients:34, sentAt: iso(-3600e3), createdAt: iso(-7200e3) },
  { id: uid(), title:'إعلان: مختبر دوكر متاح', body:'أضفنا مختبر دوكر مع فلاغات فريدة لكل طالب.', status:'sent', recipients:34, sentAt: iso(-86400e3), createdAt: iso(-90000e3) },
  { id: uid(), title:'مسودة: تحديث سياسة الغياب', body:'سياسة جديدة للغياب تبدأ من الفصل القادم.', status:'draft', recipients:0, sentAt: null, createdAt: iso(-1800e3) },
]};

const messageTypes = [
  { id: uid(), key:'evaluation', name:'تذكير تقييم', template:'لديك تقييم عملي في {{course}}', active:true },
  { id: uid(), key:'announcement', name:'إعلان عام', template:'{{body}}', active:true },
  { id: uid(), key:'certificate', name:'شهادة', template:'مبروك، أكملت {{course}}', active:false },
];

const backups = [
  { id: uid(), name:'نسخة كاملة 2026-11-29', kind:'Full', sizeBytes: 184320000, status:'ready', createdAt: iso(-86400e3), checksum:'a4f1c9e2' },
  { id: uid(), name:'نسخة قاعدة البيانات', kind:'Database', sizeBytes: 22020096, status:'ready', createdAt: iso(-172800e3), checksum:'7b2e8d13' },
  { id: uid(), name:'نسخة الأصول', kind:'Assets', sizeBytes: 162201600, status:'ready', createdAt: iso(-259200e3), checksum:'c9d4a06f' },
];

const leaderboard = { items: [
  { rank:1, name:'علي الحربي', score: 980, labs: 14 },
  { rank:2, name:'نورة العمري', score: 915, labs: 12 },
  { rank:3, name:'عمر الشمري', score: 880, labs: 11 },
  { rank:4, name:'سارة القحطاني', score: 845, labs: 10 },
]};

const collectionPaths = () => ([
  {id:'p-linux', name:'مسار لينكس', summary:'من الطرفية إلى إدارة الخدمات', labIds:[labs[0].id, labs[4].id, labs[1].id, labs[5].id, labs[2].id, labs[3].id], level:'مبتدئ', order:0},
  {id:'p-net',   name:'مسار الشبكات', summary:'العنونة والتوجيه والخدمات', labIds:[labs[2].id, labs[1].id, labs[0].id], level:'متوسط', order:1},
  {id:'p-sec',   name:'مسار الأمن', summary:'أساسيات الدفاع والتحليل', labIds:[labs[3].id, labs[5].id], level:'متقدم', order:2},
]);
const ROLE0 = process.env.PREVIEW_ROLE || 'SuperAdmin';
const pick = (r) => users.find(u=>u.role===r) || (r==='Doctor'
  ? { id:'doc-1', username:'doctor', fullName:'د. أستاذ المقرر', email:'doctor@rayat.sa', role:'Doctor', active:true, approval:'Approved', mustChangePassword:false }
  : users[0]);
let ROLE = ROLE0, me = pick(ROLE0);
const routes = {
  '/api/auth/refresh': () => ({ accessToken:'preview-token', user: me, expiresIn: 3600 }),
  '/api/auth/me': () => me,
  '/api/auth/login': () => ({ accessToken:'preview-token', user: me }),
  '/api/me': () => me,
  '/api/profile': () => ({ user: me, stats: { labs: 14, completed: 12, score: 91, minutes: 1240 } }),
  '/api/users': () => ({ items: users, total: users.length }),
  '/api/manage/users': () => ({ items: users, total: users.length }),
  '/api/manage/stats': () => stats,
  '/api/labs': () => ({ items: labs, total: labs.length }),
  '/api/catalog': () => ({ items: labs, total: labs.length }),
  '/api/courses': () => ({ items: labs, total: labs.length }),
  '/api/simulations/templates': () => ({ format:1, engines: [
    { key:'Linux', engineVersion:'1', view:'FilesAndTerminal', commands:['help','pwd','ls','cd','cat','echo','grep','chmod'], goalKinds:['FileExists','FileContains','Flag'], template: defaultSimulation },
    { key:'Windows', engineVersion:'1', view:'FilesAndTerminal', commands:['help','dir','cd','type'], goalKinds:['FileExists','Flag'], template: defaultSimulation },
    { key:'Router', engineVersion:'1', view:'TopologyAndTerminal', commands:['help','ping','show'], goalKinds:['RouterAddress','RouterUp'], template: defaultSimulation },
    { key:'Custom', engineVersion:'1', view:'CatalogTerminal', commands:['help','clear','history'], goalKinds:['Flag','CommandUsed','CommandCount','Compiled','Uploaded','PinState','SketchHas','Points'], template: defaultSimulation },
  ]}),
  '/api/simulations/library': () => ({ items: [...simEnvironments, ...simApps], limit: 500 }),
  '/api/student-groups/permissions': () => ({ items: groups }),
  '/api/leaderboard': () => leaderboard,
  '/api/manual-notifications/types': () => ({ items: messageTypes }),
  '/api/manual-notifications': () => notifications,
  '/api/policy/status': () => ({ accepted:true, policy:{ version:'2026.1', published:true, operator:'مؤسسة RayatSecure التعليمية', country:'السعودية', contact:'support@rayat.sa', terms:'يُستخدم هذا المختبر لأغراض تعليمية فقط داخل بيئة معزولة بالكامل. لا يوجد اتصال بشبكات خارجية ولا تنفيذ أوامر على خوادم حقيقية.', privacy:'تُحفظ نتائج التدريب لغرض التقييم فقط، ولا تُشارك مع أي جهة خارجية. يمكنك طلب حذف بياناتك في أي وقت عبر الدعم.' } }),
  '/api/policy/accept': () => ({ ok:true }),
  '/api/policy': () => ({ retentionDays: 365, passwordMinLength: 12, mfaRequired: true, sessionTimeoutMinutes: 30, allowedDomains: ['rayat.sa'] }),
};

const liveAttempts = [];
const server = http.createServer(async (req, res) => {
  const url = new URL(req.url, 'http://localhost');
  const path = url.pathname;
  const flash = 0;
  const hdr = String(req.headers['x-preview-role']||'').trim();
  ROLE = ['SuperAdmin','Admin','Instructor','Doctor','Student'].includes(hdr) ? hdr : ROLE0;
  me = pick(ROLE);
  res.setHeader('Content-Type', 'application/json; charset=utf-8');
  res.setHeader('Cache-Control', 'no-store');

  if (path.startsWith('/api/simulations/sessions/')) {
    return res.end(JSON.stringify({
      id: uid(), preview:false, number:1, status:'Active', revision:3, submittedAt:null, percentage:0, passed:false,
      serverTime: iso(), remainingSeconds: 1180, deadline: iso(1180e3), activity: defaultSimulation,
      prompt:'docker> ', cwd:'/home/student', earned:40, unlocked:false, serialOut:'',
      sketch:[], compiled:false, uploaded:false,
      components:[{id:'LED1',type:'LED',pin:2,label:'LED أحمر',color:'red',on:true,value:'HIGH'},{id:'LED2',type:'LED',pin:4,label:'LED أخضر',color:'green',on:false,value:'LOW'}],
      transcript:[
        { input:'help', prompt:'docker> ', output:'الأوامر المتاحة في هذه المحاكاة (16):\n  pull <arg> — تنزيل صورة\n  build <arg> — بناء صورة\n  run <arg> — تشغيل حاوية\n  inspect — بيانات التشغيل' },
        { input:'pull rayat/node:20-alpine', prompt:'docker> ', output:'Pulling from rayat/node:20-alpine\nPull complete.' },
        { input:'build api 1.0.0', prompt:'docker> ', output:'[+] Building FINISHED\nSuccessfully tagged api:1.0.0' },
      ],
      goals: defaultSimulation.app.goals.map(g=>({ id:g.id, title:g.title, flag:g.kind==='Flag', complete: g.expected==='pull'||g.expected==='build' })),
      files:[{ path:'/home/student/README.txt', name:'README.txt', directory:false, bytes:42 }],
      devices:[], links:[], device:'', attempt:null, copyAllowed:true, pasteAllowed:false, leaseGraceSeconds:25,
    }));
  }
  if (path.startsWith('/api/simulations/preview')) {
    return res.end(JSON.stringify({ id: uid(), preview:true, number:1, status:'Active', revision:1, remainingSeconds:600, activity: defaultSimulation, prompt:'docker> ', cwd:'/home/student', earned:0, unlocked:false, transcript:[], goals:[], files:[], devices:[], links:[], components:[], serialOut:'', sketch:[], compiled:false, uploaded:false }));
  }
  if (path === '/api/simulations/packages/import') { return res.end(JSON.stringify({ items: [simEnvironments[0], simApps[0]] })); }
  if (path === '/api/simulations/packages/export') { res.setHeader('Content-Type','application/json'); return res.end(JSON.stringify({ format:1, type:'RayatSecure-Simulation', environment: simEnv, app: simApp })); }

  // /api/collections/{kind} يعيد مصفوفة مباشرة (لا {items})
  if (/^\/api\/collections\/[A-Za-z]+$/.test(path)) {
    const kind = path.split('/').pop();
    if (kind === 'Path') return res.end(JSON.stringify(collectionPaths()));
    const table = {
      Path: [['مسار لينكس','من الطرفية إلى إدارة الخدمات'],['مسار الشبكات','العنونة والتوجيه'],['مسار الأمن','أساسيات الدفاع والتحليل']],
      Specialization: [['شبكات','بنية الشبكات والخدمات'],['أمن سيبراني','الدفاع والتحليل'],['أنظمة','لينكس والحاويات']],
      AcademicLevel: [['المستوى الأول',''],['المستوى الثاني',''],['المستوى الثالث',''],['المستوى الرابع','']],
      Difficulty: [['مبتدئ',''],['متوسط',''],['متقدم','']],
      Category: [['Linux',''],['Docker',''],['Networks',''],['Security','']],
    }[kind] || [];
    const out = table.map(function(pair, i){ return { id:'c-'+kind+'-'+i, name:pair[0], summary:pair[1], key:pair[0], active:true }; });
    return res.end(JSON.stringify(out));
  }
  // ── معالجات يجب أن تسبق جدول routes ───────────────────────
  if (path.startsWith('/api/assessment/monitor')) return res.end(JSON.stringify({
    approved:[], approvals:[], attempts:[
      {id:'at-1', labId:labs[0].id, fullName:'علي الحربي', universityId:'20211234', submittedAt:null, expiresAt:iso(600e3),
       monitoring:{ warningCount:0, held:false, decision:'None', lastWarningId:null }},
      {id:'at-2', labId:labs[4].id, fullName:'نورة العمري', universityId:'20211567', submittedAt:iso(-300e3), expiresAt:iso(-120e3),
       monitoring:{ warningCount:1, held:false, decision:'Allowed', lastWarningId:'w1' }}] }));
  if (path.startsWith('/api/manage/audit')) return res.end(JSON.stringify([
    {id:'au-1', action:'Policy.Update', createdAt:iso(-3600e3), actorId:'owner', target:'policy'},
    {id:'au-2', action:'Backup.Create', createdAt:iso(-7200e3), actorId:'owner', target:'backups'},
    {id:'au-3', action:'Simulation.Submit', createdAt:iso(-9000e3), actorId:'ali', target:'sim-1'},
    {id:'au-4', action:'User.Approve', createdAt:iso(-10800e3), actorId:'admin', target:'user-7'},
    {id:'au-5', action:'Lab.Publish', createdAt:iso(-14400e3), actorId:'admin', target:'lab-3'}]));
  if (path === '/api/lab-transfer/jobs') return res.end(JSON.stringify([
    {id:'tj-1', labId:labs[0].id, lab:labs[0].title, state:'Completed', attempts:214, passRate:88, createdAt:iso(-3600e3), updatedAt:iso(-3600e3)},
    {id:'tj-2', labId:labs[4].id, lab:labs[4].title, state:'Completed', attempts:176, passRate:79, createdAt:iso(-7200e3), updatedAt:iso(-7200e3)}]));
  if (path === '/api/studio/settings') return res.end(JSON.stringify({ theme:'light', accent:'teal', locale:'ar', sessionMinutes:20, allowReset:true, copyAllowed:true, pasteAllowed:false }));
  if (/^\/api\/play\/runs\/[\w-]+$/.test(path)) return res.end(JSON.stringify({
    run: { id:'run-7788', number:1, status:'Active', preview:false, startedAt:iso(-900e3), remainingSeconds:1800,
           deadline:iso(1800e3), progress:{}, finishedAt:null, roomId:null },
    lab: { id:path.split('/').pop(), code:'LNX-101', name:'أساسيات سطر الأوامر', title:'أساسيات سطر الأوامر',
           kind:'Lab', category:'Linux', difficulty:'مبتدئ', minutes:45, totalPoints:120,
           description:'التنقل بين المجلدات وقراءة الملفات في طرفية لينكس.' },
    items: [],
    definition: {
      modules:[
        { id:'m1', name:'الوحدة الأولى: مدخل إلى الطرفية', minutes:20, points:40, sections:[
          { id:'s1', title:'مقدمة الطرفية', type:'RichText', points:10, blocks:[
            { id:'s1b1', kind:'Text', points:5, title:'ما الطرفية؟', text:'الطرفية واجهة نصية تتحكم بها في نظام لينكس مباشرة. في هذا القسم ستتعرف على شكل سطر الأوامر، ومعنى الـ prompt، وكيف تقرأ موضعك الحالي في شجرة الملفات.' },
            { id:'s1b2', kind:'Text', points:5, title:'جرّب الآن', text:'جرّب الآن: اكتب pwd ثم اضغط Enter ليطبع لك المسار الكامل. ثم اكتب ls -la لعرض كل الملفات بما فيها المخفية. وأخيراً اكتب cd ~ للعودة إلى مجلدك الرئيسي.' },
            { id:'s1b3', kind:'Text', points:5, title:'قبل أن تكمل', text:'قبل أن تكمل تأكد أنك: فهمت معنى الرمز ~، وفهمت الفرق بين / و ~، وتعرف أين تقف الآن في شجرة الملفات.' } ] },
          { id:'s2', title:'لماذا الطرفية؟', type:'RichText', points:10, blocks:[
            { id:'s2b1', kind:'Text', points:5, title:'لأن الأدوات كلها هناك', text:'الطرفية أسرع من النقر، وتعمل على الخوادم التي لا شاشة لها، وهي الوسيلة الوحيدة في بيئات فحص الاختراق. معظم أدوات الأمن تُشغَّل من سطر الأوامر: nmap وgrep وcurl وdocker.' },
            { id:'s2b2', kind:'Text', points:5, title:'لماذا لا تكفي الواجهة الرسومية؟', text:'لأن الخادم في بيئة الإنتاج غالباً بلا شاشة ولا فأرة؛ الوصول يكون عبر SSH فقط. ومن لا يعرف الطرفية لا يستطيع قراءة سجلات الاختراق ولا تشخيص الخلل ولا أتمتة المهام.' } ] },
          { id:'s3', title:'تطبيق عملي', type:'Practical', points:20, simulation: defaultSimulation } ] },
        { id:'m2', name:'الوحدة الثانية: مراجعة وأوامر', minutes:25, points:80, sections:[
          { id:'s4', title:'مراجعة الأوامر', type:'RichText', points:20, blocks:[
            { id:'s4b1', kind:'Text', points:10, title:'خلاصة الأوامر', text:'هذه هي الأوامر التي ستستخدمها في كل الجولات القادمة. احفظها فهي أساس كل ما يأتي.' },
            { id:'s4b2', kind:'Text', points:10, title:'خمسة أوامر لا تُنسى', text:'خمسة أوامر لا تُنسى: pwd تسأل أين أنا؟ — ls -la تعرض ما هنا بما فيه المخفي — cd مسار تنقلك إلى مجلد — cat ملف تطبع محتواه — grep نص ملف تبحث عن نص داخله.' } ] },
          { id:'s5', title:'الاختبار الختامي', type:'SectionTest', points:60, test:{ id:'t5', minutes:15, count:4, passPercentage:70, attempts:3, restricted:false } } ] },
      ],
      finalTest: null,
    },
    attempts: liveAttempts.filter(x=>x.runId===path.split('/').pop()), questions: [
      { id:'q1', sectionId:'s5', text:'أي أمر يعرض مسار المجلد الحالي؟', type:'SingleChoice', points:15, options:[{id:'o1',text:'pwd'},{id:'o2',text:'ls'},{id:'o3',text:'cd'},{id:'o4',text:'touch'}] },
      { id:'q2', sectionId:'s5', text:'ما وظيفة الأمر grep؟', type:'SingleChoice', points:15, options:[{id:'o1',text:'البحث عن نص داخل الملفات'},{id:'o2',text:'إنشاء مجلد جديد'},{id:'o3',text:'حذف ملف'},{id:'o4',text:'تغيير صلاحيات'}] },
      { id:'q3', sectionId:'s5', text:'ضع الأوامر في الترتيب الصحيح لإنشاء مجلد ثم الدخول إليه.', type:'Ordering', points:15, options:[{id:'o1',text:'mkdir lab'},{id:'o2',text:'cd lab'},{id:'o3',text:'pwd'}] },
      { id:'q4', sectionId:'s5', text:'اختر كل الأوامر التي تقرأ محتوى ملف.', type:'MultipleChoice', points:15, options:[{id:'o1',text:'cat'},{id:'o2',text:'less'},{id:'o3',text:'rm'},{id:'o4',text:'mv'}] },
    ],
  }));
  if (/^\/api\/manage\/labs\/[\w-]+$/.test(path) && req.method === 'GET') return res.end(JSON.stringify({
    lab: { id: path.split('/').pop(), code:'LNX-101', kind:'Lab', name:'أساسيات سطر الأوامر', title:'أساسيات سطر الأوامر',
           description:'التنقل بين المجلدات وقراءة الملفات في طرفية لينكس — لاب تأسيسي يفتح باب المسار الأمني كله.',
           category:'Linux', difficulty:'وسط', minutes:45, totalPoints:120, status:'Draft', coverUrl:'',
           firstPublishedAt:null, updatedAt:iso(-3600e3),
           skills:['الطرفية','إدارة الملفات','التنقل'], objectives:['التنقل بين المجلدات','قراءة الملفات','فهم صلاحيات القراءة'],
           tools:['طرفية لينكس','محرر vim'], prerequisites:['لا يوجد'] },
    definition: {
    modules:[
      { id:'m1', name:'الوحدة الأولى: مدخل إلى الطرفية', minutes:20, points:40, sections:[
        { id:'s1', title:'مقدمة الطرفية', type:'RichText', points:10, blocks:[
          { id:'s1b1', kind:'Text', points:5, title:'ما الطرفية؟', text:'الطرفية واجهة نصية تتحكم بها في نظام لينكس مباشرة.' },
          { id:'s1b2', kind:'Text', points:5, title:'جرّب الآن', text:'اكتب pwd لتعرف مسارك الحالي.' } ] },
        { id:'s2', title:'تطبيق عملي', type:'Practical', points:30, simulation: defaultSimulation } ] },
      { id:'m2', name:'الوحدة الثانية: مراجعة وأوامر', minutes:25, points:80, sections:[
        { id:'s3', title:'مراجعة الأوامر', type:'RichText', points:20, blocks:[
          { id:'s3b1', kind:'Text', points:20, title:'خمسة أوامر', text:'pwd و ls و cd و cat و grep.' } ] },
        { id:'s4', title:'الاختبار الختامي', type:'SectionTest', points:60 } ] },
    ],
    finalTest:null,
    },
  }));
  if (/^\/api\/manage\/labs\/[\w-]+$/.test(path) && req.method === 'GET') return res.end(JSON.stringify({
    lab: { id: path.split('/').pop(), code:'LNX-101', kind:'Lab', name:'أساسيات سطر الأوامر', title:'أساسيات سطر الأوامر',
           description:'التنقل بين المجلدات وقراءة الملفات في طرفية لينكس — لاب تأسيسي يفتح باب المسار الأمني كله.',
           category:'Linux', difficulty:'وسط', minutes:45, totalPoints:120, status:'Draft', coverUrl:'',
           firstPublishedAt:null, updatedAt:iso(-3600e3),
           skills:['الطرفية','إدارة الملفات','التنقل'], objectives:['التنقل بين المجلدات','قراءة الملفات','فهم صلاحيات القراءة'],
           tools:['طرفية لينكس','محرر vim'], prerequisites:['لا يوجد'] },
    definition: {
    modules:[
      { id:'m1', name:'الوحدة الأولى: مدخل إلى الطرفية', minutes:20, points:40, sections:[
        { id:'s1', title:'مقدمة الطرفية', type:'RichText', points:10, blocks:[
          { id:'s1b1', kind:'Text', points:5, title:'ما الطرفية؟', text:'الطرفية واجهة نصية تتحكم بها في نظام لينكس مباشرة.' },
          { id:'s1b2', kind:'Text', points:5, title:'جرّب الآن', text:'اكتب pwd لتعرف مسارك الحالي.' } ] },
        { id:'s2', title:'تطبيق عملي', type:'Practical', points:30, simulation: defaultSimulation } ] },
      { id:'m2', name:'الوحدة الثانية: مراجعة وأوامر', minutes:25, points:80, sections:[
        { id:'s3', title:'مراجعة الأوامر', type:'RichText', points:20, blocks:[
          { id:'s3b1', kind:'Text', points:20, title:'خمسة أوامر', text:'pwd و ls و cd و cat و grep.' } ] },
        { id:'s4', title:'الاختبار الختامي', type:'SectionTest', points:60 } ] },
    ],
    finalTest:null,
    },
  }));
  if (/^\/api\/play\/runs\/[\w-]+\/sections\/[\w-]+\/attempts$/.test(path) && req.method === 'POST') {
    let body=''; req.on('data',c=>body+=c); req.on('end',()=>{
      const mk=()=>({ id:'att-1', runId:path.split('/')[4], sectionId:path.split('/')[6],
        number:1, status:'InProgress', startedAt:iso(0), submittedAt:null, passed:null, percentage:null,
        expiresAt:iso(1800e3), answers:{}, reviewQuestionIds:[], currentQuestionId:'q1',
        questions:[
          { id:'q1', sectionId:'s5', text:'أي أمر يعرض مسار المجلد الحالي؟', type:'SingleChoice', points:15,
            options:[{id:'q1o1',text:'pwd'},{id:'q1o2',text:'ls'},{id:'q1o3',text:'cd'},{id:'q1o4',text:'touch'}] },
          { id:'q2', sectionId:'s5', text:'ما وظيفة الأمر grep؟', type:'SingleChoice', points:15,
            options:[{id:'q2o1',text:'البحث عن نص داخل الملفات'},{id:'q2o2',text:'إنشاء مجلد جديد'},{id:'q2o3',text:'حذف ملف'},{id:'q2o4',text:'تغيير الصلاحيات'}] },
          { id:'q3', sectionId:'s5', text:'ضع الأوامر في الترتيب الصحيح لإنشاء مجلد ثم الدخول إليه.', type:'Ordering', points:15,
            options:[{id:'q3o1',text:'mkdir lab'},{id:'q3o2',text:'cd lab'},{id:'q3o3',text:'pwd'}] },
          { id:'q4', sectionId:'s5', text:'اختر كل الأوامر التي تقرأ محتوى ملف.', type:'MultipleChoice', points:15,
            options:[{id:'q4o1',text:'cat'},{id:'q4o2',text:'less'},{id:'q4o3',text:'rm'},{id:'q4o4',text:'mv'}] },
        ],
        monitoring:{ held:false, blockClipboard:false, blockDevtools:false, fullscreen:false } });
      const a=mk(); const ix=liveAttempts.findIndex(x=>x.sectionId===a.sectionId);
      if (ix>=0) liveAttempts[ix]=a; else liveAttempts.push(a);
      res.setHeader('content-type','application/json; charset=utf-8');
      res.end(JSON.stringify(a));
    });
    return;
  }
  if (path === '/api/skills/recommend') return res.end(JSON.stringify({
    level:'متوسط', averageExam:78, points:340, labsDone:7, labsTotal:24,
    next:[
      {id:'n1', title:'فحص المنافذ بـ nmap', labId:labs[0].id, hours:2, skills:['nmap','الشبكات','مسح المنافذ']},
      {id:'n2', title:'تحليل سجلات Apache', labId:labs[1].id, hours:3, skills:['grep','السجلات']},
      {id:'n3', title:'صلاحيات الملفات', labId:labs[0].id, hours:1, skills:['chmod','الصلاحيات']},
    ],
    have:[{skill:'الطرفية',score:86},{skill:'إدارة الملفات',score:74},{skill:'grep',score:69}],
    gaps:[{skill:'nmap',score:32},{skill:'تحليل الحزم',score:28},{skill:'iptables',score:21}],
    items:[], total:3 }));

  if (path === '/api/skills/matrix') return res.end(JSON.stringify({
    skills:[{name:'الطرفية',level:86},{name:'الشبكات',level:54},{name:'تحليل الحزم',level:28}],
    categories:['أساسيات','شبكات','تحليل'], items:[], total:3 }));

  if (path === '/api/reporting/catalog') return res.end(JSON.stringify({
    scope:'admin', generalAllowed:true,
    limits:{ rows:5000, students:400, fileMiB:20, hours:48, perUser:5 },
    datasets:[
      {key:'progress', label:'تقرير التقدّم', description:'تقدّم الطلاب في المختبرات.', dateMeaning:'تاريخ آخر نشاط', rooms:true, groups:true, students:true, labs:true, people:true,
       columns:[{key:'fullName',label:'الطالب',type:'text'},{key:'lab',label:'اللاب',type:'text'},{key:'progress',label:'التقدّم',type:'number'},{key:'at',label:'التاريخ',type:'date'}],
       defaults:['fullName','lab','progress','at']},
      {key:'attempts', label:'تقرير المحاولات', description:'المحاولات والنتائج والإنذارات.', dateMeaning:'تاريخ المحاولة', rooms:true, groups:true, students:true, labs:true, people:true,
       columns:[{key:'attemptId',label:'المحاولة',type:'text'},{key:'fullName',label:'الطالب',type:'text'},{key:'state',label:'الحالة',type:'text'},{key:'score',label:'النتيجة',type:'number'}],
       defaults:['attemptId','fullName','state','score']},
      {key:'certificates', label:'تقرير الشهادات', description:'الشهادات الصادرة وأرقامها.', dateMeaning:'تاريخ الإصدار', rooms:false, groups:true, students:true, labs:false, people:true,
       columns:[{key:'number',label:'الشهادة',type:'text'},{key:'pathName',label:'المسار',type:'text'},{key:'fullName',label:'الطالب',type:'text'},{key:'issuedAtUtc',label:'التاريخ',type:'date'}],
       defaults:['number','pathName','fullName','issuedAtUtc']}],
    exams:[] }));
  if (path === '/api/reporting/jobs') return res.end(JSON.stringify({ items:[
    {id:'rj-1', dataset:'progress', label:'تقرير التقدّم', state:'Ready', rows:128, createdAt:iso(-3600e3), completedAt:iso(-3500e3), format:'xlsx'},
    {id:'rj-2', dataset:'attempts', label:'تقرير المحاولات', state:'Ready', rows:1932, createdAt:iso(-7200e3), completedAt:iso(-7100e3), format:'xlsx'},
    {id:'rj-3', dataset:'certificates', label:'تقرير الشهادات', state:'Running', rows:0, createdAt:iso(-120e3), completedAt:null, format:'pdf'}], total:3 }));
  const handler = routes[path] || routes[path.replace(/\/$/, '')];
  if (handler) return res.end(JSON.stringify(handler()));

  // مسارات ديناميكية
  if (/^\/api\/(labs|courses|catalog)\/[\w-]+$/.test(path)) {
    const id = path.split('/').pop();
    const lab = labs.find(l => l.id === id) || labs[0];
    return res.end(JSON.stringify({ ...lab, sections: [{ id: uid(), title:'الوحدة الأولى', blocks:[
      { id: uid(), kind:'RichText', title:'مقدمة', content:'في هذا المختبر ستتعلم الخطوات الأساسية للتنقل في الطرفية.' },
      { id: uid(), kind:'Simulation', title:'تطبيق عملي', simulation: defaultSimulation },
    ]}], progress: 0 }));
  }
  if (/^\/api\/play\/labs\/[\w-]+/.test(path)) return res.end(JSON.stringify(labs[0]));
  if (/^\/api\/labs\/[\w-]+\/overview$/.test(path)) {
    const id = path.split('/')[3];
    const lab = labs.find(l => l.id === id) || labs[0];
    return res.end(JSON.stringify({ lab: { id:lab.id, code:lab.code, name:lab.title, title:lab.title, kind:'Lab',
        minutes:lab.minutes, totalPoints:120, description:lab.description, coverUrl:'', summary:lab.description,
        outcomes:['التنقل في الطرفية','إدارة الملفات','تشغيل الحاويات'] },
      modules:[{id:'m1', name:'الوحدة الأولى', minutes:20,
         sections:[{id:'s1', title:'مقدمة الطرفية', type:'Reading'},{id:'s2', title:'تطبيق عملي', type:'Simulation'}],
         blocks:[{id:'b1',kind:'RichText',title:'مقدمة',content:'اقرأ الهدف ثم ابدأ.'},{id:'b2',kind:'Simulation',title:'تطبيق عملي',simulation:defaultSimulation}]},
       {id:'m2', name:'الوحدة الثانية', minutes:25,
         sections:[{id:'s3', title:'مراجعة الأوامر', type:'Reading'}],
         blocks:[{id:'b3',kind:'RichText',title:'مراجعة',content:'راجع الأوامر الأساسية.'}]}],
      finalTest:{id:'ft1', title:'الاختبار الختامي', questions:5, minutes:15}, sectionCount:2, progress:40, enrolled:true }));
  }
  if (/^\/api\/play\/labs\/[\w-]+\/enrollment$/.test(path)) return res.end(JSON.stringify({ enrolled:true, progress:40, completedUnits:1, startedAt:iso(-86400e3) }));
  if (/^\/api\/labs\/[\w-]+$/.test(path)) {
    const id = path.split('/')[3];
    const lab = labs.find(l => l.id === id) || labs[0];
    return res.end(JSON.stringify({ lab: { id:lab.id, code:lab.code, name:lab.title, title:lab.title, kind:'Lab', minutes:lab.minutes, totalPoints:120, description:lab.description },
      modules:[{id:'m1', name:'الوحدة الأولى', minutes:20, blocks:[{id:'b1',kind:'RichText',title:'مقدمة',content:'اقرأ الهدف ثم ابدأ.'}]}],
      finalTest:{id:'ft1', title:'الاختبار الختامي', questions:5, minutes:15}, sectionCount:1, progress:0, enrolled:false }));
  }
  if (/^\/api\/labs\/[\w-]+\/enrollment$/.test(path)) return res.end(JSON.stringify({ enrolled:true, progress:40, completedUnits:1, startedAt:iso(-86400e3) }));
  if (/^\/api\/labs\/[\w-]+$/.test(path)) {
    const id = path.split('/')[3];
    const lab = labs.find(l => l.id === id) || labs[0];
    return res.end(JSON.stringify({ lab: {...lab, id:lab.id, code:lab.code, name:lab.title, title:lab.title, kind:'Lab', minutes:lab.minutes, totalPoints:120, description:lab.description, coverUrl:'', summary:lab.description, outcomes:['التنقل في الطرفية','إدارة الملفات','تشغيل الحاويات']},
      modules:[{id:'m1', name:'الوحدة الأولى', minutes:20, blocks:[{id:'b1',kind:'RichText',title:'مقدمة',content:'اقرأ الهدف ثم ابدأ.'},{id:'b2',kind:'Simulation',title:'تطبيق عملي',simulation:defaultSimulation}]},
               {id:'m2', name:'الوحدة الثانية', minutes:25, blocks:[{id:'b3',kind:'RichText',title:'مراجعة',content:'راجع الأوامر الأساسية.'}]}],
      finalTest:{id:'ft1', title:'الاختبار الختامي', questions:5, minutes:15}, sectionCount:2, progress:40, enrolled:true }));
  }
  if (/^\/api\/workspace\/[\w-]+\/notes$/.test(path)) return res.end(JSON.stringify({
    notes:[{id:'n1', body:'تذكير: cd ثم ls.', at:iso(-3600e3)}], text:'تذكير: cd ثم ls.', updatedAt:iso(-3600e3)}));
  if (/^\/api\/workspace\/[\w-]+$/.test(path)) {
    const lab = labs[0];
    return res.end(JSON.stringify({ lab:{ id:lab.id, code:lab.code, title:lab.title, name:lab.title, coverUrl:'', summary:lab.description,
        objectives:'التنقل في الطرفية، إدارة الملفات، تشغيل الحاويات.', tools:'طرفية افتراضية، محرر نصوص.', minutes:45, totalPoints:120, skills:['الطرفية','الملفات','الحاويات'] },
      resources:[{id:'rs-1', name:'دليل أوامر دوكر', url:'/library/li-1'},{id:'rs-2', name:'بيئة لينكس', url:'/library/li-2'}],
      attempts:[{id:'wa-1', startedAt:iso(-86400e3), submittedAt:iso(-84600e3), percentage:88, passed:true}],
      progress:{ tasks:6, completedTasks:2, points:35, runId:'r-1', finishedAt:null, completionReason:null, lastSavedAt:iso(-120e3) },
      sections:[{id:'s1', title:'الوحدة الأولى', tasks:3, minutes:20, blocks:[{id:'b1',kind:'RichText',title:'مقدمة',content:'اقرأ الهدف ثم ابدأ.'}]},
                {id:'s2', title:'الوحدة الثانية', tasks:3, minutes:25, blocks:[{id:'b2',kind:'Simulation',title:'تطبيق عملي',simulation:defaultSimulation}]}],
      blocks:[{id:'b1',kind:'RichText',title:'مقدمة',content:'ابدأ بقراءة الهدف ثم انتقل للطرفية.'},
              {id:'b2',kind:'Simulation',title:'تطبيق عملي',simulation:defaultSimulation}] }));
  }
  if (/^\/api\/play\/runs\/[\w-]+\/review$/.test(path)) return res.end(JSON.stringify({
    id:'r-1', name:labs[0].title, finishedAt:iso(-82800e3), points:88, percentage:88, passed:true,
    content:{ sections:[
      {id:'s1', title:'الوحدة الأولى', blocks:[{id:'b1', kind:'RichText', title:'مقدمة', content:'شرح مراجعة: التنقل في الطرفية باستخدام cd و ls.'}]},
      {id:'s2', title:'الوحدة الثانية', blocks:[{id:'b2', kind:'RichText', title:'الحاويات', content:'شرح مراجعة: الفرق بين الصورة والحاوية.'}]}] },
    exams:[{id:'e1', title:'الاختبار الختامي', score:88, passed:true, attempts:[{id:'ea-1', at:iso(-82800e3), score:88, passed:true}]}] }));
  if (/^\/api\/play\/runs\/[\w-]+\/summary$/.test(path)) return res.end(JSON.stringify({
    id:'r-1', name:labs[0].title, role:'Student', roomId:null, createdAt:iso(-90000e3), startedAt:iso(-86400e3),
    finishedAt:iso(-82800e3), elapsedSeconds:3560, points:88, totalPoints:120, percentage:88, passed:true,
    correct:22, total:25, minutes:38,
    exams:[{id:'e1', title:'الاختبار الختامي', score:88, passed:true, at:iso(-82800e3)}],
    sections:[{id:'s1',title:'القسم الأول',score:90},{id:'s2',title:'القسم الثاني',score:86}] }));
  if (/^\/api\/reporting\/center|^\/api\/admin\/reports$/.test(path)) return res.end(JSON.stringify({
    datasets:[{id:'d1',name:'تقرير التقدّم',kind:'Progress',rows:128,updatedAt:iso(-3600e3)},
              {id:'d2',name:'تقرير المحاولات',kind:'Attempts',rows:1932,updatedAt:iso(-7200e3)},
              {id:'d3',name:'تقرير النتائج',kind:'Results',rows:1804,updatedAt:iso(-10800e3)}],
    items:[{id:'d1',name:'تقرير التقدّم',kind:'Progress',rows:128,updatedAt:iso(-3600e3)}], total:3 }));
  if (path === '/api/reports' || path === '/api/admin/reports') return res.end(JSON.stringify({
    datasets:[{id:'d1',name:'تقرير التقدّم',kind:'Progress',rows:128,updatedAt:iso(-3600e3)},
              {id:'d2',name:'تقرير المحاولات',kind:'Attempts',rows:1932,updatedAt:iso(-7200e3)},
              {id:'d3',name:'تقرير النتائج',kind:'Results',rows:1804,updatedAt:iso(-10800e3)}],
    items:[{id:'d1',name:'تقرير التقدّم',kind:'Progress',rows:128,updatedAt:iso(-3600e3)}], total:3 }));
  if (/^\/api\/studio\/quality/.test(path)) return res.end(JSON.stringify([
    {id:labs[0].id,title:labs[0].title,score:96,issues:0},{id:labs[4].id,title:labs[4].title,score:88,issues:2}].map(x=>x)));


  // ── عقود إضافية للواجهات ──────────────────────────────────
  if (path === '/api/owner/audit' || path === '/api/ops/audit') return res.end(JSON.stringify({ items:[
    {id:uid(),at:iso(-3600e3),actor:'admin@rayat.local',action:'Policy.Update',target:'policy',ip:'10.0.0.4',result:'Success'},
    {id:uid(),at:iso(-7200e3),actor:'owner@rayat.local',action:'Backup.Create',target:'backups',ip:'10.0.0.9',result:'Success'},
    {id:uid(),at:iso(-9000e3),actor:'ali@rayat.local',action:'Simulation.Submit',target:'sim-1',ip:'10.0.1.7',result:'Success'},
  ], total:3, auditChainValid:true, chain:{ valid:true, head:'9f1e2d3c', count:412 } }));
  if (path === '/api/ops/status' || path === '/api/ops' || path === '/api/manage/ops') return res.end(JSON.stringify({
    generatedAtUtc: iso(), version:'17.3.0', uptimeSeconds:918273,
    health:{ auditChainValid:true, auditEvents:412, auditFiles:8, database:'Healthy' },
    resources:{ cpuFraction:0.38, workingMiB:6120, pressure:0.22 },
    activeSessions:14, loginFailuresLast:3, serverErrorsLast:1, actions:{},
    categories:{Linux:612, Docker:431, Networks:388, Security:301},
    services:[{name:'API',state:'Running',latencyMs:12,cpu:0.31,memory:0.58},
              {name:'Runner',state:'Running',latencyMs:44,cpu:0.52,memory:0.61},
              {name:'Worker',state:'Running',latencyMs:9,cpu:0.12,memory:0.34},
              {name:'Database',state:'Running',latencyMs:3,cpu:0.26,memory:0.47}],
    queue:{pending:2,processing:0,failed:0},
    incidents:[{id:'i1',title:'ارتفاع زمن الاستجابة',severity:'Minor',at:iso(-5*3600e3),resolved:true}],
    labs:[{id:labs[0].id,title:labs[0].title,attempts:214}],
    daily:[{date:iso(-86400e3).slice(0,10),attempts:22},{date:iso(-3600e3).slice(0,10),attempts:14}],
    pressureSamples:[{at:iso(-300e3),pressure:0.21},{at:iso(-240e3),pressure:0.24},{at:iso(-180e3),pressure:0.19}] }));
  if (path === '/api/owner/security') return res.end(JSON.stringify({
    version:'17.3.0', enabled:true, expiredChallenges:0, mfaRequired:true, activeSessions:14, failedLogins24h:3, blockedIps:2,
    lastScanAt: iso(-86400e3),
    images:[{id:'img-1', title:'صورة شاشة الدخول', active:true, at:iso(-86400e3)},
            {id:'img-2', title:'صورة سياسة كلمة المرور', active:true, at:iso(-172800e3)}],
    findings:[{id:'f1',severity:'Medium',title:'حسابان بلا مصادقة ثنائية',at:iso(-86400e3)},
              {id:'f2',severity:'Low',title:'سياسة طول كلمة المرور 10 أحرف',at:iso(-172800e3)}] }));
  if (path === '/api/owner/resources') return res.end(JSON.stringify({ cpu:{used:38,total:100}, memory:{usedMb:6120,totalMb:16384}, storage:{usedGb:412,totalGb:1024}, network:{inKbps:820,outKbps:340}, hosts:3 }));
  if (path === '/api/owner/assignments') return res.end(JSON.stringify({ items:[
    {id:uid(),title:'مختبر لينكس — الدفعة أ',groupId:'g1',groupName:'CS-101',dueAt:iso(6*86400e3),assigned:32,completed:19},
    {id:uid(),title:'محاكاة دوكر — الدفعة ب',groupId:'g2',groupName:'CS-205',dueAt:iso(9*86400e3),assigned:28,completed:11}], total:2 }));
  if (path === '/api/assignments') return res.end(JSON.stringify({ items:[
    {id:uid(),title:'مختبر لينكس — الدفعة أ',lab:'أساسيات سطر الأوامر',dueAt:iso(6*86400e3),status:'Open',progress:60},
    {id:uid(),title:'محاكاة دوكر',lab:'مهمة دوكر',dueAt:iso(9*86400e3),status:'Open',progress:25}], total:2 }));
  if (path === '/api/notifications') return res.end(JSON.stringify({ items:[
    {id:uid(),title:'أُضيف مختبر جديد: دوكر',body:'مختبر محاكاة جديد متاح الآن في المكتبة.',at:iso(-3*3600e3),read:false,kind:'Lab'},
    {id:uid(),title:'تذكير: مهمة لينكس',body:'يتبقى يومان لتسليم مهمة أساسيات سطر الأوامر.',at:iso(-86400e3),read:true,kind:'Assignment'},
    {id:uid(),title:'حصلت على شهادة',body:'شهادة إتمام مسار الشبكات جاهزة للتحميل.',at:iso(-3*86400e3),read:true,kind:'Certificate'},
  ], total:3, unread:1 }));
  if (path === '/api/analytics' || path === '/api/admin/analytics' || path === '/api/reports') return res.end(JSON.stringify({
    totals:{users:128,students:104,staff:18,labs:26,published:21,sessions:1932}, rangeDays:30,
    completionRate:74, averageScore:81, activeToday:37,
    labs:[{id:labs[0].id,title:labs[0].title,attempts:214,passes:188,passRate:88,avgScore:86,minutes:45},
          {id:labs[4].id,title:labs[4].title,attempts:176,passes:139,passRate:79,avgScore:81,minutes:40},
          {id:labs[2].id,title:labs[2].title,attempts:143,passes:102,passRate:71,avgScore:77,minutes:60}],
    daily:Array.from({length:14},(_,i)=>({date:iso(-(13-i)*86400e3).slice(0,10),logins:18+((i*7)%23),attempts:6+((i*5)%11),completions:4+((i*3)%9)})),
    scoreBuckets:[{label:'0-20',count:3},{label:'21-40',count:7},{label:'41-60',count:19},{label:'61-80',count:41},{label:'81-100',count:34}] }));
  if (path === '/api/manage/stats') return res.end(JSON.stringify({
    students:3, pending:5, labs:6, rooms:4, groups:2, faculty:3, completed:412,
    attempts:1932, passed:1418, failed:514, passRate:73, average:81 }));
  if (path === '/api/manage/analytics') return res.end(JSON.stringify({
    generatedAtUtc: iso(),
    summary:{ attempts:1932, passed:1418, average:81, needSupport:12 },
    trend:Array.from({length:8},(_,i)=>({week:new Date(Date.now()-(7-i)*7*86400e3).toISOString().slice(0,10), average:62+((i*4)%14), attempts:180+((i*13)%70)})),
    completion:[
      {labId:labs[0].id, lab:labs[0].title, started:214, completed:188, rate:88},
      {labId:labs[4].id, lab:labs[4].title, started:176, completed:139, rate:79},
      {labId:labs[2].id, lab:labs[2].title, started:143, completed:102, rate:71}],
    hardest:[
      {questionId:'q1', text:'أي أمر يعرض الحاويات العاملة؟', attempts:176, failed:38, rate:78},
      {questionId:'q2', text:'ما الفرق بين image و container؟', attempts:169, failed:44, rate:74},
      {questionId:'q3', text:'أي خيار يربط المنفذ؟', attempts:142, failed:41, rate:71}],
    slowest:[
      {labId:labs[2].id, lab:labs[2].title, averageMinutes:74, started:143},
      {labId:labs[4].id, lab:labs[4].title, averageMinutes:52, started:176}],
    support:[
      {student:'عمر الشمري', attempts:6, passed:1, average:48, warnings:2},
      {student:'ليان القحطاني', attempts:4, passed:1, average:55, warnings:1},
      {student:'يوسف العتيبي', attempts:5, passed:2, average:58, warnings:0}],
    rooms:[
      {roomId:'rm-1', room:'CS-101', attempts:412, average:83, completed:96},
      {roomId:'rm-2', room:'CS-205', attempts:338, average:79, completed:71}],
    categories:[
      {name:'Linux', attempts:612, average:85},{name:'Docker', attempts:431, average:80},
      {name:'Networks', attempts:388, average:76},{name:'Security', attempts:301, average:74}],
    health:{ auditChainValid:true, auditEvents:412, auditFiles:8, database:'Healthy' },
    resources:{ cpuFraction:0.38, workingMiB:6120, pressure:0.22 },
    activeSessions:14, actions:[], loginFailuresLast:3, serverErrorsLast:1,
    pressureSamples:[{at:iso(-300e3),pressure:0.21},{at:iso(-240e3),pressure:0.24},{at:iso(-180e3),pressure:0.19}] }));
  if (path === '/api/monitoring' || path === '/api/admin/monitoring') return res.end(JSON.stringify({
    uptimeSeconds: 918273, healthy:true, requestsPerMinute: 142, errorRate:0.4,
    services:[{name:'API',state:'Healthy',latencyMs:18,cpu:31,memory:58},{name:'Runner',state:'Healthy',latencyMs:44,cpu:52,memory:61},
              {name:'Worker',state:'Healthy',latencyMs:9,cpu:12,memory:34},{name:'Database',state:'Healthy',latencyMs:3,cpu:26,memory:47}],
    incidents:[{id:uid(),title:'ارتفاع زمن الاستجابة',severity:'Minor',at:iso(-5*3600e3),resolved:true}] }));
  if (path.startsWith('/api/studio/labs')) return res.end(JSON.stringify(labs.map(l=>({id:l.id,title:l.title,code:l.code,published:l.published}))));
  if (path.startsWith('/api/studio/quality')) return res.end(JSON.stringify({ items: labs.map(l=>({id:l.id,title:l.title,score:l.published?96:71,issues:l.published?0:3})), total:labs.length }));
  if (path === '/api/lab-transfer/labs') return res.end(JSON.stringify(labs.map(l=>({id:l.id,title:l.title,code:l.code}))));
  if (path === '/api/manage/labs') return res.end(JSON.stringify(labs.map(l=>({id:l.id,title:l.title,code:l.code,published:l.published}))));
  if (path.startsWith('/api/manage/labs/paged')) return res.end(JSON.stringify({ items: labs, total: labs.length, page:1, pageSize:30 }));
  if (path.startsWith('/api/manage/achievements')) return res.end(JSON.stringify({ items:[
    {id:'a1', title:'أول خطوة', description:'أتممت أول مختبر', points:10, active:true, earned:42},
    {id:'a2', title:'مُشغّل الحاويات', description:'أتممت محاكاة دوكر', points:30, active:true, earned:17}], total:2 }));
  if (path.startsWith('/api/users/identity-requests')) return res.end(JSON.stringify({ items:[], total:0 }));
  if (path === '/api/lab-transfer/candidates') return res.end(JSON.stringify(labs.map(l=>({id:l.id, title:l.title, code:l.code, published:l.published}))));
  if (path === '/api/lab-transfer/jobs') return res.end(JSON.stringify([
    {id:'tj-1', labId:labs[0].id, lab:labs[0].title, state:'Completed', attempts:214, passRate:88, createdAt:iso(-3600e3), updatedAt:iso(-3600e3)},
    {id:'tj-2', labId:labs[4].id, lab:labs[4].title, state:'Completed', attempts:176, passRate:79, createdAt:iso(-7200e3), updatedAt:iso(-7200e3)}]));
  if (path === '/api/ops') return res.end(JSON.stringify({ healthy:true, uptimeSeconds:918273, version:'17.3.0',
    auditChainValid:true, database:{ok:true,latencyMs:4}, queue:{pending:2,processing:0,failed:0}, sessions:{active:14},
    services:[{name:'API',state:'Running',latencyMs:12},{name:'Runner',state:'Running',latencyMs:31},
              {name:'Worker',state:'Running',latencyMs:8},{name:'Storage',state:'Running',latencyMs:5}],
    incidents:[{id:'i1',title:'ارتفاع زمن الاستجابة',severity:'Minor',at:iso(-5*3600e3),resolved:true}],
    labs:[{id:labs[0].id,title:labs[0].title,attempts:214},{id:labs[4].id,title:labs[4].title,attempts:176}],
    daily:[{date:iso(-3600e3).slice(0,10),attempts:14},{date:iso(-86400e3).slice(0,10),attempts:22}] }));
  if (path === '/api/owner/backups') return res.end(JSON.stringify({
    version:'17.3.0', lastBackupAt: iso(-3600e3), intervalHours:24, integrity:'Verified', encryption:'Disabled',
    settings:{ version:'17.3.0', pgBin:'/usr/lib/postgresql/16/bin', rarPath:'/usr/bin/unrar', retentionDays:14, encryption:'Disabled' },
    history:[{id:'bh-1', name:'backup-2026-11-29', status:'Completed', bytes:96866980, createdAt:iso(-3600e3)},
             {id:'bh-2', name:'backup-2026-11-28', status:'Completed', bytes:96866980, createdAt:iso(-90000e3)}],
    reminders:{ enabled:false, days:3, lastBackupAt: iso(-3600e3), due:false,
      groups:[{group:'Library',due:false,lastAt:iso(-3600e3)},{group:'Coursework',due:false,lastAt:iso(-7200e3)},{group:'Labs',due:false,lastAt:iso(-3600e3)},{group:'Core',due:false,lastAt:iso(-1800e3)}] },
    items:[{id:uid(),name:'backup-2026-11-29',version:'17.3.0',bytes:96866980,createdAt:iso(-3600e3),status:'Completed',sha256:'0c185a5c1b6067c0f0ef4605f24ada83'},
           {id:uid(),name:'backup-2026-11-28',version:'17.3.0',bytes:96866980,createdAt:iso(-90000e3),status:'Completed',sha256:'7d21f0ab93c4e0a1'}], total:2 }));
  if (path === '/api/auth/sessions' || path === '/api/account/sessions') return res.end(JSON.stringify([
    {id:uid(),deviceLabel:'Chrome · Windows',ip:'10.0.1.7',current:true,createdAt:iso(-86400e3),lastRenewedAt:iso(-60e3),revokedAt:null},
    {id:uid(),deviceLabel:'Safari · iPhone',ip:'10.0.1.9',current:false,createdAt:iso(-4*86400e3),lastRenewedAt:iso(-7200e3),revokedAt:null}]));
  if (path === '/api/certificates/me') return res.end(JSON.stringify({ certificates:[
    {number:'RayatSecure-CERT-2026-0142',issuer:'جامعة RayatSecure',pathName:'مسار الشبكات',holder:'علي الحربي',issuedAtUtc:iso(-6*86400e3),labCount:7,skills:['العنونة','التوجيه','خدمات الشبكة'],verifyUrl:'/certificates/verify/RayatSecure-CERT-2026-0142'},
    {number:'RayatSecure-CERT-2026-0157',issuer:'جامعة RayatSecure',pathName:'مسار لينكس',holder:'علي الحربي',issuedAtUtc:iso(-2*86400e3),labCount:6,skills:['الطرفية','الأذونات','إدارة الخدمات'],verifyUrl:'/certificates/verify/RayatSecure-CERT-2026-0157'}], total:2 }));
  if (path === '/api/certificates') return res.end(JSON.stringify({ items:[], total:0 }));
  if (path === '/api/achievements' || path === '/api/my-achievements') return res.end(JSON.stringify({ items:[
    {id:uid(),title:'أول خطوة',description:'أتممت أول مختبر',earnedAt:iso(-10*86400e3),points:10,rarity:'Common',earned:true},
    {id:uid(),title:'مُشغّل الحاويات',description:'أتممت محاكاة دوكر كاملة',earnedAt:iso(-3*86400e3),points:30,rarity:'Rare',earned:true},
    {id:uid(),title:'سيد الطرفية',description:'أنجزت 20 أمراً بلا خطأ',earnedAt:null,points:50,rarity:'Epic',earned:false}], total:3, points:340 }));
  if (path === '/api/paths') return res.end(JSON.stringify({ items:collectionPaths(), total:3 }));
  if (path === '/api/rooms') return res.end(JSON.stringify({ items:[
    {id:uid(),name:'غرفة CS-101',members:24,instructor:'د. سامي',active:true,nextAt:iso(3600e3)},
    {id:uid(),name:'غرفة CS-205',members:18,instructor:'د. هدى',active:false,nextAt:iso(26*3600e3)}], total:2 }));
  if (path === '/api/play/my-progress') return res.end(JSON.stringify([
    {labId: labs[0].id, lab:labs[0].title, roomId:null, finishedAt: iso(-86400e3), score:96, points:96, percentage:96, passed:true,
     exams:[{id:'e1', title:'الاختبار الختامي', score:96, passed:true, at:iso(-86400e3)}]},
    {labId: labs[2].id, lab:labs[2].title, roomId:null, finishedAt: iso(-2*86400e3), score:88, points:88, percentage:88, passed:true,
     exams:[{id:'e2', title:'الاختبار الختامي', score:88, passed:true, at:iso(-2*86400e3)}]},
    {labId: labs[3].id, lab:labs[3].title, roomId:null, finishedAt: null, score:null, points:35, percentage:35, passed:null, exams:[]}]));
  if (path === '/api/student' || path === '/api/student/progress') return res.end(JSON.stringify({
    user: me, totals:{labs:14,completed:12,score:91,minutes:1240,certificates:2,achievements:8},
    items:[{id:uid(),lab:'أساسيات سطر الأوامر',score:96,status:'Completed',at:iso(-86400e3)},
           {id:uid(),lab:'مهمة دوكر',score:88,status:'Completed',at:iso(-2*86400e3)}] }));
  if (path === '/api/student-groups') return res.end(JSON.stringify({ items:[
    {id:uid(),name:'CS-101 · الشبكات',members:24,instructor:'د. سامي',role:'Student',joinedAt:iso(-30*86400e3)},
    {id:uid(),name:'CS-205 · الأمن',members:18,instructor:'د. هدى',role:'Student',joinedAt:iso(-14*86400e3)}], total:2 }));
  if (path === '/api/managed/operations' || path === '/api/admin/environments') return res.end(JSON.stringify({
    items:[{id:uid(),key:'docker-ops-lab',name:'دوكر · ميناء الحاويات',engine:'Custom',version:'1.0.0',active:true,instances:3},
           {id:uid(),key:'linux-basics',name:'لينكس · الأساسيات',engine:'Linux',version:'1',active:true,instances:5},
           {id:uid(),key:'router-v4',name:'شبكات · التوجيه',engine:'Router',version:'1',active:true,instances:2}], total:3 }));
  if (path === '/api/library/categories') return res.end(JSON.stringify([
    {id:'lc-1', name:'أدوات الشبكات', parentId:null},{id:'lc-2', name:'بيئات لينكس', parentId:null},
    {id:'lc-3', name:'أدوات التحليل الأمني', parentId:null},{id:'lc-4', name:'مسح المنافذ', parentId:'lc-1'},{id:'lc-5', name:'حاويات وبناء', parentId:'lc-2'}]));
  if (path.startsWith('/api/library/items')) return res.end(JSON.stringify({ items:[
    {id:'li-1', title:'حزمة أدوات الشبكة', name:'net-tools.zip', bytes:8421376, categoryId:'lc-1', description:'أدوات فحص الشبكة الأساسية لبيئة لينكس.', sha256:'a1b2c3d4e5f60718', uploadId:'u-1', ownerId:'1'},
    {id:'li-2', title:'بيئة لينكس الجاهزة', name:'linux-env.tar.gz', bytes:52428800, categoryId:'lc-2', description:'صورة بيئة تدريب لينكس معتمدة.', sha256:'b2c3d4e5f6071829', uploadId:'u-2', ownerId:'1'},
    {id:'li-3', title:'مجموعة سكربتات الفحص', name:'audit-scripts.zip', bytes:1048576, categoryId:'lc-3', description:'سكربتات مراجعة إعدادات النظام.', sha256:'c3d4e5f607182930', uploadId:'u-3', ownerId:'1'}], total:3 }));
  if (path === '/api/backgrounds') return res.end(JSON.stringify([
    {id:'bg-1', name:'شبكة هادئة', kind:'Grid', active:true},{id:'bg-2', name:'دائرة التعلّم', kind:'Orb', active:true},
    {id:'bg-3', name:'مسار قُطبي', kind:'Rings', active:true}]));
  if (path.startsWith('/api/backgrounds/')) return res.end(JSON.stringify({ id:'bg-1', name:'شبكة هادئة', kind:'Grid', active:true, ownerId:me.id }));
  if (path === '/api/library' || path === '/api/library/manage') return res.end(JSON.stringify({ items: labs, total: labs.length }));
  if (path === '/api/skills/matrix') return res.end(JSON.stringify({ skills:[
    {id:uid(),name:'الطرفية',level:3,progress:80},{id:uid(),name:'الحاويات',level:2,progress:55},{id:uid(),name:'الشبكات',level:2,progress:40},{id:uid(),name:'الأمن',level:1,progress:20}], total:4 }));
  if (path === '/api/roadmap') return res.end(JSON.stringify({ items:[
    {id:uid(),title:'إتقان الطرفية',state:'Done'},{id:uid(),title:'إدارة الحاويات',state:'Active'},{id:uid(),title:'أمن الشبكات',state:'Locked'}], total:3 }));

  // ── عقود مؤكدة من سجل الشبكة ──────────────────────────────
  if (path === '/api/owner/backups/reminders') return res.end(JSON.stringify({ enabled:true, days:3, lastBackupAt: iso(-3600e3), due:false, nextDueAt: iso(82800e3),
    groups:[{group:'Library',due:false,lastAt:iso(-3600e3)},{group:'Coursework',due:false,lastAt:iso(-7200e3)},{group:'Labs',due:false,lastAt:iso(-3600e3)},{group:'Core',due:false,lastAt:iso(-1800e3)}] }));
  if (path === '/api/manual-notifications/inbox' || path === '/api/manual-notifications/sent') return res.end(JSON.stringify({ items:[
    {id:'mn-1', title:'تعميم: صيانة مجدولة', body:'ستُجرى صيانة مساء الجمعة من 10 م حتى 12 م.', at:iso(-4*3600e3), readAt:null,
     type:'Announcement', icon:'megaphone', senderName:'إدارة الجامعة', replyKind:'Choice',
     options:[{key:'ack', label:'اطّلعت'},{key:'question', label:'لدي سؤال'}], reply:null},
    {id:'mn-2', title:'مهمة جديدة', body:'أُسندت إليك مهمة لينكس — الدفعة أ.', at:iso(-86400e3), readAt:iso(-82000e3),
     type:'Assignment', icon:'clipboard', senderName:'د. سامي', replyKind:'Text',
     options:[], reply:{text:'تم الاستلام.', at:iso(-80000e3)}}], total:2, unread:1 }));
  if (path === '/api/reporting/catalog') return res.end(JSON.stringify([
    {id:'rc-1', name:'تقرير التقدّم', kind:'Progress', description:'تقدّم الطلاب في المختبرات.', columns:['الطالب','اللاب','التقدّم','التاريخ']},
    {id:'rc-2', name:'تقرير المحاولات', kind:'Attempts', description:'المحاولات والنتائج والإنذارات.', columns:['المحاولة','الطالب','الحالة','النتيجة']},
    {id:'rc-3', name:'تقرير الشهادات', kind:'Certificates', description:'الشهادات الصادرة وأرقامها.', columns:['الشهادة','المسار','الطالب','التاريخ']}]));
  if (path === '/api/reporting/jobs') return res.end(JSON.stringify([
    {id:'rj-1', name:'تقرير التقدّم', kind:'Progress', status:'Completed', rows:128, requestedAt:iso(-3600e3), completedAt:iso(-3500e3), format:'CSV'},
    {id:'rj-2', name:'تقرير المحاولات', kind:'Attempts', status:'Completed', rows:1932, requestedAt:iso(-7200e3), completedAt:iso(-7100e3), format:'CSV'},
    {id:'rj-3', name:'تقرير الشهادات', kind:'Certificates', status:'Running', rows:0, requestedAt:iso(-120e3), completedAt:null, format:'PDF'}]));
  if (path === '/api/studio/settings') return res.end(JSON.stringify({ theme:'light', accent:'teal', locale:'ar', sessionMinutes:20, allowReset:true, copyAllowed:true, pasteAllowed:false }));
  if (path === '/api/owner/backups/status') return res.end(JSON.stringify({ due:false, lastBackupAt:iso(-3600e3), version:'17.3.0' }));
  if (path === '/api/reporting/center') return res.end(JSON.stringify({ items:[
    {id:'d1',name:'تقرير التقدّم',kind:'Progress',rows:128,updatedAt:iso(-3600e3)},
    {id:'d2',name:'تقرير المحاولات',kind:'Attempts',rows:1932,updatedAt:iso(-7200e3)}], total:2 }));

  res.statusCode = 200;
  res.end(JSON.stringify({ items: [], total: 0 }));
});
server.listen(5080, '127.0.0.1', () => console.log('preview api on 5080'));
