# Szeregówka: 4 domy z działającym wnętrzem i ogródkami

Zabudowa szeregowa odtworzona ze zdjęcia właściciela, dla Unity 6 URP na Windowsie. Zrobiona w Blenderze 5.3. Nie jest ustawiona na mapie. Aut nie ma, właściciel ich nie chce.

| Plik | Zawartość | Trójkąty |
|---|---|---|
| `Osiedle/Modele/Dom_1…4.fbx` | bryła i umeblowane wnętrze jednego segmentu, każdy w innym stylu | 1,31 mln każdy |
| `Osiedle/Modele/Ogrod_1…4.fbx` | taras, ogrodzenie i wyposażenie ogródka | 50–139 tys. |
| `Osiedle/Modele/Budynek_wspolny.fbx` | ściany szczytowe, filary, rynny, numery | 10 tys. |
| `Osiedle/Modele/Otoczenie.fbx` | ulica, krawężniki, latarnie, rabaty, grunt | 39 tys. |
| `Osiedle/Modele/Budynek_sasiedni.fbx` | zamknięta bryła do tła, bez wnętrz | 460 tys. |
| `Osiedle/Modele/Rosliny.fbx` | 19 roślin i 5 kępek trawy; drzewa, żywopłoty, krzewy, tuje i bukszpan mają 2 LOD-y | 3–71 tys. w LOD0 |
| `Osiedle/Tekstury` | 397 map, 1K i 2K (kolor, normalna, maska) | – |
| `Osiedle/Dane` | opis części w JSON: typ, oś, zakres ruchu, grupa świateł | – |
| `Osiedle/Skrypty`, `Osiedle/Editor` | logika w C# i budowanie sceny z menu | – |
| `widoki/` | rendery 4K z Blendera | – |
| `zrodla-blender/` | skrypty Pythona, którymi zbudowano model | – |

Nic nie jest w Git LFS.

## Jak pobrać tylko ten folder

Nie klonuj całego repozytorium:

```
git clone --depth 1 --filter=blob:none --sparse --branch claude/szeregowka-20270101 https://github.com/wawerpatryk89-sketch/braxhorn-city
cd braxhorn-city
git sparse-checkout set dev/source-assets/szeregowka
```

## Jak wstawić do Unity

1. Skopiuj folder `Osiedle` do `Assets`, razem z plikami `.meta`.
2. Poczekaj na import, potem wybierz z menu **Osiedle > Zbuduj wszystko**. Skrypt tworzy materiały dla aktywnego potoku, prefaby z koliderami i interakcjami oraz scenę `Osiedle/Sceny/Osiedle.unity`.
3. Wciśnij Play. WASD – ruch, E – użyj, N – noc i dzień, F – latarka.
4. Do mapy gry bierz prefaby z `Osiedle/Prefaby`. Scena jest tylko pokazowa.
5. Ustaw Rendering Path na Forward+, bo w jednym pokoju bywa kilka lamp.

Postać gry zamiast mojego gracza: interakcje wywołuje `Interakcja.Uzyj(Gracz, RaycastHit)`. Drzwi, światła, krany i ekrany nie korzystają z argumentu `Gracz`. Korzystają z niego siadanie, rower, huśtawka i podnoszenie przedmiotów, więc te cztery trzeba podpiąć do waszej postaci.

## Co działa

| Element | Sztuk |
|---|---|
| Drzwi, okna, szafki, klapy, lamele pergoli (zawias) | 190 |
| Szuflady, skrzydła przesuwne (przesuw) | 132 |
| Segmentowe bramy garażowe | 4 |
| Włączniki światła / lampki i latarenki | 48 / 18 |
| Krany i prysznice z wodą | 24 |
| Lustra z odbiciem na żywo | 16 |
| Siedzenia i łóżka | 78 |
| Przedmioty do podniesienia i rzucenia | 167 |
| Rowery do jazdy | 8 |

Do tego telewizory, komputery, płyty grzejne, spłuczki, grill, ognisko, parasol, huśtawki i jacuzzi.

## Wymiary

| Element | Wymiar |
|---|---|
| Szereg po licu ścian | 26,4 × 12,8 m |
| Jeden segment (w osiach) | 6,5 m |
| Kalenica | 9,2 m |
| Podłoga parteru / piętra | 0,00 m / 3,00 m |
| Front parteru od jezdni | 9,3 m |
| Głębokość ogródka | 11 m |
| Brama garażowa | 2,60 × 2,28 m |

Skala: 1 jednostka = 1 m. Początek to lewy narożnik frontu segmentu 1, na poziomie podłogi parteru. Front patrzy na **+Z**, odwrotnie niż w `dom-blizniak`, więc przy łączeniu obróć o 180° wokół Y. Wymiary są oszacowane ze zdjęcia, a układ pokoi jest propozycją.

## Co sprawdzone, a co nie

- **Sprawdzone:** FBX i JSON wczytane z powrotem do Blendera. Wszystkie 423 elementy domu nr 3 (odbicie lustrzane) są na miejscu i otwierają się we właściwą stronę. Skrypty gry kompilują się z bibliotekami Unity 2021.3 bez błędów.
- **Częściowo:** skrypt edytora sprawdziłem ze starszą biblioteką UnityEditor, a jedną funkcję (`SaveAsPrefabAsset`) tylko w dokumentacji Unity 6.
- **Niesprawdzone:** nie uruchamiałem tego w edytorze Unity ani w grze. Pierwszy import i Play trzeba zrobić u Ciebie.

## Czego nie ma

- LOD-ów domów i mebli. Z daleka gasną lampy i znikają drobne przedmioty (`Oswietlenie.cs`).
- Wypalonego oświetlenia i UV pod lightmapy.
- Zmywarki, pralki, aut. Książki na półkach, obrazy, zasłony, regały i ekspres są nieruchome.
- Pliku `.blend`: waży 271 MB, a limit GitHuba to 100 MB na plik. Ma go właściciel.

## Na co uważać

- Segmenty 3 i 4 są lustrzanym odbiciem 1 i 2, ale siatki są przeliczone. Nie ma skali −1.
- Z listy `MATERIALY-WLASCICIELA.md` użyte są `rough_linen`, `waffle_pique_cotton` i `curly_teddy_natural`. Resztę dobrałem do zdjęcia, z Poly Haven i ambientCG (CC0).
- Paski LED i oczka to materiały `LED_cieply` i `Oczko_LED`. Jeśli mają nie świecić, wystarczy wyłączyć w nich emisję.
