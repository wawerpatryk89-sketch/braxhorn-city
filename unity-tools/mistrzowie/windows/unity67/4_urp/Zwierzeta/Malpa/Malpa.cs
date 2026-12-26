// Zachowanie kapucynki: chodzi, biega, rozglada sie na dwoch nogach, siada i je owoc, spi, straszy gracza i ucieka.
// Animacje sa "w miejscu", ten skrypt przesuwa zwierze z predkoscia zgodna z krokiem.
using UnityEngine;

public class Malpa : Zwierze
{
    [Header("Predkosci zgodne z animacjami, m/s - przy tych wartosciach stopy sie nie slizgaja")]
    public float predkoscChodu = 0.50f;
    public float predkoscBiegu = 2.0f;
    [Header("Glosnosci")]
    [Range(0f, 1f)] public float glos = .45f;
    [Range(0f, 1f)] public float kroki = .16f, jedzenie = .35f;

    // chwile, w ktorych dlon albo stopa dotyka ziemi, w czesciach cyklu
    static readonly float[] FazyChodu = { 0f, .12f, .50f, .62f }, FazyBiegu = { 0f, .11f, .47f, .58f };
    static readonly float[] Jedzenie = { .62f, 1.12f, 1.55f, 2.15f, 2.78f, 3.92f, 4.42f, 4.95f, 5.55f, 6.15f };
    const float CyklChodu = .60f, CyklBiegu = .40f, CzasJedzenia = 7f; int nr; float poprz;

    protected override void Awake() { base.Awake(); if (enabled) Graj("Stoi", Random.Range(1f, 5f), 0f); }
    protected override void Graj(string s, float czas, float plynnie = .22f) { nr = 0; poprz = -1e-4f; base.Graj(s, czas, plynnie); }

    // Do wywolania z innych skryptow
    public void Stoj() { Graj("Stoi", 5f, .30f); }
    public void RozgladajSie() { Graj("Rozglada_sie", 6.6f, .25f); }
    public void Jedz(int ileRazy = 1) { Graj("Je", CzasJedzenia * ileRazy, .45f); }
    public void Spij(float sekundy) { Graj("Spi", sekundy, .70f); }
    public void Reaguj() { Graj("Reaguje", 3.2f, .10f); }
    public void Idz(Vector3 dokad) { cel = Ziemia(dokad); Graj("Chodzi", 40f, .25f); }
    public void Biegnij(Vector3 dokad) { cel = Ziemia(dokad); Graj("Biegnie", 20f, .15f); }

    public override void Uciekaj(Vector3 od) { if (stan == "Biegnie" && mozg == null) return; spokoj = 3f; Biegnij(Dokad(od, 9f * skala)); }

    void KrokiCyklu(float[] fazy, float cykl, float sila)
    {
        float a = Mathf.Repeat(t, cykl) / cykl; if (a < poprz) poprz -= 1f;
        foreach (var f in fazy) if ((f > poprz && f <= a) || (f - 1f > poprz && f - 1f <= a)) Krok(kroki * sila);
        poprz = a;
    }

    protected override void Zachowanie(float dt)
    {
        switch (stan)
        {
            case "Chodzi": KrokiCyklu(FazyChodu, CyklChodu, .8f); if (IdzDoCelu(predkoscChodu, 100f, dt)) Graj("Stoi", Random.Range(2f, 6f), .25f); break;
            case "Biegnie": KrokiCyklu(FazyBiegu, CyklBiegu, 1f); if (IdzDoCelu(predkoscBiegu, 200f, dt)) Graj("Stoi", Random.Range(2f, 5f), .20f); break;
            case "Je":
                float c = Mathf.Repeat(t, CzasJedzenia); if (c < .1f && nr >= Jedzenie.Length) nr = 0;
                if (nr < Jedzenie.Length && c > Jedzenie[nr]) { bool kes = nr < 2 || nr == 5 || nr == 6; Glos(kes ? "Kes" : "Zucie", jedzenie * (kes ? .8f : 1f)); nr++; }
                break;
            case "Reaguje":
                if (nr == 0 && t > .30f) { Glos("Ostrzezenie", glos); nr = 1; } else if (nr == 1 && t > .80f) { Glos("Ostrzezenie", glos * .8f); nr = 2; } else if (nr == 2 && t > 1.7f) { Glos("Szczebiot", glos * .6f); nr = 3; }
                break;
            case "Rozglada_sie":
                if (nr == 0 && t > 1.3f) { Glos("Cwierkanie", glos * .7f); nr = 1; } else if (nr == 1 && t > 3.4f) { if (Random.value < .5f) Glos("Zew", glos * .8f); nr = 2; }
                break;
        }
        if (mozg != null && samodzielne) { mozg.Mysl(dt); return; }
        if (!samodzielne) { if (t >= koniec && stan != "Stoi") Graj("Stoi", 1e9f); return; }
        var g = Gracz();
        if (g && spokoj <= 0f)
        {
            var k = g.position - transform.position; k.y = 0; float o = k.magnitude;
            if (o < ucieka && stan != "Biegnie") { var p = Losowe(promien); for (int i = 0; i < 10 && ((p - g.position).magnitude < 5f || Vector3.Dot(p - transform.position, k) > 0f); i++) p = Losowe(promien); spokoj = 3f; if (stado) { Uciekaj(g.position); stado.Sploszone(this, g.position); } else Biegnij(p); return; }
            if (o < zauwaza && stan != "Reaguje" && stan != "Biegnie") { spokoj = 7f; Reaguj(); return; }
        }
        if (g && stan == "Reaguje") Skret(g.position, 50f);
        if (t < koniec || stan == "Chodzi" || stan == "Biegnie") return;
        float x = Random.value;
        if (x < .34f) Idz(Losowe(Mathf.Min(promien, 5f))); else if (x < .44f) Biegnij(Losowe(promien)); else if (x < .62f) Jedz(Random.Range(1, 4)); else if (x < .82f) RozgladajSie(); else if (x < .88f) Spij(Random.Range(15f, 40f)); else Stoj();
    }
}
