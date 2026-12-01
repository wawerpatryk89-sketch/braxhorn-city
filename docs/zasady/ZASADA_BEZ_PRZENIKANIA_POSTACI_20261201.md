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

## Stan na 1.12.2026

| miejsce | stan |
|---|---|
| Globalny mechanizm w Unity (strefy + korekta IK dla każdej postaci) | **nie istnieje** — do zrobienia jako jeden wspólny system |
| OBÓZ — trening na tarczach (Nyxa trzyma, Brax bije), commit f35d3293 | **nie spełnia**, pomiar niżej |
| OBÓZ — narzędzie kontroli | `unity-tools/oboz/tarcze/bez_przenikania.py` (pełne siatki, klatka po klatce) |

Pomiar treningu na tarczach (`python3 bez_przenikania.py <SourceData Areny>`), w centymetrach:

| cios | Brax w poduszce tarczy przed trafieniem / po | kończyna Braxa w ciele Nyxy | ciało Nyxy w jej tarczy |
|---|---|---|---|
| lewy prosty | 3,0 / 3,0 | 0 | 0 |
| prawy prosty | 3,6 / 3,7 | 0 | 0 |
| hak na korpus | 4,9 / 2,6 | 0 | 9,9 |
| kopnięcie wysokie | 11,0 / 10,9 (stopa przechodzi przez całą poduszkę) | 2,5 | 11,0 |
| kopnięcie niskie | 10,9 / 11,0 (stopa przechodzi przez całą poduszkę) | 0 | 0 |

Przyczyna: tarcza była ustawiana pod punkt kości (knykieć, środek stopy) + 3 cm, a nie pod powierzchnię pięści / buta;
tarcze i ręce Nyxy sprawdzane tylko względem osi jej tułowia i głowy, bez ud, rogów i włosów.
