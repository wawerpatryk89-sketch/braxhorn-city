# Osiedle szeregowe – paczka do Unity

Unity 2021.3 lub nowsze, najlepiej Unity 6 z URP. Na PC.

## Start

1. Assets > Import Package > Custom Package… i wybierz `Osiedle.unitypackage`. Import trwa kilka minut.
2. W górnym menu wybierz **Osiedle > Zbuduj wszystko**. Powstaną materiały, prefaby i scena.
3. Otworzy się scena `Assets/Osiedle/Sceny/Osiedle.unity`. Wciśnij Play.

Światła: w URP ustaw Rendering Path na **Forward+** (w Unity 6 na PC to ustawienie domyślne). Przy zwykłym Forward część lamp w pokoju może nie świecić.

Obraz bliższy renderom da wypalone oświetlenie (Lighting > Generate Lighting). Wcześniej zaznacz w modelach Generate Lightmap UVs, a dużym obiektom ustaw Contribute GI.

## Sterowanie

| Klawisz | Działanie |
|---|---|
| WASD, mysz | ruch i rozglądanie |
| Shift, Ctrl, Spacja | bieg, kucanie, skok |
| E | użyj: otwórz, zapal, usiądź, podnieś, wsiądź na rower |
| lewy przycisk myszy | rzuć trzymany przedmiot |
| F, N | latarka, dzień i noc |
| Esc | uwolnij kursor |

## Foldery

- `Modele` – FBX. Każda ruchoma część jest osobnym obiektem z punktem obrotu w zawiasie.
- `Tekstury` – `_A` kolor, `_N` normalne, `_M` maska (R metal, A gładkość).
- `Dane` – opis części: typ, oś, kąt, grupa świateł.
- `Skrypty` – logika. Drzwi, szuflady i okna obsługuje `Ruchomy.cs`.
- `Editor` – budowanie prefabów i sceny.

## Własne elementy

Dodaj do obiektu `Ruchomy`, ustaw oś i zakres, dołóż collider. Nowy typ interakcji: klasa dziedzicząca po `Interakcja`.

## Co jest nieruchome

Zmywarki, pralki i samochodów nie ma. Ekspres do kawy, regały, obrazy, zasłony i ogrodzenia to zwykłe obiekty bez animacji. Latarnie zapalają się tylko nocą. Książek na półkach nie da się wyjąć.

## Licencje

Modele drobnych mebli i roślin doniczkowych, skany materiałów i niebo: Poly Haven i ambientCG, CC0 (wolno używać komercyjnie, bez podpisu).
