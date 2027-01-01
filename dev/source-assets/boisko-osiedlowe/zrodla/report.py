import json,os,hashlib,numpy as np,shutil,spec as S
from glbread import load_all
V=json.load(open('out/verify.json'));R=json.load(open('out/test_ruchu.json'));B=json.load(open('out/build.json')); N,G=load_all('out/glb'); by={n['name']:n for n in N}
f=lambda x,d=2:f'{x:.{d}f}'.replace('.',',').replace('-','−')
aux=lambda n:n['name'][:4] in('COL_','TRG_','OBRY')
rows='\n'.join(f'| {a} | {b} | {c} |' for a,b,c,_ in V['testy'])
osie='\n'.join(f"| `{o['wezel']}` | ({f(o['os'][0],3)}; {f(o['os'][1],3)}; {f(o['os'][2],3)}) | {o['yaw']:+d}° | `{o['klip']}` |".replace('-','−') for o in V['osie'] if 'Szafka' not in o['wezel'])
mod=[];tv=0
desc={'01':'murawa, linie, kostka, odwodnienie, ciągła kolizja gruntu','02':'ściany, dach, szyby, drzwi zewnętrzne, oprawy pod okapem','03':'ściany działowe, szafki, ławki, natryski, WC, apteczka, magazynek','04':'ogrodzenie, 2 furtki, brama serwisowa, szyld','05':'bramki, siatki, piłkochwyty, wyzwalacze goli','06':'trybuna, wiaty z ławkami, stolik sędziego, barierka','07':'6 masztów, klosze (emisja) i światła osobno','08':'tablica wyników, piłka, torba kapitana, chorągiewki','09':'punkty i obrys wycięcia gruntu'}
for fn,(g,a,ns) in G.items():
    v=[p['v'] for n in ns if n['prims'] and not aux(n) for p in n['prims']] or [p['v'] for n in ns for p in n['prims']]; v=np.vstack(v); s=v.max(0)-v.min(0); st=V['stat'][fn]
    mod.append(f"| `{fn}` | {desc[fn[7:9]]} | {f(s[0])} × {f(s[1])} × {f(s[2])} | {st['tri']:,} | {st['mat']} | {st['col']} |".replace(',','\u00a0' if False else ',').replace(f"{st['tri']:,}",f"{st['tri']:,}".replace(',',' ')))
