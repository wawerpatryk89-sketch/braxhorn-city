// Slon: liczby zgodne z animacjami w Slon.glb. Samo zachowanie jest w Wspolne/Czworonog.cs
public class Slon : Czworonog
{
    static readonly float[] Chod = { 0f, 0.2f, 0.5f, 0.7f }, Bieg = { 0f, 0.22f, 0.5f, 0.72f };
    static readonly Odglos[] Je = new[] { new Odglos(1.1f, "Trawa", 0.9f), new Odglos(1.5f, "Trawa", 0.8f), new Odglos(4.1f, "Zucie", 1f), new Odglos(5.4f, "Zucie", 1f), new Odglos(6.8f, "Zucie", 0.9f) };
    static readonly Odglos[] Reakcja = new[] { new Odglos(0.65f, "Trabienie", 1f) };
    static readonly Odglos[] Patrzenie = new[] { new Odglos(1.2f, "Pomruk", 1f) };
    public Slon()
    {
        predkoscChodu = 1.1f; predkoscBiegu = 3.2f; zwrotChod = 28f; zwrotBieg = 45f;
        zauwaza = 12f; ucieka = 5f; promien = 30f;
    }
    protected override float CyklChodu { get { return 2f; } }
    protected override float CyklBiegu { get { return 0.95f; } }
    protected override float[] FazyChodu { get { return Chod; } }
    protected override float[] FazyBiegu { get { return Bieg; } }
    protected override float CzasPatrzy { get { return 8f; } }
    protected override float CzasJe { get { return 9f; } }
    protected override float CzasReaguje { get { return 4.6f; } }
    protected override Odglos[] PrzyJedzeniu { get { return Je; } }
    protected override Odglos[] PrzyReakcji { get { return Reakcja; } }
    protected override Odglos[] PrzyPatrzeniu { get { return Patrzenie; } }
    protected override bool Drapieznik { get { return false; } }
}
