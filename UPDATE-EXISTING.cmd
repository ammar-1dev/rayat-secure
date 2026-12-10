@echo off
chcp 65001 >nul
cd /d "%~dp0"
echo This updates an EXISTING installation, not a new database.
echo Enter the existing project folder at the PowerShell prompt.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\apply-update.ps1"
pause
