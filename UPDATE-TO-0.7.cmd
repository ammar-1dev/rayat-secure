@echo off
chcp 65001 >nul
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -Command "$path=Read-Host 'EXISTING CyberLabs 0.6/0.6.1 folder'; & '.\scripts\update-07.ps1' -ExistingRoot $path"
set "RESULT=%ERRORLEVEL%"
echo.
pause
exit /b %RESULT%
