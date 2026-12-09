// MIASTO MISTRZÓW - the marina motorboats' cards. Owner 9.12.2026 21:17: "I trzeba dać w tym, w wypożyczalni, każdy ma ile mocy
// zrobić, każdy, żeby miał ileś mocy, numerek swój ... Ile koni ma, jaką prędkość osiąga i te motorówki mają być szybkie ... takie
// wyścigowe ogólnie zrób, nie? Wszystkie. Wiadomo, jedna lepsza od drugiej, ileś koni, wszystko ładnie, perfekt, gdzie wchodzisz
// do wypożyczalni i sobie wybierasz, chcesz taką, tyle koni". One card per berth L01-L10 in the berths' order
// (BraxChampionsHarbour.Motorowki): the number is the berth's, its engines x horsepower, its top speed (km/h) and the seconds it
// takes to reach it. 21:35: his Tripo boats off ("do wyjebania") - the classic on every berth, each stronger than the one
// before, until his new models come (a line per boat then). BraxChampionsHarbour runs each boat by its card and paints its number on both sides by the bow;
// BraxChampionsWypozyczalnia hangs the card under the boat's photograph.
public static class BraxChampionsMotorowkiKarty
{
    public static readonly (string nazwa, int silniki, int kmSilnika, int kmh, float doMax)[] Karty =
    {
        ("KLASYK MAHOŃ", 2, 320, 82, 11f), ("KLASYK HEBAN", 2, 360, 88, 10.7f), ("KLASYK JASNY", 2, 400, 94, 10.4f),
        ("KLASYK MAHOŃ", 2, 450, 100, 10.1f), ("KLASYK HEBAN", 2, 500, 106, 9.8f), ("KLASYK JASNY", 2, 560, 112, 9.5f),
        ("KLASYK MAHOŃ", 2, 620, 118, 9.2f), ("KLASYK HEBAN", 2, 690, 125, 8.9f), ("KLASYK JASNY", 2, 760, 132, 8.6f),
        ("KLASYK MAHOŃ", 2, 850, 140, 8.3f),
    };
    /// <summary>The card of a berth id ("L01" -> 0).</summary>
    public static int Miejsce(string id) => id != null && id.Length > 1 && int.TryParse(id.Substring(1), out int n) ? ((n - 1) % Karty.Length + Karty.Length) % Karty.Length : 0;
    public static string Numer(int miejsce) => (miejsce + 1).ToString("00");
    /// <summary>"2 X 1100 KM" (the letter kit has no multiplication sign: X, as on a race sheet in capitals).</summary>
    public static string Moc(int miejsce) => Karty[miejsce].silniki + " X " + Karty[miejsce].kmSilnika + " KM";
    public static string Predkosc(int miejsce) => Karty[miejsce].kmh + " KM/H";
}
