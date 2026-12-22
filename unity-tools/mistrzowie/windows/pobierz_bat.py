#!/usr/bin/env python3
"""POBIERZ_GRE.bat dla części gry w katalogu: pobiera (z wznawianiem), sprawdza rozmiar, skleja, rozpakowuje, robi skrót i włącza grę."""
import sys
from pathlib import Path

NAZWA = 'BRAXHORN Miasto Mistrzow'
EXE = 'Miasto Mistrzow.exe'


def bat(czesci, repo, tag):
    """czesci: [(nazwa, bajty)]"""
    mb = sum(b for _, b in czesci) // 1_000_000
    l = ['@echo off', 'setlocal', 'title BRAXHORN Miasto Mistrzow - pobieranie', f'set "BAZA=https://github.com/{repo}/releases/download/{tag}"',
         'set "CEL=%USERPROFILE%\\BRAXHORN"', 'if not exist "%CEL%" mkdir "%CEL%"', 'cd /d "%CEL%" || goto blad',
         f'echo Pobieram gre: {len(czesci)} plikow, razem {mb} MB. Nie zamykaj tego okna.']
    for i, (n, b) in enumerate(czesci, 1):
        l += [f'echo Plik {i} z {len(czesci)}', f'call :rozmiar {n}', f'if "%R%"=="{b}" goto mam{i}',
              f'curl.exe -L --fail --retry 20 --retry-delay 5 -C - -o {n} "%BAZA%/{n}"', f'call :rozmiar {n}', f'if not "%R%"=="{b}" goto blad', f':mam{i}']
    l += ['echo Rozpakowuje...', 'copy /b ' + '+'.join(n for n, _ in czesci) + ' gra.tar.gz >nul || goto blad', 'tar.exe -xzf gra.tar.gz || goto blad',
          'del gra.tar.gz'] + [f'del {n}' for n, _ in czesci]
    l += ['powershell -NoProfile -Command "$s=(New-Object -ComObject WScript.Shell).CreateShortcut([Environment]::GetFolderPath(\'Desktop\')+\'\\Miasto Mistrzow.lnk\');'
          f"$s.TargetPath='%CEL%\\{NAZWA}\\{EXE}';$s.WorkingDirectory='%CEL%\\{NAZWA}';$s.Save()\"",
          f'start "" "%CEL%\\{NAZWA}\\{EXE}"', 'echo Gotowe. Skrot do gry jest na pulpicie.', 'timeout /t 8 >nul', 'exit /b 0',
          ':rozmiar', 'set "R="', 'if exist %1 for %%F in (%1) do set "R=%%~zF"', 'exit /b 0',
          ':blad', 'echo Cos poszlo nie tak. Uruchom ten plik jeszcze raz - pobieranie ruszy od miejsca, w ktorym stanelo.', 'pause', 'exit /b 1']
    return '\r\n'.join(l) + '\r\n'


if __name__ == '__main__':
    kat = Path(sys.argv[1])
    cz = [(p.name, p.stat().st_size) for p in sorted(kat.glob('gra.part*'))]
    assert cz, 'brak części gry'
    (kat / 'POBIERZ_GRE.bat').write_bytes(bat(cz, *sys.argv[2:4]).encode('ascii'))
    print('BRAX_WINDOWS_BAT', len(cz), 'części')
