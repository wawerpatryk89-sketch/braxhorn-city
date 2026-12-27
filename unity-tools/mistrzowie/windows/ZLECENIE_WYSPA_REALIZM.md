# Zlecenia dla wykonawcy wyspy (przekazane właścicielowi 27.12.2026)

Modeli konto 2 nie poprawia. Właściciel dostaje gotowe zlecenie i sam przekazuje je wykonawcy.

## 1. Przegląd wyspy pod realizm (27.12, 00:31) – etap 1, tylko ocena

Wykonawca dostaje arkusz 12 zdjęć z gry i ma oddać listę: numer zdjęcia i obiekt, co zdradza grę, jak to wygląda naprawdę, co zrobić, kto robi (MODEL czy GRA).
Do oceny: baobaby, akacje, palmy, drzewa dżungli, paprocie i krzaki, trawa, skały i góry, ziemia i drogi, plaża, dno morza i jezior, brzegi wody, wiaty, wieża, pomosty, bar, widok z góry i z daleka.
Wypalona trawa sawanny jest zaakceptowana, nie ruszać.
Etap 2 dopiero po akceptacji listy: jedna rzecz naraz, najpierw jeden baobab i jedna akacja jako próbka.

Zasady: nie zmieniać kształtu terenu, przebiegu dróg, położenia obiektów ani nazw plików; GLB, 1 jednostka = 1 metr, PBR (kolor, normalna OpenGL, chropowatość, AO), bez wypalonego światła i własnych shaderów; LOD0–LOD3 z tym samym kształtem i kolorem z daleka; osobne proste kolizje; tylko własne modele albo CC0, ze źródłem i licencją; paczka zaszyfrowana (`paczka_pc/zamknij.py`), gałąź `miasto-wyspa`; bez łączenia się z komputerem Shadow, bez buildów, bez skryptów do gry.

## 2. Sawanna, drzewa i wieża (27.12, 00:27) – do etapu 2

1. Baobab, 3 różne sztuki, od nowa: pień gruby i nierówny, z fałdami, u dołu szeroki, przechodzi w korzenie; gałęzie wychodzą z pnia płynnie, grube, krzywe, coraz cieńsze; korona rzadka, liście w kępkach na końcach gałęzi; kora ze zdjęcia, 4096, bez powtarzania.
2. Akacja parasolowata, 3 różne sztuki, od nowa: płaska, rzadka korona z kilku pięter, z prześwitami; drobne liście na gałązkach.
3. Liście: skany CC0, gałązki 0,6–1 m, matowa oliwkowa zieleń; osobne mapy: kolor, normalna, chropowatość, przezroczystość, prześwitywanie.
4. Każde drzewo w LOD0–LOD3.
5. Wieża widokowa: schody od ziemi na samą górę, stopnie 17–18 cm, bieg min. 1,2 m, podesty, poręcze, otwór w górnym pomoście; osobna prosta kolizja schodów (pochylnia) i podestów.
6. Najpierw jeden baobab i jedna akacja do sprawdzenia w grze.

## 3. Drzewa i krzewy dżungli (26.12, 23:5x)

Od nowa: skanowane liście CC0, atlas 4096, co najmniej 4 gatunki dżungli, karty gałązek 0,6–1 m, 4 LOD-y. Najpierw próbka `dz_sredni_1` i `krzew_1`.
Powód: obecne modele mają płaskie kanciaste liście, jedną teksturę 1024 i LOD2 z 4 trójkątów.

## Do zlecenia później

- Ranna zebra po ataku hien (rany na modelu); krew na trawie robi gra.
- Lwy (nie ma ich w paczce).
