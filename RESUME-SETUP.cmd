@echo off
cd /d "%~dp0"
if not exist "%~dp0runtime\CyberLabs.Api.dll" (
  echo Copy this add-on into the existing CyberLabs folder beside START-LOCAL.cmd.
  pause
  exit /b 1
)
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\setup-new.ps1" -ResumeOnly
echo.
pause