pk='\n'.join(f'| {k} | {f(a)} × {f(b)} m | {f(c,1)} m² |' for k,(a,b,c) in V['pokoje'].items())
cut=' '.join(f'({f(x,1)}; {f(z,1)})' for x,z in B['wyciecie'])
tri=f"{V['suma_tri']:,}".replace(',',' '); od=R['slupek']['odbicie']
open('out/Raport_importu.md','w').write(f"""# Osiedlowe boisko z szatniami: raport z pierwszego odbioru

Etap 1: bryła, funkcjonalny rozkład, wymiary. Dziewięć plików GLB odczytałem ponownie i zmierzyłem siatkę. Współrzędne podaję w układzie Unity: X w prawo, Y w górę, +Z do ulicy. Odczyt odtwarza zasadę glTFast (odwrócona oś X). Walidator glTF Khronos: 0 błędów, 0 ostrzeżeń w każdym pliku. W edytorze Unity niczego nie uruchamiałem.

## Wymiary i sprawdzenia

| Element | Wymagane | Po imporcie |
|---|---|---|
{rows}

Wartości „założone” są moje, w zleceniu ich nie było. Światło drzwi i furtek jest liczone po otwarciu, razem z grubością skrzydła.

## Pawilon

| Pomieszczenie | W świetle ścian | Powierzchnia |
|---|---|---|
{pk}

## Wysokości wejść

| Miejsce | Lokalnie Y | Świat Y |
|---|---|---|
| Furtka od ulicy, furtka do parku, brama serwisowa | 0,000 | 0,2071 |
| Murawa, kostka, kraty odwodnienia | 0,000 (kraty −0,003) | 0,2071 |
| Progi i posadzka pawilonu | +0,015 | 0,2221 |

## Obrys wycięcia gruntu

Jeden wielokąt bez otworów, {f(S.CUT.area,1)} m² z 7392 m². Węzeł `OBRYS_Wyciecie_Gruntu` w `Boisko_09_Punkty.glb`, te same punkty w `punkty.json`. Kolejno (X; Z) lokalnie:

{cut}

Poza obrysem grunt, trawnik, chodnik i jezdnia zostają miejskie. Słupki ogrodzenia i cztery z sześciu masztów stoją w gruncie miasta. Nawierzchnia kończy się 0,5 m przed granicą działki od ulicy i od parku: ten pas dokłada integrator razem z podłączeniem.

## Części ruchome

Kolider jest dzieckiem ruchomego węzła. Każda część ma klip `Otworz_…` i `Zamknij_…` (1,2 s). Poza spoczynkowa to zamknięcie.

| Węzeł | Oś (Unity X; Y; Z) | Obrót Y | Klip |
|---|---|---|---|
{osie}
| `Szafka_Gosp_01…14_Drzwi`, `Szafka_Gosc_01…14_Drzwi` | dziecko szafki, oś na lewej krawędzi | −105° | `Szafka_…` |

- `Tablica_Wynikow` odłącza się jednym węzłem razem z cyframi i kolizją. Miejsce powrotu: `PUNKT_Tablica_Uchwyt`, czyli (5,50; 3,55; −30,85).
- `Torba_Kapitana` i `Pilka_Meczowa` mają własną kolizję.
- Siatki `Siatka_Bramka_Zachod` i `Siatka_Bramka_Wschod` mają kształty `Hit_Srodek`, `Hit_Zplus`, `Hit_Zminus`, a `Siatka_Pilkochwyt_…` kształt `Hit_Srodek`. Klip `Uderzenie_…` to ugięcie i powrót do zera. Drugi kanał UV, składowa X, to swoboda wierzchołka: 0 = krawędź przypięta, 1 = środek. Nadaje się do wag Cloth.

## Test ruchu z ponownego importu

Film `Test_ruchu_z_importu.mp4`. Pozycje, klipy i kolidery pochodzą z wczytanych plików GLB.

- Strzał: piłka 20,6 m/s, wyzwalacz gola zadziałał po {f(R['strzal']['gol'])} s, siatka ugięła się o {f(R['siatka']['max_ugiecie_m'])} m i wróciła do zera. Przypięta krawędź się nie ruszyła.
- Słupek: piłka {f(od['przed'],1)} m/s, po odbiciu {f(od['po'],1)} m/s, zmiana kierunku o {f(od['kat'],0)}°. Gola nie zaliczono.
- Trasa: {f(R['trasa']['dlugosc_m'],1)} m z szatni gospodarzy do środka pola, bez przerwy (w filmie ze ściętymi zakrętami, w tabeli po prostych 41,7 m). Najbliższa przeszkoda {f(R['trasa']['odstep_od_osi_m'])} m od osi, kapsuła potrzebuje 0,35 m.

Ruch piłki liczył skrypt testowy (odbicie sprężyste 0,74). W grze robi to fizyka Unity.

## Budowa

| Plik | Zawartość | Rozmiar X × Y × Z, m | Trójkąty | Materiały | Kolizje i wyzwalacze |
|---|---|---|---|---|---|
{chr(10).join(mod)}

Razem {tri} trójkątów i {V['suma_mat']} różnych materiałów. To siatka etapu 1, czyli przyszły LOD0 przed fazami i detalem. LOD1 i LOD2 jeszcze nie ma.

- Kolizje: `COL_BOX_` pudełko, `COL_CONVEX_` bryła wypukła, `COL_SPHERE_` kula, `COL_MESH_Grunt` jedna ciągła płyta. Wyzwalacze: `TRG_BOX_Gol_Zachod`, `TRG_BOX_Gol_Wschod`, aktywne dopiero, gdy cała piłka minie linię.
- Wnętrze wyłącza się węzłami `PAWILON_WNETRZE`, `RUCHOME_Wnetrze`, `SWIATLA_Wnetrze`, małe rekwizyty węzłem `REKWIZYTY`.
- Światła: 6 reflektorów na masztach po 414 cd, 5 opraw pod okapem po 9 cd, 8 lamp wewnątrz po 7 cd. Wartości startowe dla URP bez fizycznej ekspozycji. Emisja jest w osobnych węzłach `…Klosz…` i `Tablica_Cyfry`.
- Punkty: `PUNKT_Gosp_01…07`, `PUNKT_Gosc_01…07`, `PUNKT_Sedzia`, `PUNKT_Lawka_Gosp/Gosc_01…07`, `PUNKT_Trener_…`, `PUNKT_Zmiana_…`, `PUNKT_Widz_01…60`, `PUNKT_Wozek_1…2`, `PUNKT_Torba_Kapitana`, `PUNKT_Spozniony_Zawodnik`, `PUNKT_Trasa_01…07`, `PUNKT_Wejscie_…`, `PUNKT_Wjazd_Serwis`. Pełna lista ze współrzędnymi w `punkty.json`.

## Tekstury w tym etapie

Tylko dwie, obie policzone od razu w 4096 × 4096, bez powiększania, własne (kod w `zrodla/textures.py`), bez obcych licencji:

| Plik | Kanały | Skala |
|---|---|---|
| `BO_Siatka_BaseColorAlpha_4K.png` | RGB kolor sRGB, A krycie (liniowe) | kafel 0,96 m, oczko 12 cm |
| `BO_Panel_BaseColorAlpha_4K.png` | RGB kolor sRGB, A krycie (liniowe) | kafel 1,00 m, oczko 5 × 20 cm |

Pozostałe materiały to jednolite kolory bryły. Pierwszy kanał UV jest w metrach (1 jednostka = 1 m), więc docelowe wzory zachowają skalę świata. W siatkach i panelach UV odpowiada kaflowi tekstury.

Przeliczenie na Unity URP: gładkość = 1 − chropowatość.

## Czego jeszcze nie ma (etap 2)

- materiały PBR 4K, atlasy detali, maska zwilżenia, próby z 0,5 / 2 / 30 m;
- ślady po korkach, wydeptane pola bramkowe, granulat przy odpływie, mokre ślady pod ławką;
- fazy na krawędziach i drobny detal, LOD1 i LOD2;
- na renderach po deszczu mokra nawierzchnia jest tylko w podglądzie, nie w GLB.
""")
open('out/README.md','w').write(f"""# Osiedlowe boisko z szatniami (między apartamentami T04 i T05)

**Etap 1, do pierwszego odbioru: bryła z funkcjonalnym rozkładem i sprawdzone wymiary.** To jeszcze nie jest gotowy model do gry. Działka 88 × 84 m, zrobione w Blenderze 5.3.1 dla Unity URP na PC. Nie jest wstawione do miasta, projekt główny bez zmian.

- `glb/`: 9 modułów GLB z kolizjami i klipami ruchu. Wszystkie mają ten sam początek układu.
- `Boisko_Osiedlowe.blend`: plik roboczy, sceny `DZIEN` i `NOC`. Kolekcje `REF_…` to podgląd (manekiny, domy, drzewa), nie eksportować.
- `Boisko_Rzut_wymiary.pdf`: rzut działki i pawilonu z wymiarami, wejściami i zapleczem.
- `Raport_importu.md`: wymiary po ponownym imporcie, osie, nazwy, trójkąty, obrys wycięcia, lista rzeczy na etap 2.
- `Test_ruchu_z_importu.mp4`: furtka, brama, trasa z szatni, strzał, odbicie od słupka, odłączana tablica.
- `BoiskoSetup.cs`: skrypt do `Assets/Editor`. Kompiluje się z bibliotekami Unity 2021.1, nie był uruchamiany w edytorze.
- `punkty.json`: punkty, osie i obrys wycięcia gruntu.

**Szare bloki, drzewa, ulica i kolorowe manekiny na zdjęciach to atrapy tylko do podglądu. Nie ma ich w plikach GLB i nie idą do gry.** Domy T04 i T05 zostają te, które są już w mieście.

- `tekstury/`, `widoki/`, `zrodla/`: mapy źródłowe, rendery, skrypty budowy.

Pliki tego etapu są małe i leżą w zwykłym gicie, bez LFS. Mapy 4K z etapu 2 trafią do LFS, jak w innych modułach.

## Jak obejrzeć w Unity

1. Zainstaluj glTFast (`com.unity.cloud.gltfast`) i wrzuć folder `glb` do projektu testowego.
2. Utwórz pusty obiekt `BOISKO` i wstaw pod niego wszystkie 9 modułów z pozycją (0; 0; 0), obrotem 0 i skalą 1. **Bez mnożnika skali miasta.**
3. Włóż `BoiskoSetup.cs` do `Assets/Editor`, zaznacz `BOISKO` i wybierz Braxhorn > Boisko > 1. Kolizje i wyzwalacze. Bez tego widać bryły kolizji.
4. Wybierz 2. Dzien albo 3. Noc.

Docelowe miejsce w świecie: `BOISKO` na (1234; 0,2071; 746), obrót 0. Ulica jest po stronie +Z, park po stronie −Z. Wstawienie, wycięcie gruntu i podłączenie ulic robi integrator.
""")
json.dump(dict(uklad='Unity lokalny, metry, poczatek w swiecie (1234; 0.2071; 746)',punkty={k:dict(x=round(v[0],3),y=round(v[1],3),z=round(v[2],3),obrot_y=v[3]) for k,v in B['punkty'].items()},osie=V['osie'],wyciecie_gruntu=B['wyciecie']),open('out/punkty.json','w'),ensure_ascii=False,indent=1)
