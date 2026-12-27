// Bielik amerykanski: krazy wysoko, nurkuje po rybe, zjada ja na ziemi lub grzedzie, siedzi, spi, wola, ucieka przed graczem.
// Animacje sa "w miejscu", ten skrypt przesuwa ptaka, przechyla go w zakretach i pilnuje wysokosci.
using UnityEngine;
using UnityEngine.Events;

public class Bielik : Zwierze
{
    [Header("Lot")]
    [Tooltip("Jak wysoko krazy nad ziemia, metry")] public float wysokosc = 26f;
    [Tooltip("Promien kola, metry")] public float promienKola = 24f;
    [Tooltip("Metry na sekunde")] public float predkoscSzybowania = 9f, predkoscLotu = 11f, predkoscNurkowania = 19f;
    [Header("Polowanie na ryby")]
    public bool poluje = true;
    [Tooltip("Wysokosc lustra wody w swiecie")] public float poziomWody = 0f;
    [Tooltip("Miejsca nad woda, gdzie lapie ryby. Puste = sam szuka wody w poblizu")] public Transform[] lowiska;
    [Tooltip("Wywolywane w chwili zlapania ryby, np. na plusk z czasteczek")] public UnityEvent zlapal;
    [Header("Grzedy")]
    [Tooltip("Galezie, skaly, slupy. Punkt na samym wierzchu, os Z pokazuje, gdzie ptak patrzy. Puste = siada na ziemi")] public Transform[] grzedy; [Tooltip("Na tej grzedzie siedzi od poczatku gry. Puste = tam, gdzie stoi prefab")] public Transform grzedaNaStart;
    [Header("Predkosci zgodne z animacjami, m/s - przy tych wartosciach stopy sie nie slizgaja")]
    public float predkoscChodu = .36f; public float predkoscBiegu = 1.25f;
    [Header("Kazda sztuka troche inna")] [Range(0f, .15f)] public float rozrzutWielkosci = .06f;
    [Header("Glosnosci")] [Range(0f, 1f)] public float glos = .75f, skrzydla = .55f, plusk = .7f, jedzenie = .5f, kroki = .5f;

    enum Tryb { Siedzi, Start, Krazy, Leci, Nurkuje, Lapie, Podchodzi, Laduje }
    const float TStart = 1.65f, TOderwanie = .5f, TLapie = 2.2f, TChwyt = .8f, TLadowanie = 2.2f, TDotkniecie = 1.2f, Machniecie = .4f;
    Tryb tryb = Tryb.Siedzi; float kat, przechyl, wznios, skret, v, sk = 1f, czas, doZewu, dziob, sY, strona = 1f, doPolowania, wsp; Vector3 start, vStart, srodek, ladowisko; bool zRyba, naGrzedzie, macha; int nieudane, nr, krokNr, machNr; Transform zuchwa, grzeda;

    public Bielik() { zauwaza = 9f; ucieka = 5f; promien = 60f; }
    protected override bool Jednorazowa(string s) { return s == "Start" || s == "Ladowanie" || s == "Ladowanie_ryba" || s == "Lapie"; }
    protected override void Graj(string s, float c, float plynnie = .22f) { nr = 0; krokNr = 0; machNr = 0; base.Graj(s, c, plynnie); }

    protected override void Awake()
    {
        base.Awake(); if (!enabled) return;
        transform.localScale *= Random.Range(1f - rozrzutWielkosci, 1f + rozrzutWielkosci); sk = transform.lossyScale.x; predkoscChodu *= sk; predkoscBiegu *= sk; au.minDistance = 4f; au.maxDistance = 130f;
        foreach (var k in GetComponentsInChildren<Transform>(true)) if (k.name == "Zuchwa") zuchwa = k;
        kat = transform.eulerAngles.y; srodek = dom; doZewu = Random.Range(5f, 20f); doPolowania = Random.Range(25f, 60f); strona = Random.value < .5f ? 1f : -1f;
        if (grzedaNaStart) { grzeda = grzedaNaStart; naGrzedzie = true; transform.position = grzeda.position; kat = grzeda.eulerAngles.y; }      // gra sadza ptaka od razu na grzedzie, a nie na ziemi
        if (dom.y > Ziemia(dom).y + 6f) Krazaj(); else Usiadz(Random.Range(6f, 20f));
    }

