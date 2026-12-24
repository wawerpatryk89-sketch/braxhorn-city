# Próba: Galeria Główna w URP (Android)

Osobna aplikacja „Galeria URP” (`com.braxhorn.galeriaurp`). Gry nie zmienia. Właściciel, 24.12.2026: „całą galerię puścić na URP, na Android”,
„jakieś postacie”, „mojego Braxa z gry”, „sterowaniem przeniósł z Miasta Mistrzów”.

**Budowa rusza tylko od zmiany pliku `START.txt` i tylko po „tak” właściciela.** Zwykłe poprawki wysyłamy bez tego pliku i z `[skip ci]`.

1. `miasto/` – w odtworzonym (tylko do odczytu) mieście 4fee90c składa samą galerię V2 (kod 1e1cc61), Braxa ze sterowaniem z gry i 10 pracowników.
2. `zloz.py zbierz` – przenosi to do małego projektu, razem ze skryptami gry; zapis zaszyfrowany w wydaniu `galeria-urp-proba`.
3. `projekt/` – shadery, światło i ustawienia URP 17 (Forward+, GPU Resident Drawer, SSAO, sondy odbić, ACES), Vulkan; budowa APK.

Poprawka tylko w `projekt/` nie składa galerii od nowa. Sprawdzenie: `python3 -m unittest test_proba_urp`.

Jeszcze niesprawdzone, bo wymaga Unity i telefonu: wygląd, klatki na moto g86 i Edge 60 Pro, zużycie pamięci.
