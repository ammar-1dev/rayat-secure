@echo off
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\prepare-cloud.ps1" -Provider Supabase
set "RESULT=%ERRORLEVEL%"
pause
exit /b %RESULT%
