# Dane gry poza APK — jeden mechanizm dla wszystkich rejonów

Decyzja właściciela z 10.12.2026: gra rośnie (fabuła, ludzie, auta), jakości nie tniemy. Android nie zainstaluje APK
większego niż 4 GiB, więc dane świata wychodzą z APK do plików danych obok.

Stan: napisane i sprawdzone poza Unity (pakowanie, wypakowanie, sumy). **Nie było jeszcze sprawdzone w Unity ani na
telefonie.**

## Jak to działa

- Build tnie paczki bazy (`*.bundle`) na pliki danych poniżej 1,9 GB: `BraxContentBuild/dane/braxhorn-<strefa>-dane-<8 znaków bazy>-<i>z<n>.zip`
  (zwykłe ZIP-y bez kompresji) i zapisuje spis `spis.json`. Ten sam spis jedzie w APK jako `Resources/BraxContentDane.json`.
- Katalog scen zostaje w APK. Paczka większa niż jeden plik danych zostaje w APK (ostrzeżenie w logu).
- Gra przy starcie (`BraxContent.Initialize`) sprawdza, czy wszystkie paczki ze spisu są w `<folder gry>/BraxContent/dane-<baza>`.
  Jeśli nie, pokazuje ekran DANE GRY: przycisk WYBIERZ PLIK DANYCH (systemowy wybór pliku, ten sam co przy aktualizacjach),
  pasek postępu, kontrola rozmiaru i SHA-256 każdej paczki. Pliki wrzucone ręcznie do `.../BraxContent/inbox` bierze sama.
- APK bez spisu działa jak dotąd (wszystko w środku). Błąd przy cięciu w buildzie = wszystko idzie do APK jak dotąd.

## Pliki mechanizmu (wspólne, bez nazwy rejonu w środku)

- `unity-city/Assets/Updates/BraxContentDanePaczka.cs` — spis, podział, pakowanie, wypakowanie (bez Unity).
- `unity-city/Assets/Updates/BraxContentDane.cs` — ekran i wczytywanie w grze.
- `unity-city/Assets/Editor/Updates/BraxContentDaneBuild.cs` — strona buildu.
- `unity-city/Assets/Updates/BraxContent.cs`, `unity-city/Assets/Editor/Updates/BraxContentBuild.cs` — po dwa miejsca podpięcia.
- `unity-tools/updates/dane_poza_apk.py` — kontrola dostawy (`sprawdz`) i opis wydania (`opis`).
- `unity-tools/updates/test_dane_poza_apk.py`, `unity-tools/updates/dane_proba/` — testy (próba poza Unity wymaga `dotnet`).

## Co robi rejon

1. Przed `BraxContentBuild.Baseline(strefa, sceny)` ustawia `BraxContentDaneBuild.PozaApk = true;`.
2. W swoim workflow po kroku Unity: `python3 unity-tools/updates/dane_poza_apk.py sprawdz <projekt>/BraxContentBuild/dane`,
   potem dostawa plików `*.zip` i `spis.json` razem z APK (artefakt, wydanie).

Zmiana w mechanizmie dotyczy wszystkich rejonów naraz i musi przejść testy każdego z nich.
