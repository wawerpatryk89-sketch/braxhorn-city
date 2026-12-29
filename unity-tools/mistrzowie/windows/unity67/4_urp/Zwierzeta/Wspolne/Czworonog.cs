// Zachowanie duzych zwierzat na czterech nogach. Kazdy gatunek podaje w swoim skrypcie predkosci, chwile krokow i dzwieki.
// Animacje sa "w miejscu", ten skrypt przesuwa zwierze z predkoscia zgodna z krokiem, wiec stopy sie nie slizgaja.
using System.Collections.Generic;
using UnityEngine;

public abstract class Czworonog : Zwierze
{
    public struct Odglos { public float chwila, sila; public string nazwa; public Odglos(float c, string n, float s) { chwila = c; nazwa = n; sila = s; } }

    [Header("Predkosci zgodne z animacjami, m/s")]
    public float predkoscChodu = 1f;
    public float predkoscBiegu = 5f;
    [Header("Zwroty, stopnie na sekunde")]
    public float zwrotChod = 45f, zwrotBieg = 90f;
    [Header("Kazda sztuka troche inna")]
    [Range(0f, .2f), Tooltip("O ile sztuki roznia sie wielkoscia. Predkosc zmienia sie razem z wielkoscia")] public float rozrzutWielkosci = .07f;
    [Header("Glosnosci")]
    [Range(0f, 1f)] public float glos = .6f;
    [Range(0f, 1f)] public float kroki = .5f, jedzenie = .5f;

    protected abstract float CyklChodu { get; }
    protected abstract float CyklBiegu { get; }
    protected abstract float[] FazyChodu { get; }
    protected abstract float[] FazyBiegu { get; }
    protected abstract float CzasPatrzy { get; }
    protected abstract float CzasJe { get; }
    protected abstract float CzasReaguje { get; }
    protected abstract Odglos[] PrzyJedzeniu { get; }
    protected abstract Odglos[] PrzyReakcji { get; }
    protected abstract Odglos[] PrzyPatrzeniu { get; }
    /// true: goni wzrokiem i straszy, false: po przestraszeniu ucieka
    protected virtual bool Drapieznik { get { return false; } }
    /// skradanie nie moze byc szybsze, niz pozwalaja ugiete lapy
    protected virtual float Hamulec { get { return 1f; } }
    int nr; float poprz;

    protected override void Awake()
    {
        base.Awake(); if (!enabled) return;
        au.minDistance = 3f; au.maxDistance = 60f;
        float w = Random.Range(1f - rozrzutWielkosci, 1f + rozrzutWielkosci * .6f); transform.localScale *= w; predkoscChodu *= w; predkoscBiegu *= w; Graj("Stoi", Random.Range(1f, 6f), 0f);
    }
    // WSTAWANIE (wlasciciel 28.12.2026, 17:51-17:55: "zyrafy z ziemi wyrastaly", "podskakuje dziwnie", "w powietrzu lataja"): kto lezal, najpierw wstaje na cztery nogi, dopiero potem idzie.
    // Duze zwierzeta (zyrafa, slon, zebra) przy czlowieku i w dzien spia na stojaco, jak prawdziwe.
    float wstaje; static readonly HashSet<string> Duze = new HashSet<string> { "Zyrafa", "Slon", "Zebra" };
    bool NaStojaco { get { if (!Duze.Contains(Gatunek_)) return false; if (Gatunek_ == "Zyrafa" && !Natura.Noc) return true; var k = Camera.main; return k && (k.transform.position - transform.position).magnitude < 210f * Mathf.Max(.5f, skala); } }
    protected override void Graj(string s, float czas, float plynnie = .30f)
    {
        if (s == "Spi" && czas < 1e8f && NaStojaco) { s = "Stoi"; if (stan == "Stoi") { koniec = t + czas; return; } }
        bool zLezenia = stan == "Spi" && s != "Spi" && t > .5f; if (zLezenia) { wstaje = Duze.Contains(Gatunek_) ? 2.2f : s == "Biegnie" ? .95f : 1.3f; if (s != "Chodzi" && s != "Biegnie") plynnie = Mathf.Max(plynnie, wstaje); } else if (wstaje > .4f && stan != "Spi" && (s == "Chodzi" || s == "Biegnie")) zLezenia = true;      /* zmiana zdania w polowie wstawania: dalej najpierw wstaje */ if (zLezenia) { } else if (s == "Spi") { wstaje = 0f; if (Duze.Contains(Gatunek_) && czas < 1e8f) plynnie = Mathf.Max(plynnie, 2.2f); }
        nr = 0; poprz = -1e-4f; base.Graj(s, czas, plynnie); if (zLezenia && (s == "Chodzi" || s == "Biegnie")) { NajpierwKlip("Stoi", wstaje * .75f); wstal = false; } else wstal = true;
    }
    // z ziemi wychodzi na nogi, dopiero stojac rusza: bieg nalozony na lezace cialo wygladal, jakby zwierze wyskakiwalo z trawy (film wlasciciela 28.12.2026, 18:38)
    bool wstal = true;
    float Rusza(float dt) { if (wstaje > 0f) wstaje -= dt; if (!wstal && wstaje < .32f) { wstal = true; if (stan == "Chodzi" || stan == "Biegnie") NajpierwKlip(stan, .30f); } return wstaje <= 0f ? 1f : wstaje > .5f ? 0f : 1f - wstaje * 2f; }

