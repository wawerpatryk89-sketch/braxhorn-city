# Drążek i lina — źródła prób Blender

Plik blend zawiera 61 klatek podciągnięcia i 73 klatki dwóch przechwytów na linie.
Wariant referencyjny powstał na szkielecie z Warming Up.fbx z paczki animacje pozycja A.zip.
Zweryfikowano po ponownym otwarciu w Blenderze 4.3: w czasie podciągnięcia oba nadgarstki
trzymają punkty chwytu, a na linie ręce zmieniają wysokość na przemian. Biodra wracają do
wysokości początkowej na drążku i unoszą się pomiędzy przechwytami na linie.

Pomiar dotyczy nadgarstków, a nie kontaktu palców ani samokolizji siatki.
To materiał do dopasowania do modelu Braxa. Eksport jego szkieletu i siatki
jest w artefakcie Areny v271 o rozmiarze 837 MB. Limit pobierania wynosi 512 MiB.
Próbne klipy nie są importowane przez Unity ani podłączone do stanowisk.

Skrypt przyjmuje docelowy model FBX ze szkieletem Mixamo i zachowuje pozycję wiązania.
Uruchomienie: blender -b --python drazek_i_lina.py -- model.fbx katalog_wyniku
