@echo off
chcp 65001 >nul
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\recovery-center.ps1"
set "RESULT=%ERRORLEVEL%"
echo.
pause
exit /b %RESULT%
