// Zachowanie ary: chodzi, je, spi, reaguje na gracza, odlatuje i laduje. Animacje sa "w miejscu", ten skrypt przesuwa ptaka.
using UnityEngine;

public class Ara : Zwierze
{
    [Header("Predkosci zgodne z animacjami, m/s - przy tych wartosciach stopy sie nie slizgaja")]
    public float predkoscChodu = 0.22f;
    public float predkoscBiegu = 0.70f;
    public float predkoscLotu = 8f, wysokoscLotu = 4f;
    [Header("Glosnosci")]
    [Range(0f, 1f)] public float glos = .45f;
    [Range(0f, 1f)] public float kroki = .16f, dziob = .32f, skrzydla = .12f;

    const float CzasStartu = 1.1f, OderwanieOdZiemi = 0.33f, CzasLadowania = 1.5f, DotkniecieZiemi = 0.8f;
    static readonly float[] Dziobie = { 1.0f, 1.55f, 2.1f, 3.25f, 3.58f, 3.92f, 4.25f, 4.6f };
    AudioSource auSkrzydla; float hC, nastepnyZew; int nr, krokNr;

    protected override bool Jednorazowa(string s) { return s == "Start" || s == "Ladowanie"; }
    protected override void Awake()
    {
        base.Awake(); if (!enabled) return; var p = Klipy("Skrzydla_petla");
        auSkrzydla = gameObject.AddComponent<AudioSource>(); auSkrzydla.clip = p != null && p.Length > 0 ? p[0] : null; auSkrzydla.loop = true; auSkrzydla.playOnAwake = false; auSkrzydla.spatialBlend = 1; auSkrzydla.minDistance = 1; auSkrzydla.maxDistance = 25; auSkrzydla.volume = 0;
        Graj("Stoi", Random.Range(1f, 4f), 0f);
    }
    protected override void Graj(string s, float czas, float plynnie = .18f) { nr = 0; krokNr = 0; base.Graj(s, czas, plynnie); }

    // Do wywolania z innych skryptow
    public void Stoj() { Graj("Stoi", 4f); }
    public void RozgladajSie() { Graj("Rozglada_sie", 6f); }
    public void Jedz() { Graj("Je", 6f); }
    public void Spij(float sekundy) { Graj("Spi", sekundy); }
    public void Reaguj() { Graj("Reaguje", 3f); }
    public void Idz(Vector3 dokad) { cel = Ziemia(dokad); Graj("Chodzi", 30f); }
    public void Biegnij(Vector3 dokad) { cel = Ziemia(dokad); Graj("Biegnie", 20f); }
    public void Odlec(Vector3 dokad) { cel = Ziemia(dokad); Graj("Start", CzasStartu); if (auSkrzydla.clip) { auSkrzydla.volume = skrzydla * glosnosc; auSkrzydla.PlayDelayed(.30f); } nastepnyZew = Random.Range(1.5f, 5f); }

    public override void Uciekaj(Vector3 od) { if (stan == "Start" || stan == "Leci" || stan == "Ladowanie") return; spokoj = 4f; Odlec(Dokad(od, 24f)); }

