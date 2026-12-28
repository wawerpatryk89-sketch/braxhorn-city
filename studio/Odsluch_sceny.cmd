@echo off
setlocal
cd /d "%~dp0"
where py >nul 2>nul
if errorlevel 1 (
  python scena.py
) else (
  py -3 scena.py
)
if errorlevel 1 (
  pause
  exit /b 1
)
start "" "Scena\rozmowa.wav"
