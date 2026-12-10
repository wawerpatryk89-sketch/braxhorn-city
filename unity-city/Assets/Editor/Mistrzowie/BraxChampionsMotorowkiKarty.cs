// MIASTO MISTRZÓW - the marina motorboats' cards. Owner 9.12.2026 21:17: "I trzeba dać w tym, w wypożyczalni, każdy ma ile mocy
// zrobić, każdy, żeby miał ileś mocy, numerek swój ... Ile koni ma, jaką prędkość osiąga i te motorówki mają być szybkie ... takie
// wyścigowe ogólnie zrób, nie? Wszystkie. Wiadomo, jedna lepsza od drugiej, ileś koni, wszystko ładnie, perfekt, gdzie wchodzisz
// do wypożyczalni i sobie wybierasz, chcesz taką, tyle koni". One card per berth L01-L10 in the berths' order
// (BraxChampionsHarbour.Motorowki): the number is the berth's, its engines x horsepower, its top speed (km/h) and the seconds it
// takes to reach it. 21:35: his Tripo boats off ("do wyjebania"). 23:12-23:16 his two new models (the racer and the Apex X12
// catamaran, two colours each) on berths 04-07: the racer a step over the classics, the catamaran the fastest of the marina;
// 10.12 berths 08-10 the two runabouts he sent from Sketchfab (22:31-22:32). Every boat its own power and speed.
// BraxChampionsHarbour runs each boat by its card and paints its number on both sides by the bow;
// BraxChampionsWypozyczalnia hangs the card under the boat's photograph.
public static class BraxChampionsMotorowkiKarty
{
    public static readonly (string nazwa, int silniki, int kmSilnika, int kmh, float doMax)[] Karty =
    {
        // (10.12 the berths mixed, five models two of each: the classic, the racer, the Apex X12, the runabouts, the Vortex R12 -
        // twin 400 / 550 hp supercharged outboards)
        ("KLASYK MAHOŃ", 2, 320, 82, 11f), ("RACER CZERWONY", 2, 600, 118, 8.6f), ("APEX X12 KOBALT", 2, 1100, 150, 7.4f),
        ("SPEEDSTER MAHOŃ", 2, 450, 100, 9.6f), ("VORTEX R12 KOBALT", 2, 400, 114, 8.8f),
        ("KLASYK HEBAN", 2, 360, 88, 10.7f), ("RACER CZARNY", 2, 700, 126, 8.2f), ("APEX X12 POMARAŃCZ", 2, 1350, 165, 6.9f),
        ("GRAN TURISMO HEBAN", 2, 500, 106, 9.3f), ("VORTEX R12 GRAFIT", 2, 550, 124, 8.4f),
    };
    /// <summary>The card of a berth id ("L01" -> 0).</summary>
    public static int Miejsce(string id) => id != null && id.Length > 1 && int.TryParse(id.Substring(1), out int n) ? ((n - 1) % Karty.Length + Karty.Length) % Karty.Length : 0;
    public static string Numer(int miejsce) => (miejsce + 1).ToString("00");
    /// <summary>"2 X 1100 KM" (the letter kit has no multiplication sign: X, as on a race sheet in capitals).</summary>
    public static string Moc(int miejsce) => Karty[miejsce].silniki + " X " + Karty[miejsce].kmSilnika + " KM";
    public static string Predkosc(int miejsce) => Karty[miejsce].kmh + " KM/H";
}
