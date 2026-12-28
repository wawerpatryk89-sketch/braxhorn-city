@echo off
setlocal
cd /d "%~dp0"
chcp 65001 >nul
where py >nul 2>nul
if errorlevel 1 (
  python studio.py start
) else (
  py -3 studio.py start
)
if errorlevel 1 (pause & exit /b 1)
if exist Odsluch.html start "" "Odsluch.html"
if not exist Odsluch.html start "" notepad.exe "teksty.csv"
pause
