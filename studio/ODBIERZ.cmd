@echo off
setlocal
cd /d "%~dp0"
chcp 65001 >nul
set "zip=%~f1"
if not defined zip set "zip=%~dp0Dla_Claude.zip"
where py >nul 2>nul
if errorlevel 1 (
  python studio.py odbierz "%zip%"
) else (
  py -3 studio.py odbierz "%zip%"
)
if errorlevel 1 (pause & exit /b 1)
echo Otworz Odsluch_sceny.cmd, jesli masz juz czasy w scena.csv.
pause
