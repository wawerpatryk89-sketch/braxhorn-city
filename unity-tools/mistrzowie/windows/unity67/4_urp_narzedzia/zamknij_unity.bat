@echo off
rem Zamyka zawieszone Unity (tylko edytor, nie Unity Hub).
taskkill /F /IM Unity.exe
timeout /t 3 >nul
