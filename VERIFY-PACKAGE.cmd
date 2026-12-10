@echo off
setlocal
powershell.exe -NoLogo -NoProfile -File "%~dp0scripts\verify-release.ps1" %*
set "RC=%ERRORLEVEL%"
if not "%RC%"=="0" pause
exit /b %RC%
