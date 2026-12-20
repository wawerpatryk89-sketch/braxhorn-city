# Transport Miasta Mistrzów

Pierwsza budowa z tymi zmianami wymaga wygenerowania świata od fundamentu. Dawny zapis nie zawiera otworu wejściowego M6 ani pojazdów na trasach. Tryb „tylko APK” korzysta z poprzednio zapisanej sceny.

## Co trafia do sceny

- Jeden skład metra 101/102 pokonuje trasę Plaża / Promenada, Galeria Wschodnia, Dworzec, Sport Zachód, Areny / Hotele, Centrum i wraca. Postoje M1 wypadają po 4 min 48 s i 14 min 52 s symulacji. Każdy trwa 20 sekund. Nie ma oddzielnego składu na M1.
- Bilet kosztuje 4 zł w portfelu gry i działa przez 20 minut od zakupu. Bramka sprawdza go tylko przy wejściu. Wyjście pozostaje dostępne po wygaśnięciu. Obie taśmy schodów na każdej stacji przewożą gracza w górę.
- Volt 34 ma pięć członów i dziesięć przystanków na pętli. Przy 16 zespołach autobusowych są po dwie wiaty, w tym U13–U16 przy Nadmorskiej. Na dworcu D2 doszły oznaczenia dwóch peronów i ośmiu stanowisk.
- Oś X400 nosi nazwę Aleja Wolności. Występuje na tablicach ulicznych i przy TR02, U09 i U10. Wstawienie wiat nie zmienia tras autobusów.

## Weryfikacja

Generator infrastruktury eksportuje obie osie torów przez `transport_mm.py`. Edytor odczytuje je w jednostkach świata. Warianty w `Assets/Mistrzowie/Transport/Dane` muszą być zgodne z wynikiem eksportu. Zmiana układu wymaga ich ponownego wygenerowania. Skala K jest już w pozycjach stacji i torów. Pojazdy i wiaty skalowane są tylko w edytorze.

Testy źródłowe z katalogu `unity-tools/mistrzowie` obejmują rozkład, oba kierunki na M1, kompletność geometrii i tekstur, połączenia tuneli oraz zapowiedzi.

```sh
python3 -m unittest test_transport_mm_20261220 test_metro_five_stations test_metro_network_links test_metro_regressions test_wiaty_z_osiedla_20261207
```

W Unity i na urządzeniu pozostają do sprawdzenia wejście z promenady, odmowa bez biletu, zakup, przejście i wyjście, przenoszenie pasażera w zakrętach, zatrzymanie zamykania drzwi na przeszkodzie, zgodność ruchu poręczy, głośność i wydajność podczas doczytywania stacji. Kontrola źródeł i symulacja rozkładu nie stanowią odbioru Androida.

## Autorzy i materiały

Wagony bazują na [Metro Train 3D – Free 3D](https://sketchfab.com/3d-models/metro-train-3d-free-3d-c6bfec7c75b147909a39de96045495c5) autorstwa [kane_sk06](https://sketchfab.com/kanesk06), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Adaptacja BRAXHORN obejmuje czoło 101, poszycie, materiały, dach, odbieraki, lusterka, wnętrza, drzwi, stopnie, przegub, oznaczenia i ruch. Zachowaj informację o autorze, licencji i zmianach przy dalszej dystrybucji.

Efekty dźwiękowe powstały w syntezie. Zapowiedzi wykorzystują syntetyczny głos [Piper pl_PL-gosia-medium](https://huggingface.co/rhasspy/piper-voices/tree/main/pl/pl_PL/gosia/medium). Oryginalne modele bramek oraz materiały miejskie zachowują istniejące oznaczenia w projekcie.
