import json,os,glob,numpy as np,spec as S,mats as MT
V=json.load(open('out/verify.json'));R=json.load(open('out/test_ruchu.json'));B=json.load(open('out/build.json')); f=lambda x,d=2:f'{x:.{d}f}'.replace('.',',').replace('-','−'); th=lambda x:f'{x:,}'.replace(',',' ')
rows='\n'.join(f'| {a} | {b} | {c} |' for a,b,c,_ in V['testy'])
osie='\n'.join(f"| `{o['wezel']}` | ({f(o['os'][0],3)}; {f(o['os'][1],3)}; {f(o['os'][2],3)}) | {'+' if o['yaw']>0 else '−'}{abs(o['yaw'])}° | `{o['klip']}` |" for o in V['osie'] if 'Szafka' not in o['wezel'])
desc={'01':'murawa, linie, kostka, odwodnienie, ślady użytkowania, ciągła kolizja gruntu','02':'ściany, dach, stolarka, rynny, drzwi zewnętrzne, oprawy pod okapem','03':'ściany działowe, szafki, ławki, natryski, WC, apteczka, magazynek','04':'ogrodzenie, 2 furtki, brama serwisowa, szyld, regulamin','05':'bramki z kotwami, siatki, piłkochwyty, banery, wyzwalacze goli','06':'trybuna, wiaty z ławkami, stolik sędziego, barierka','07':'6 masztów, klosze (emisja) i światła osobno','08':'tablica wyników, piłka, torba kapitana, chorągiewki, pachołki, woda, ręczniki','09':'punkty i obrys wycięcia gruntu','10':'mokra warstwa na kostce, tylko po deszczu'}
mod='\n'.join(f"| `{k}` | {desc[k[7:9]]} | {' × '.join(f(x) for x in v['size'])} | {' / '.join(th(x) for x in v['tri'])} | {' / '.join(str(x) for x in v['mat'])} | {v['col']} |" for k,v in V['stat'].items())
pk='\n'.join(f'| {k} | {f(a)} × {f(b)} m | {f(c,1)} m² |' for k,(a,b,c) in V['pokoje'].items()); cut=' '.join(f'({f(x,1)}; {f(z,1)})' for x,z in B['wyciecie'])
TX=sorted(glob.glob('out/glb/tekstury/*')); mb=sum(os.path.getsize(p) for p in TX)/1e6; od=R['slupek']['odbicie']; sub=[sum(s['sub'][L] for s in V['stat'].values()) for L in(0,1,2)]
SETS=[('Trawa','murawa syntetyczna, także linie (osobny kolor `BO_Linia`)','2 × 2 m'),('Kostka','kostka 20 × 10 cm w jodełkę, strefy zmian','2 × 2 m'),('Beton','krawężnik, fundamenty, dach, posadzka magazynku','2 × 2 m'),('Tynk','ściany; V = 0 to podłoga, stąd brud przy cokole','3 × 3 m'),('Drewno','lamele, ławki, blat','1,1 × 3,0 m, 10 desek'),('Lakier','wszystkie metale malowane, tworzywa i ceramika; kolor z mnożnika materiału','1 × 1 m (sufit 1,5 × 1,5 m)'),('Ocynk','stal ocynkowana','1 × 1 m'),('Posadzka','guma w szatniach i holu','2 × 2 m'),('Plytka','płytki 20 × 20 cm','2 × 2 m'),('Przezrocza','szkło i poliwęglan: kurz, zacieki (bez mapy normalnej)','1 × 1 m'),('Siatka','siatki, oczko 12 cm (tylko kolor z kryciem)','0,96 × 0,96 m'),('Panel','panel ogrodzenia, oczko 5 × 20 cm (tylko kolor z kryciem)','1 × 1 m'),('Detale','wspólny atlas małych detali: piłka, ruszt, tabliczki, regulamin, baner, numery, próbki kolorów','atlas'),('Dekale','wspólny atlas śladów: korki, wydeptania, granulat, mokre ślady, opony, zacieki','atlas'),('Deszcz','mokra warstwa na kostce (bez mapy normalnej)','88 × 88 m, rzut z góry')]
st='\n'.join(f'| `BO_{a}_…` | {b} | {c} |' for a,b,c in SETS)
open('out/Raport_importu.md','w').write(f"""# Osiedlowe boisko z szatniami: raport po ponownym imporcie GLB

Dziesięć plików GLB odczytałem ponownie i zmierzyłem siatkę. Współrzędne podaję w układzie Unity: X w prawo, Y w górę, +Z do ulicy. Odczyt odtwarza zasadę glTFast (odwrócona oś X). Walidator glTF Khronos: 0 błędów i 0 ostrzeżeń w każdym pliku. W edytorze Unity ani w URP niczego nie uruchamiałem.

## Wymiary i sprawdzenia

| Element | Wymagane | Po imporcie |
|---|---|---|
{rows}

Wartości „założone” są moje, w zleceniu ich nie było. Światło drzwi i furtek jest liczone po otwarciu, razem z grubością skrzydła.

## Trójkąty i materiały na każdy LOD

| | LOD0 | LOD1 | LOD2 |
|---|---|---|---|
| Trójkąty | {th(V['tri'][0])} | {th(V['tri'][1])} | {th(V['tri'][2])} |
| Różne materiały | {V['mat'][0]} | {V['mat'][1]} | {V['mat'][2]} |
| Podsiatki do narysowania | {sub[0]} | {sub[1]} | {sub[2]} |

| Plik | Zawartość | Rozmiar X × Y × Z, m | Trójkąty LOD0 / 1 / 2 | Materiały LOD0 / 1 / 2 | Kolizje i wyzwalacze |
|---|---|---|---|---|---|
{mod}

Węzeł `Nazwa` trzyma oś ruchu, a jego dzieci `Nazwa_LOD0…2` siatki. Gdy brakuje LOD2 (ślady, tabliczki, drobne rekwizyty), obiekt pokazuje LOD1, a potem znika. Progi ustawia `BoiskoSetup.cs`.

## Pawilon

| Pomieszczenie | W świetle ścian | Powierzchnia |
|---|---|---|
{pk}

## Wysokości wejść

| Miejsce | Lokalnie Y | Świat Y |
|---|---|---|
| Furtka od ulicy, furtka do parku, brama serwisowa | 0,000 | 0,2071 |
| Murawa, kostka, ruszt odwodnienia | 0,000 (ruszt −0,003) | 0,2071 |
| Progi i posadzka pawilonu | +0,015 | 0,2221 |

## Obrys wycięcia gruntu

Jeden wielokąt bez otworów, {f(S.CUT.area,1)} m² z 7392 m². Węzeł `OBRYS_Wyciecie_Gruntu` w `Boisko_09_Punkty.glb`, te same punkty w `punkty.json`. Kolejno (X; Z) lokalnie:

{cut}

Poza obrysem grunt, trawnik, chodnik i jezdnia zostają miejskie. Moduł nie zawiera zieleni. Słupki ogrodzenia i cztery z sześciu masztów stoją w gruncie miasta. Nawierzchnia kończy się 0,5 m przed granicą działki od ulicy i od parku: ten pas dokłada integrator razem z podłączeniem.

## Części ruchome

Kolider jest dzieckiem ruchomego węzła. Każda część ma klip `Otworz_…` i `Zamknij_…` (1,2 s). Poza spoczynkowa to zamknięcie.

| Węzeł | Oś (Unity X; Y; Z) | Obrót Y | Klip |
|---|---|---|---|
{osie}
| `Szafka_Gosp_01…14_Drzwi`, `Szafka_Gosc_01…14_Drzwi` | dziecko szafki, oś na lewej krawędzi | −105° | `Szafka_…` |

- `Tablica_Wynikow` odłącza się jednym węzłem razem z cyframi i kolizją. Miejsce powrotu: `PUNKT_Tablica_Uchwyt`, czyli (5,50; 3,55; −30,85).
- `Torba_Kapitana`, `Pilka_Meczowa`, `Pacholek_…`, `Skrzynka_Wody_…` i `Kosz_…` mają własną kolizję.
- Siatki `Siatka_Bramka_…` mają kształty `Hit_Srodek`, `Hit_Zplus`, `Hit_Zminus`, a `Siatka_Pilkochwyt_…` kształt `Hit_Srodek` (LOD0 i LOD1). Klip `Uderzenie_…` to ugięcie i powrót do zera. Drugi kanał UV, składowa X, to swoboda wierzchołka: 0 = krawędź przypięta, 1 = środek. Nadaje się do wag Cloth.

## Test ruchu z ponownego importu

Film `Test_ruchu_z_importu.mp4`. Pozycje, klipy, kolidery i materiały pochodzą z wczytanych plików GLB.

- Strzał: piłka 20,6 m/s, wyzwalacz gola zadziałał po {f(R['strzal']['gol'])} s, siatka ugięła się o {f(R['siatka']['max_ugiecie_m'])} m i wróciła do zera. Przypięta krawędź się nie ruszyła. W filmie siatka ma kolor testowy.
- Słupek: piłka {f(od['przed'],1)} m/s, po odbiciu {f(od['po'],1)} m/s, zmiana kierunku o {f(od['kat'],0)}°. Gola nie zaliczono.
- Trasa: {f(R['trasa']['dlugosc_m'],1)} m z szatni gospodarzy do środka pola, bez przerwy (w filmie ze ściętymi zakrętami, w tabeli po prostych 41,7 m). Najbliższa przeszkoda {f(R['trasa']['odstep_od_osi_m'])} m od osi, kapsuła potrzebuje 0,35 m.

Ruch piłki liczył skrypt testowy (odbicie sprężyste 0,74). W grze robi to fizyka Unity.

## Światła

- Maszty: 6 reflektorów po 517 cd, oś 41° od pionu, brzeg stożka 88°, czyli nic nie świeci powyżej poziomu. Najciemniejsze miejsce pola ma 0,40 średniej jasności (obliczenie dla samych reflektorów).
- Pod okapem 5 opraw po 9 cd, wewnątrz 8 lamp po 12 cd. To wartości startowe dla URP bez fizycznej ekspozycji.
- Emisja jest w osobnych węzłach `…Klosz…` i `Tablica_Cyfry`, z osobnymi materiałami `BO_Emisja_…`. W mapach koloru nie ma poświaty ani wypalonych cieni.

Kolizje: `COL_BOX_` pudełko, `COL_CONVEX_` bryła wypukła, `COL_SPHERE_` kula, `COL_MESH_Grunt` jedna ciągła płyta. Wyzwalacze `TRG_BOX_Gol_Zachod` i `TRG_BOX_Gol_Wschod` działają dopiero, gdy cała piłka minie linię. Lista punktów ze współrzędnymi jest w `punkty.json`.

Materiały opisuje `Materialy_PBR.md`.
""")
fac='\n'.join(f"| `{n}` | {m[0]} | {' / '.join(f(x) for x in m[2])} | {f(m[3])} |" for n,m in MT.M.items())
open('out/Materialy_PBR.md','w').write(f"""# Materiały PBR: kanały, skala, licencja

{len(TX)} map w folderze `glb/tekstury`, każda policzona od razu w 4096 × 4096. Niczego nie powiększałem. Razem {f(mb,0)} MB. Wszystkie moduły GLB wskazują na te same pliki, więc mapa jest w projekcie tylko raz.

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
{st}

UV są policzone w metrach i podzielone przez rozmiar kafla, więc wzór ma tę samą skalę na każdym obiekcie.

## Mnożniki materiałów

Wartość końcowa = mapa × mnożnik. Kolor mnożnika podany liniowo.

| Materiał | Zestaw | Kolor R / G / B | Chropowatość |
|---|---|---|---|
{fac}

## Unity URP

- Gładkość = 1 − (kanał G mapy ORM × mnożnik chropowatości). glTFast czyta ORM wprost i robi to sam.
- Jeśli przenosisz materiały na URP/Lit: Metallic Map potrzebuje R = metaliczność (B z ORM) i A = gładkość (1 − G z ORM × mnożnik), Occlusion bierze R z ORM. Mnożnik trzeba wliczyć do mapy albo ustawić suwakiem Smoothness.
- Import map: BaseColor z sRGB, Normal jako Normal map, ORM i Maska bez sRGB, mipmapy włączone, filtr anizotropowy 8. `BoiskoSetup.cs` ustawia to sam dla plików `BO_…_4K`.
- Wszystkie mapy naraz to około {f(len(TX)*22.4/1000,1)} GB pamięci karty przy kompresji BC7. Jeśli to za dużo, najpierw zmniejsz w imporcie `Posadzka`, `Plytka`, `Beton` i `Przezrocza` do 2048.

## Mokro i sucho

- `Boisko_10_Deszcz.glb` to cienka warstwa 18 mm nad kostką. Włącz ją po deszczu. Pod okapem pawilonu i wiatami zostaje sucho.
- Maska ma rzut z góry na kwadrat 88 × 88 m: u = (X + 44) / 88, v = (Z + 44) / 88, lokalnie. Możesz nią sterować w shaderze także murawą: gładkość w górę, kolor ciemniej o około 25%.
- Ślady użytkowania to osobne siatki `Slady_…`, 4–11 mm nad powierzchnią. Można je wyłączyć bez zmiany nawierzchni.

Czytelność z 0,5 m, 2 m i 30 m, sucho i mokro, pokazuje `widoki/16_materialy_05_2_30_m.jpg`.
""")
open('out/README.md','w').write(f"""# Osiedlowe boisko z szatniami (między apartamentami T04 i T05)

Kompletny moduł na działce 88 × 84 m, zrobiony w Blenderze 5.3.1 dla Unity URP na PC. Nie jest wstawiony do miasta, projekt główny bez zmian.

- `glb/`: 10 modułów GLB z LOD0–LOD2, kolizjami i klipami ruchu. Wszystkie mają ten sam początek układu.
- `glb/tekstury/`: {len(TX)} map PBR 4096 × 4096 wspólnych dla wszystkich modułów. **Ten folder musi leżeć obok plików GLB.**
- `Boisko_Osiedlowe.blend`: plik roboczy, sceny `DZIEN` i `NOC`. Czyta mapy z `glb/tekstury`. Kolekcje `REF_…` to tylko podgląd, nie eksportować.
- `Boisko_Rzut_wymiary.pdf`: rzut działki i pawilonu z wymiarami, wejściami i zapleczem.
- `Raport_importu.md`: wymiary po ponownym imporcie, trójkąty i materiały na LOD, osie, nazwy, obrys wycięcia.
- `Materialy_PBR.md`: kanały, skala wzorów, przeliczenie na gładkość, licencja.
- `Test_ruchu_z_importu.mp4`: furtka, brama, trasa z szatni, strzał, odbicie od słupka, odłączana tablica.
- `BoiskoSetup.cs`: skrypt do `Assets/Editor`. Kompiluje się z bibliotekami Unity 2021.1, nie był uruchamiany w edytorze.
- `punkty.json`: punkty, osie i obrys wycięcia gruntu.
- `widoki/`, `zrodla/`: zdjęcia i skrypty budowy.

**Drzewa, trawnik za ogrodzeniem, ulica i postać na zdjęciach są tylko do podglądu. Nie ma ich w plikach GLB.**

GLB, blend i mapy są w Git LFS. Po sklonowaniu pobierz je poleceniem `git lfs pull`.

## Jak wstawić do Unity

1. Zainstaluj glTFast (`com.unity.cloud.gltfast`). Włóż `BoiskoSetup.cs` do `Assets/Editor` **przed** mapami, wtedy od razu dostaną dobre ustawienia importu.
2. Skopiuj cały folder `glb` razem z `tekstury` do projektu.
3. Utwórz pusty obiekt `BOISKO` i wstaw pod niego wszystkie moduły z pozycją (0; 0; 0), obrotem 0 i skalą 1. **Bez mnożnika skali miasta.**
4. Zaznacz `BOISKO` i wybierz Braxhorn > Boisko > 1. LOD, kolizje i wyzwalacze. Bez tego widać naraz wszystkie LOD, bryły kolizji i mokrą warstwę.
5. Wybierz 2. Dzien albo 3. Noc. Mokrą kostkę włącza punkt 4. Deszcz.

Docelowe miejsce w świecie: `BOISKO` na (1234; 0,2071; 746), obrót 0. Ulica jest po stronie +Z, park po stronie −Z. Wstawienie, wycięcie gruntu i podłączenie ulic robi integrator.
""")
json.dump(dict(uklad='Unity lokalny, metry, poczatek w swiecie (1234; 0.2071; 746)',punkty={k:dict(x=round(v[0],3),y=round(v[1],3),z=round(v[2],3),obrot_y=v[3]) for k,v in B['punkty'].items()},osie=V['osie'],wyciecie_gruntu=B['wyciecie']),open('out/punkty.json','w'),ensure_ascii=False,indent=1); print('RAPORT OK',round(mb),'MB')
