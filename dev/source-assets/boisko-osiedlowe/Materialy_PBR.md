# Materiały PBR: kanały, skala, licencja

41 map w folderze `glb/tekstury`, każda policzona od razu w 4096 × 4096. Niczego nie powiększałem. Razem 457 MB. Wszystkie moduły GLB wskazują na te same pliki, więc mapa jest w projekcie tylko raz.

**Licencja:** wszystkie mapy powstały dla tego projektu z kodu w `zrodla/` (szumy, geometria wzoru, rysowane tabliczki). Nie ma w nich zdjęć ani cudzych tekstur. Napisy złożone są krojem Inter (licencja SIL OFL 1.1, pozwala na użycie w grze).

## Kanały

| Plik | Przestrzeń | Zawartość |
|---|---|---|
| `…_BaseColor_4K.jpg` | sRGB | kolor bez wypalonego oświetlenia i poświaty; w murawie jest tylko lekkie przyciemnienie między źdźbłami |
| `…_BaseColorAlpha_4K.png` | sRGB, A liniowo | kolor i krycie |
| `…_Normal_4K.png` | liniowo | normalna w przestrzeni stycznej, zielony kanał w górę (OpenGL, tak samo jak Unity) |
| `…_ORM_4K.jpg` | liniowo | R = zacienienie (AO), G = chropowatość, B = metaliczność |
| `BO_Zwilzenie_Maska_4K.png` | liniowo | R = ogólna wilgotność po deszczu, G = kałuże, B = mokre ślady użytkowe (pod ławkami, przy natryskach) |

Kolor i ORM to JPEG jakości 97 i 94 bez podpróbkowania barwy, normalne i maski są bezstratne. Styczne (MikkTSpace) są zapisane w GLB.

## Zestawy i skala świata

| Zestaw | Gdzie | Rozmiar kafla |
|---|---|---|
| `BO_Trawa_…` | murawa syntetyczna, także linie (osobny kolor `BO_Linia`) | 2 × 2 m |
| `BO_Kostka_…` | kostka 20 × 10 cm w jodełkę, strefy zmian | 2 × 2 m |
| `BO_Beton_…` | krawężnik, fundamenty, dach, posadzka magazynku | 2 × 2 m |
| `BO_Tynk_…` | ściany; V = 0 to podłoga, stąd brud przy cokole | 3 × 3 m |
| `BO_Drewno_…` | lamele, ławki, blat | 1,1 × 3,0 m, 10 desek |
| `BO_Lakier_…` | wszystkie metale malowane, tworzywa i ceramika; kolor z mnożnika materiału | 1 × 1 m (sufit 1,5 × 1,5 m) |
| `BO_Ocynk_…` | stal ocynkowana | 1 × 1 m |
| `BO_Posadzka_…` | guma w szatniach i holu | 2 × 2 m |
| `BO_Plytka_…` | płytki 20 × 20 cm | 2 × 2 m |
| `BO_Przezrocza_…` | szkło i poliwęglan: kurz, zacieki (bez mapy normalnej) | 1 × 1 m |
| `BO_Siatka_…` | siatki, oczko 12 cm (tylko kolor z kryciem) | 0,96 × 0,96 m |
| `BO_Panel_…` | panel ogrodzenia, oczko 5 × 20 cm (tylko kolor z kryciem) | 1 × 1 m |
| `BO_Detale_…` | wspólny atlas małych detali: piłka, ruszt, tabliczki, regulamin, baner, numery, próbki kolorów | atlas |
| `BO_Dekale_…` | wspólny atlas śladów: korki, wydeptania, granulat, mokre ślady, opony, zacieki | atlas |
| `BO_Deszcz_…` | mokra warstwa na kostce (bez mapy normalnej) | 88 × 88 m, rzut z góry |

UV są policzone w metrach i podzielone przez rozmiar kafla, więc wzór ma tę samą skalę na każdym obiekcie.

## Mnożniki materiałów

Wartość końcowa = mapa × mnożnik. Kolor mnożnika podany liniowo.

