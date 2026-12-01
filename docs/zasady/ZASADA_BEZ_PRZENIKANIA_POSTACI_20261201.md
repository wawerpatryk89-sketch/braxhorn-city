# ZASADA: postacie nie przenikają — dla KAŻDEJ postaci w grze (właściciel, 1.12.2026, 23:02)

Dotyczy wszystkich rejonów (OBÓZ, MIASTO R1, OSIEDLE, MIASTO MISTRZÓW, Arena) i wszystkich wykonawców.

## Słowa właściciela

> „Do każdej postaci, która będzie w grze, blokada przenikania przez ciało. Że jeżeli dojdzie ręka, powiedzmy, do
> serca, przykładowo, to nie wejdzie w ciało, tylko dojdzie do niej i dalej nie przejdzie. To trzeba stworzyć
> globalnie pod każdą postać, która będzie w grze. Zapisz gdzieś to ogół dostępne dla każdego, że to było wiadome
> na potem. I też się zastosuj.”

## Co to znaczy

1. Ręka, noga, głowa ani żaden sprzęt trzymany przez postać **nie wchodzi w ciało** — ani cudze, ani własne.
   Kończyna dochodzi do powierzchni i tam się zatrzymuje albo ześlizguje.
2. To samo dla sprzętu: pięść / stopa nie przechodzi przez tarczę, worek, gruszkę, linę ringu, ścianę.
   Sprzęt miękki (tarcza, worek) **ustępuje** pod ciosem — nie jest przebijany.
3. Obowiązuje każdą postać, która trafi do gry — istniejące (Brax, Nyxa, zawodnicy Areny, NPC) i przyszłe (trener
   obozu). Nie robi się tego osobno „pod jedną scenę”: jeden wspólny mechanizm, postać dostaje go automatycznie.
4. Nie wymaga tworzenia postaci ani animacji od nowa — animacje zostają, mechanizm je koryguje.

## Wymagania techniczne (wspólne)

- **Strefy ciała** dopasowane do anatomii konkretnej postaci, liczone automatycznie z jej siatki i wag kości (głowa,
  szyja, klatka, brzuch, miednica, ramiona, przedramiona, dłonie, uda, golenie, stopy; rogi, ogon i włosy, jeśli są).
  Nie jedna kapsuła na całą postać i nie rozmiary „na oko” — Brax i Nyxa mają zupełnie inne obwody.
- **Korekta ruchu** po animacji, przed wyświetleniem klatki: jeśli dłoń / stopa / łokieć / kolano wchodzi w strefę,
  cel kończyny jest wypychany na powierzchnię strefy i kończyna ustawiana przez IK (łokieć i kolano zginają się jak
  zawias, bez wykręcania). Cios trafia i zatrzymuje się na powierzchni.
- **Sprzęt miękki** ustępuje o głębokość kontaktu do ustalonego maksimum, potem cios się kończy.
- **Rekwizyty w rękach** (tarcze, łapy, rękawice) liczą się jak część ciała tego, kto je trzyma.
- Wydajność na telefonie: strefy to proste bryły (kapsuły / kule), bez kolizji siatka–siatka w grze.

## Odbiór (każdy wykonawca, przed zdjęciami do akceptacji)

- Pozy i ułożenia ustawiane z kodu (IK, sceny treningu) sprawdza się **na pełnych siatkach postaci, klatka po klatce**,
  nie na punktach kości — but ma ponad 10 cm grubości, pięść 6–9 cm przed kością knykcia.
- Próg: nic nie wchodzi głębiej niż 5 mm (poza sprzętem miękkim, który ustępuje).
- W raporcie liczby z kontroli, nie „wygląda dobrze”. Czego nie da się sprawdzić bez telefonu (ruch w grze) — napisać.

## Stan na 2.12.2026

| miejsce | stan |
|---|---|
| Globalny mechanizm w Unity (strefy + korekta IK dla każdej postaci) | **nie istnieje** — do zrobienia jako jeden wspólny system |
| OBÓZ — trening na tarczach (Nyxa trzyma, Brax bije) | ułożenia i dane **spełniają** zasadę w pomiarze na siatkach (niżej); ruch w grze do sprawdzenia na telefonie |
| OBÓZ — narzędzie kontroli | `unity-tools/oboz/tarcze/bez_przenikania.py` (pełne siatki, klatka po klatce) |
| OBÓZ — pozostałe ćwiczenia i sparingi | niesprawdzone |

Pomiar treningu na tarczach (`python3 bez_przenikania.py <SourceData Areny>`), w centymetrach — wszystko 0,0 poza szczeliną:

| cios | Brax w tarczy przed trafieniem | szczelina przy trafieniu | Brax w tarczy po trafieniu | Brax w Nyxie | Nyxa w tarczy | tarcza w tarczy |
|---|---|---|---|---|---|---|
| lewy prosty | 0,0 | 0,4 | 0,0 (tarcza ustępuje 1,5) | 0,0 | 0,0 | 0,0 |
| prawy prosty | 0,0 | 0,4 | 0,0 | 0,0 | 0,0 | 0,0 |
| hak na korpus | 0,0 | 0,0 | 0,0 (cios kończy się na tarczy) | 0,0 | 0,0 | 0,0 |
| kopnięcie wysokie | 0,0 | 0,5 | 0,0 (cios kończy się na tarczy) | 0,0 | 0,0 | 0,0 |
| kopnięcie niskie | 0,0 | 0,4 | 0,0 | 0,0 | 0,0 | 0,0 |

Jak to zrobione (wzór dla innych scen):
- tarcza ustawiana pod **powierzchnię** pięści / buta z siatki postaci, nie pod punkt kości; dosuwana, aż w klatkach dojścia nic w nią nie wchodzi i dotyka kończyny;
- po trafieniu tarcza ustępuje razem z ręką o tabelę z siatki (klatka po klatce), najwyżej tyle, ile jest wolnego miejsca przed ciałem trzymającego; głębiej cios się kończy — poza bijącego ma twardą granicę (`BraxObozZawodnik.GranicaPozy`);
- zły przycisk = brak ciosu (cios obok tarczy szedłby w trzymającego);
- trzymający staje tak (odległość, krok w bok, przysiad), żeby tarcza nie wchodziła w jego ciało ani w drugą tarczę.

Pomiar sprzed poprawki (commit f35d3293): stopa przechodziła przez całą poduszkę (11 cm), pięść 3–5 cm, tarcza w ciele Nyxy do 11 cm.
