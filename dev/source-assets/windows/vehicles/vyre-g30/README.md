# VYRE G30 R3 · Braxhorn City · PC

Zaakceptowana wersja z płaską deską, analogowymi zegarami, silnikiem V6 i nagłośnieniem. Obie sceny zapisano w Blenderze 4.3.2. Dźwięki są w nich osadzone.

![Kokpit R3](VYRE_G30_R3_Deska.jpg)

## Podgląd

[Film z dźwiękiem, 19 s](VYRE_G30_R3_Film.mp4) · [Kokpit i nadwozie, 14 stron](VYRE_G30_R3_Kokpit_i_auto.pdf)

Otwórz [01_Pokaz.blend](01_Pokaz.blend) i wciśnij spację w widoku 3D. Scena działa osobno.

## Ręczne sterowanie

Zapisz w jednym folderze [część 1](02_Sterowanie.blend.001), [część 2](02_Sterowanie.blend.002) oraz [Scal_sterowanie.cmd](Scal_sterowanie.cmd). W systemie Windows uruchom plik CMD. Po złączeniu danych sprawdzi on sumę SHA-256 i zachowa obie części. Otwórz powstały plik w Blenderze. [START.txt](START.txt) opisuje sterowanie.

W systemach z poleceniem cat, w pustym katalogu docelowym, do którego pobrano obie części, można użyć

```sh
cat 02_Sterowanie.blend.001 02_Sterowanie.blend.002 > 02_Sterowanie.blend
```

Plik po scaleniu ma 18 490 015 bajtów. Suma SHA-256 wynosi `56fec974bed799005296230e86b405cf0b434c15a3f89bab492c5d472056600b`.

To źródła do dalszej pracy na PC. Sceny zawierają animacje mechanizmów. Integracja z grą, fizyka jazdy i optymalizacja pozostają osobnym etapem.
