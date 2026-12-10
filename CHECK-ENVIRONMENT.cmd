@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\check-environment.ps1"
if errorlevel 1 pause
