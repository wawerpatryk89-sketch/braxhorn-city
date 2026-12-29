# RUCH ZWIERZĄT I LUDZI — jak to robić

Zasada właściciela (29.12.2026, 14:41): „Nic nie robisz na oko, tylko i wyłącznie dokumentacja Unity od wszystkiego… animację każdą jedną i obliczenia.”

## Zanim klip wejdzie do gry
1. **Wzór:** prędkość, długość kroku, ile czasu łapa stoi i kąty stawów bierzemy z pomiarów prawdziwego zwierzęcia, z podanym źródłem. Tygrys: Day i Jayne 2007, J. Exp. Biol. 210:642–654.
2. **Łapa stoi w miejscu**, dopóki dotyka ziemi. Nogę liczy się od łapy do biodra (odwrotna kinematyka), nie odwrotnie.
3. **Miary, które klip musi spełnić:**
   - ślizg łapy w jednym podparciu najwyżej 2,5 cm przy wielkości 1 (`slizg.py`, liczony na punkcie styku, nie na kości);
   - żadna część ciała nie wchodzi w ziemię głębiej niż 1,5 cm i nie wisi, gdy ma leżeć;
   - noga nie jest wyprostowana bardziej niż 0,96 długości;
   - skóra rozciągnięta ponad półtora raza najwyżej na 3 % krawędzi;
   - szew pętli 0 mm.
4. **Obejrzeć** rysunek z boku, z przodu i z ukosa (`render.py`), dopiero potem wgrywać.

## W Unity
- Chody tego samego zwierzęcia mają wspólną fazę (0 = lewa tylna dotyka ziemi) i idą w jednym takcie. Tak każe dokumentacja Blend Trees: klipy muszą mieć te same chwile stóp w czasie znormalizowanym. W kodzie: `Zwierze.Odmiany`, `Klip`, `TempoKlipu`.
- Tempo klipu = prędkość zwierzęcia / prędkość klipu. Bez tego łapy jadą po ziemi.
- Import: drżenie stóp bierze się z usuwania klatek (Rotation Error). Zmniejszyć błąd, nie wyłączać całkiem. Ludzie: Foot IK, Loop Pose, 4 kości na punkt skóry.
- Nowe klipy idą do pliku `<Zwierze>_Ruch.glb` obok modelu, potem polecenie pilota `klipy`. Oryginał zostaje, więc zawsze można wrócić.
- Drobne ruchy (uszy, łapa w górze, mycie, zadyszka, paszcza, patrzenie) dokłada `Postawa.cs`, a co zwierzę robi i po co, mówi `<Gatunek>Dzien.cs`.

## Po wgraniu
- Obejrzeć w grze z bliska i zmierzyć jeszcze raz (`zwyspa seria nazwa n` daje kolejne klatki). Dopóki tego nie ma, w dzienniku stoi „w grze nieobejrzane”.

Narzędzia: `ruch-narzedzia/` (Python, bez modeli). Wzór gotowego gatunku: tygrys.
