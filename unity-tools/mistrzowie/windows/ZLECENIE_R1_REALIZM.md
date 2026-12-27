# Zlecenie dla wykonawcy: realizm Starego Rynku i Bartodziejów (R1)

Właściciel, 27.12.2026, 05:03–05:04: „Wiem, że chodzą, ale mało realizm… całe to wygląda mało realistycznie, o to chodzi.” Obejrzane w grze (Unity 6000.7 URP, DX11), 40–55 kl/s.

```
ZLECENIE: realizm Starego Rynku i Bartodziejów (R1). Obejrzane w grze 27.12, Unity 6000.7 URP, DX11.
Zasady: nie zmieniaj położeń, nazw obiektów ani nazw plików (plan_ustawienia.json i rozstawienie_wzorow.json zostają ważne). Oddaj te same pliki GLB poprawione, na tej samej gałęzi, plus zdjęcia przed i po z tych samych miejsc. Bez Unity i bez wchodzenia na Shadow.

1. Nawierzchnie. Plac „teren_plac_chroniony” to teraz jedna jasnoszara płaszczyzna. Ma być kostka albo płyty z fugami w skali 1:1, z mapą normalnych i szorstkości, z zabrudzeniami, plamami, łatami, pęknięciami, zagłębieniami na kałuże, krawężnikami z fazą i różnicą poziomów. Tak samo asfalt i chodniki na Bartodziejach: łaty, pęknięcia, wtopione studzienki, oznakowanie poziome, wytarte pasy.
2. Elewacje. Kolory są czyste jak na makiecie. Dodaj zacieki pod parapetami i gzymsami, brudny cokół, odpryski i przebarwienia tynku, różnice odcienia między kondygnacjami, rynny i rury spustowe, obróbki blacharskie, kable, skrzynki, numery domów, tabliczki. Gzymsy, obramienia okien i boniowanie jako geometria o głębokości 5–15 cm, nie sama tekstura.
3. Okna i witryny. Szyby osobnym materiałem szkła (gładkie, odbijające, lekko przyciemnione), ościeża głębokie na 15–25 cm, za szybą firanki, rolety albo proste wnętrze. Witryny sklepów: towar, światło, naklejki, godziny otwarcia.
4. Dachy. Dachówka z geometrią albo mocną mapą normalnych, gąsiory, kominy z czapami, okna dachowe, mech, zacieki, rynny.
5. Bloki na Bartodziejach („Sklodowskiej_32a” i podobne). Widoczne łączenia płyt, zacieki pod balkonami, balkony każdy inny (pranie, anteny, rowery, skrzynki, zabudowy), domofony, skrzynki na listy, zadaszenia klatek, śmietniki, wydeptane trawniki.
6. Zieleń. Drzewa miejskie są rzadkie i kanciaste: gęstsza korona, cztery poziomy LOD, kora z mapą normalnych, kraty i misy wokół pni. Trawniki z nierówną krawędzią i kępami, nie płaska zielona plama.
7. Drobiazgi, które robią miasto: latarnie, znaki, sygnalizacja, słupki, hydranty, przystanki, plakaty, graffiti w bramach, kratki, pokrywy, śmieci przy krawężnikach.
8. Tekstury: PBR (barwa, normalna, szorstkość, metal, AO), bez wypalonych cieni i świateł w barwie, przy ziemi co najmniej 512 px na metr.
9. Wydajność. Wnętrza to 30 z 36,6 mln trójkątów. Każde wnętrze jako osobny węzeł z trzema poziomami LOD, widoczne tylko z bliska. Budynki LOD0–LOD3. Powtarzalne elementy dalej jako wzory do instancingu.
10. Wzorzec jakości: zwiastun GTA 6. Najpierw oddaj jedną pierzeję rynku i jeden blok jako próbkę do akceptacji, potem resztę.
```

Po naszej stronie (gra, nie model): światło i cienie sceny R1, cień kontaktowy, odbicia w szybach, latarnie z `swiatla.json` na noc, ludzie i auta.
