// Krab plazowy: chodzi bokiem, dlubie w piasku, macha szczypcami, a przed graczem ucieka i zakopuje sie w piasku.
// Animacje sa "w miejscu", ten skrypt przesuwa kraba z predkoscia zgodna z krokiem, wiec nogi sie nie slizgaja.
using UnityEngine;

public class Krab : Zwierze
{
    [Header("Predkosci zgodne z animacjami, m/s")] public float predkoscChodu = .15f; public float predkoscBiegu = 1.15f;
    [Header("Zachowanie kraba")]
    [Tooltip("Zakopuje sie, gdy gracz jest blisko i nie ma dokad uciekac")] public bool zakopujeSie = true;
    [Tooltip("Wychodzi z piasku, gdy gracz jest dalej niz tyle metrow")] public float bezpiecznie = 5f;
    [Tooltip("Nie wchodzi ponizej tej wysokosci, wpisz tu poziom wody. Bardzo mala liczba = bez granicy")] public float poziomWody = -10000f;
    [Header("Kazda sztuka troche inna")] [Range(0f, .3f)] public float rozrzutWielkosci = .18f;
    [Header("Glosnosci")] [Range(0f, 1f)] public float kroki = .35f, szczypce = .5f;

    float bok = 1f, kat, krokCo, glosCo; Vector3 os = Vector3.up;
    // DZIEN KRABA (wlasciciel, 27.12.2026: "zeby nie bylo monotonii"): usposobienie tej sztuki (stale), zakopanie na dluzej w upal i grozenie szczypcami drugiemu krabowi
    float ruchliwy = .5f, zadziorny = .5f, zakopanyDo, patrzDo, katDo;

    public Krab() { zauwaza = 3f; ucieka = 2.2f; promien = 4f; }
    protected override bool Jednorazowa(string s) { return s == "Zakopuje_sie" || s == "Wychodzi"; }

    protected override void Awake()
    {
        base.Awake(); if (!enabled) return; { var los = new System.Random(Mathf.RoundToInt(transform.position.x * 31f + transform.position.z * 17f)); ruchliwy = (float)los.NextDouble(); zadziorny = (float)los.NextDouble(); }
        au.minDistance = .5f; au.maxDistance = 10f; float w = Random.Range(1f - rozrzutWielkosci, 1f + rozrzutWielkosci); transform.localScale *= w; predkoscChodu *= w; predkoscBiegu *= w; kat = transform.eulerAngles.y; if (samodzielne) kat = Random.Range(0f, 360f); Graj("Stoi", samodzielne ? Random.Range(.5f, 5f) : 1e9f, 0f);
    }

    // Do wywolania z innych skryptow
    public void Idz(Vector3 dokad) { Rusz(dokad, false); }
    public void Biegnij(Vector3 dokad) { Rusz(dokad, true); }
    public void ZakopSie() { if (stan != "Zakopuje_sie" && stan != "Schowany") Graj("Zakopuje_sie", 1.6f, .10f); }
    public void Wyjdz() { if (stan == "Schowany") Graj("Wychodzi", 2.6f, 0f); }
    public bool Zakopany { get { return stan == "Zakopuje_sie" || stan == "Schowany"; } }

    void Rusz(Vector3 dokad, bool szybko)
    {
        cel = Ziemia(dokad); var d = cel - transform.position; float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;      // idzie tym bokiem, ktory ma blizej do celu
        float wLewo = Mathf.Abs(Mathf.DeltaAngle(kat, yaw + 90f)), wPrawo = Mathf.Abs(Mathf.DeltaAngle(kat, yaw - 90f)); bok = wLewo <= wPrawo ? -1f : 1f;
        Graj((szybko ? "Biegnie" : "Chodzi") + (bok > 0f ? "_P" : ""), szybko ? 6f : 25f, szybko ? .08f : .18f); krokCo = 0;
    }
    bool Sucho(Vector3 p) { return p.y > poziomWody + .03f; }
    Vector3 Miejsce(float r) { for (int i = 0; i < 10; i++) { var p = Losowe(r); if (Sucho(p)) return p; } return dom; }