    protected override void Zachowanie(float dt)
    {
        switch (stan)
        {
            case "Chodzi": case "Biegnie":
                bool idzie = stan == "Chodzi"; int k0 = Mathf.FloorToInt(t / (idzie ? .4f : .2f)); if (k0 > krokNr) { krokNr = k0; Krok(kroki * (idzie ? 1f : 1.3f)); }      // lapa dotyka ziemi co pol cyklu
                if (IdzDoCelu(idzie ? predkoscChodu : predkoscBiegu, idzie ? 90f : 160f, dt)) Graj("Stoi", Random.Range(2f, 5f));
                return;
            case "Start":
                float u = Mathf.Clamp01((t - OderwanieOdZiemi) / (CzasStartu - OderwanieOdZiemi)); Skret(cel, 120 * u);
                transform.position += (transform.forward * predkoscLotu * .55f * u + Vector3.up * 1.9f * Mathf.Sqrt(u)) * dt;
                if (t >= koniec) Graj("Leci", 60f, 0f);
                return;
            case "Leci":
                auSkrzydla.volume = Mathf.MoveTowards(auSkrzydla.volume, skrzydla * glosnosc * .55f, dt * .06f);                  // w rownym locie jeszcze ciszej niz przy starcie
                nastepnyZew -= dt; if (nastepnyZew <= 0f) { nastepnyZew = Random.Range(7f, 15f); Glos("Zew", glos); }
                Skret(cel, 100); var p = transform.position; var plasko = cel - p; plasko.y = 0; float odl = plasko.magnitude;
                float docelowa = odl > 6f ? cel.y + wysokoscLotu : cel.y + .55f + odl * .35f, vv = Mathf.Lerp(predkoscLotu * .35f, predkoscLotu, Mathf.Clamp01(odl / 8f));
                p += transform.forward * vv * dt; p.y = Mathf.MoveTowards(p.y, docelowa, 2.4f * dt); transform.position = p;
                if ((odl < 1.3f && p.y < cel.y + 1.2f) || t > koniec) { hC = p.y; cel = Ziemia(p + transform.forward * .9f); Graj("Ladowanie", CzasLadowania, .08f); }
                return;
            case "Ladowanie":
                float a = Mathf.Clamp01(t / DotkniecieZiemi), s = a * a * (3 - 2 * a); var q = transform.position; var w = cel - q; w.y = 0;
                q += w * Mathf.Clamp01(dt * 4f * (1 - a) + dt); q.y = Mathf.Lerp(hC, cel.y, s); transform.position = q;
                if (a >= 1 && nr == 0) { nr = 1; Krok(kroki * 1.6f); }
                if (auSkrzydla.isPlaying) { auSkrzydla.volume = skrzydla * glosnosc * .8f * Mathf.Clamp01((1.05f - t) * 4f); if (t > 1.05f) auSkrzydla.Stop(); }
                if (t >= koniec) { spokoj = 6f; Graj("Stoi", 2f); }
                return;
            case "Reaguje":
                if (nr == 0 && t > .42f) { Glos("Skrzek", glos); nr = 1; } else if (nr == 1 && t > .92f) { Glos("Skrzek", glos * .75f); nr = 2; }
                break;
            case "Je":
                if (nr < Dziobie.Length && t > Dziobie[nr]) { Glos(nr < 3 ? "Dziobanie" : "Gryzienie", dziob * (nr < 3 ? 1f : .7f)); nr++; }
                break;
            case "Rozglada_sie":
                if (nr == 0 && t > 2.4f) { if (Random.value < .6f) Glos("Cichy_glos", glos * .7f); nr = 1; }
                break;
        }
        if (!samodzielne) { if (t >= koniec && stan != "Stoi" && stan != "Spi") Graj("Stoi", 1e9f); return; }
        var g = Gracz();
        if (g && spokoj <= 0)
        {
            var k = g.position - transform.position; k.y = 0; float o = k.magnitude;
            if (o < ucieka && stan != "Reaguje") { var c = Losowe(promien); for (int i = 0; i < 8 && Vector3.Distance(c, g.position) < 6f; i++) c = Losowe(promien); Odlec(c); return; }
            if (o < zauwaza && stan != "Reaguje") { spokoj = 8f; Reaguj(); return; }
        }
        if (g && stan == "Reaguje") Skret(g.position, 60);
        if (t < koniec) return;
        float x = Random.value;
        if (x < .28f) Idz(Losowe(Mathf.Min(promien, 2.5f))); else if (x < .36f) Biegnij(Losowe(Mathf.Min(promien, 4f))); else if (x < .58f) Jedz(); else if (x < .80f) RozgladajSie(); else if (x < .86f) Spij(Random.Range(12f, 25f)); else Stoj();
    }
}
