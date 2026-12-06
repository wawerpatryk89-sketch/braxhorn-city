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

Przy plaży miasta edytor rozmieszcza do ośmiu skupisk, po maksymalnie 16 kolonii. Po zanurzeniu w morzu gra umieszcza dalsze skupiska na rzeczywistym dnie miasta, willi i otwartego morza. Wybiera różne modele z manifestu, uwzględnia ich wagi i unika bezpośrednich powtórzeń. Pokazuje kolonie w promieniu 36 jednostek. Limit wynosi 24 przy niskiej jakości, 32 przy średniej i 40 przy wysokiej. Każda kolonia stoi u podstawy na piasku. Nachylenie dna, głębokość i przeszkody ograniczają wybór miejsca.

Ryby pięciu rodzajów poruszają się po wodzie także poza rafami. Do ośmiu grup ryb przemieszcza się między komórkami. Dodatkowo do trzech mant ma oddzielne trasy i płynnie porusza płetwami. Gra przed ruchem sprawdza dno i pełną szerokość ławicy, również przy mijaniu pomostu lub łodzi. Modele z klipem zachowują własną animację, a pozostałe korzystają z animacji ogona w shaderze i GPU instancing.

„Deep-sea corals” to jeden skan siedliska z Sur Ridge autorstwa MBARI. Wersja mobilna zachowuje proporcje i atlas barw oryginału. Siatkę uproszczono z 797 323 do 8 836 trójkątów, a teksturę zmniejszono z 4096 do 1024 px. Wysokość ekspozycji tej kolonii w grze wynosi 1,65 m. Z kolekcji Smithsonian National Museum of Natural History gra korzysta z ośmiu koralowców i gąbki. Są to skany osobnych okazów. Przykłady obejmują różowy wachlarz *Thesea rubra*, radialnie żebrowaną *Fungia samboangensis*, stołową *Acropora diomedeae* oraz pofałdowaną *Pavona cactus*. Muzeum oznaczyło media 3D każdego użytego okazu jako CC0. Manifest przechowuje stronę okazu, adres pliku źródłowego i sumę SHA-256. Modele zachowują barwy i teksturę okazów muzealnych. Pole `wysokosc_m` określa rozmiar w grze, a `gora` i `styk` określają orientację i głębokość osadzenia podstawy.

Ujęcia żywych kolonii *Agaricia agaricites* i *Orbicella franksi* pochodzą od Patrica Lengachera. *Corallium rubrum* dostarcza kolorową kolonię z podwodnego skanu zespołu Septentrion. Te trzy modele zachowują oryginalne barwy. Mobilne wersje zawierają odpowiednio 8 500, 8 498 i 12 924 trójkąty oraz tekstury o boku 1024 px.

Atrybucje wszystkich modeli znajdują się w `ATTRIBUTION.txt` i w dystrybucji gry w `StreamingAssets/Mistrzowie/Rafa-Autorzy.txt`.
