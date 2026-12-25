# Próba: Galeria Główna w URP (Android)

Osobna aplikacja „Galeria URP” (`com.braxhorn.galeriaurp`). Gry nie zmienia. Właściciel, 24.12.2026: „całą galerię puścić na URP, na Android”,
„jakieś postacie”, „mojego Braxa z gry”, „sterowaniem przeniósł z Miasta Mistrzów”.

**Budowa rusza tylko od zmiany pliku `START.txt` i tylko po „tak” właściciela.** Zwykłe poprawki wysyłamy bez tego pliku i z `[skip ci]`.

1. `miasto/` – w odtworzonym (tylko do odczytu) mieście 4fee90c składa samą galerię V2 (kod 1e1cc61), Braxa ze sterowaniem z gry i 10 pracowników.
2. `zloz.py zbierz` – przenosi to do małego projektu, razem ze skryptami gry; zapis zaszyfrowany w wydaniu `galeria-urp-proba`.
3. `projekt/` – shadery, światło i ustawienia URP 17 (Forward+, GPU Resident Drawer, SSAO, sondy odbić, ACES), Vulkan; budowa APK.

Poprawka tylko w `projekt/` nie składa galerii od nowa. Sprawdzenie: `python3 -m unittest test_proba_urp`.

Jeszcze niesprawdzone, bo wymaga Unity i telefonu: wygląd, klatki na moto g86 i Edge 60 Pro, zużycie pamięci.

## Próba 2 (24.12.2026, po zdjęciach właściciela z Samsunga)

- Sufity LED: atrium i pasaże mają panoramę Drogi Mlecznej, która płynie 75 cm/s (`g1_sufit_galaktyka.jpg`, dawny plik z nowym obrazem), kino ma słońce i planety krążące po orbitach. Podgląd bez Unity: `podglad/sufit.py` (ten sam kod co w shaderze).
- Kolory: Neutral zamiast ACES, bez podbitego kontrastu i nasycenia; więcej światła rozproszonego we wnętrzu i na Braxie.
- Kino: repertuar, plakaty, filmy i reklamy właściciela (`zloz.py kino`, te same zaszyfrowane paczki co w grze).
- Lżej dla telefonu, według dokumentacji Unity 6: SSAO „After Opaque" ze źródłem „Depth" (scena nie rysuje się drugi raz), „Small-Mesh Screen-Percentage", rzeczy stojące całe w cieniu budynku nie idą do mapy cieni.
- Światło wnętrza: dach, stropy i ściany rzucają teraz cień (wcześniej słońce świeciło przez dach na sklepy), lampy ×2,2, białe światło odbite. Dobrane na podglądzie z danych APK.
- Budowa staje, jeśli w APK nie ma panoramy. APK nr 4 jej nie miało (nowa właściwość shadera wyszła pusta), dlatego panorama leży w starym pliku `g1_sufit_galaktyka.jpg`.

## Próba 3 (25.12.2026, zdjęcia wzorów właściciela i licznik z moto g86: 9 kl./s w próbie 1)

- Sufity w stylu jego zdjęć: mocno niebieska Droga Mleczna na czerni (własny obraz), dwie warstwy płyną 2–3,6 m/s, duże gwiazdy z promieniami, spadające gwiazdy, w atrium co 30 s przelatuje planeta. Kino: planety większe i około trzy razy szybsze, kometa z ogonem.
- Policzone z danych próby 1: patrząc w sufit na piętrze telefon rysował 0,6 mln trójkątów w kadrze i do 19 mln w cieniach (36 tys. drobnych rzeczy). Od próby 2 cień rzuca bryła budynku (1,9 mln), a rzeczy w jej cieniu nie.
- NISKA: GPU Occlusion Culling i rozdzielczość sceny 0,6–0,8 dobierana do klatek. ŚREDNIA i WYSOKA bez tego, do porównania.
