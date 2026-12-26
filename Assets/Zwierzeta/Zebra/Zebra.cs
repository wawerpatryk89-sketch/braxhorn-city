// Zebra: liczby zgodne z animacjami w Zebra.glb. Samo zachowanie jest w Wspolne/Czworonog.cs
public class Zebra : Czworonog
{
    static readonly float[] Chod = { 0f, 0.22f, 0.5f, 0.72f }, Bieg = { 0f, 0.12f, 0.4f, 0.54f };
    static readonly Odglos[] Je = new[] { new Odglos(0.9f, "Skubanie", 1f), new Odglos(1.9f, "Skubanie", 1f), new Odglos(2.9f, "Skubanie", 1f), new Odglos(3.8f, "Skubanie", 1f), new Odglos(5.1f, "Zucie", 1f), new Odglos(6f, "Zucie", 1f), new Odglos(6.8f, "Zucie", 0.8f) };
    static readonly Odglos[] Reakcja = new[] { new Odglos(0.55f, "Szczek", 1f), new Odglos(2.25f, "Parskniecie", 0.8f) };
    static readonly Odglos[] Patrzenie = new[] { new Odglos(3.2f, "Parskniecie", 0.8f) };
    public Zebra()
    {
        predkoscChodu = 1.2f; predkoscBiegu = 8.5f; zwrotChod = 50f; zwrotBieg = 95f;
        zauwaza = 11f; ucieka = 6f; promien = 30f;
    }
    protected override float CyklChodu { get { return 1.06f; } }
    protected override float CyklBiegu { get { return 0.46f; } }
    protected override float[] FazyChodu { get { return Chod; } }
    protected override float[] FazyBiegu { get { return Bieg; } }
    protected override float CzasPatrzy { get { return 6.4f; } }
    protected override float CzasJe { get { return 8f; } }
    protected override float CzasReaguje { get { return 3.2f; } }
    protected override Odglos[] PrzyJedzeniu { get { return Je; } }
    protected override Odglos[] PrzyReakcji { get { return Reakcja; } }
    protected override Odglos[] PrzyPatrzeniu { get { return Patrzenie; } }
    protected override bool Drapieznik { get { return false; } }
}
