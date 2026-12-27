// Zolw olbrzymi: chodzi, je, spi, a przed graczem chowa sie do skorupy i wychodzi, gdy gracz odejdzie. Liczby zgodne z animacjami w ZolwOlbrzymi.glb
using UnityEngine;

public class ZolwOlbrzymi : Czworonog
{
    const float CzasChowania = 1.2f, CzasWychodzenia = 4.2f;
    static readonly float[] Chod = { 0f, 0.21f, 0.5f, 0.71f }, Bieg = { 0f, 0.18f, 0.5f, 0.68f };
    static readonly Odglos[] Je = new[] { new Odglos(0.95f, "Kes", 1f), new Odglos(2f, "Kes", 1f), new Odglos(2.95f, "Kes", 1f), new Odglos(4.3f, "Zucie", 1f), new Odglos(5.1f, "Zucie", 1f), new Odglos(5.9f, "Zucie", 0.8f) };
    static readonly Odglos[] Reakcja = new[] { new Odglos(0.12f, "Syk", 1f), new Odglos(0.55f, "Krok", 1f), new Odglos(4.3f, "Oddech", 1f) };
    static readonly Odglos[] Patrzenie = new[] { new Odglos(2.4f, "Stekniecie", 0.8f), new Odglos(5f, "Oddech", 0.7f) };

    [Header("Chowanie do skorupy")]
    [Tooltip("Gdy gracz jest dalej niz tyle metrow, zolw wychodzi")] public float bezpiecznie = 5.8f;
    [Tooltip("Najkrotszy czas w skorupie, sekundy")] public float wSkorupie = 4f;
    bool trzymaj, syk, stuk, oddech;

    public ZolwOlbrzymi()
    {
        predkoscChodu = 0.14f; predkoscBiegu = 0.3f; zwrotChod = 10f; zwrotBieg = 18f;
        zauwaza = 3.2f; ucieka = 0f; promien = 10f;
    }
    protected override float CyklChodu { get { return 2.6f; } }
    protected override float CyklBiegu { get { return 1.35f; } }
    protected override float[] FazyChodu { get { return Chod; } }
    protected override float[] FazyBiegu { get { return Bieg; } }
    protected override float CzasPatrzy { get { return 8f; } }
    protected override float CzasJe { get { return 7.5f; } }
    protected override float CzasReaguje { get { return 7.6f; } }
    protected override Odglos[] PrzyJedzeniu { get { return Je; } }
    protected override Odglos[] PrzyReakcji { get { return Reakcja; } }
    protected override Odglos[] PrzyPatrzeniu { get { return Patrzenie; } }
    protected override bool Jednorazowa(string s) { return s == "Chowa_sie" || s == "Wychodzi"; }

    // Do wywolania z innych skryptow
    /// Chowa sie i siedzi w skorupie, az wywolasz Wyjdz()
    public void SchowajSie() { trzymaj = true; Chowaj(); }
    public void Wyjdz() { trzymaj = false; if (stan == "Schowany" || stan == "Chowa_sie") { oddech = false; Graj("Wychodzi", CzasWychodzenia, .20f); } }
    public bool Schowany { get { return stan == "Schowany" || stan == "Chowa_sie"; } }
    /// chowa sie na noc i sam wychodzi rano (ZolwDzien)
    public void SchowajNaNoc() { naNoc = true; SchowajSie(); } bool naNoc;

    void Chowaj() { syk = stuk = false; Graj("Chowa_sie", CzasChowania, .12f); }

    protected override void Zachowanie(float dt)
    {
        var g = samodzielne ? Gracz() : null; float o = 1e9f;
        if (g) { var k = g.position - transform.position; k.y = 0f; o = k.magnitude; }
        switch (stan)
        {
            case "Chowa_sie":
                if (!syk && t > .10f) { syk = true; Glos("Syk", glos); }
                if (!stuk && t > .52f) { stuk = true; Krok(kroki); }
                if (t >= CzasChowania) Graj("Schowany", 1e9f, .15f);
                return;
            case "Schowany":
                if (naNoc && !Natura.Noc && o > bezpiecznie) { naNoc = false; Wyjdz(); return; }
                if (!trzymaj && t > wSkorupie && o > bezpiecznie) Wyjdz();
                return;
            case "Wychodzi":
                if (o < zauwaza) { Chowaj(); return; }
                if (!oddech && t > .9f) { oddech = true; Glos("Oddech", glos); }
                if (t >= CzasWychodzenia) Graj("Stoi", samodzielne ? Random.Range(3f, 7f) : 1e9f, .25f);
                return;
        }
        if (o < zauwaza) { trzymaj = naNoc = false; if (mozg != null && mozg.dzien != null) mozg.dzien.Przerwij(); Chowaj(); return; }
        base.Zachowanie(dt);
    }
}
