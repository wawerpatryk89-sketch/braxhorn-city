# Zlecenie: bokserski szlafrok Braxa (życzenie 290)

Miasto Mistrzów, Windows, Unity 6.7, URP. Szlafrok na wejście do klatki. Brax wychodzi w nim z tunelu i zrzuca go tuż przed klatką.

**Czego nie ruszać:** samego Braxa. Bez zmian w jego ciele, twarzy, rogach, stroju i teksturach. Oddajesz osobny model zakładany na niego.

## Wygląd
- Długi szlafrok bokserski do połowy łydki, z przodu rozcięty, wiązany szerokim pasem.
- Czarna satyna z prawdziwymi fałdami, zielona lamówka (#8CFF46) na kapturze, rękawach, pasie i dole.
- **Kaptur na głowie, z dwoma obszytymi otworami na rogi.** Rogi wychodzą na zewnątrz i nie przebijają materiału. Twarz widać, oczy w cieniu kaptura.
- Szerokie rękawy do nadgarstka, dłonie i rękawice wolne.
- Na plecach duża głowa byka z logo BRAXHORN i napis BRAX, haft, nie naklejka. Mały byk na piersi.
- Materiał matowy do półmatu, bez białych odblasków.

## Technicznie
- Dwa pliki: `Szlafrok_Brax.fbx` (założony, na szkielecie Braxa, te same nazwy kości) i `Szlafrok_Rzucony.fbx` (sam, bez ciała, do leżenia na podłodze).
- Do 25 tysięcy trójkątów, siatka z obu stron, tekstury 4096: kolor, normal, mask. Własny materiał URP/Lit.
- Dół, rękawy i kaptur gotowe pod Unity Cloth: osobna grupa wierzchołków `luzne` (0 = trzyma się ciała, 1 = całkiem luźne).
- Ruch zrzucania: `Szlafrok_Zrzut.fbx`, 2–2,5 s przy 30 kl/s. Materiał zsuwa się z barków, leci do tyłu i opada. Tylko tkanina. Ruchu Braxa nie robić.
- Nic nie przenika przez ciało w chodzie, truchcie i przy rękach w górze.

## Oddanie
Zamknięta paczka na nowej gałęzi `miasto-szlafrok`, nazwa `szlafrok-brax`, tak samo jak auta i busy. Do tego pięć zdjęć: przód, tył, bok, kaptur z bliska, plecy z bliska. Otwartych plików nie dawać do publicznego repozytorium.
