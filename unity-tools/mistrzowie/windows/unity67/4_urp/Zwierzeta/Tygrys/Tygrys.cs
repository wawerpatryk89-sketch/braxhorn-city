// Tygrys: liczby zgodne z animacjami w Tygrys.glb. Samo zachowanie jest w Wspolne/Czworonog.cs
public class Tygrys : Czworonog
{
    static readonly float[] Chod = { 0f, 0.22f, 0.5f, 0.72f }, Bieg = { 0f, 0.09f, 0.45f, 0.55f };
    static readonly Odglos[] Je = new[] { new Odglos(0.8f, "Kes", 1f), new Odglos(1.25f, "Kes", 1f), new Odglos(1.75f, "Zucie", 1f), new Odglos(2.15f, "Zucie", 0.9f), new Odglos(2.6f, "Zucie", 1f), new Odglos(3.4f, "Kes", 1f), new Odglos(3.9f, "Kes", 1f), new Odglos(4.45f, "Zucie", 1f), new Odglos(4.9f, "Zucie", 0.9f), new Odglos(5.35f, "Zucie", 1f) };
    static readonly Odglos[] Reakcja = new[] { new Odglos(0.45f, "Warczenie", 1f), new Odglos(1.55f, "Syk", 0.8f) };
    static readonly Odglos[] Patrzenie = new[] { new Odglos(1.4f, "Pomruk", .7f) };
    public Tygrys()
    {
        predkoscChodu = 1f; predkoscBiegu = 7.2f; zwrotChod = 75f; zwrotBieg = 150f;
        zauwaza = 10f; ucieka = 0f; promien = 25f;
    }
    protected override float CyklChodu { get { return 1.05f; } }
    protected override float CyklBiegu { get { return 0.44f; } }
    protected override float[] FazyChodu { get { return Chod; } }
    protected override float[] FazyBiegu { get { return Bieg; } }
    protected override float CzasPatrzy { get { return 6.4f; } }
    protected override float CzasJe { get { return 6f; } }
    protected override float CzasReaguje { get { return 3.4f; } }
    protected override Odglos[] PrzyJedzeniu { get { return Je; } }
    protected override Odglos[] PrzyReakcji { get { return Reakcja; } }
    protected override Odglos[] PrzyPatrzeniu { get { return Patrzenie; } }
    protected override bool Drapieznik { get { return true; } }
    protected override bool Miekko { get { return true; } }
    // wlasciciel, 29.12.2026, 00:16: "chodza zamulone"
    protected override float Zwawosc { get { return 1.22f; } }
}
