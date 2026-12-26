// Hiena: liczby zgodne z animacjami w Hiena.glb. Samo zachowanie jest w Wspolne/Czworonog.cs
public class Hiena : Czworonog
{
    static readonly float[] Chod = { 0f, 0.2f, 0.5f, 0.7f }, Bieg = { 0f, 0.12f, 0.42f, 0.54f };
    static readonly Odglos[] Je = new[] { new Odglos(0.8f, "Kes", 1f), new Odglos(1.25f, "Kes", 1f), new Odglos(1.75f, "Zucie", 1f), new Odglos(2.15f, "Zucie", 0.9f), new Odglos(2.6f, "Zucie", 1f), new Odglos(3.4f, "Kes", 1f), new Odglos(3.9f, "Kes", 1f), new Odglos(4.45f, "Zucie", 1f), new Odglos(4.9f, "Zucie", 0.9f), new Odglos(5.35f, "Zucie", 1f) };
    static readonly Odglos[] Reakcja = new[] { new Odglos(0.45f, "Warczenie", 0.8f), new Odglos(1.2f, "Chichot", 1f) };
    static readonly Odglos[] Patrzenie = new[] { new Odglos(0.9f, "Lup", 1f), new Odglos(3.6f, "Lup", 0.9f) };
    public Hiena()
    {
        predkoscChodu = 0.92f; predkoscBiegu = 5.8f; zwrotChod = 65f; zwrotBieg = 130f;
        zauwaza = 9f; ucieka = 3f; promien = 22f;
    }
    protected override float CyklChodu { get { return 0.84f; } }
    protected override float CyklBiegu { get { return 0.42f; } }
    protected override float[] FazyChodu { get { return Chod; } }
    protected override float[] FazyBiegu { get { return Bieg; } }
    protected override float CzasPatrzy { get { return 6.4f; } }
    protected override float CzasJe { get { return 6f; } }
    protected override float CzasReaguje { get { return 3.4f; } }
    protected override Odglos[] PrzyJedzeniu { get { return Je; } }
    protected override Odglos[] PrzyReakcji { get { return Reakcja; } }
    protected override Odglos[] PrzyPatrzeniu { get { return Patrzenie; } }
    protected override bool Drapieznik { get { return false; } }
}