    protected override bool NaNogach { get { return stan != "Spi" && wstaje <= .05f && wstal; } }

    // Do wywolania z innych skryptow
    public void Stoj() { Graj("Stoi", Random.Range(5f, 11f), .40f); }
    public void RozgladajSie() { Graj("Rozglada_sie", CzasPatrzy, .35f); }
    public void Jedz(int ileRazy = 1) { Graj("Je", CzasJe * ileRazy, .80f); }
    public void Spij(float sekundy) { Graj("Spi", sekundy, 1.20f); }
    public void Reaguj() { Graj("Reaguje", CzasReaguje, .15f); }
    public void Idz(Vector3 dokad) { cel = Ziemia(dokad); Graj("Chodzi", 60f, .35f); }
    public void Biegnij(Vector3 dokad) { cel = Ziemia(dokad); Graj("Biegnie", 20f, .25f); }

    public override void Uciekaj(Vector3 od) { if (stan == "Biegnie" && mozg == null) return; spokoj = 4f; Biegnij(Dokad(od, Mathf.Max(18f, predkoscBiegu * 4f) * skala)); }

    void KrokiCyklu(float[] fazy, float cykl, float sila)
    {
        if (Odmiany && StoiKlip) return; float a = Odmiany ? Faza : Mathf.Repeat(t, cykl) / cykl; if (a < poprz) poprz -= 1f;
        foreach (var f in fazy) if ((f > poprz && f <= a) || (f - 1f > poprz && f - 1f <= a)) Krok(kroki * sila);
        poprz = a;
    }
    void Odgrywaj(Odglos[] o, float okres, float sila)
    {
        float c = okres > 0 ? Mathf.Repeat(t, okres) : t; if (okres > 0 && c < .1f && nr >= o.Length) nr = 0;
        if (nr < o.Length && c >= o[nr].chwila) { Glos(o[nr].nazwa, sila * o[nr].sila); nr++; }
    }

    protected override void Zachowanie(float dt)
    {
        float ru = Rusza(dt); if (ru <= 0f && (stan == "Chodzi" || stan == "Biegnie")) { if (mozg != null && samodzielne) mozg.Mysl(dt); return; }
        switch (stan)
        {
            case "Chodzi": KrokiCyklu(FazyChodu, CyklChodu, .7f); if (IdzDoCelu(predkoscChodu * ru * Hamulec, zwrotChod, dt)) Graj("Stoi", Random.Range(2f, 7f), .40f); break;
            case "Biegnie": KrokiCyklu(FazyBiegu, CyklBiegu, 1f); if (IdzDoCelu(predkoscBiegu * ru, zwrotBieg, dt)) Graj("Stoi", Random.Range(2f, 5f), .40f); break;
            case "Je": Odgrywaj(PrzyJedzeniu, CzasJe, jedzenie); break;
            case "Reaguje": Odgrywaj(PrzyReakcji, 0, glos); break;
            case "Rozglada_sie": Odgrywaj(PrzyPatrzeniu, 0, glos * .7f); break;
        }
        if (mozg != null && samodzielne) { mozg.Mysl(dt); return; }
        if (!samodzielne) { if (t >= koniec && stan != "Stoi") Graj("Stoi", 1e9f, .40f); return; }
        var g = Gracz();
        if (g && spokoj <= 0f)
        {
            var k = g.position - transform.position; k.y = 0; float o = k.magnitude;
            if (!Drapieznik && o < ucieka && stan != "Biegnie") { var p = Losowe(promien); for (int i = 0; i < 12 && ((p - g.position).magnitude < promien * .6f || Vector3.Dot(p - transform.position, k) > 0f); i++) p = Losowe(promien); spokoj = 4f; if (stado) { Uciekaj(g.position); stado.Sploszone(this, g.position); } else Biegnij(p); return; }
            if (o < zauwaza && stan != "Reaguje" && stan != "Biegnie") { spokoj = 9f; Reaguj(); return; }
        }
        if (g && stan == "Reaguje") Skret(g.position, 35f);
        if (t < koniec || stan == "Chodzi" || stan == "Biegnie") return;
        float x = Random.value;
        if (x < .36f) Idz(Losowe(Mathf.Min(promien, 14f))); else if (x < .40f) Biegnij(Losowe(promien)); else if (x < .64f) Jedz(Random.Range(1, 4)); else if (x < .82f) RozgladajSie(); else if (x < .88f) Spij(Random.Range(20f, 60f)); else Stoj();
    }
}
