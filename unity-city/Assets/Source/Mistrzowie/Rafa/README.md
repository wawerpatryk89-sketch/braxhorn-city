# BRAXHORN CITY — Miasto Mistrzów: rafa koralowa i ryby

Właściciel 5.12.2026: „w morzu rafy koralowe itd, jak zanurkuję, by coś się tam działo, ryby powinny pływać też”,
„mam ryby i rafę, dostarczę [przez] GPT, niektórym rybom trzeba dodać ruch, płaszczkę też mam bez ruchu”.

## Co wgrać do tego katalogu (gałąź `gpt/miasto-mistrzow-kasyno-t11-20261105`)

1. Pliki **.glb** (glTF 2.0, tekstury w środku pliku) — koralowce, gąbki, rośliny, kamienie rafy, ryby, płaszczka.
   - tekstury najwyżej **1024 px** (ZASADA-1), np. `npx @gltf-transform/cli resize in.glb out.glb --width 1024 --height 1024`;
   - bez kompresji Draco i WebP (projekt ich nie czyta);
   - koralowiec / gąbka / roślina / kamień do **15 000** trójkątów, ryba / płaszczka do **5 000**
     (`npx @gltf-transform/cli simplify ...`, bez zmiany wyglądu z bliska — porównać przed i po);
   - ryby i płaszczka **bez animacji** wystarczą: ruch (ogon, skrzydła płaszczki) robi shader `Braxhorn/ChampionsRyba`.
2. **rafa.json** — lista modeli według wzoru `unity-tools/mistrzowie/rafa_szablon.json`: plik, rodzaj
   (`koral`, `gabka`, `roslina`, `kamien`, `ryba`, `plaszczka`), prawdziwy rozmiar w metrach (`wysokosc_m` dla tego,
   co stoi na dnie, `dlugosc_m` dla tego, co pływa), `przod` ryby (oś głowy w pliku: `+z`, `-z`, `+x`, `-x` —
   sprawdzić w przeglądarce glTF), `waga` (jak często stoi na rafie), `tytul`, `autor`, `licencja`, `url`.
3. Licencje tylko **CC0 / domena publiczna / CC BY / CC BY-SA** (na Sketchfab: „CC Attribution”, „CC Attribution-ShareAlike”,
   „CC0”). **Nie wolno:** NC (NonCommercial), ND (NoDerivs), „Standard”/„Editorial”, brak licencji.
4. Kontrola i pliki `.meta` ze stałym GUID + `ATTRIBUTION.txt`:

   ```
   python3 unity-tools/mistrzowie/rafa_sprawdz.py            # same błędy/uwagi
   python3 unity-tools/mistrzowie/rafa_sprawdz.py --zapisz   # gdy 0 błędów: .meta i ATTRIBUTION.txt
   ```

   Wgrywać dopiero przy `WYNIK: 0 błędów`. Nie wgrywać ZIP-ów. Commit z `[skip ci]`. **Bez uruchamiania buildu** —
   APK tylko na wyraźne słowo właściciela (workflow_dispatch).

## Co robi gra

`BraxChampionsRafaBuild` (wywoływany w `BraxChampionsFoundation` po dnie morza): do 8 raf przy plaży miasta, co ~80 j.
wzdłuż linii wody, tam gdzie dno jest 4,5–12 m pod wodą; na każdej 34 sztuki w kole 10 m, każda w swoim prawdziwym
rozmiarze × K (±25 %), stopa 3 cm w piasku, nic nie wystaje nad wodę, nic na nabrzeżach i kadłubach. Ryby i płaszczka:
jedna siatka na gatunek w prawdziwym rozmiarze, ławice krążą wokół raf (`BraxChampionsRafa`, GPU instancing, bez cieni),
rysowane tylko pod powierzchnią morza blisko rafy. Brak `rafa.json` = ostrzeżenie w buildzie, morze bez rafy.