    // Do wywolania z innych skryptow
    public override void Uciekaj(Vector3 od) { Odlec(); }      // wymagane przez wspolna podstawe zwierzat gry
    public void Krazaj() { srodek = dom + Kolo(promien * .4f); tryb = Tryb.Krazy; czas = Random.Range(30f, 70f); if (v < 5f) v = 5f; Szybuj(); }
    public void Odlec() { if (tryb != Tryb.Siedzi) return; zRyba = false; tryb = Tryb.Start; v = 0f; sY = 0f; cel = Kierunek(); for (int i = 0; i < 12 && !Droga(transform.position + Vector3.up * .5f, cel + Vector3.up * 6f); i++) cel = transform.position + Quaternion.Euler(0f, kat + (i + 1) * 30f * (i % 2 == 0 ? 1f : -1f), 0f) * Vector3.forward * 30f; Graj("Start", TStart, .16f); }
    public void Poluj(Vector3 gdzie) { cel = gdzie; cel.y = poziomWody; if (tryb == Tryb.Siedzi) { Odlec(); doPolowania = 0f; } else { tryb = Tryb.Nurkuje; czas = 25f; nr = 0; } }
    public void Wyladuj(Vector3 gdzie) { grzeda = null; ladowisko = gdzie; Podejdz(); }
    public void SiadzNa(Transform t) { grzeda = t; ladowisko = t.position; Podejdz(); }
    public void Zawolaj() { if (tryb == Tryb.Siedzi) Graj("Wola", 3.6f, .3f); else Zew(); }

    // ---- pomocnicze
    static Vector3 Kolo(float r) { var k = Random.insideUnitCircle * r; return new Vector3(k.x, 0f, k.y); }
    Vector3 Przod() { return Quaternion.Euler(0f, kat, 0f) * Vector3.forward; }
    float Grunt(Vector3 p, float skad = 80f)          // najwyzszy punkt terenu albo dachu pod ptakiem
    {
        var tr = Physics.RaycastAll(new Vector3(p.x, p.y + skad, p.z), Vector3.down, 320f + skad, podloze, QueryTriggerInteraction.Ignore); float y = -1e9f; foreach (var h in tr) if (!h.transform.IsChildOf(transform) && h.point.y > y) y = h.point.y; return y < -1e8f ? Mathf.Min(dom.y, poziomWody) : y;
    }
    bool Droga(Vector3 a, Vector3 b) { var d = b - a; foreach (var h in Physics.RaycastAll(a, d.normalized, d.magnitude, podloze, QueryTriggerInteraction.Ignore)) if (!h.transform.IsChildOf(transform)) return false; return true; }
    bool Woda(Vector3 p) { return Grunt(p) < poziomWody - .4f; }
    bool Lowisko(out Vector3 w)
    {
        if (lowiska != null && lowiska.Length > 0) { var l = lowiska[Random.Range(0, lowiska.Length)]; if (l) { w = l.position + Kolo(3f); w.y = poziomWody; return true; } }
        for (int i = 0; i < 16; i++) { w = dom + Kolo(promien); w.y = poziomWody; if (Woda(w) && Woda(w + Vector3.forward * 3f) && Woda(w - Vector3.forward * 3f) && Woda(w + Vector3.right * 3f) && Woda(w - Vector3.right * 3f)) return true; }
        w = dom; return false;
    }
    Vector3 Kierunek() { var g = Gracz(); var d = g ? transform.position - g.position : Przod(); d.y = 0f; if (d.magnitude < .1f) d = Przod(); return transform.position + (Quaternion.Euler(0f, Random.Range(-35f, 35f), 0f) * d.normalized) * 30f; }
    void Szybuj() { macha = false; if (stan != "Szybuje") Graj("Szybuje", 1e9f, .45f); }
    void Machaj() { macha = true; string s = zRyba ? "Niesie" : "Leci"; if (stan != s) Graj(s, 1e9f, .30f); }
    void Zew() { doZewu = Random.Range(14f, 38f); Glos("Zew", glos); dziob = 1.5f; }
    void Usiadz(float ile) { tryb = Tryb.Siedzi; czas = ile; v = 0f; przechyl = wznios = 0f; transform.rotation = Quaternion.Euler(0f, kat, 0f); if (zRyba) Graj("Je", 1e9f, .25f); else Graj(naGrzedzie ? "Siedzi" : "Stoi", naGrzedzie ? 1e9f : 4f, .35f); }

