BRAXHORN X1000 R  |  sportowy motocykl jednoosobowy  |  V2

Model/Braxhorn_X1000R.glb zawiera model z nowym przodem. W każdym reflektorze jest jedna soczewka i światło dzienne z dwoma ostrymi zakończeniami. X1000 R ma czerwony lakier, owiewki z elementami z włókna węglowego, siodło z fakturą skóry i czerwonym szwem, dwa ryflowane podnóżki oraz osobne dźwignie obsługiwane stopami. Po prawej znajduje się pojedynczy wydech, po lewej łańcuch.

Podgląd
W folderze Podglad są zdjęcia i obrót kamery wokół motocykla. Dwa ujęcia ze słowem skret pokazują krańcowe pozycje przedniego koła z klipu X1000R_Steering. Klip trwa 9 sekund. Kierownica, widelec, błotnik i przednie koło skręcają o 13° w obie strony, a rama lekko zmienia pochylenie, żeby utrzymać opony na ziemi. Owiewka, reflektory i wyświetlacz pozostają przy ramie. W filmie 360° koło jest ustawione na wprost.

Wymiary modelu przy kierownicy na wprost
Długość 2,096 m   |   szerokość z lusterkami 0,955 m   |   wysokość 1,184 m
Rozstaw osi 1,466 m   |   opony o średnicy 600 i 660 mm   |   przednie tarcze 330 mm

Unity 6 URP
1. Przenieś folder Assets/BraxhornX1000R do Assets w projekcie z aktywnym URP.
2. Po wczytaniu skryptów wybierz Tools > Braxhorn > X1000R - Create URP Prefab.
3. Skrypt tworzy Braxhorn_X1000R.prefab w podfolderze GeneratedX1000R i zaznacza go w edytorze. Nie zmienia sceny. Ponowne użycie tworzy osobny folder.
4. Klip skrętu ma wyłączony automatyczny start. Na instancji można wywołać GetComponent<Animation>().Play("X1000R_Steering"). Dwa dodatkowe światła punktowe typu Spot, BeamLeft i BeamRight, są domyślnie wyłączone. Materiał LED ma emisję.

Jednostką jest metr. W Unity przód wskazuje +Z, pion +Y. W GLB przód wskazuje −X, pion +Y.
Ride/Steering jest węzłem skrętu, a lokalna oś skrętu w Unity to (0, 0.909961, −0.414693).
Ride/Steering/WheelFront i Ride/WheelRear mają punkty obrotu w piastach. Oś toczenia w Unity to lokalna X.
Ride/Chassis obejmuje nadwozie, silnik i osprzęt. Ride/Drive obejmuje m.in. łańcuch.

Poziomy szczegółowości w Unity
LOD0   264 524 trójkąty   31 podsiatek
LOD1    75 578 trójkątów  17 podsiatek
LOD2    21 281 trójkątów   9 podsiatek
Pełny bieżnik jest na LOD0. LOD1 i LOD2 mają uproszczone opony. Warianty z dalszej odległości zawierają mniej drobnych części.

Model wizualny do akceptacji. Zegar TFT, stopka i łańcuch są statyczne. Pakiet nie zawiera fizyki jazdy, kolizji, kierowcy ani dźwięku. Plik GLB ma osadzone tekstury. Importer korzysta bezpośrednio z danych siatek oraz map PBR. Wygląd lakieru, metalu i szkła zależy od oświetlenia i odbić.

Sprawdzono plik GLB, dane siatek, tekstury i zgodność 181 próbek obu ścieżek animacji. Importu w edytorze Unity i działania na Androidzie nie testowano.

Materiały
Własne mapy lakieru, gumy, splotu włókna węglowego i wyświetlacza połączono z dostosowanymi materiałami CC0.
Rob Tuytel, Poly Haven, Leather Red 02 — https://polyhaven.com/a/leather_red_02
ambientCG, Metal050C — https://ambientcg.com/view?id=Metal050C
ambientCG, Metal051B — https://ambientcg.com/view?id=Metal051B
https://polyhaven.com/license
https://docs.ambientcg.com/license/