| Materiał | Zestaw | Kolor R / G / B | Chropowatość |
|---|---|---|---|
| `BO_TrawaA` | Trawa | 0,80 / 0,84 / 0,80 | 1,00 |
| `BO_TrawaB` | Trawa | 1,00 / 1,00 / 1,00 | 1,00 |
| `BO_Linia` | Linia | 1,00 / 1,00 / 1,00 | 1,00 |
| `BO_Kostka` | Kostka | 1,00 / 1,00 / 1,00 | 1,00 |
| `BO_StrefaGosp` | Kostka | 0,52 / 0,74 / 0,38 | 1,00 |
| `BO_StrefaGosc` | Kostka | 0,55 / 0,70 / 0,92 | 1,00 |
| `BO_Kraweznik` | Beton | 1,00 / 1,00 / 1,00 | 1,00 |
| `BO_Beton` | Beton | 0,80 / 0,80 / 0,78 | 1,00 |
| `BO_Dach` | Beton | 0,13 / 0,14 / 0,15 | 1,00 |
| `BO_TynkGrafit` | Tynk | 0,07 / 0,08 / 0,08 | 1,00 |
| `BO_TynkJasny` | Tynk | 0,90 / 0,89 / 0,86 | 1,00 |
| `BO_Drewno` | Drewno | 1,00 / 1,00 / 1,00 | 1,00 |
| `BO_DrewnoDaleko` | Drewno | 0,47 / 0,47 / 0,48 | 1,00 |
| `BO_Posadzka` | Posadzka | 1,00 / 1,00 / 1,00 | 1,00 |
| `BO_Plytka` | Plytka | 1,00 / 1,00 / 1,00 | 1,00 |
| `BO_StalOcynk` | Ocynk | 1,00 / 1,00 / 1,00 | 1,00 |
| `BO_StalCiemna` | Lakier | 0,03 / 0,03 / 0,04 | 1,00 |
| `BO_BialyLakier` | Lakier | 0,89 / 0,90 / 0,87 | 0,75 |
| `BO_ZielenMarki` | Lakier | 0,09 / 0,23 / 0,05 | 0,95 |
| `BO_SiedziskoCiemne` | Lakier | 0,02 / 0,03 / 0,03 | 1,00 |
| `BO_Skaj` | Lakier | 0,04 / 0,08 / 0,10 | 0,85 |
| `BO_Sufit` | Lakier | 0,81 / 0,81 / 0,76 | 1,00 |
| `BO_Ceramika` | Lakier | 0,90 / 0,91 / 0,90 | 0,28 |
| `BO_Szklo` | Przezrocza | 0,34 / 0,47 / 0,48 | 0,22 |
| `BO_Poliweglan` | Przezrocza | 0,76 / 0,85 / 0,85 | 0,45 |
| `BO_Siatka` | Siatka | 1,00 / 1,00 / 1,00 | 0,80 |
| `BO_Panel` | Panel | 1,00 / 1,00 / 1,00 | 0,55 |
| `BO_Detale` | Detale | 1,00 / 1,00 / 1,00 | 1,00 |
| `BO_Dekale` | Dekale | 1,00 / 1,00 / 1,00 | 1,00 |
| `BO_Deszcz` | Deszcz | 1,00 / 1,00 / 1,00 | 1,00 |

## Unity URP

- Gładkość = 1 − (kanał G mapy ORM × mnożnik chropowatości). glTFast czyta ORM wprost i robi to sam.
- Jeśli przenosisz materiały na URP/Lit: Metallic Map potrzebuje R = metaliczność (B z ORM) i A = gładkość (1 − G z ORM × mnożnik), Occlusion bierze R z ORM. Mnożnik trzeba wliczyć do mapy albo ustawić suwakiem Smoothness.
- Import map: BaseColor z sRGB, Normal jako Normal map, ORM i Maska bez sRGB, mipmapy włączone, filtr anizotropowy 8. `BoiskoSetup.cs` ustawia to sam dla plików `BO_…_4K`.
- Wszystkie mapy naraz to około 0,9 GB pamięci karty przy kompresji BC7. Jeśli to za dużo, najpierw zmniejsz w imporcie `Posadzka`, `Plytka`, `Beton` i `Przezrocza` do 2048.

## Mokro i sucho

- `Boisko_10_Deszcz.glb` to cienka warstwa 18 mm nad kostką. Włącz ją po deszczu. Pod okapem pawilonu i wiatami zostaje sucho.
- Maska ma rzut z góry na kwadrat 88 × 88 m: u = (X + 44) / 88, v = (Z + 44) / 88, lokalnie. Możesz nią sterować w shaderze także murawą: gładkość w górę, kolor ciemniej o około 25%.
- Ślady użytkowania to osobne siatki `Slady_…`, 4–11 mm nad powierzchnią. Można je wyłączyć bez zmiany nawierzchni.

Czytelność z 0,5 m, 2 m i 30 m, sucho i mokro, pokazuje `widoki/16_materialy_05_2_30_m.jpg`.
