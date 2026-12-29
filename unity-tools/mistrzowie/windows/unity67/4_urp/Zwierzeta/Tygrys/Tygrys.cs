// Tygrys: liczby zgodne z animacjami w Tygrys.glb. Samo zachowanie jest w Wspolne/Czworonog.cs
using UnityEngine;
public class Tygrys : Czworonog
{
    static readonly float[] Chod = { 0f, 0.27f, 0.5f, 0.77f }, Klus = { 0f, 0.5f }, Bieg = { 0f, 0.09f, 0.45f, 0.55f };
    static readonly Odglos[] Je = new[] { new Odglos(0.8f, "Kes", 1f), new Odglos(1.25f, "Kes", 1f), new Odglos(1.75f, "Zucie", 1f), new Odglos(2.15f, "Zucie", 0.9f), new Odglos(2.6f, "Zucie", 1f), new Odglos(3.4f, "Kes", 1f), new Odglos(3.9f, "Kes", 1f), new Odglos(4.45f, "Zucie", 1f), new Odglos(4.9f, "Zucie", 0.9f), new Odglos(5.35f, "Zucie", 1f) };
    static readonly Odglos[] Reakcja = new[] { new Odglos(0.45f, "Warczenie", 1f), new Odglos(1.55f, "Syk", 0.8f) };
    static readonly Odglos[] Patrzenie = new[] { new Odglos(1.4f, "Pomruk", .7f) };
    public Tygrys()
    {
        predkoscChodu = 1.12f; predkoscBiegu = 7.2f; zwrotChod = 75f; zwrotBieg = 150f;
        zauwaza = 10f; ucieka = 0f; promien = 25f;
    }
    protected override float CyklChodu { get { return 1f; } }
    protected override float CyklBiegu { get { return 0.44f; } }
    protected override float[] FazyChodu { get { return chod == 2 ? Klus : Chod; } }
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
    protected override float Zwawosc { get { return 1.10f; } }

    // RUCH OBLICZONY (29.12.2026, Tygrys_Ruch.glb): katy lap z pomiarow zywych tygrysow (Day i Jayne 2007), lapa stoi w miejscu, dopoki dotyka ziemi. Predkosci klipow przy wielkosci 1: chod 1,12, skradanie 0,62, klus 2,55 m/s.
    static readonly string[] Kroki = { "Chodzi", "Skrada", "Trucht" }; static readonly float[] V = { 1.12f, .62f, 2.55f }; int chod; float glowaDo, glowaNast;
    protected override bool Odmiany { get { return true; } }
    protected override void Awake() { predkoscChodu = V[0]; if (klipy == null || System.Array.FindIndex(klipy, k => k && k.name == "Skrada") < 0) { predkoscChodu = 1f; Debug.LogWarning(name + ": bez nowych klipow (Tygrys_Ruch.glb), uzyj polecenia klipy", this); } base.Awake(); }
    protected override string Klip(string s)
    {
        if (s == "Chodzi")
        {
            float v = V[0] * mnoznik * rozped; bool nisko = postawa && postawa.Przysiad > (chod == 1 ? .35f : .6f);
            chod = nisko && MaKlip("Skrada") ? 1 : MaKlip("Trucht") && v > (chod == 2 ? 1.6f : 1.9f) ? 2 : 0; return Kroki[chod];
        }
        // lezy z podniesiona glowa, gdy na cos patrzy; drzemie z broda na ziemi i co jakis czas sprawdza okolice
        if (s == "Spi" && koniec < 1e8f && mozg_Zyje && MaKlip("Lezy"))
        {
            if (stan != "Spi" || t < .1f) { glowaDo = Time.time + Random.Range(3f, 7f); glowaNast = Time.time + Random.Range(18f, 45f); }
            if (postawa && postawa.Patrz > .3f) glowaDo = Mathf.Max(glowaDo, Time.time + 2.5f); else if (Time.time > glowaNast) { glowaDo = Time.time + Random.Range(4f, 9f); glowaNast = glowaDo + Random.Range(18f, 45f); }
            return Time.time < glowaDo ? "Lezy" : "Spi";
        }
        return s;
    }
    protected override float Hamulec { get { return chod == 1 ? Mathf.Min(1f, .92f / Mathf.Max(.1f, V[0] * mnoznik)) : 1f; } }
    protected override float TempoKlipu { get { return stan == "Chodzi" ? V[0] / V[chod] * Hamulec : 1f; } }
    // daleko i spieszno: klus, jak prawdziwy tygrys na dluzszej drodze; blizej celu przechodzi w chod
    protected override float Rozpedz(Vector3 p, float tempo) { var d = p - transform.position; d.y = 0f; return tempo >= 1.2f && MaKlip("Trucht") && d.magnitude > 14f * Skala && !(postawa && postawa.Przysiad > .3f) ? 2.35f / (V[0] * Zwawosc) : tempo; }
}