    /// Wybiera miejsce do siadania i ustawia sie na prostej do ladowania
    void Siadaj()
    {
        grzeda = null; if (grzedy != null && grzedy.Length > 0) for (int i = 0; i < 6 && !grzeda; i++) { var k = grzedy[Random.Range(0, grzedy.Length)]; if (k && !Blisko(k.position, 14f)) grzeda = k; }
        if (grzeda) ladowisko = grzeda.position;
        else for (int i = 0; i < 14; i++) { ladowisko = Ziemia(dom + Kolo(promien * .5f)); if (ladowisko.y > poziomWody + .15f && Plasko(ladowisko) && !Blisko(ladowisko, 16f) && Droga(transform.position + Vector3.up, ladowisko + Vector3.up * 1.6f)) break; }
        Podejdz();
    }
    bool Plasko(Vector3 p) { for (int i = 0; i < 4; i++) if (Mathf.Abs(Ziemia(p + Quaternion.Euler(0f, 90f * i, 0f) * Vector3.forward * 2f).y - p.y) > 1.1f) return false; return true; }
    bool Blisko(Vector3 p, float r) { var g = Gracz(); return g && (g.position - p).magnitude < r; }
    void Podejdz() { naGrzedzie = grzeda; if (tryb == Tryb.Siedzi) { Odlec(); wsp = 1f; return; } tryb = Tryb.Podchodzi; czas = 40f; }

    // ---- lot: skret z przechylem, plynne wznoszenie
    void Lec(Vector3 dokad, float chceV, float najwSkret, float dt, bool pilnuj = true)
    {
        unika -= dt; if (unika > 0f) najwSkret = Mathf.Max(najwSkret, 85f); var p = transform.position; var d = dokad - p; float h = new Vector2(d.x, d.z).magnitude, chce = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        v = Mathf.MoveTowards(v, chceV, dt * (chceV > v ? 5f : 4f + Mathf.Max(v - predkoscLotu, 0f) * .9f)); float s = Mathf.Clamp(Mathf.DeltaAngle(kat, chce) * 1.3f, -najwSkret, najwSkret); skret = Mathf.MoveTowards(skret, s, dt * najwSkret * 2.2f); kat += skret * dt;
        float a = Mathf.Clamp(Mathf.Atan2(d.y, Mathf.Max(h, 3f)) * Mathf.Rad2Deg, -62f, 34f); float naGrunt = pilnuj ? Grunt(p + Przod() * v * .5f, 7f) + 1.6f : -1e9f; if (p.y < naGrunt) a = 58f; wznios = Mathf.MoveTowards(wznios, a, dt * (p.y < naGrunt ? 160f : 55f));
        przechyl = Mathf.Lerp(przechyl, -Mathf.Clamp(Mathf.Atan(skret * Mathf.Deg2Rad * v / 9.81f) * Mathf.Rad2Deg * 1.15f, -58f, 58f), 1f - Mathf.Exp(-4f * dt));
        p += Quaternion.Euler(-wznios, kat, 0f) * Vector3.forward * v * dt; if (pilnuj) { float g = Grunt(p, 7f) + .9f; if (p.y < g) p.y = Mathf.MoveTowards(p.y, g, dt * Mathf.Clamp((g - p.y) * 9f, 1f, 16f)); } transform.position = p; Obroc(dt, wznios * .8f);
    }
    float pochyl; void Obroc(float dt, float ile) { pochyl = Mathf.Lerp(pochyl, ile, 1f - Mathf.Exp(-5f * dt)); transform.rotation = Quaternion.Euler(-pochyl, kat, przechyl); }
    /// Przed dziobem sciana albo wzgorze: skreca tam, gdzie jest wolne, i idzie w gore
    float unika; bool Wolne(Vector3 p, float a, float ile) { return Droga(p, p + Quaternion.Euler(-Mathf.Max(wznios, 0f), a, 0f) * Vector3.forward * ile); }
    Vector3 Omin(Vector3 dokad)
    {
        var p = transform.position + Vector3.up * .3f; float g = Grunt(p + Przod() * v * 1.2f) + 3f, ile = v * 2.2f; if (dokad.y < g) dokad.y = g; if (Wolne(p, kat, ile)) { if (unika > 0f && !Wolne(p, Mathf.Atan2(dokad.x - p.x, dokad.z - p.z) * Mathf.Rad2Deg, ile)) return p + Przod() * 12f + Vector3.up * 8f; return dokad; }
        unika = 1f; float s = Mathf.DeltaAngle(kat, Mathf.Atan2(dokad.x - p.x, dokad.z - p.z) * Mathf.Rad2Deg) >= 0f ? 1f : -1f;
        for (int i = 1; i < 6; i++) for (int j = 0; j < 2; j++) { float a = kat + i * 30f * (j == 0 ? s : -s); if (Wolne(p, a, ile)) return p + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 12f + Vector3.up * 10f; }
        return p + Quaternion.Euler(0f, kat + 170f, 0f) * Vector3.forward * 12f + Vector3.up * 14f;
    }

