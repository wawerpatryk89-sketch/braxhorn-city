// Krokodyl: liczby zgodne z animacjami w Krokodyl.glb. Samo zachowanie jest w Wspolne/Czworonog.cs
public class Krokodyl : Czworonog
{
    static readonly float[] Chod = { 0f, 0.42f, 0.5f, 0.92f }, Bieg = { 0f, 0.03f, 0.5f, 0.53f };
    static readonly Odglos[] Je = new[] { new Odglos(1.15f, "Klapniecie", 1f), new Odglos(1.7f, "Kes", 1f), new Odglos(2.2f, "Kes", 0.9f), new Odglos(3.9f, "Zucie", 1f), new Odglos(4.95f, "Zucie", 0.9f) };
    static readonly Odglos[] Reakcja = new[] { new Odglos(0.3f, "Syk", 1f), new Odglos(1.86f, "Klapniecie", 1f), new Odglos(2.05f, "Warczenie", 0.8f) };
    static readonly Odglos[] Patrzenie = new[] { new Odglos(2.3f, "Pomruk", 1f) };
    public Krokodyl()
    {
        predkoscChodu = 0.65f; predkoscBiegu = 2.8f; zwrotChod = 32f; zwrotBieg = 70f;
        zauwaza = 7f; ucieka = 0f; promien = 14f;
    }
    /// Plywanie w miejscu: punkt zerowy zwierzecia musi byc na powierzchni wody, a przesuwa je Twoj skrypt (1.1 m/s). Odznacz "Samodzielne".
    public void Plyn(float sekundy) { Graj("Plywa", sekundy, .60f); }
    protected override float CyklChodu { get { return 1.25f; } }
    protected override float CyklBiegu { get { return 0.5f; } }
    protected override float[] FazyChodu { get { return Chod; } }
    protected override float[] FazyBiegu { get { return Bieg; } }
    protected override float CzasPatrzy { get { return 7f; } }
    protected override float CzasJe { get { return 7f; } }
    protected override float CzasReaguje { get { return 3.6f; } }
    protected override Odglos[] PrzyJedzeniu { get { return Je; } }
    protected override Odglos[] PrzyReakcji { get { return Reakcja; } }
    protected override Odglos[] PrzyPatrzeniu { get { return Patrzenie; } }
    protected override bool Drapieznik { get { return true; } }
}