    public override void Uciekaj(Vector3 od) { if (Zakopany) return; var d = transform.position - od; d.y = 0f; Rusz(transform.position + d.normalized * 2.5f, true); }

    protected override void Zachowanie(float dt)
    {
        var g = samodzielne ? Gracz() : null; float o = 1e9f; Vector3 k = Vector3.zero; if (g) { k = g.position - transform.position; if (Mathf.Abs(k.y) < 3f) k.y = 0f; o = k.magnitude; }
        switch (stan)
        {
            case "Zakopuje_sie": if (t >= koniec) Graj("Schowany", 4f, 0f); return;
            case "Schowany": if (samodzielne && t > 4f && o > bezpiecznie && Time.time > zakopanyDo) Wyjdz(); return;
            case "Wychodzi": if (samodzielne && o < ucieka && t < 1.1f) { Graj("Schowany", 4f, .25f); return; } if (t >= koniec) Graj("Stoi", samodzielne ? Random.Range(1f, 4f) : 1e9f, .15f); return;
        }
        bool bieg = stan.StartsWith("Biegnie"), idzie = bieg || stan.StartsWith("Chodzi");
        if (samodzielne && o < ucieka && !bieg)
        {
            if (zakopujeSie && (o < ucieka * .45f || Random.value < .35f)) { ZakopSie(); return; }
            var od = -k.normalized; Vector3 p = transform.position; bool jest = false; for (int i = 0; i < 8 && !jest; i++) { p = Ziemia(transform.position + Quaternion.AngleAxis(Random.Range(-50f, 50f), Vector3.up) * od * Random.Range(1.5f, 3.5f)); jest = Sucho(p) && Mathf.Abs(p.y - transform.position.y) < 1f; }
            if (jest) Rusz(p, true); else ZakopSie(); return;
        }
        if (idzie) { Idzie(bieg, dt); if (stan != "Stoi" || t > 0f) return; }
        if (samodzielne && o < zauwaza && spokoj <= 0f && stan != "Reaguje") { spokoj = 7f; Graj("Reaguje", 3.2f, .10f); glosCo = .4f; }
        if (stan == "Reaguje" && g) kat = Mathf.MoveTowardsAngle(kat, Mathf.Atan2(k.x, k.z) * Mathf.Rad2Deg, 160f * dt); else if (stan == "Macha" && Time.time < patrzDo) kat = Mathf.MoveTowardsAngle(kat, katDo, 140f * dt);
        if ((stan == "Reaguje" || stan == "Je" || stan == "Macha") && (glosCo -= dt) <= 0f) { Glos("Stuk", szczypce * (stan == "Reaguje" ? 1f : .5f)); glosCo = Random.Range(.5f, 1.3f); }
        Ustaw(dt); if (t < koniec) return; if (!samodzielne) { if (stan != "Stoi") Graj("Stoi", 1e9f, .25f); return; }
        // kraby plazowe sa najruchliwsze rano, o zmierzchu i noca; w upal siedza w piasku albo stoja. Ruchliwy chodzi wiecej, zadziorny czesciej macha szczypcami
        float h = Natura.Godzina; bool noc = Natura.Noc, zmierzch = h > 17f && !noc, rano = h >= 5.5f && h < 9f; float chec = (noc ? .9f : zmierzch || rano ? 1f : Natura.Upal ? .25f : .6f) * (.6f + ruchliwy * .8f);
        if (Natura.Upal && zakopujeSie && Random.value < .22f * (1.3f - ruchliwy)) { zakopanyDo = Time.time + Random.Range(40f, 120f); ZakopSie(); return; }
        // drugi krab tuz obok: odwraca sie do niego i grozi; mniejszy ustepuje bokiem, rowny odmachuje
        var sasiad = Sasiad(1.1f); if (sasiad && Random.value < .45f + zadziorny * .45f) { Groz(sasiad.transform.position, 3f * Random.Range(1, 3)); if (sasiad.transform.lossyScale.x < transform.lossyScale.x * .97f || Random.value < .3f) sasiad.Ustap(transform.position); else sasiad.Groz(transform.position, 3f); return; }
        float x = Random.value, p1 = .40f * chec, p2 = p1 + .26f, p3 = p2 + .05f + zadziorny * .12f, p4 = p3 + .10f, p5 = p4 + (1f - Mathf.Min(1f, chec)) * .25f + .03f;
        if (x < p1) Rusz(Miejsce(promien), Random.value < .15f); else if (x < p2) { Graj("Je", 4.8f * Random.Range(1, 4), .30f); glosCo = 1f; } else if (x < p3) { Graj("Macha", 3f * Random.Range(1, 3), .25f); glosCo = 1f; } else if (x < p4) Graj("Rozglada_sie", 6f, .3f); else if (x < p5) Graj("Spi", Random.Range(15f, 40f), .8f); else Graj("Stoi", Random.Range(2f, 6f), .3f);
    }
    Krab Sasiad(float r) { Krab b = null; float bd = r * r; foreach (var q in Wszystkie) { var o = q as Krab; if (!o || o == this || !o.isActiveAndEnabled || o.Zakopany) continue; float d = (o.transform.position - transform.position).sqrMagnitude; if (d < bd) { bd = d; b = o; } } return b; }
    /// odwraca sie przodem do punktu i macha szczypcami
    public void Groz(Vector3 na, float ile) { if (Zakopany || stan.StartsWith("Biegnie")) return; var d = na - transform.position; katDo = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; patrzDo = Time.time + 2.5f; Graj("Macha", ile, .25f); glosCo = .6f; }
    /// ustepuje silniejszemu: szybko bokiem metr dalej, a gdy nie ma dokad, grozi
    public void Ustap(Vector3 od) { if (Zakopany || stan.StartsWith("Biegnie")) return; var d = transform.position - od; d.y = 0f; if (d.sqrMagnitude < .0001f) d = Vector3.right; var p = Ziemia(transform.position + Quaternion.AngleAxis(Random.Range(-35f, 35f), Vector3.up) * d.normalized * Random.Range(.8f, 1.5f)); if (Sucho(p) && Mathf.Abs(p.y - transform.position.y) < .6f) Rusz(p, true); else Groz(od, 3f); }

