# Ruchy postaci (narzędzie)

Jedno miejsce ze wszystkimi ruchami postaci: podgląd na każdej postaci, dobieranie, dokładanie i zapis do gry
(Windows `.bytes`, Unity `FBX`).

## Jak otworzyć

W folderze `narzedzie` uruchom `python -m http.server 8080` i wejdź na `http://localhost:8080`.
Na telefonie i komputerze działa tak samo.

## Co tu jest

- `narzedzie/`: gotowe narzędzie. `p/` postacie, `k/` ruchy, `z/` zwierzęta, `dane.json` spis.
- `budowa/`: skrypty, które robią z nagrań ruchy i składają narzędzie (`buduj.sh`). Ścieżki są z maszyny, na której
  to powstało, więc na innym komputerze trzeba je zmienić.
- `budowa/sprawdzanie/`: skrypty do oglądania ruchów klatka po klatce i do pomiarów.

## Czego tu nie ma

- **Ruchów Rokoko** (ponad 350 sztuk). To repozytorium jest publiczne, a licencja Rokoko pozwala używać ich w grze, ale nie
  rozdawać dalej. Tutaj jest więc wersja bez nich: 1908 ruchów. Pełna wersja ma 2269. Z pobraną paczką
  pełną wersję składa `buduj.sh`, a wersję bez Rokoko `BEZ_RK=1 buduj.sh`.
- **Modeli znajomych.** Najnowsze są zaszyfrowane, starszych nie używamy. Wgrywa się je w narzędziu z pliku FBX.

## Jak pilnowane są deformacje

- `gra.js`, `G.prostuj`: wiele plików ma stopę zapisaną pod stałym kątem i but się wygina. Kąt jest mierzony w chwilach,
  gdy stopa stoi, i usuwany z całego ruchu.
- `gra.js`, `G.podeszwa` i `G.plasko`: stojąca stopa leży na podłodze całą podeszwą, także u postaci, które w pozie
  spoczynkowej mają palce w dół. Pomiar: `budowa/bramka_stop.js`.
- `gra.js`, `G.dopnij`: stopa podporowa stoi w miejscu.
- `gra.js`, `G.odsun`: ręka nie wchodzi w tułów ani w udo. Kształt ciała jest liczony z siatki danej postaci, a strona,
  na którą odsuwa się rękę, z nagrania.
- `gra.js`, `G.resztka`: pomiar, ile ręki zostało w ciele. Narzędzie samo ostrzega przy takim ruchu.

- `gra.js`, `G.pion`: ciało leży i stoi na podłodze, nic nie wisi i nie wchodzi pod ziemię. Liczone na siatce postaci.
- `gra.js`, `G.rownowaga`: kto stoi bez oparcia, ma środek ciężkości nad stopami. Pomiar: `budowa/sprawdzanie/balans.js`.

## Mimika

- `twarz.js`: mruganie, mowa, śmiech, płacz z łzami, złość, ból i inne miny na modelach, które nie mają kości ani
  kształtów twarzy. Punkty twarzy gotowych postaci są w `twarze.json`.
- `punkty.js` i `punkty68.json`: same znajdują twarz nowej postaci (sieć z face-api.js, licencja MIT). Można je
  poprawić ręcznie w narzędziu.
- Zapis do gry nie zawiera jeszcze mimiki. Działa w narzędziu.

## Opisy

- `budowa/prop.js`, część OPIS: które nagrania nie mogą stać pod daną nazwą, bo pokazują co innego. Grupy takich samych
  ruchów są w `budowa/grupy.json`, polskie nazwy w `budowa/nazwy.py`.
- `rekwizyty.js`: proste przedmioty do podglądu (kubek, telefon, gitara, sztanga). Do gry się nie zapisują.

Pomiar pełnej wersji: 93 postacie razy 154 ruchy codzienne, czyli 14 322 pary. W 24 parach ręka na pojedyncze klatki
wchodzi w ciało głębiej niż 5% wysokości bioder. Chód: stopa podporowa mediana 0,5 cm/s, 95% poniżej 4,3 cm/s.

Walki nie są ruszane.
