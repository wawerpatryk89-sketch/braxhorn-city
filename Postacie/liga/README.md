# Zawodnicy ligi

Globalny katalog zawodników do lig głównych BRAXHORN CITY. Każdy rejon może korzystać z tej samej postaci przez jej identyfikator. Przynależność do ligi jest niezależna od miejsca występowania.

## Zawodnicy z Braxhorn Arena

Do tej kategorii należy cała obsada zawodników Braxhorn Arena. Przy przenoszeniu zachowujemy oryginalne modele, stroje, animacje i tryb walki każdego zawodnika. Warianty stroju przypisujemy do tego samego zawodnika. Źródłem jest [projekt Arena dla Unity 6](https://github.com/wawerpatryk89-sketch/braxhorn-arena/tree/codex/arena-unity6-migration-20261102/unity-arena). Ten wpis określa przeznaczenie obsady. Import plików do City pozostaje do wykonania.

## Nowi zawodnicy ligi

Po potwierdzeniu zawodnika dobierz do jego stylu normalne poruszanie się, spoczynek, gesty, sześć ataków (trzy ręką i trzy nogą), uniki, blok, reakcje na trafienie oraz ruchy do treningu i sparingu w klatce. Zawodnik uruchamia pozycję bojową przy pierwszym własnym ataku lub po otrzymanym trafieniu.

## Stan na 2.12.2026 — paczki przysłane przez właściciela, sprawdzone plik po pliku

Właściciel 2.12.2026: „Proszę te postacie od razu zapisać na GitHubie. Tam zawodnicy liga… tam gdzie powinno być w segregacji” oraz „pamiętaj, że jest liga męska i damska”. Akceptacja wizualna nowych paczek jeszcze nie zapadła („Dopiero ich zaakceptujemy”) — karty mają `owner_visual_acceptance: false`.

Sprawdzone w każdej paczce: model, szkielet (wszędzie 65 kości), tekstury (wszędzie 2048 px), lista animacji, rozmowa, mimika. Żadna paczka nie była testowana w Unity, a ruch nie był jeszcze oglądany — to następny krok (filmiki z małej sceny próbnej).

Duże pliki NIE są jeszcze w GitHub: sesja, która zapisywała karty, nie może wgrywać binariów do szkicu „Postacie”. Nazwy, rozmiary i sumy SHA-256 każdej paczki są w kartach (`archives`, `uploaded: false`).

### Liga męska

| Zawodnik | Animacje | Rozmowa | Mimika | Karta |
|---|---|---|---|---|
| Bokser | 60 (na modelu) | tak | tak | [bokser-f81d2d9b-20261202](bokser-f81d2d9b-20261202/) |
| Pitbull | 61 (na modelu) | tak | tak | [pitbull-756bbabc-20261202](pitbull-756bbabc-20261202/) |
| Goryl | 45 (na modelu) | tak | tak | [goryl-661c98d6-20261202](goryl-661c98d6-20261202/) |
| Bulldog | 40 (na modelu) | tak | tak | [bulldog-liga-20261202](bulldog-liga-20261202/) |

Z Braxhorn Arena: Krov, Miś, Danny, Azrak (oraz Brax — grywalny).

### Liga damska

| Zawodnik | Animacje | Rozmowa | Mimika | Karta |
|---|---|---|---|---|
| Wilczyca | 45 (na modelu) | tak | tak | [wilczyca-3021a61f-20261202](wilczyca-3021a61f-20261202/) |
| Lwica | 45 (na modelu) | tak | tak | [lwica-4f12ae60-20261202](lwica-4f12ae60-20261202/) |
| Gepardzica (Zawodniczka V2) | 4 (dane/źródła) | tak | tak | [zawodniczka-v2-20261202](zawodniczka-v2-20261202/) |
| Liga 16cbcd75 (próba) | 29 (dane/źródła) | BRAK | BRAK | [zawodniczka-16cbcd75-20261202](zawodniczka-16cbcd75-20261202/) |
| Dobermanka | 29 (dane NPZ) | tak | tak | [zawodniczka-3a1093f8-20261127](zawodniczka-3a1093f8-20261127/) |
| f55f1fe4 | 31 (dane NPZ) | BRAK | BRAK | [zawodniczka-f55f1fe4-20261127](zawodniczka-f55f1fe4-20261127/) |
| Rottweiler | 45 (na modelu) | tak | tak | [rottweiler-9383cfac-20261202](rottweiler-9383cfac-20261202/) |
| Pantera | 45 (na modelu) | tak | tak | [pantera-81cbf27e-20261202](pantera-81cbf27e-20261202/) |
| Pitbulka | 45 (na modelu, GLB) | tak | tak | [pitbulka-79145b1e-20261202](pitbulka-79145b1e-20261202/) |

Z Braxhorn Arena: Vexa, Nina (oraz Nyxa — grywalna).

Rottweiler i Pantera: liga ustalona 2.12.2026 po obejrzeniu modeli z paczek (oba kobiece), właściciel potwierdził. Rottweiler „on” to ochroniarz banku (`ochroniarz_banku_5cc1e1e1`, NPC w obsadzie globalnej).

Pitbulka (79145b1e) to osobna zawodniczka — do 2.12 była błędnie dopisana do karty Pitbulla jako „starszy prototyp”.

Każda karta ma pole `appearance` (wygląd z obejrzanego modelu) i, gdzie dotyczy, `same_character_as` (ten sam zawodnik w surowych modelach Tripo / starej szóstce obozu).

### Razem

13 nowych zawodników (4 męska, 9 damska) + 8 z Braxhorn Arena = 21 (19 rywali oraz Brax i Nyxa jako gracze). Do City fizycznie przeniesieni są dotąd tylko Brax i Nyxa (obóz); pozostała szóstka z Areny czeka na import.

### Do zrobienia

- Mimika dla ósemki z Braxhorn Arena (nie mają żadnej).
- Brax i Nyxa jako gracze: pływanie, auto, siadanie i pozostałe zwykłe czynności.
- Rozmowa i mimika: `zawodniczka-f55f1fe4`, `zawodniczka-16cbcd75`.
- Zawodniczka V2: na modelu są tylko 4 klipy, 41 ruchów leży jako osobne pliki źródłowe.
- Pantera, Lwica, Rottweiler, Pitbulka, mimika Bulldoga: dane w GLB — do przeniesienia do formatu importowanego przez Unity.
- Odrzucone / poza ligą: stary „Bulldog pakiet częściowy” (właściciel 2.12: „Bulldog jest zły, mam innego”) — nie zapisany. Ochroniarz bez animacji walki — karta w `Postacie/uslugi/ochrona/`, kategoria do potwierdzenia.
- Nie dotarły jeszcze z folderu właściciela „Nowe postacie” (17 plików): `BRAXHORN_CAMP_TR…NY.zip` (41,2 MB) i `LIGA_V7_BARKI_TEST.zip` (1,8 MB).

