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
    // dzien z zycia tej jednej ary (AraDzien.cs) i sploszenie razem ze stadem
    [System.NonSerialized] public AraDzien dzien; float ploszPo = -1f; Vector3 ploszDo; /// <summary>skrzeczy na druga are, nie na czlowieka: nie odwraca sie do niego</summary>
    [System.NonSerialized] public bool naSwoich;
    public bool WLocie { get { return stan == "Start" || stan == "Leci" || stan == "Ladowanie"; } }

    protected override bool Jednorazowa(string s) { return s == "Start" || s == "Ladowanie"; }
    protected override void Awake()
    {
        base.Awake(); if (!enabled) return; var p = Klipy("Skrzydla_petla");
        auSkrzydla = gameObject.AddComponent<AudioSource>(); auSkrzydla.clip = p != null && p.Length > 0 ? p[0] : null; auSkrzydla.loop = true; auSkrzydla.playOnAwake = false; auSkrzydla.spatialBlend = 1; auSkrzydla.minDistance = 1; auSkrzydla.maxDistance = 25; auSkrzydla.volume = 0;
        wysokoscLotu = Mathf.Max(wysokoscLotu, Random.Range(14f, 21f));      // właściciel 27.12, 05:47: „te papugi latają tak nisko, nie widać”: lecą nad koronami, na tle nieba
        Graj("Stoi", Random.Range(1f, 4f), 0f); if (samodzielne) dzien = new AraDzien(this);
    }
    protected override void Graj(string s, float czas, float plynnie = .18f) { nr = 0; krokNr = 0; if (s != "Reaguje") naSwoich = false; base.Graj(s, czas, plynnie); }

    // Do wywolania z innych skryptow
    public void Stoj() { Graj("Stoi", 4f); }
    public void RozgladajSie() { Graj("Rozglada_sie", 6f); }
    public void Jedz() { Graj("Je", 6f); }
    public void Spij(float sekundy) { Graj("Spi", sekundy); }
    public void Reaguj() { Graj("Reaguje", 3f); }
    public void Idz(Vector3 dokad) { cel = Ziemia(dokad); Graj("Chodzi", 30f); }
    public void Biegnij(Vector3 dokad) { cel = Ziemia(dokad); Graj("Biegnie", 20f); }
    public void Odlec(Vector3 dokad) { if (dzien != null) dzien.Przerwij(); Lec(dokad); }      // stado i ucieczka: przerywa to, co ara wlasnie robila
    /// lot w ramach sceny dnia (nie przerywa sceny)
    public void Lec(Vector3 dokad) { cel = Ziemia(dokad); Graj("Start", CzasStartu); if (auSkrzydla.clip) { auSkrzydla.volume = skrzydla * glosnosc; auSkrzydla.PlayDelayed(.30f); } nastepnyZew = Random.Range(1.5f, 5f); }

    // LOT PO TRASIE (wlasciciel, 28.12.2026, 22:45: "ptaki nie na ziemi, tylko maja latac"): kilka punktow po kolei bez siadania, dopiero ostatni to ladowanie
    readonly System.Collections.Generic.Queue<Vector3> trasa = new System.Collections.Generic.Queue<Vector3>(); float trasaPo = -1f, fala; public bool MaTrase { get { return trasa.Count > 0 || trasaPo > 0f; } }
    public void LecTrasa(System.Collections.Generic.IList<Vector3> p, float po, Vector3 obok) { trasa.Clear(); if (p.Count == 0) return; foreach (var q in p) trasa.Enqueue(q + obok); if (dzien != null) dzien.Przerwij(); trasaPo = Time.time + Mathf.Max(.01f, po); fala = Random.value * 6.28f; }
    public override void Uciekaj(Vector3 od) { if (WLocie) return; spokoj = 4f; Odlec(Dokad(od, 24f)); }
    /// jedna zrywa sie przed czlowiekiem, reszta stada w poblizu leci za nia po chwili, kazda troche gdzie indziej
    void Poderwij(Vector3 dokad) { if (!stado) return; foreach (var q in stado.Sztuki) { var o = q as Ara; if (!o || o == this || o.WLocie || !o.isActiveAndEnabled || (o.transform.position - transform.position).sqrMagnitude > 81f) continue; o.ploszPo = Time.time + Random.Range(.15f, .9f); o.ploszDo = dokad + new Vector3(Random.Range(-3.5f, 3.5f), 0f, Random.Range(-3.5f, 3.5f)); } }

    public override Dzien DzienZ { get { return dzien; } }
    protected override void Zachowanie(float dt)
    {
        if (dzien != null && samodzielne && dzien.scena != "") dzien.Krok();      // scena biegnie takze w locie (druga ara startuje chwile po pierwszej)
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
                if (trasa.Count > 0 && (new Vector2(cel.x - transform.position.x, cel.z - transform.position.z)).sqrMagnitude < 81f) { cel = trasa.Count > 1 ? trasa.Dequeue() : Ziemia(trasa.Dequeue()); koniec = t + 60f; }
                Skret(cel, trasa.Count > 0 ? 62f : 100f); var p = transform.position; var plasko = cel - p; plasko.y = 0; float odl = plasko.magnitude;
                float docelowa = trasa.Count > 0 ? Mathf.Max(Ziemia(p).y, cel.y) + wysokoscLotu + Mathf.Sin(Time.time * .7f + fala) * 1.6f : odl > 6f ? Mathf.Max(cel.y + Mathf.Min(wysokoscLotu, 2f + odl * .42f), cel.y) : cel.y + .55f + odl * .35f, vv = Mathf.Lerp(predkoscLotu * .35f, predkoscLotu, Mathf.Clamp01(odl / 8f));
                p += transform.forward * vv * dt; p.y = Mathf.MoveTowards(p.y, docelowa, 2.4f * dt); transform.position = p;
                if (trasa.Count == 0 && odl < 1.3f && p.y < cel.y + 1.2f || t > koniec) { hC = p.y; cel = Ziemia(p + transform.forward * .9f); Graj("Ladowanie", CzasLadowania, .08f); }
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
        if (trasaPo > 0f && Time.time >= trasaPo) { trasaPo = -1f; if (!WLocie && trasa.Count > 0) { spokoj = 6f; Lec(trasa.Dequeue()); return; } }
        if (ploszPo > 0f && Time.time >= ploszPo) { ploszPo = -1f; spokoj = 6f; Odlec(ploszDo); return; }
        var g = Gracz();
        if (g && spokoj <= 0)
        {
            var k = g.position - transform.position; k.y = 0; float o = k.magnitude;
            if (o < ucieka && stan != "Reaguje") { var c = Losowe(promien); for (int i = 0; i < 8 && Vector3.Distance(c, g.position) < 6f; i++) c = Losowe(promien); Odlec(c); Poderwij(c); return; }
            if (o < zauwaza && stan != "Reaguje") { spokoj = 8f; if (dzien != null) dzien.Przerwij(); Reaguj(); return; }
        }
        if (g && stan == "Reaguje" && !naSwoich) Skret(g.position, 60);
        if (dzien != null)      // co robi i kiedy, decyduje jej dzien
        {
            if (dzien.scena == "") { if (stan == "Reaguje" && t < koniec) return; dzien.Krok(); }
            if (t >= koniec && stan != "Stoi" && stan != "Spi") Graj("Stoi", 1e9f); return;
        }
        if (t < koniec) return;
        float x = Random.value;
        if (x < .28f) Idz(Losowe(Mathf.Min(promien, 2.5f))); else if (x < .36f) Biegnij(Losowe(Mathf.Min(promien, 4f))); else if (x < .58f) Jedz(); else if (x < .80f) RozgladajSie(); else if (x < .86f) Spij(Random.Range(12f, 25f)); else Stoj();
    }
}
