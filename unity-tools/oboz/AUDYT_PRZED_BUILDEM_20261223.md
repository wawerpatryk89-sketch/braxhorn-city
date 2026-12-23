# OBÓZ — globalny audyt przed buildem (zasada właściciela 2.12.2026)

Gałąź robocza `claude/oboz-premium-20261218`, 23.12.2026. Ostatni zbudowany SHA: `e8ec5395` (19.12, run 50492922543).
**Polecenie właściciela 23.12, 00:34:** „Działaj zrób tą rozgrywkę i puść bulid”; 00:35: „Jak padnie to napraw i ponów”.

## 1. Zmiany od ostatniego buildu
- **Przyjazd (19–21.12):** teren dojazdu z drogą i lasem, zawodnicy w autokarze, kierowca (Rocketbox, koszula BRAXHORN, czapka właściciela,
  mruganie, mowa), radio i klakson, torby w ręce i pod łóżkami. Klucz zapisu przyjazdu ma nowy przedrostek, więc film pokaże się jeszcze raz.
- **Po filmie:** ekran prowadzi gracza („ZBIÓRKA · IDŹ DO TRENERA” i znacznik z odległością). Wcześniej był tylko gwizdek co 14 s.
- **Nowy wygląd z Blendera:** 15 miejsc, siatki z wypalonym światłem (`Assets/Oboz/Premium`), shadery `ObozPremium`, `ObozOgien`, `ObozTablica`,
  malowana mapa gruntu, bejce domków i słupów, tablica wyników z drewna, prosta 100 m rozdzielona z pętlą, chodnik dookoła ronda.
- **Przejścia:** 172 nowe przeszkody w siatce przejść, 140 tras Ligi sprawdzonych, komplet.
- **Światło:** cienie .80, światło otoczenia 1.18, odbicie nieba .42 (białe niebo szarzyło drewno i różowiło czerwień).

## 2. Kompresja
- Tekstury z modeli GLB (surowe, bez mipmap): 53 sztuki → ASTC z mipmapami, 579 MB → 130 MB pamięci. Atlas liter i modele Menu pominięte celowo.
- Zastąpione bryły nie ciągną swoich tekstur do APK. Plansze tablicy 4096×2048 ASTC 4×4.
- Nowe kafle: JPG 256–1024 → ASTC 6×6 (kolor), 5×5 (normalne), mipmapy, bez Read/Write. Mapa gruntu ASTC 6×6.
- Paczki siatek: 72 MB w repo (gzip), siatki bez Read/Write.

## 3. Migotanie, rysowanie, rozgrywka
- Farba na bieżni ma przesunięcie głębi, tartan i podbudowę buduje kod gry z materiałem właściciela.
- Brzeg drogi schodzi pod łąkę (rząd czarnych kropek z daleka).
- Rzeczy małe i wnętrza znikają z odległości (34 / 62 / 85 m), środki budynków nie rzucają cienia słońca.
- Szacunek obciążenia: 1,3–1,7 mln trójkątów nowych brył w zasięgu, ok. 0,25–0,33 mln w kadrze. Nie mierzone na telefonie.
- Naprawione po zdjęciach z gry: chorągwie tyłem do widza, szpary w ścianach i nad drzwiami, plamy światła na podłogach, brak czerwonej
  nawierzchni bieżni, lustrzana plansza tablicy, wiszący napis „BIEŻNIA 100 M”.

## 4. Sprawdzone bez Unity
- `check_csharp_scopes.py`: 427 plików, 0 błędów. Testy źródeł: 773 + 2, bez błędów.

## 5. Sprawdzone w Unity 6000.0.58f2 (bez telefonu)
- Scena składa się bez błędów (runy 51227997786, 51244249622, 51267950437): 15 miejsc, 1208 siatek, trasy Ligi 140/140, plansza tablicy odwrócona poprawnie.
- Zdjęcia z gry w dzień obejrzane: brama, domki, łaźnia, kadra, bieżnia, tablica, oktagon, ringi, hala z zewnątrz, siłownia, stołówka z zewnątrz.
- Przyjazd w Play Mode przechodzi cały: jazda, wysiadanie, powitanie, torby w domkach, oddanie sterowania.

## 6. Niesprawdzone w chwili startu buildu
- Dzień 1 po dojściu do trenera (run 51296673595 w toku). Dwie wcześniejsze próby stały przez błąd samej próby, nie gry.
- Wieczór ze światłem lamp na ścieżkach, środki budynków po rozjaśnieniu, kreska na szwie nieba (run 51292922847 w toku).
- Telefon: płynność, pamięć i wygląd.

**Decyzja właściciela 23.12, 10:59:** „A możesz puścić samo APK. Chociaż niech se leci” — build przed końcem obu prób.
