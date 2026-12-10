@echo off
chcp 65001 >nul
cd /d "%~dp0"
echo.
echo RayatSecure / CyberLabs 0.8 - Content Studio
echo تحديث تثبيت 0.7 العامل إلى طبقة المحتوى 0.8.
echo استخرج هذه الحزمة في مجلد منفصل تمامًا عن التثبيت القائم، وأوقف السيرفر أولًا.
echo.
powershell -NoProfile -ExecutionPolicy Bypass -Command "$path=Read-Host 'EXISTING CyberLabs 0.7 folder'; & '.\scripts\update-07.ps1' -ExistingRoot $path"
set "RESULT=%ERRORLEVEL%"
echo.
echo المحدّث الموثّق يتحقق من بصمات MANIFEST.sha256 ويحفظ appsettings.Local.json و.local والمخزن والأرشيفات.
echo النسخة 0.8 لا تضيف ترحيل قاعدة بيانات؛ أمر --migrate يبقى آمنًا بلا تغيير على المخطط.
echo بعد الانتهاء: شغّل التثبيت القائم وحدّث المتصفح، ثم افتح /studio.
echo.
pause
exit /b %RESULT%
