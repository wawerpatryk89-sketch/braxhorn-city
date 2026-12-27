BRAXHORN C18    /    CHOPPER    /    model 3D do akceptacji

C18 to autorski, jednoosobowy chopper bez napisów i emblematów. Ma wiśniowy lakier z czarnymi polami i złotą linią, wydłużony widelec, szprychowe koła, pikowane siodło, żebrowany silnik V2 oraz dwa wydechy po prawej stronie. Po lewej stronie jest łańcuch złożony ze 118 ogniw. Na kierownicy znajduje się analogowy prędkościomierz wyskalowany w km/h.

Oglądanie
Model/Braxhorn_C18.glb zawiera pełną geometrię, osadzone materiały PBR i klip C18_Steering. Do oglądania potrzebna jest przeglądarka obsługująca animacje glTF 2.0. Klip trwa 9 sekund. Kierownica, lampa, przedni błotnik, widelec i przednie koło skręcają razem o 18° na każdą stronę. Podczas skrętu pochylenie ramy delikatnie się zmienia, aby opony pozostały przy podłożu.

Folder Podglad zawiera 14 ujęć studyjnych, planszę ze zbliżeniami podnóżków, dwa dodatkowe kadry kontrolne przy pełnym skręcie i 8-sekundowy film dookoła motocykla. Film przedstawia nieruchomy motocykl z kierownicą na wprost. Nie ma dźwięku. Kadry skrajnego skrętu pochodzą z klipu GLB.

Wymiary przy kołach na wprost
Długość                            2,631 m
Szerokość                          0,947 m
Wysokość                           1,431 m
Rozstaw osi                        1,926 m
Średnice obręczy                   przód 23″, tył 18″
Średnice zewnętrzne opon           przód 743 mm, tył 652 mm
Szerokości opon z detalami boku    przód 126 mm, tył 283 mm

Punktem odniesienia dla profilu opon były wymiary 130/60 VR 23 oraz 280/35 VR 18 w katalogu Avon Cobra Chrome. Wzór bieżnika jest własny.
https://www.avontyres.com/en-gb/tyres/cobra-chrome?cartype=motorcycle

Wariant do Unity 6 URP
Skrypt tworzy prefab z danych siatek .bytes i tekstur. Nie wymaga instalowania importera GLB. Nie dodaje obiektu do sceny.

1. Po akceptacji skopiuj podfolder BraxhornC18 z Assets do folderu Assets w projekcie z aktywnym URP.
2. Po wczytaniu skryptów wybierz Tools > Braxhorn > C18 - Create URP Prefab.
3. Prefab Braxhorn_C18.prefab powstanie w podfolderze GeneratedC18. Ponowne uruchomienie importera utworzy osobny folder.
4. Komponent Animation zawiera klip C18_Steering z wyłączonym automatycznym startem. Aby obejrzeć skręt w trybie Play, na instancji wywołaj GetComponent<Animation>().Play("C18_Steering").
5. Dodatkowy reflektor LowBeam jest podpięty pod widelec i domyślnie wyłączony. Materiał klosza ma własną emisję. Wygląd lakieru i chromu zależy od oświetlenia oraz odbić w scenie.

Jednostka długości wynosi jeden metr. W Unity przód motocykla wskazuje +Z, pion +Y. W GLB przód to −X, a pion +Y. Początek układu współrzędnych prefabu znajduje się na poziomie podłoża.

Ride — pochylenie maszyny przy skręcie
Ride/Steering — oś główki ramy. W układzie Unity kierunek osi lokalnej wynosi (0, 0.777146, −0.629320).
Ride/Steering/WheelFront — przednie koło z tarczą
Ride/WheelRear — tylne koło z tarczą i tylną zębatką
Ride/SideStand — boczna stopka w pozycji złożonej
Ride/Chassis, Ride/Saddle, Ride/V_Twin, Ride/Pipes, Ride/Drive — zespoły wizualne

Koła mają osobne punkty obrotu w środkach piast. W Unity ich lokalną osią toczenia jest X. Klip pokazowy animuje sam skręt z korekcją pochylenia. Koła nie toczą się w pokazie, a łańcuch, silnik, wskazówka prędkościomierza i stopka są statyczne. Projekt nie zawiera sterownika jazdy, fizyki, kolizji, kierowcy ani dźwięków.

Poziomy szczegółowości w wariancie Unity
LOD0    257 304 trójkąty     56 podsiatek
LOD1     74 666 trójkątów    28 podsiatek
LOD2     14 645 trójkątów    11 podsiatek
Pierwszy poziom służy do zbliżeń. Na ostatnim uproszczono m.in. opony, szprychy i dekoracje lakieru. Przed użyciem na telefonie sprawdź rzeczywistą wydajność i progi przełączania poziomów.

Weryfikacja
Model GLB sprawdzono walidatorem Khronos i wczytano do Blendera. Porównano pozycje wierzchołków LOD0 z plikiem GLB, sprawdzono indeksy siatek, odczyt tekstur, przeliczenie dwóch ścieżek animacji po 181 próbek oraz składnię C#. Nie wykonano kompilacji ani testu w edytorze Unity lub na Androidzie. Gra pozostała bez zmian.

Materiały
Na potrzeby Braxhorn opracowano materiały gumy i lakieru, fakturę pikowania oraz tarczę zegara. Własne elementy 3D i mapy uzupełniono o dostosowane materiały CC0.
Rob Tuytel, Poly Haven, Leather Red 02 — https://polyhaven.com/a/leather_red_02
ambientCG, Metal050C — https://ambientcg.com/view?id=Metal050C
ambientCG, Metal051B — https://ambientcg.com/view?id=Metal051B
https://polyhaven.com/license
https://docs.ambientcg.com/license/

Podnóżki
Dwa wysunięte do przodu podnóżki kierowcy z gumowymi rowkami mają po 134 mm długości części gumowej, a ich górna powierzchnia leży około 29 cm nad podłożem. Krótsze walce powyżej to końcówki dźwigni nożnych. Nie ma drugiego miejsca ani podnóżków dla pasażera. Stopka boczna jest oddzielnym elementem.

W końcowej wersji przesunięto wewnętrzne końce wsporników podnóżków do rur ramy. Planszę C18_Podnozki wyrenderowano po tej korekcie. Pozostałe ujęcia i film pokazują stan sprzed korekty. Położenie samych podnóżków się nie zmieniło.
