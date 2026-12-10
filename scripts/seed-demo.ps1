param([string]$BaseUrl='http://localhost:5080',[PSCredential]$Credential)
. "$PSScriptRoot\common.ps1"
try {
    Write-Host 'Optional demo content only. No student accounts are created.' -ForegroundColor Cyan
    if ($Credential) { $username = $Credential.UserName; $password = $Credential.GetNetworkCredential().Password }
    else { $username = Read-Host 'Owner username'; $password = Read-SecretText 'Owner password' }
    $loginBody = @{ username=$username; password=$password } | ConvertTo-Json
    $login = Invoke-RestMethod -Uri "$BaseUrl/api/auth/login" -Method Post -ContentType 'application/json; charset=utf-8' -Body ([Text.Encoding]::UTF8.GetBytes($loginBody))
    $password = $null
    $headers = @{ Authorization="Bearer $($login.accessToken)"; 'X-CyberLabs'='1' }
    function Call-Api([string]$Path,[string]$Method,$Body) {
        $params = @{ Uri="$BaseUrl/api$Path"; Method=$Method; Headers=$headers }
        if ($null -ne $Body) { $params.ContentType='application/json; charset=utf-8'; $params.Body=[Text.Encoding]::UTF8.GetBytes(($Body | ConvertTo-Json -Depth 20)) }
        return Invoke-RestMethod @params
    }
    $existing = @(Call-Api '/manage/labs' 'Get' $null)
    if (@($existing | Where-Object { $_.name -eq 'أساسيات الحماية الرقمية' }).Count -gt 0) { throw 'Example content already exists; nothing changed.' }
    function New-Question([string]$Text,[string]$Correct,[string]$Wrong) {
        return @{ id=[guid]::NewGuid().ToString(); text=$Text; type='SingleChoice'; weight=1; guidance='راجع محتوى الدرس قبل إعادة المحاولة.'; options=@(@{id=[guid]::NewGuid().ToString();text=$Correct;correct=$true},@{id=[guid]::NewGuid().ToString();text=$Wrong;correct=$false}) }
    }
    function Test-Settings { return @{minutes=10;count=2;attempts=3;cooldownMinutes=0;passPercentage=70;penalties=@(0,10,20)} }
    $read = @{id=[guid]::NewGuid().ToString();title='عادات رقمية آمنة';type='Explanation';points=30;content="الأمن السيبراني ممارسة يومية، وليس أداة واحدة.`n`nاستخدم كلمة مرور فريدة لكل حساب، واحفظها في مدير كلمات مرور موثوق. فعّل المصادقة متعددة العوامل عندما تتاح. حدّث نظام التشغيل والمتصفح، وتحقق من مصدر أي ملف قبل فتحه.`n`nلا تختبر نظامًا لا تملكه دون تصريح مكتوب. التدريبات هنا تعليمية داخل المنصة فقط."}
    $taskId=[guid]::NewGuid().ToString()
    $task = @{id=$taskId;title='فك ترميز رسالة';type='Task';points=30;content="تحدٍ تعليمي نصي: حوّل الرموز العشرية التالية إلى أحرف ASCII، ثم أرسل النص الناتج كعلم.`n`n67 89 66 69 82 123 108 101 97 114 110 125`n`nهذا ترميز وليس تشفيرًا. لا يحتاج هذا المثال إلى الاتصال بأي موقع أو نظام خارجي.";flagHash=''}
    $questions=@((New-Question 'أي خيار أفضل لحماية عدة حسابات؟' 'كلمات مرور فريدة لكل حساب' 'نفس كلمة المرور لجميع الحسابات'),(New-Question 'متى يجوز اختبار نظام أمني لا تملكه؟' 'بعد الحصول على تصريح واضح من المالك' 'إذا كان النظام متاحًا على الإنترنت'))
    $test=@{id=[guid]::NewGuid().ToString();title='تحقق من معرفتك';type='SectionTest';points=40;content='اختبر فهمك للمبادئ الأساسية.';test=(Test-Settings);questions=$questions}
    $lab = Call-Api '/manage/labs' 'Post' @{name='أساسيات الحماية الرقمية';description='ابدأ بعادات آمنة، ثم حل أول تحدٍ نصي واختبر معرفتك. مثال توضيحي قابل للتجربة.';kind='Mixed';totalPoints=100;minutes=25;revision=0;definition=@{modules=@(@{id=[guid]::NewGuid().ToString();name='خطوتك الأولى';points=100;sections=@($read,$task,$test)})}}
    $null = Call-Api "/manage/labs/$($lab.id)/sections/$taskId/flag" 'Post' @{flag='CYBER{learn}'}
    $null = Call-Api "/manage/labs/$($lab.id)/publish" 'Post' @{published=$true}
    $examQuestions=@((New-Question 'ما الذي يعنيه وجود HTTPS في عنوان الموقع؟' 'اتصال مشفر، لكنه لا يضمن موثوقية صاحب الموقع' 'أن كل محتوى الموقع مضمون وآمن'),(New-Question 'وصلك رابط يطلب كلمة مرورك بشكل عاجل. ما الخطوة الأفضل؟' 'فتح الخدمة من عنوانها المعروف والتحقق من الطلب' 'كتابة كلمة المرور فورًا في الرابط'))
    $exam=Call-Api '/manage/labs' 'Post' @{name='تمييز الروابط الآمنة';description='اختبار قصير في الاتصال المشفر والتعامل مع الرسائل المشبوهة.';kind='Exam';totalPoints=100;minutes=10;revision=0;definition=@{modules=@();finalTest=@{id=[guid]::NewGuid().ToString();title='اختبار الوعي الأمني';type='SectionTest';points=100;content='اختر إجابة واحدة لكل سؤال.';test=(Test-Settings);questions=$examQuestions}}}
    $null=Call-Api "/manage/labs/$($exam.id)/publish" 'Post' @{published=$true}
    $null=Call-Api '/manage/collections/Path' 'Post' @{name='الخطوات الأولى';description='أساسيات الحماية الرقمية والوعي بالمخاطر.';active=$true;labIds=@($lab.id,$exam.id)}
    $null=Call-Api '/manage/collections/Category' 'Post' @{name='الوعي الأمني';description='تدريبات تمهيدية.';active=$true;labIds=@($lab.id,$exam.id)}
    $null=Call-Api '/manage/achievements' 'Post' @{name='خطوتك الأولى';description='أكمل أول لاب في التعلّم العام.';rule='Labs';threshold=1;active=$true}
    Write-Host 'Two published labs, one path, one category and one achievement were created.' -ForegroundColor Green
} catch { Write-Host $_.Exception.Message -ForegroundColor Red; exit 1 }
