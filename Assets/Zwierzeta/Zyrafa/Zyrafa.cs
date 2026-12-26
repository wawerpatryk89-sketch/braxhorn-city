// Zyrafa: liczby zgodne z animacjami w Zyrafa.glb. Samo zachowanie jest w Wspolne/Czworonog.cs
public class Zyrafa : Czworonog
{
    static readonly float[] Chod = { 0f, 0.14f, 0.5f, 0.64f }, Bieg = { 0f, 0.12f, 0.44f, 0.57f };
    static readonly Odglos[] Je = new[] { new Odglos(1.7f, "Liscie", 1f), new Odglos(2.6f, "Zucie", 1f), new Odglos(3.5f, "Zucie", 1f), new Odglos(5.5f, "Liscie", 1f), new Odglos(6.4f, "Zucie", 1f), new Odglos(7.2f, "Zucie", 0.8f) };
    static readonly Odglos[] Reakcja = new[] { new Odglos(0.6f, "Parskniecie", 1f) };
    static readonly Odglos[] Patrzenie = new[] { new Odglos(3f, "Parskniecie", 0.6f) };
    public Zyrafa()
    {
        predkoscChodu = 1.2f; predkoscBiegu = 6f; zwrotChod = 35f; zwrotBieg = 60f;
        zauwaza = 10f; ucieka = 5f; promien = 30f;
    }
    protected override float CyklChodu { get { return 1.85f; } }
    protected override float CyklBiegu { get { return 0.78f; } }
    protected override float[] FazyChodu { get { return Chod; } }
    protected override float[] FazyBiegu { get { return Bieg; } }
    protected override float CzasPatrzy { get { return 8f; } }
    protected override float CzasJe { get { return 8f; } }
    protected override float CzasReaguje { get { return 4f; } }
    protected override Odglos[] PrzyJedzeniu { get { return Je; } }
    protected override Odglos[] PrzyReakcji { get { return Reakcja; } }
    protected override Odglos[] PrzyPatrzeniu { get { return Patrzenie; } }
    protected override bool Drapieznik { get { return false; } }
}