    protected override void Zachowanie(float dt)
    {
        czas -= dt; doPolowania -= dt; dziob -= dt; if (tryb != Tryb.Siedzi && tryb != Tryb.Lapie && tryb != Tryb.Laduje && tryb != Tryb.Nurkuje) { doZewu -= dt; if (doZewu <= 0f) Zew(); }
        Skrzydla(); var p = transform.position;
        switch (tryb)
        {
            case Tryb.Siedzi: Siedzenie(dt); return;
            case Tryb.Start:
                float u = Mathf.Clamp01((t - TOderwanie) / (TStart - TOderwanie)); Obrot(cel, 90f * u + 25f, dt); v = predkoscLotu * .62f * u; p += (Przod() * v + Vector3.up * 2.2f * sk * Mathf.Sqrt(u)) * dt; transform.position = p; transform.rotation = Quaternion.Euler(0f, kat, przechyl); pochyl = 0f;
                if (t >= TStart) { wznios = 14f; tryb = Tryb.Krazy; czas = Random.Range(30f, 70f); srodek = dom + Kolo(promien * .4f); Graj("Leci", 1e9f, 0f); macha = true; if (wsp > 0f) { wsp = 0f; Podejdz(); } }
                return;
            case Tryb.Krazy:
                var o = p - srodek; o.y = 0f; float naKole = Mathf.Atan2(o.x, o.z) * Mathf.Rad2Deg, r = promienKola * (1f + .12f * Mathf.Sin(Time.time * .11f)); var dokad = srodek + Quaternion.Euler(0f, naKole + strona * Mathf.Lerp(75f, 32f, Mathf.Clamp01(r / Mathf.Max(o.magnitude, .1f))), 0f) * Vector3.forward * r;
                float cy = Mathf.Max(Grunt(srodek), poziomWody) + wysokosc; if (macha ? p.y > cy + 1f : p.y < cy - 4f) { if (macha) Szybuj(); else Machaj(); }
                float hz = new Vector2(dokad.x - p.x, dokad.z - p.z).magnitude; dokad.y = macha ? p.y + hz * .24f : p.y - hz * .055f; Lec(Omin(dokad), macha ? predkoscLotu : predkoscSzybowania, 40f, dt);
                if (!samodzielne) return; Vector3 w;
                if (poluje && doPolowania <= 0f && !zRyba && p.y > poziomWody + 9f) { doPolowania = Random.Range(60f, 140f); if (!Lowisko(out w)) return; if (!Droga(p, w + Vector3.up * 1.5f)) { doPolowania = 4f; return; } { cel = w; tryb = Tryb.Nurkuje; czas = 25f; nr = 0; return; } }
                if (czas <= 0f) Siadaj();
                return;
            case Tryb.Nurkuje: Nurkowanie(dt, p); return;
            case Tryb.Lapie:
                if (t < TChwyt) { float zost = Mathf.Max(TChwyt - t, .02f); var d = cel - p; d.y = 0f; float od = Vector3.Dot(d, Przod()); v = Mathf.MoveTowards(v, Mathf.Clamp(od / zost, 4f, 14f), dt * 30f); p += Przod() * v * dt; float q = Mathf.Clamp01(t / TChwyt); p.y = Mathf.Lerp(sY, poziomWody, q * q * (3f - 2f * q)); }
                else { if (nr == 0) { nr = 1; zRyba = true; Glos("Plusk", plusk); if (zlapal != null) zlapal.Invoke(); } v = Mathf.MoveTowards(v, predkoscLotu * .75f, dt * 4f); float q = (t - TChwyt) / (TLapie - TChwyt); p += Przod() * v * dt; p.y += 2.6f * q * dt; }
                transform.position = p; przechyl = Mathf.MoveTowards(przechyl, 0f, dt * 90f); Obroc(dt, 0f); if (t >= TLapie) { wznios = 8f; Graj("Niesie", 1e9f, 0f); macha = true; Siadaj(); }
                return;
            case Tryb.Podchodzi: Podejscie(dt, p); return;
            case Tryb.Laduje:
                float a = Mathf.Clamp01(t / TDotkniecie), a2 = a * a, h0 = 2f * a2 * a - 3f * a2 + 1f, h1 = a2 * a - 2f * a2 + a, s1 = a2 * (3f - 2f * a); var n = start * h0 + vStart * (TDotkniecie * h1) + ladowisko * (1f - h0); n.y = Mathf.Lerp(start.y, ladowisko.y, s1); transform.position = n;
                if (naGrzedzie && grzeda) { float g = grzeda.eulerAngles.y; if (Mathf.Abs(Mathf.DeltaAngle(kat, g)) > 90f) g += 180f; kat = Mathf.MoveTowardsAngle(kat, g, dt * 75f * Mathf.Clamp01(t * 1.5f)); }
                przechyl = Mathf.MoveTowards(przechyl, 0f, dt * 80f); wznios = 0f; Obroc(dt, 0f); if (a >= 1f && nr == 0) { nr = 1; Krok(kroki); }
                if (t >= TLadowanie) { pochyl = 0f; Usiadz(zRyba ? Random.Range(24f, 40f) : Random.Range(18f, 50f)); }
                return;
        }
    }
    void Obrot(Vector3 dokad, float ile, float dt) { var d = dokad - transform.position; if (new Vector2(d.x, d.z).magnitude > .5f) kat = Mathf.MoveTowardsAngle(kat, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, ile * dt); }

