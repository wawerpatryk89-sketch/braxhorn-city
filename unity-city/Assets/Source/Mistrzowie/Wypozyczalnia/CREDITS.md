# Wypożyczalnia w marinie — obrazy naszych łodzi

Właściciel 9.12.2026 18:13–18:14: „mógłbyś zrobić obrazki, nie? Gdzieś tam na ścianach, jakie mamy łodzie i motorówki. Jachty”,
„skutery wodne, motorówki i jachty”. `obrazy/*.jpg` to zdjęcia (render Blender, `unity-tools/mistrzowie/wypozyczalnia/obrazy_lodzi.py`)
tych samych modeli, które stoją w marinie (`Assets/Source/HarborBeach/Models`), na otwartym morzu, 1536 × 1024. Oprawione na
ścianie biura przez `BraxChampionsWypozyczalnia.ObrazyLodzi`.

| Obraz | Model | Skąd | Autor | Licencja |
|---|---|---|---|---|
| skuter_wodny.jpg | jetski_01.glb (Jetski Collection) | https://sketchfab.com/3d-models/jetski-collection-d261f758b40c45fdb03ddb57fe89a59e | Jungle Jim | CC BY 4.0 |
| motorowka.jpg, motorowka_heban.jpg, motorowka_jasna.jpg | bateau_riva_boat.glb (Bateau Riva Boat) | https://sketchfab.com/3d-models/bateau-riva-boat-91f0f11ba42b4000abf788d54d73b9b1 | Configcars / maxipub | CC BY 4.0 |
| jacht.jpg | yacht.glb (Yacht) | https://sketchfab.com/3d-models/yacht-0dd451f295d049cea20c17d3ffa87ee3 | Sergei | CC BY 4.0 |

Zmiany: ujęcie (render na morzu, światło popołudnia). `motorowka_heban` i `motorowka_jasna`: ta sama łódź w kolorach z mariny
(18:38: drewno przyciemnione / rozjaśnione, pas nad wodą biały / granatowy - `BraxChampionsHarbour.RivaWariant`). Na wszystkich
trzech motorówkach, jak w marinie (19:47 „zrób Braxhorn ... nie żadnej ten. Znaczy Riva”, `BraxChampionsHarbour.RivaBraxhorn`):
zdjęte obce napisy modelu (chromowany podpis na pawęży, napisy na burtach, desce i materacu) i obca flaga na rufie; w ich
miejscu napis BRAXHORN w polerowanej stali (Montserrat SemiBold, SIL OFL) i powiewająca bandera BRAXHORN (`../Flagi`).

Łodzie Tripo właściciela (SPORT, LUXURY, FUTURA) zdjęte z mariny 9.12 21:35 („do wyjebania”) - bez zdjęć.

Nowe łodzie mariny (miejsca 04-10) i ich zdjęcia są tylko w zaszyfrowanej paczce `braxhorn-sklep-motorowki-02`
(`unity-tools/mistrzowie/motorowki/motorowki_02.py`, zdjęcia: `obrazy_lodzi.py --motorowki02 --zdjecia`):

| Zdjęcia | Model | Skąd | Autor | Licencja |
|---|---|---|---|---|
| racer_czerwony.jpg, racer_czarny.jpg | Braxhorn_Crimson_Racer_v2.glb | model właściciela (9.12 23:12) | właściciel | jego |
| apex_kobalt.jpg, apex_pomarancz.jpg | Braxhorn_Apex_X12.glb | model właściciela (9.12 23:16) | właściciel | jego |
| speedster_mahon.jpg, speedster_heban.jpg | Speed Boat 05 | https://sketchfab.com/3d-models/speed-boat-05-4642235bd4b94480a1cd797484fb879a | agt14032013 | CC BY 4.0 |
| gt_heban.jpg | Fast Boat 13 | https://sketchfab.com/3d-models/fast-boat-13-103ea93e5f6f4d8b95af626c08e60421 | agt14032013 | CC BY 4.0 |

Zmiany w Speed Boat 05 i Fast Boat 13: wszystkie ich tekstury-zdjęcia (sęczna sosna, siedziska jak beton, szczotkowana stal)
zastąpione mapami Poly Haven (CC0: smoked_walnut_veneer, lacquered_cherry_wood, teak_veneer, leather_white) albo gładkim
wykończeniem; siatki uproszczone do 8 %; ich śruby i koło sterowe na własnych węzłach (kręcą się w grze); napis BRAXHORN,
numer miejsca i bandera BRAXHORN; dziób +z, metry, stępka na y = 0. Czcionka napisów: Montserrat SemiBold (SIL OFL).
