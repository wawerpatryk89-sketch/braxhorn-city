# Pomiar zawartości APK bez Unity (MIASTO R1, 10.12.2026)

Czyta pliki scen prosto z APK w wydaniu GitHuba (zakresy bajtów, bez pobierania 1,7 GB): hierarchia obiektów każdej sceny,
trójkąty i obrys każdej siatki (ze scalaniem statycznym). Odpowiada na pytanie „co waży w tym kwadracie / w scenie głównej”.

Wymaga: `pip install UnityPy requests`, zalogowany `gh`. Katalog roboczy dowolny (pliki pomocnicze .json powstają obok).

    export BRAX_REPO_DIR=/ścieżka/do/repo BRAX_APK_ASSET=<id zasobu> BRAX_APK_ROZMIAR=<bajty>
    python3 lista.py                 # spis plików APK -> lista.json
    python3 flat.py 1                # scena nr 1 (kolejność scen: BuildSettings w globalgamemanagers) -> level1.obiekty.json
    python3 zapyt.py 1 2 30          # 30 najcięższych grup (2 poziomy nazw)
    python3 zapyt.py 1 vol 38.2,51.2,5.3,7.8,36.9,47.4   # co stoi w bryle x0,x1,y0,y1,z0,z1

Wynik dla APK 0a912b9: dok projektu `MIASTO-R1-APK-0a912b9-PRZYCZYNA-RYSOWANIA-10-12`.
