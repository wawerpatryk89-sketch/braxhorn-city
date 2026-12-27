@echo off
setlocal
cd /d "%~dp0" || exit /b 1
if exist "02_Sterowanie.blend" (
  echo Plik 02_Sterowanie.blend juz istnieje. Nie zmieniono go.
  pause
  exit /b 1
)
if not exist "02_Sterowanie.blend.001" goto error
if not exist "02_Sterowanie.blend.002" goto error
if exist "02_Sterowanie.blend.tmp" goto error
copy /b /-y "02_Sterowanie.blend.001"+"02_Sterowanie.blend.002" "02_Sterowanie.blend.tmp" >nul || goto error
powershell.exe -NoProfile -NonInteractive -Command "if ((Get-FileHash -LiteralPath '02_Sterowanie.blend.tmp' -Algorithm SHA256).Hash -ne '56fec974bed799005296230e86b405cf0b434c15a3f89bab492c5d472056600b') { exit 1 }" || goto error
ren "02_Sterowanie.blend.tmp" "02_Sterowanie.blend" || goto error
echo Gotowe. Suma SHA-256 zgodna. Otworz 02_Sterowanie.blend w Blenderze.
pause
exit /b 0
:error
echo Nie mozna scalic pliku. Sprawdz obie czesci, uprawnienia i wolne miejsce.
pause
exit /b 1
