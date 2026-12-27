# BRAXHORN CITY · 7 motocykli z dźwiękiem

**[Pobierz odtwarzacz z oboma filmami w jednym ZIP-ie · 11,9 MB](https://raw.githubusercontent.com/wawerpatryk89-sketch/braxhorn-city/refs/heads/codex/motocykle-windows-20261227/Handoff/Motocykle_Windows/TELEFON/Braxhorn7.zip)**

Rozpakuj cały ZIP i otwórz `index.html` w przeglądarce. Wybierz **Jazda** lub **Silniki**, a następnie nazwę motocykla. Jeśli masz już lokalną kopię folderu `TELEFON`, otwórz od razu plik `index.html` z tego folderu. Odtwarzacz korzysta z dwóch filmów obok pliku HTML. Działa offline, bez klucza, konta i serwera.

| Film | Czas | Rozdzielczość | Pobierz |
|---|---|---|---|
| Jazda siedmiu motocykli | 23 s | 1280 × 720 | [Jazda.mp4](https://raw.githubusercontent.com/wawerpatryk89-sketch/braxhorn-city/refs/heads/codex/motocykle-windows-20261227/Handoff/Motocykle_Windows/TELEFON/Jazda.mp4) |
| Rozruch, praca silników, przegazowanie i spaliny | 1 min 57 s | 896 × 504 | [Motory.mp4](https://raw.githubusercontent.com/wawerpatryk89-sketch/braxhorn-city/refs/heads/codex/motocykle-windows-20261227/Handoff/Motocykle_Windows/TELEFON/Motory.mp4) |
| Jazda w wersji QuickTime | 23 s | 960 × 540 | [Braxhorn7.mov](https://raw.githubusercontent.com/wawerpatryk89-sketch/braxhorn-city/refs/heads/codex/motocykle-windows-20261227/Handoff/Motocykle_Windows/TELEFON/Braxhorn7.mov) |

Każdy film możesz otworzyć bezpośrednio w odtwarzaczu wideo. Wszystkie mają obraz H.264 i dźwięk AAC. MOV jest dostępny oddzielnie. [Sumy SHA-256](SHA256.txt) pozwalają sprawdzić pobrane pliki. [Licencja Barlow](Barlow-OFL.txt) dotyczy kroju pisma w odtwarzaczu.

## Dla Claude Code

Do obejrzenia obu filmów wystarczy powyższy ZIP. W nowym katalogu można go pobrać i sprawdzić w ten sposób.

```bash
curl -fL 'https://raw.githubusercontent.com/wawerpatryk89-sketch/braxhorn-city/refs/heads/codex/motocykle-windows-20261227/Handoff/Motocykle_Windows/TELEFON/Braxhorn7.zip' -o Braxhorn7.zip
unzip -q Braxhorn7.zip -d Braxhorn7
cd Braxhorn7
sha256sum -c SHA256.txt
```

To animacje 3D. [Źródła siedmiu motocykli, przejazd UHD i instrukcja próby w Unity 6 na Windows](../README.md) są w katalogu nadrzędnym. Test w Unity i integracja z miastem pozostają osobnymi zadaniami.