    void Idzie(bool bieg, float dt)
    {
        var d = cel - transform.position; d.y = 0f; float v = bieg ? predkoscBiegu : predkoscChodu; if (d.magnitude < Mathf.Max(.04f, v * dt * 1.5f) || t > koniec) { Graj("Stoi", Random.Range(.8f, 4f), bieg ? .10f : .20f); return; }
        kat = Mathf.MoveTowardsAngle(kat, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - 90f * bok, (bieg ? 420f : 90f) * dt); var kier = Quaternion.Euler(0f, kat, 0f) * new Vector3(bok, 0f, 0f); var n = Ziemia(transform.position + kier * v * dt); if (!Sucho(n)) { Graj("Stoi", 1f, .15f); return; } transform.position = n; Ustaw(dt);
        if ((krokCo -= dt) <= 0f) { Krok(kroki * (bieg ? 1f : .6f)); krokCo = bieg ? .075f : .13f; }
    }
    /// przechyla kraba zgodnie z nachyleniem piasku
    void Ustaw(float dt)
    {
        var p = transform.position; const float e = .06f; var a = Ziemia(p + Vector3.right * e) - Ziemia(p - Vector3.right * e); var b = Ziemia(p + Vector3.forward * e) - Ziemia(p - Vector3.forward * e); var n = Vector3.Cross(b, a).normalized; if (n.y < .5f) n = Vector3.up; os = Vector3.Slerp(os, n, 1f - Mathf.Exp(-12f * dt)); transform.rotation = Quaternion.FromToRotation(Vector3.up, os) * Quaternion.Euler(0f, kat, 0f); if (stan[0] != 'C' && stan[0] != 'B') { var z = Ziemia(p); if (Mathf.Abs(z.y - p.y) > .002f) { p.y = Mathf.MoveTowards(p.y, z.y, dt * .5f); transform.position = p; } }
    }
}
