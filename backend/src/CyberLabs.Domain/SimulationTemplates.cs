namespace CyberLabs.Domain;
public static class SimulationTemplates {
 public static SimActivity Create(string engine){
  if(engine==CustomEngine.Key)return Custom();
  if(engine=="Arduino")return Arduino();
  if(engine==CodeSimulationEngine.Key)return Code();
  var e=new SimEnvironment{Engine=engine,Key=engine.ToLowerInvariant()+"-starter",Name=engine=="Linux"?"Kali · مساحة لينكس":engine=="Windows"?"Windows · مساحة العمل":"Router · شبكة تجريبية",Commands=SimRules.Commands(engine).ToList(),Hostname=engine=="Linux"?"kali":"rayat",Accent=engine=="Linux"?"teal":engine=="Windows"?"blue":"violet"};
  var a=new SimApp{Engine=engine,Key=engine.ToLowerInvariant()+"-first-app",Name=engine=="Router"?"تهيئة واجهة الراوتر":"ملفك الأول والتحدي",Instructions=engine=="Router"?"اختر R1. ادخل وضع الإعداد، واضبط GigabitEthernet0/0 بعنوان10.10.10.1 وقناع255.255.255.0 ثم فعّل الواجهة. افحص الاتصال بالعنوان10.10.10.2.\nالتلميح: enable ثم configure terminal. نتائج ping في هذا الإصدار لاتصال IPv4 المباشر المدعوم فقط.":engine=="Linux"?"استكشف ملفات البيئة. أنشئ report.txt داخل /home/student واكتب فيه ready. ابحث عن ملف الفلاغ في مجلد .vault ثم سلّم الفلاغ. يمكنك استخدام help لعرض الأوامر.":"استكشف القرص الافتراضي ومستكشف الملفات. أنشئ report.txt داخل C:\\Users\\Student واكتب فيه ready. ابحث عن ملف الفلاغ داخل مجلد Documents ثم سلّمه. الأوامر التعليمية محدودة؛ هذه ليست نسخة Windows حقيقية."};
  if(engine=="Router"){
   e.StartPath="/";e.Devices=[new(){Name="R1",Interfaces=[new(){Name="GigabitEthernet0/0"}]},new(){Name="R2",Interfaces=[new(){Name="GigabitEthernet0/0",Address="10.10.10.2/24",Up=true}]}];
   e.Links=[new(){From="R1",FromPort="GigabitEthernet0/0",To="R2",ToPort="GigabitEthernet0/0"}];
   a.Goals=[new(){Title="ضبط عنوان واجهة R1",Kind="RouterAddress",Device="R1",Port="GigabitEthernet0/0",Expected="10.10.10.1/24"},new(){Title="تفعيل واجهة R1",Kind="RouterUp",Device="R1",Port="GigabitEthernet0/0"}];
  }else {
   var root=engine=="Windows"?"C:\\Users\\Student":"/home/student";e.StartPath=root;
   e.Files=[new(){Path=root+(engine=="Windows"?"\\README.txt":"/README.txt"),Content="Welcome to RayatSecure. Create report.txt containing ready, then locate your flag."},new(){Path=root+(engine=="Windows"?"\\Documents\\flag.txt":"/.vault/flag.txt"),Content="{{FLAG}}\n"}];
   a.Goals=[new(){Title="إنشاء تقرير يحتوي ready",Kind="FileContains",Path=root+(engine=="Windows"?"\\report.txt":"/report.txt"),Expected="ready"},new(){Title="العثور على الفلاغ وتسليمه",Kind="Flag"}];
  }
  return new(){Environment=e,App=a,AssistantReference=SimulationAiReferences.For(engine)};
 }
 /// <summary>Starter custom simulation: 4 authored commands, 2 flags, 3 goals. Edit freely.</summary>
 static SimActivity Arduino(){
  var e=new SimEnvironment{
   Engine=CustomEngine.Key,Key="esp32-board",Name="لوحة ESP32 · Arduino IDE",Accent="blue",Board="esp32",
   Hostname="esp32",Username="student",StartPath="/",
   Welcome="Arduino / ESP32 simulator — لوحة افتراضية.\nاكتب help لعرض الأوامر. كل أمر صحيح = 10 نقاط.",
   UnlockPoints=100,
   Commands=["new","sketch","compile","upload","set","serial","pins","help","clear","history"],
   Components=[
    new(){Id="LED1",Type="LED",Pin=2,Label="LED أحمر",Color="red"},
    new(){Id="LED2",Type="LED",Pin=4,Label="LED أخضر",Color="green"},
    new(){Id="BTN1",Type="BUTTON",Pin=0,Label="زر",Color="gray"},
    new(){Id="SENSOR",Type="DHT22",Pin=15,Label="حساس حرارة",Color="yellow"}],
   Flags=[new(){Key="FLAG1",Title="فلاغ لوحتك",Hint="اقرأ الشاشة التسلسلية بعد 100 نقطة",SerialCommand="flag"}],
   Catalog=[
    new(){Name="new",Description="سكتش جديد",Arity=0,Output="Sketch reset. ابدأ بالكتابة."},
    new(){Name="use",Description="اختر مكتبة",Arity=1,Output="Library {arg1} imported."},
    new(){Name="pinmode",Description="اضبط منفذًا",Arity=2,Output="pinMode({arg1}, {arg2}) written to sketch."},
    new(){Name="digitalwrite",Description="اكتب على منفذ",Arity=2,Output="digitalWrite({arg1}, {arg2}) written to sketch."},
    new(){Name="delay",Description="انتظار",Arity=1,Output="delay({arg1}) written to sketch."},
    new(){Name="serialbegin",Description="ابدأ الشاشة التسلسلية",Arity=1,Output="Serial.begin({arg1}); written to sketch."},
    new(){Name="serialprint",Description="اطبع",Arity=1,Output="Serial.println({arg1}); written to sketch."},
    new(){Name="compile",Description="ترجم السكتش",Arity=0,Mode="Compile",Output="Compiling..."},
    new(){Name="upload",Description="ارفع للوحة",Arity=0,Mode="Upload",Output="Uploading..."},
    new(){Name="set",Description="غيّر حالة منفذ",Arity=2,Mode="Pin",Output="",Pin=0}],
   Files=[]};
  var goals=new List<SimGoal>();
  foreach(var (name,title) in new[]{
    ("use IDLE","استورد مكتبة"),("pinmode 2 OUTPUT","اضبط المنفذ 2"),("digitalwrite 2 HIGH","أشعل LED"),
    ("delay 1000","أضف انتظارًا"),("serialbegin 9600","ابدأ الشاشة"),("serialprint READY","اطبع READY"),
    ("pinmode 4 OUTPUT","اضبط المنفذ 4"),("digitalwrite 4 HIGH","أشعل LED الثاني"),
    ("compile","ترجم السكتش"),("upload","ارفع للوحة")})
   goals.Add(new(){Title=title,Kind="CommandUsed",Expected=name,Points=10});
  goals.Add(new(){Title="جمع 100 نقطة",Kind="Points",Expected="100",Points=0});
  goals.Add(new(){Title="ترجمة ناجحة",Kind="Compiled",Points=0});
  goals.Add(new(){Title="رفع ناجح",Kind="Uploaded",Points=0});
  goals.Add(new(){Title="فلاغ لوحتك",Kind="Flag",Flag="FLAG1",Points=0});
  var a=new SimApp{Engine=CustomEngine.Key,Key="esp32-first-app",Name="أضيء LED على ESP32",
   Instructions="اكتب 10 أوامر صحيحة. كل أمر = 10 نقاط. عند 100 نقطة يصبح الأمر `flag` متاحًا على الشاشة التسلسلية ويكشف فلاغك الخاص.",
   Goals=goals};
  return new(){Environment=e,App=a,AssistantReference=SimulationAiReferences.For(CustomEngine.Key)};
 }
 static SimActivity Custom(){
  var e=new SimEnvironment{
   Engine=CustomEngine.Key,Key="custom-starter",Name="محاكاة مرنة · نموذج",Accent="amber",
   Hostname="lab",Username="student",StartPath="/",
   Welcome="محاكاة مرنة من تأليفك. اكتب help لعرض الأوامر المتاحة.",
   Commands=["scan","connect","dump","status"],
   Catalog=[
    new(){Name="scan",Description="فحص الشبكة",Arity=1,ArgPattern="^[0-9a-zA-Z._/-]{1,64}$",Output="Scanning {arg1}...\n22/tcp   open  ssh\n80/tcp   open  http\n443/tcp  open  https\n"},
    new(){Name="connect",Description="الاتصال بخدمة",Arity=1,Output="Connected to {arg1}.\nWelcome banner: RayatSecure-LAB\n"},
    new(){Name="dump",Description="استخراج محتوى",Arity=1,Output="Dumping {arg1}...\nNOTE: your flag is stored under the vault.\n"},
    new(){Name="status",Description="حالة الجلسة",Arity=0,Output="session: active\nnetwork: isolated\ncommands: tracked\n"}],
   Flags=[
    new(){Key="FLAG1",Title="الفلاغ الأول",Hint="RAYAT{32 hex}",FilePath="/.vault/flag1.txt"},
    new(){Key="FLAG2",Title="الفلاغ الثاني",Hint="RAYAT{32 hex}",FilePath="/.vault/flag2.txt"}],
   Files=[
    new(){Path="/README.txt",Content="1) help لعرض الأوامر.\n2) scan ثم connect.\n3) ابحث عن الفلاغين في /.vault وسلّمهما."},
    new(){Path="/.vault/flag1.txt",Content="{{FLAG1}}"},
    new(){Path="/.vault/flag2.txt",Content="{{FLAG2}}"}]};
  var a=new SimApp{Engine=CustomEngine.Key,Key="custom-first-app",Name="أول مهمة مرنة",
   Instructions="استخدم help، ثم scan 127.0.0.1، ثم ابحث عن الفلاغين في /.vault وسلّمهما.",
   Goals=[
    new(){Title="شغّل الفحص",Kind="CommandUsed",Expected="scan"},
    new(){Title="الفلاغ الأول",Kind="Flag",Flag="FLAG1"},
    new(){Title="الفلاغ الثاني",Kind="Flag",Flag="FLAG2"}]};
  return new(){Environment=e,App=a,AssistantReference=SimulationAiReferences.For(CustomEngine.Key)};
 }
 /// <summary>Starter programming simulation: one editor, submit-to-grade, real functional execution.</summary>
 static SimActivity Code(string language="cpp"){
  var isPython=language=="python";
  var starter=isPython
    ? "import sys\n\n\ndef main():\n    data = sys.stdin.read().strip().split()\n    if not data:\n        print(0)\n        return\n    # اكتُب حلّه هنا\n    print(0)\n\n\nmain()\n"
    : "#include <bits/stdc++.h>\nusing namespace std;\n\nint main(){\n    ios::sync_with_stdio(false);\n    cin.tie(nullptr);\n    string line;\n    // اكتُب حلّه هنا\n    cout << 0 << '\\n';\n    return 0;\n}\n";
  var reference=isPython
    ? "import sys\n\n\ndef main():\n    data = sys.stdin.read().strip().split()\n    if len(data) < 2:\n        print(0)\n        return\n    print(int(data[0]) + int(data[1]))\n\n\nmain()\n"
    : "#include <bits/stdc++.h>\nusing namespace std;\n\nint main(){\n    ios::sync_with_stdio(false);\n    cin.tie(nullptr);\n    int a = 0, b = 0;\n    cin >> a >> b;\n    cout << a + b << '\\n';\n    return 0;\n}\n";
  var e=new SimEnvironment{
   Engine=CodeSimulationEngine.Key,Key="code-starter",Name="برمجة · "+(isPython?"Python":"C++"),Accent="green",
   Hostname="lab",Username="student",StartPath="/",
   Welcome="اكتب البرنامج الكامل في المحرّر ثم اضغط «تحقق» أو «تسليم». يُقارَن كودك بالمحارف مع الحل النموذجي حسب نسبة النجاح المطلوبة.",
   Language=language,Reference=reference,
   Commands=[]};
  var a=new SimApp{Engine=CodeSimulationEngine.Key,Key="code-first-app",Name="أول حل برمجي",
   Code=starter,
   Instructions=isPython
     ? "اكتب برنامج Python يقرأ عددين صحيحين ويطبع مجموعهما باتباع الخطوات التالية:\n1. استورد الوحدة `import sys`\n2. عرّف الدالة `def main():`\n3. اقرأ المدخلات وقسّمها: `data = sys.stdin.read().strip().split()`\n4. تحقّق أن عدد العناصر لا يقل عن 2: `if len(data) < 2: print(0); return`\n5. اطبع مجموع العددين: `print(int(data[0]) + int(data[1]))`\n6. استدعِ الدالة `main()` في نهاية الملف"
     : "اكتب برنامج C++ يقرأ عددين صحيحين ويطبع مجموعهما باتباع الخطوات التالية:\n1. أضف الترويسة `#include <bits/stdc++.h>` والسطر `using namespace std;`\n2. داخل `int main()` أضف تسريع الإدخال/الإخراج `ios::sync_with_stdio(false);` و`cin.tie(nullptr);`\n3. عرّف متغيرين صحيحين: `int a = 0, b = 0;`\n4. اقرأ العددين من الإدخال القياسي: `cin >> a >> b;`\n5. اطبع مجموع العددين متبوعًا بسطر جديد: `cout << a + b << '\\n';`\n6. أنهِ البرنامج بالسطر `return 0;`",
   Goals=[
    new(){Title="تطابق الكود مع الحل النموذجي (مقارنة بالمحارف)",Kind="CodeMatches",Points=100,MinimumPercent=80}]};
  return new(){Environment=e,App=a,PassPercentage=80,AssistantReference=SimulationAiReferences.For(CodeSimulationEngine.Key,language)};
 }
 /// <summary>Public entry for the Code engine template with an explicit language.</summary>
 public static SimActivity CreateCode(string language="cpp")=>Code(language);
}
