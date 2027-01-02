# Auta do podmiany · 2.01.2027

Polecenie właściciela (2.01.2027, 17:31): wszystkie poprawione auta podmienić, a po podmianie stare usunąć.

Nowe wersje są w paczkach `auta-poprawki` (wersja z 03:45) i `auta-k6` na gałęzi `miasto-auta-poprawki`. Sposób włożenia opisuje `CZYTAJ.md` w każdej paczce.

## Podmienić

Po zrobieniu wpisać X w ostatnich kolumnach.

| Auto | Plik modelu | Gdzie stoi | Podmienione | Stare usunięte |
|---|---|---|---|---|
| BRAXHORN E7 | `E7` | salon | | |
| BRAXHORN SHOOTING BRAKE GT | `GT4` | salon | | |
| BRAXHORN S9 | `S9` | salon | | |
| BRAXHORN GRAN COUPÉ | `grancoupe_bx10019` | salon, ruch | | |
| BRAXHORN HYPER GT | `hypergt_bx10018` | salon, ruch | | |
| BRAXHORN VANTA X | `vanta_bx10020` | salon | | |
| BRAXHORN R9 SPYDER | `r9_bx10021` | salon | | |
| BRAXHORN GRAPHITE | `graphite_bx10014` | salon, ruch | | |
| BRAXHORN ROADSTER METALIK | `metalik_bx10010` | salon, ruch | | |
| Policja BX 10001 | `policja_bx10001` | miasto | | |
| Policja BX 10002 i kombi (2) | `policja_bx10002` | miasto | | |
| Policja SPKP BX 10003, obie sztuki | `spkp_bx10003` | miasto | | |
| Star 200 | `klasyk_star_zielony` | klasyki | | |
| Star 28 | `klasyk_star_pomaranczowy` | klasyki | | |
| Syrena 105 niebieska | `klasyk_syrena_niebieska` | klasyki | | |
| Żuk | `klasyk_zuk_bus` | klasyki | | |
| Nysa (tylko miejsce kierowcy) | `nysa_milicja_gpt` | klasyki | | |

Nowe auto, niczego nie zastępuje: **BRAXHORN K6** (`k6_bx10027`), salon.

Auta mieszkańców w ruchu dostają nowe wersje po ponownym wygenerowaniu życia miasta.

Żuk też idzie do podmiany, ale z bliska dalej wygląda słabo. Trzymać go na dalszym planie, docelowo potrzebny jest nowy model.

## Po podmianie usunąć stare

Najpierw sprawdzić w Unity, że nowe auto stoi na miejscu, otwiera drzwi i da się do niego wsiąść. Potem usunąć:

1. stare auto ze sceny, jeśli zostało obok nowego. W jednym miejscu ma stać jedna sztuka;
2. starsze wersje paczki `auta-poprawki` (z 00:45, 01:35 i 02:55) pobrane na komputer;
3. kopię sceny sprzed podmiany, gdy właściciel obejrzy nowe auta.

Jeśli starsza wersja paczki była już włożona do projektu, usunąć też folder `Assets/Braxhorn/AutaPoprawki/Siatki` i postawić te auta od nowa. Bez tego może zostać stara siatka, bo program bierze gotową, gdy ma tyle samo punktów.

## Nie usuwać

- **Oryginalnych plików GLB poprawionych aut.** Nowe wersje powstają z nich przy każdym budowaniu sceny. Bez oryginału auto się nie zbuduje.
- Aut bez zmian: B69, GT V5, K88, V77, S62, S2 Spider, Roadster, Imperial, karetka, taxi, radiowóz P4 M 214, Fiat 125p, oba 126p, Polonez, Syrena 105 (FSM), oba Trabanty.

## Na koniec

Jeśli w projekcie jest już główne wsiadanie do aut (gałąź `ruchy-postaci`, paczka `ruchy-postaci-v2`), po podmianie uruchomić menu **BRAXHORN → Auta → Zmierz auta w scenie**. Pomiar trzeba powtórzyć po każdej zmianie modelu.

Nowe auta nie były jeszcze uruchamiane w Unity.