    void Nurkowanie(float dt, Vector3 p)
    {
        var d = cel - p; d.y = 0f; float od = d.magnitude, wys = p.y - poziomWody; bool prosto = Vector3.Dot(d.normalized, Przod()) > .985f; float zaKiedy = 9f + v * .6f;
        if (nr == 0) { macha = false; if (stan != "Szybuje") Szybuj(); var c = cel; c.y = p.y; float min = wys * 1.2f + 27f; if (od < min && !prosto) { c = p + Przod() * 20f + Quaternion.Euler(0f, kat, 0f) * Vector3.right * strona * 3f; c.y = p.y; if (od > min * .8f) c = cel + Vector3.up * wys; } if (prosto && od > wys * 1.0f + 20f || czas < 12f) { if (!Droga(p, cel + Vector3.up * 1.5f)) { doPolowania = 5f; Krazaj(); return; } if (wys > 6f) Graj("Nurkuje", 1e9f, .3f); nr = 1; } else { Lec(Omin(c), predkoscSzybowania, 55f, dt); return; } }
        // cel nurkowania lezy przed miejscem zlapania, zeby zdazyl wyrownac tuz nad woda
        if (stan == "Nurkuje" && (wys < 3.6f || od < zaKiedy + 4f)) { Graj("Szybuje", 1e9f, .25f); nr = 1; }
        bool strome = stan == "Nurkuje"; var pt = cel - d.normalized * Mathf.Min(od, zaKiedy + 3f) + Vector3.up * 1.9f; if (!strome) pt = cel + Vector3.up * Mathf.Lerp(1.1f, 1.9f, Mathf.Clamp01(od / 14f)); Lec(pt, strome ? predkoscNurkowania : predkoscLotu * .85f, 70f, dt, od > 12f);
        p = transform.position; d = cel - p; d.y = 0f; od = d.magnitude; if (p.y < poziomWody + .9f) { p.y = poziomWody + .9f; transform.position = p; if (wznios < 0f) wznios = 0f; }
        if (od < v * TChwyt * .92f && p.y < poziomWody + 3.5f) { if (Vector3.Dot(d.normalized, Przod()) > .9f && Woda(cel)) { tryb = Tryb.Lapie; sY = p.y; cel = p + Przod() * od; cel.y = poziomWody; wznios = 0f; Graj("Lapie", TLapie, .15f); } else Krazaj(); }
        else if (czas <= 0f || od < 2f) Krazaj();
    }
    void Podejscie(float dt, Vector3 p)
    {
        var d = ladowisko - p; d.y = 0f; float od = d.magnitude; var c = ladowisko + Vector3.up * (1.2f * sk + Mathf.Max(od - 5f, 0f) * .30f); if (!zRyba) c.y += .2f; c.y = Mathf.Max(c.y, od > 14f ? Grunt(p + Przod() * 6f) + 3f : c.y);
        bool ciasno = od < v * v * .16f && Vector3.Dot(d.normalized, Przod()) < .8f; if (ciasno) { c = p + Przod() * 20f; c.y = ladowisko.y + 6f; }          // za ciasno na skret: odlatuje kawalek i zawraca
        if (od > 12f && (Blisko(ladowisko, ucieka * 2f) && !naGrzedzie)) { Siadaj(); return; }
        if (od > 13f && od < 16f && !Droga(p, ladowisko + Vector3.up * 1.6f)) { if (++nieudane > 4) { nieudane = 0; Krazaj(); } else Siadaj(); return; }
        float chce = Mathf.Lerp(5.2f, predkoscLotu * .9f, Mathf.Clamp01((od - 4f) / 16f)); if (zRyba || p.y < c.y - .6f || od < 9f) Machaj(); else Szybuj();
        Lec(od > 10f ? Omin(c) : c, chce, 85f, dt, od > 14f); p = transform.position; d = ladowisko - p; d.y = 0f; od = d.magnitude;
        if (od < v * TDotkniecie * .62f && p.y - ladowisko.y < 3.2f && p.y > ladowisko.y + .5f && Vector3.Dot(d.normalized, Przod()) > .75f) { tryb = Tryb.Laduje; start = p; vStart = Przod() * v; Graj(zRyba ? "Ladowanie_ryba" : "Ladowanie", TLadowanie, .15f); return; }
        if (czas <= 0f) { czas = 40f; Siadaj(); }
    }

