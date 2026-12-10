@echo off
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\restore-cloud.ps1" -VerifyOnly
set "RESULT=%ERRORLEVEL%"
pause
exit /b %RESULT%
