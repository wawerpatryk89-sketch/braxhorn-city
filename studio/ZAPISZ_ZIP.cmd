@echo off
setlocal
cd /d "%~dp0"
chcp 65001 >nul
set "akcja=oddaj"
if exist "glosy.csv" set "akcja=zwroc"
where py >nul 2>nul
if errorlevel 1 (
  python studio.py %akcja%
) else (
  py -3 studio.py %akcja%
)
if errorlevel 1 (pause & exit /b 1)
echo Paczka zapisana lokalnie. Nigdzie jej nie wyslano.
pause
