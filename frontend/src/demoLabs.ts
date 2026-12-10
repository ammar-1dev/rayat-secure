// بيانات تجريبية للعرض فقط — تعمل عند غياب الباكند (API يرجّع HTML بدل JSON)
// تُلغى كليًا بمجرد أن يستجيب /labs بأي نتيجة صحيحة.
const T = [
  ['shield', 'تحليل التهديدات السيبرانية المتقدم', 'Threat Analysis', 'Mixed', 45, 120, ['SIEM', 'Detection'], 'متوسط'],
  ['flask', 'مختبر الهندسة العكسية للبرمجيات الخبيثة', 'Malware RE', 'Mixed', 60, 180, ['IDA', 'Static'], 'متقدم'],
  ['layers', 'أساسيات التشفير وحماية البيانات', 'Cryptography', 'Exam', 30, 90, ['AES', 'PKI'], 'مبتدئ'],
  ['terminal', 'اختبار الاختراق الأخلاقي — شبكات', 'Ethical Hacking', 'Mixed', 50, 150, ['Nmap', 'Linux'], 'متوسط'],
  ['shield', 'الاستجابة للحوادث الرقمية', 'Incident Response', 'Mixed', 40, 130, ['SOAR', 'Triage'], 'متقدم'],
  ['flask', 'أمن التطبيقات والويب OWASP', 'Web AppSec', 'Exam', 35, 100, ['OWASP', 'SQLi'], 'متوسط'],
  ['terminal', 'تحليل حركة الشبكة والتجسس', 'Network Forensics', 'Mixed', 55, 160, ['Wireshark', 'PCAP'], 'متقدم'],
  ['layers', 'أمن السحابة وإدارة الهوية', 'Cloud Security', 'Mixed', 48, 140, ['IAM', 'S3'], 'متوسط'],
  ['shield', 'اختبار الاختراق اللاسلكي', 'Wireless Pentest', 'Mixed', 42, 125, ['Wi-Fi', 'Aircrack'], 'متوسط'],
  ['flask', 'تحليل البرمجيات الخبيثة المتقدم', 'Advanced Malware', 'Exam', 65, 200, ['YARA', 'Sandbox'], 'متقدم'],
  ['terminal', 'أمن سلسلة التوريد DevSecOps', 'DevSecOps', 'Mixed', 38, 110, ['CI-CD', 'SAST'], 'متوسط'],
  ['layers', 'أمن قواعد البيانات ومنع التسريب', 'Database Security', 'Exam', 33, 95, ['DBA', 'Encryption'], 'مبتدئ'],
  ['shield', 'مركز العمليات الأمنية SOC — وردية ليلية', 'SOC Night Shift', 'Mixed', 44, 128, ['Splunk', 'Alerting'], 'متوسط'],
  ['flask', 'هندسة عكسية لتطبيق أندرويد', 'Android RE', 'Mixed', 58, 175, ['APK', 'Frida'], 'متقدم'],
  ['terminal', 'الهندسة الاجتماعية والتصيّد', 'Phishing Defense', 'Exam', 28, 85, ['Email', 'Awareness'], 'مبتدئ'],
  ['layers', 'تشفير البريد وتوقيع PGP', 'PGP & Email', 'Mixed', 31, 92, ['PGP', 'Keys'], 'مبتدئ'],
  ['terminal', 'التحقيق الجنائي على الأقراص', 'Disk Forensics', 'Mixed', 52, 158, ['Autopsy', 'NTFS'], 'متقدم'],
  ['shield', 'إدارة الثغرات والتقارير', 'Vulnerability Mgmt', 'Mixed', 36, 115, ['CVE', 'CVSS'], 'متوسط'],
  ['flask', 'تحليل حزم الشبكة المتقدم', 'Packet Deep Dive', 'Exam', 46, 138, ['tcpdump', 'TCP'], 'متوسط'],
  ['layers', 'أمن واجهات API', 'API Security', 'Mixed', 41, 122, ['JWT', 'OWASP'], 'متوسط'],
  ['terminal', 'اختبار الاختراق الداخلي', 'Internal Pentest', 'Mixed', 63, 190, ['AD', 'Mimikatz'], 'متقدم'],
  ['shield', 'أمن الأجهزة الطرفية', 'Endpoint Defense', 'Mixed', 34, 108, ['EDR', 'Sysmon'], 'متوسط'],
  ['flask', 'تحليل التشفير غير المتماثل', 'Asymmetric Crypto', 'Exam', 39, 118, ['RSA', 'ECC'], 'متقدم'],
  ['layers', 'أمن المحتوى وإدارة المخاطر', 'Risk & Compliance', 'Mixed', 25, 78, ['ISO', 'NIST'], 'مبتدئ'],
];
const D: Record<string, string> = {
  'Threat Analysis': 'رصد التهديدات الحيّة داخل مركز عمليات أمني مصغّر، وربط التنبيهات بسيناريو هجوم واقعي.',
  'Malware RE': 'تفكيك عيّنة مشفّرة خطوة بخطوة، واستخراج مؤشرات الاختراق دون تشغيلها.',
  'Cryptography': 'بناء قناة مشفّرة، وكسر ضعف في بروتوكول قديم لفهم أين تنهار الثقة.',
  'Ethical Hacking': 'مسح شبكة معزولة، وتحديد المنافذ والخدمات المكشوفة بأدوات Linux وNmap.',
  'Incident Response': 'تصنيف حادثة تسريب بيانات، وقيادة الاستجابة من الاحتواء حتى التقرير النهائي.',
  'Web AppSec': 'استغلال ثغرة حقن SQL في تطبيق ويب تجريبي، ثم ترقيعها وتوثيق الدفاع.',
  'Network Forensics': 'تحليل حزم PCAP لالتقاط أثر التجسس وإعادة بناء الجلسة المشبوهة.',
  'Cloud Security': 'تأمين حاوية S3 ومفاتيح IAM، واكتشاف صلاحيات مفرطة قبل استغلالها.',
  'Wireless Pentest': 'اعتراض شبكة Wi-Fi ضعيفة التشفير، وتحصينها ببروتوكول WPA3.',
  'Advanced Malware': 'بناء قاعدة YARA وربط عيّنة داخل ساندبوكس معزول.',
  'DevSecOps': 'إدخال فحص SAST في خط CI/CD، وإيقاف نشر ثغرة قبل الوصول للإنتاج.',
  'Database Security': 'تشفير أعمدة حساسة، وتدقيق صلاحيات، وإثبات صفر تسريب.',
  'SOC Night Shift': 'وردية ليلية في مركز عمليات: فرز 40 تنبيهًا وتحديد الهجوم الحقيقي بينها.',
  'Android RE': 'قفص أندرويد معزول: تحليل APK مشبوه وتتبّع استدعاءات Frida.',
  'Phishing Defense': 'فرز رسائل تصيّد متقدم، وإعداد قواعد حجب فعّالة.',
  'PGP & Email': 'توليد مفاتيح، توقيع رسالة، والتحقق من هوية المرسل.',
  'Disk Forensics': 'صورة قرص مشفّرة: استعادة ملفات محذوفة وبناء الخط الزمني.',
  'Vulnerability Mgmt': 'ترتيب ثغرات CVSS، وتخطيط معالجة تناسب المخاطر.',
  'Packet Deep Dive': 'تحليل TCP ثلاثي الاتجاه، واكتشاف إعادة توجيه مشبوهة.',
  'API Security': 'استغلال JWT ضعيف التوقيع، ثم تأمين نقاط النهاية.',
  'Internal Pentest': 'تحرّك جانبي داخل Active Directory معزولة.',
  'Endpoint Defense': 'بصمة EDR: كشف عملية مشبوهة وحجبها فوريًا.',
  'Asymmetric Crypto': 'بناء مفتاح RSA، ومحاكاة هجوم نص مفتوح مختار.',
  'Risk & Compliance': 'ربط ضوابط NIST بمخاطر عملية، وإعداد ملف امتثال.',
};
const L = [
  ['Ahmad_Alzahrani', 2480], ['Sara.M', 2210], ['Khaled_Yemeni', 1985],
  ['Noor_A', 1740], ['Omar.S', 1520],
];
export const isDemoJson = (e?: string) => !!e && /Unexpected token|<!doctype|not valid JSON|Failed to fetch|NetworkError/i.test(e);
export function demoLabs(path: string, demo: boolean) {
  if (!demo) return null;
  const u = new URL(path, 'http://x'), p = u.searchParams;
  const search = (p.get('search') || '').toLowerCase(), kind = p.get('kind') || '', diff = p.get('difficulty') || '';
  let items = T.map(([icon, name, en, k, minutes, points, skills, difficulty], i) => ({
    id: 'demo-' + (i + 1), name, nameEn: en, kind: k, minutes, points, totalPoints: points, skills, difficulty: difficulty as string,
    description: D[en as string] || 'سيناريو عملي تفاعلي داخل بيئة معزولة.', icon, published: true,
  }));
  if (kind) items = items.filter(x => x.kind === kind);
  if (diff) items = items.filter(x => x.difficulty === diff);
  if (search) items = items.filter(x => (x.name + ' ' + x.nameEn + ' ' + ([] as string[]).concat(x.skills as any).join(' ')).toLowerCase().includes(search));
  return { items, total: items.length, demo: true };
}
export function demoBoard() {
  return L.map(([username, points]) => ({ username, points }));
}
export function demoFilterOptions() {
  return { collection: ['أمن الشبكات', 'الدفاع السيبراني', 'الجرائم الرقمية'], specialization: ['الأمن السيبراني', 'علوم الحاسب'], academicLevel: ['المستوى الأول', 'المستوى الثالث'], difficulty: ['مبتدئ', 'متوسط', 'متقدم'] };
}