    void Siedzenie(float dt)
    {
        var g = Gracz(); float od = g ? (g.position - transform.position).magnitude : 1e9f;
        if (samodzielne && g && od < ucieka) { Odlec(); return; }
        if (samodzielne && g && od < zauwaza && spokoj <= 0f && stan != "Reaguje" && !naGrzedzie) { spokoj = 9f; Graj("Reaguje", 3.4f, .15f); return; }
        switch (stan)
        {
            case "Reaguje":
                if (g) { Obrot(g.position, 50f, dt); transform.rotation = Quaternion.Euler(0f, kat, 0f); }
                if (nr == 0 && t > .40f) { nr = 1; Glos("Krzyk", glos); } else if (nr == 1 && t > 1.08f) { nr = 2; if (Random.value < .5f) Glos("Krzyk", glos * .7f); }
                if (t >= koniec) Graj(zRyba ? "Je" : "Stoi", zRyba ? 1e9f : 3f, .3f); break;
            case "Wola": if (nr == 0 && t > .30f) { nr = 1; Glos("Wolanie", glos); } if (t >= koniec) Graj(naGrzedzie ? "Siedzi" : "Stoi", naGrzedzie ? 1e9f : 4f, .3f); break;
            case "Je":
                float x = t % 8f; for (int i = 0; i < 3; i++) { float a = 1.1f + 2.2f * i; int k = i * 3 + (int)(t / 8f) * 9; if (nr == k && x > a + .28f) { nr++; Glos("Szarpanie", jedzenie); } else if (nr == k + 1 && x > a + .74f) { nr++; Glos("Zucie", jedzenie); } else if (nr == k + 2 && x > a + 1.02f) { nr++; Glos("Zucie", jedzenie * .8f); } }
                if (czas <= 0f) { zRyba = false; doPolowania = Random.Range(90f, 180f); Usiadz(Random.Range(10f, 25f)); } return;
            case "Chodzi": case "Biegnie":
                bool idzie = stan == "Chodzi"; int kr = Mathf.FloorToInt(t / (idzie ? .5f : .25f)); if (kr > krokNr) { krokNr = kr; Krok(kroki * .8f); } bool doszedl = IdzDoCelu(idzie ? predkoscChodu : predkoscBiegu, idzie ? 80f : 140f, dt); kat = transform.eulerAngles.y; if (doszedl || transform.position.y < poziomWody) Graj("Stoi", 3f, .25f); break;
        }
        if (!samodzielne) { if (t >= koniec && stan != "Stoi") Graj("Stoi", 1e9f); return; }
        if (czas <= 0f) { Odlec(); return; }
        if (naGrzedzie) { if (stan == "Siedzi" && t > 9f && Random.value < dt * .07f) { if (Random.value < .72f || czas < 14f) Graj("Wola", 3.6f, .35f); else Graj("Spi", Random.Range(10f, 22f), .8f); } else if (stan == "Spi" && t >= koniec) Graj("Siedzi", 1e9f, .8f); return; }
        if (t < koniec || stan == "Reaguje" || stan == "Wola") return; float l = Random.value;
        if (l < .40f) { cel = Ziemia(transform.position + Kolo(3.5f)); if (cel.y > poziomWody + .1f) Graj("Chodzi", 9f, .25f); else Graj("Stoi", 4f); } else if (l < .72f) Graj("Rozglada_sie", 6f, .3f); else if (l < .86f) Graj("Wola", 3.6f, .3f); else Graj("Stoi", 4f);
    }
    /// Szum kazdego uderzenia skrzydel, rowno z animacja
    void Skrzydla()
    {
        float od = stan == "Start" ? .47f : stan == "Lapie" ? 1.02f : .02f; int ile = stan == "Leci" || stan == "Niesie" ? 1 << 30 : stan == "Start" || stan == "Lapie" || stan == "Ladowanie" || stan == "Ladowanie_ryba" ? 3 : 0;
        if (machNr < ile && t > od + machNr * Machniecie) { machNr = Mathf.Max(machNr + 1, ile > 3 ? Mathf.CeilToInt((t - od) / Machniecie) : 0); Glos("Skrzydlo", skrzydla * (ile == 3 ? 1f : .65f)); }
    }
    /// W locie dziob otwiera sie razem z glosem
    void LateUpdate() { if (dziob > 0f && zuchwa && tryb != Tryb.Siedzi) zuchwa.localRotation = zuchwa.localRotation * Quaternion.Euler(-12f * Mathf.Clamp01(dziob * 3f) * (.55f + .45f * Mathf.Sin(Time.time * 26f)), 0f, 0f); }
}
