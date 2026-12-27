# Daizen K27 Trail · Komis 04 · Miasto Mistrzów · Windows

2684 cm³ • 129 KM • 295 Nm • R4 TD • 4×4. Parametry fabularne. Pakiet dla Claude’a do zadań 263, 264 i 249.

## Pobieranie na komputerze właściciela

W PowerShell przejdź do katalogu [paczka_pc](../unity-tools/mistrzowie/windows/paczka_pc) w lokalnym projekcie gry z kluczem właściciela klucz.xml. Nie publikuj klucza.

```powershell
.\pobierz_paczke.ps1 -Galaz miasto-daizen -Nazwa daizen
```

Skrypt pobiera [spis](./daizen.json) i części archiwum, weryfikuje sumy i rozpakowuje zawartość w paczki/daizen/Daizen_K27_Trail. Bez klucza można przeczytać tę instrukcję i spis. W publicznym repozytorium znajdują się wyłącznie zaszyfrowane zasoby.

## Integracja

- Otwórz Zrodlo~/Daizen_K27_Trail.blend w Blenderze 4.3.2 lub zgodnym. Spacja uruchamia pokaz z dźwiękiem.
- Model/Daizen_K27_Trail.glb ma 503 940 trójkątów. Wczytaj model z osadzonymi materiałami. Węzeł nadrzędny konwertuje z osi Z w górę do Y w górę. Jednostką jest metr. W Blenderze przód to −X.
- Parametry.json zawiera dane auta, kąty zawiasów i listę dźwięków. W grze wyłącz samoczynne odtwarzanie klipu K27_Pokaz_24fps. Powiąż Steer ze skrętem, Wheel z obrotem wokół lokalnej Y, Door z drzwiami i Bonnet z maską. Tylne drzwi z zapasem otwierają się w bok wokół Z o 93°. Pojedynczy emiter spalin to Exhaust_L. Dodaj cząstki wydechu w kierunku lokalnej +X w układzie modelu.
- W Dzwiek są rozruch, trzy pętle silnika do mieszania według obrotów, pełna próbka i sześć efektów otwierania i zamykania. Zastosuj płynne przejścia.
- Przed użyciem w ruchu opracuj LOD, fizykę, kolizje, światła i materiały URP. Zweryfikuj jazdę, kamerę wnętrza, szyby, drzwi, bagażnik, wsiadanie, silnik i dym w Unity na Windows.

Walidacja glTF wykazała 0 błędów i 0 ostrzeżeń. Porównano osiem kanałów animacji z Blenderem w jedenastu klatkach. Integracja z grą i test jazdy pozostają do wykonania.
