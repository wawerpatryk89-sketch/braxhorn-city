# Miasto R1 • 21 grudnia 2026

## Projekt Blendera

Plik główny to `R1_Studio.blend` (Blender 4.3.2). Katalog `dev/source-assets/r1-blender` zawiera 10 zaszyfrowanych zestawów z 172 plikami, w tym 22 pliki Blendera. Zawartość czterech archiwów dzielnic jest już rozpakowana w tych zestawach. Poniższe polecenia uruchamia się z głównego katalogu repozytorium.

```bash
r1=unity-tools/claude/r1_20261221
python3 "$r1/archiwum.py"
```

Pierwsza kontrola porównuje części paczek z sumami SHA-256. Do odtworzenia oryginałów służy instalator projektu z OpenSSL i zmienną środowiskową `KLUCZ`. Wskaż nowy katalog poza repozytorium. Po rozpakowaniu skrypt sprawdza sumy każdego pliku.

```bash
python3 "$r1/archiwum.py" --odtworz "$HOME/R1-20261221"
```

Zachowaj względne ścieżki bibliotek obok `R1_Studio.blend`. Na komputerze z mniejszą ilością pamięci można wczytywać każdą z 13 kolekcji osobno. Kolekcja 11 zawiera lokalne zmiany. Kolekcję 12 z wariantami źródłowymi pozostaw ukrytą. Plik `Archiwum/R1_Miasto.blend` dokumentuje wcześniejszy układ. Materiały z katalogów `Warsztat` i `Proby` otwieraj oddzielnie.

## Co wczytuje generator Unity

Projekt `unity-city` używa Unity 6000.0.58f2. Instalator `install_sklep_modele.py` umieszcza dwa zestawy w `Assets/Source/Prywatne/Miasto`. Podstawowy zestaw `r1_remont` zawiera 873 obiekty. Zestaw `r1_studio` zawiera 3410 obiektów i 63 źródła światła. Część tekstur jest wspólna. Skrypty `eksport.py` i `eksport_studio.py` opisują sposób eksportu obu zestawów.

- `BraxBydgoszcz` i `BraxR1Remont` wczytują zmiany Rynku, Długiej, Zaułka, brzegów, osiedla, pawilonu 38B, piwnic, frontu SOR, pasażu i startu. Oryginalne grupy są zastępowane po odczytaniu kompletnego segmentu. Światła powierzchniowe Blendera mają w Unity odpowiedniki punktowe.
- `BraxSupermarket` wczytuje trzy kasy w hali osiedlowej. W przypadku braku danych zachowuje wcześniejsze stanowiska.
- `R1Komentarz` korzysta ze 187 nagrań głosu A. Modele i animacje personelu oraz żużlowców są dostępne w źródłach. Pełna obsada w grze wymaga osobnej integracji. Zachowano ustawienie `BraxBezAutILudzi.Wlaczone`.

## Kontrole

Do testów poza edytorem potrzebne są zależności Pythona z generatorów R1, Mono i mcs. Drugi test korzysta z obu zainstalowanych katalogów i tworzy własne dane do prób błędów.

```bash
bash "$r1/sprawdz.sh"
miasto=unity-city/Assets/Source/Prywatne/Miasto
bash "$r1/sprawdz_import.sh" "$miasto/r1_remont" "$miasto/r1_studio"
```

Testy obejmują geometrię, łączenie danych Bartodziejów i stadionu, start biegu, komentarz oraz odczyt segmentów na atrapach API Unity. W edytorze pozostaje kontrola oświetlenia, fizyki, drzwi, ruchu taśmy i widoczności w grze. Wykaz `Kontrola_184.csv` odnotowuje dwie puste siatki podwórek w scenie 23 dawnej kompilacji 239. Sam wykaz nie rozstrzyga, czy brakuje tam nawierzchni.
