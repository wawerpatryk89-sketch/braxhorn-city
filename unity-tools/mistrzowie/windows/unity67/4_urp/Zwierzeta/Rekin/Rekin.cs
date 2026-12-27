// Zarlacz bialy: plywa sam pod woda, czasem wystawia pletwe, krazy wokol gracza, atakuje i wyskakuje z wody.
// Animacje sa "w miejscu", ten skrypt przesuwa rekina i dogina mu cialo na zakretach.
using UnityEngine;
using UnityEngine.Events;

public class Rekin : Zwierze
{
    [Header("Woda")]
    [Tooltip("Wysokosc lustra wody w swiecie")] public float poziomWody = 0f;
    [Tooltip("Jak gleboko plywa, metry pod lustrem wody")] public float glebokoscMin = 1.6f, glebokoscMax = 7f;
    [Tooltip("Najblizej dna, metry")] public float nadDnem = 1.2f;
    [Header("Predkosci, m/s")] public float predkoscPlywania = 1.1f; public float predkoscSzybka = 5.2f;
    [Header("Zachowanie rekina")]
    [Tooltip("Atakuje gracza, ktory jest w wodzie")] public bool atakuje = true;
    [Tooltip("Z ilu metrow gryzie")] public float zasieg = 1.6f;
    [Tooltip("Co ile sekund srednio wyskakuje z wody. 0 = nigdy")] public float wyskokCo = 150f;
    [Tooltip("Tu podepnij odbieranie zycia. Wywolywane w chwili ugryzienia")] public UnityEvent ugryzienie;
    [Header("Kazda sztuka troche inna")] [Range(0f, .2f)] public float rozrzutWielkosci = .10f;
    [Header("Glosnosci")] [Range(0f, 1f)] public float plusk = .55f, szczeki = .5f;

    enum Tryb { Krazy, Pletwa, WokolGracza, Atak, Gryzie, Odplywa, Nabiera, Leci }
    Tryb tryb; float v, vCel, skret, przechyl, wznios, kat, doWyskoku, czas, sk, dlug; Vector3 lot; bool ugryzl, nadWoda; Transform[] kregi; float strona = 1f; readonly Quaternion[] baza = new Quaternion[16], ostatnia = new Quaternion[16]; readonly bool[] jest = new bool[16];
    static readonly int[] doginane = { 4, 3, 2, 1, 0, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 };

    public Rekin() { zauwaza = 22f; ucieka = 0f; promien = 30f; }
    protected override bool Jednorazowa(string s) { return s == "Wyskok"; }

    protected override void Awake()
    {
        base.Awake(); if (!enabled) return;
        transform.localScale *= Random.Range(1f - rozrzutWielkosci, 1f + rozrzutWielkosci); sk = transform.lossyScale.x; dlug = 4f * sk; predkoscPlywania *= sk; predkoscSzybka *= sk; au.minDistance = 4f; au.maxDistance = 70f;
        kregi = new Transform[16]; foreach (var t in GetComponentsInChildren<Transform>(true)) { int k; if (t.name.Length == 3 && t.name[0] == 'K' && int.TryParse(t.name.Substring(1), out k) && k < 16) kregi[k] = t; }
        kat = transform.eulerAngles.y; v = vCel = predkoscPlywania; doWyskoku = wyskokCo * Random.Range(.5f, 1.5f); if (samodzielne) Krazaj(); else Graj("Plywa", 1e9f, 0f);
    }

    // Do wywolania z innych skryptow
    public void Plyn(Vector3 dokad, bool szybko = false) { tryb = Tryb.Krazy; cel = dokad; czas = 40f; Predkosc(szybko ? predkoscSzybka : predkoscPlywania); }
    public void Atakuj() { tryb = Tryb.Atak; czas = 8f; ugryzl = false; Predkosc(predkoscSzybka); }
    public void Wyskocz() { tryb = Tryb.Nabiera; czas = 6f; cel = transform.position + Przod() * dlug * 3f; cel.y = poziomWody - Mathf.Min(glebokoscMax, 3f * sk); Predkosc(predkoscSzybka); }
    public void WystawPletwe() { tryb = Tryb.Pletwa; czas = Random.Range(20f, 40f); cel = NowyCel(); Predkosc(predkoscPlywania * 1.2f); }

    static bool PoraLowow { get { float h = Natura.Godzina; return h >= 5.5f && h < 8f || h > 17.5f && h < 20.5f; } }
    void Krazaj() { tryb = Tryb.Krazy; cel = NowyCel(); czas = Random.Range(10f, 24f); Predkosc(predkoscPlywania); }
    void Predkosc(float p) { vCel = p; string k = p > predkoscPlywania * 2f ? "Plywa_szybko" : "Plywa"; if (stan != k) Graj(k, 1e9f, .45f); }
    Vector3 Przod() { return Quaternion.Euler(0f, kat, 0f) * Vector3.forward; }
    float Dno(Vector3 p)
    {
        var tr = Physics.RaycastAll(new Vector3(p.x, poziomWody + .5f, p.z), Vector3.down, 200f, podloze, QueryTriggerInteraction.Ignore); float y = -1e9f; foreach (var h in tr) if (!h.transform.IsChildOf(transform) && h.point.y > y) y = h.point.y; return y;
    }
    bool Woda(Vector3 p) { return poziomWody - Dno(p) > nadDnem + 1.6f * sk; }
    Vector3 NowyCel()
    {
        for (int i = 0; i < 14; i++) { var k = Random.insideUnitCircle * promien; var p = new Vector3(dom.x + k.x, 0f, dom.z + k.y); if (!Woda(p) || (p - transform.position).magnitude < dlug * 2f) continue; p.y = Mathf.Max(poziomWody - Random.Range(glebokoscMin, glebokoscMax), Dno(p) + nadDnem); return p; }
        return new Vector3(dom.x, poziomWody - glebokoscMin, dom.z);
    }

    public override void Uciekaj(Vector3 od) { if (tryb == Tryb.Krazy || tryb == Tryb.Pletwa) Odplyn(); }

    protected override void Zachowanie(float dt)
    {
        if (!samodzielne && tryb == Tryb.Krazy && stan != "Plywa" && t >= koniec) Graj("Plywa", 1e9f, .4f);
        czas -= dt; if (tryb == Tryb.Leci) { Lot(dt); return; }
        var p = transform.position; var g = Gracz(); bool wWodzie = g && g.position.y < poziomWody + .5f && Woda(g.position); float o = g ? (g.position - p).magnitude : 1e9f;
        if (samodzielne)
        {
            if (wyskokCo > 0f) doWyskoku -= dt * (PoraLowow ? 2.2f : Natura.Upal ? .6f : 1f);      // o swicie i o zmierzchu rekin poluje: czesciej wyskakuje i czesciej plynie z pletwa nad woda
            switch (tryb)
            {
                case Tryb.Krazy: case Tryb.Pletwa:
                    if (atakuje && wWodzie && o < zauwaza && spokoj <= 0f) { tryb = Tryb.WokolGracza; czas = Random.Range(7f, 14f); strona = Random.value < .5f ? 1f : -1f; Predkosc(predkoscPlywania * 1.5f); break; }
                    if (wyskokCo > 0f && doWyskoku <= 0f && !wWodzie && poziomWody - Dno(p) > 4.5f * sk && Woda(p + Przod() * dlug * 3f)) { doWyskoku = wyskokCo * Random.Range(.5f, 1.5f); Wyskocz(); break; }
                    var d = cel - p; if (tryb == Tryb.Krazy) d.y *= .3f; else d.y = 0f; if (d.magnitude < dlug * .8f || czas <= 0f) { if (Random.value < (PoraLowow ? .5f : Natura.Noc ? .35f : .2f)) WystawPletwe(); else Krazaj(); }
                    break;
                case Tryb.WokolGracza:
                    if (!wWodzie || o > zauwaza * 1.6f) { spokoj = 6f; Krazaj(); break; }
                    var w = p - g.position; w.y = 0; w = Quaternion.AngleAxis(38f * strona, Vector3.up) * w.normalized * 6.5f * sk; cel = g.position + w; cel.y = poziomWody - .52f * sk; if (stan == "Plywa" && t > 4f && Random.value < dt * .2f) Graj("Reaguje", 3.3f, .3f); if (czas <= 0f && o > dlug * .9f) { if (Charakter.AtakujLudzi) Atakuj(); else { czas = Random.Range(6f, 12f); strona = -strona; } }      // prawdziwy atak na czlowieka dopiero, gdy wlasciciel go wlaczy; do tego czasu rekin tylko krazy z pletwa nad woda
                    break;
                case Tryb.Odplywa: if (czas <= 0f) { spokoj = Random.Range(4f, 10f); Krazaj(); } break;
            }
        }
        if (tryb == Tryb.Atak)
        {
            if (!g || (!wWodzie && samodzielne)) Krazaj(); else { cel = g.position + Vector3.down * .25f; var doG = cel - p; if (Pysk(p, cel) < zasieg * 1.9f && Vector3.Dot(doG.normalized, transform.forward) > .90f && stan != "Je") { Graj("Je", 3.4f, .12f); tryb = Tryb.Gryzie; czas = 3.3f; ugryzl = false; } else if (czas <= 0f) Odplyn(); }
        }
        else if (tryb == Tryb.Gryzie)
        {
            if (g) cel = g.position; if (!ugryzl && g) { float zost = Mathf.Max(.60f - t, .05f), od = Pysk(p, cel) - .25f * sk; v = vCel = Mathf.Clamp(od / zost, predkoscPlywania * .6f, predkoscSzybka); } else vCel = predkoscPlywania * .5f; if (!ugryzl && t > .60f) { ugryzl = true; Glos("Klapniecie", szczeki); if (g && Pysk(p, g.position) < zasieg) { Glos("Plusk", plusk * .7f); if (ugryzienie != null) ugryzienie.Invoke(); if (samodzielne && Natura.GraczWWodzie) Natura.Zran(46f, transform.position, "Rekin"); } } if (czas <= 0f) Odplyn();
        }
        else if (tryb == Tryb.Nabiera)
        {
            var d = cel - p; if (czas > 3.4f) { if (d.magnitude < dlug * .8f || czas < 3.6f) { czas = 3.4f; } } else { cel = p + Przod() * dlug; cel.y = poziomWody + dlug * 1.4f; vCel = predkoscSzybka * 1.55f; if (p.y > poziomWody - .55f * sk) { tryb = Tryb.Leci; lot = transform.forward * v; lot.y = Mathf.Max(lot.y, 7.4f * Mathf.Sqrt(sk)); nadWoda = true; Graj("Wyskok", 2.6f, .12f); Glos("Plusk", plusk); return; } if (czas <= 0f) Krazaj(); }
        }
        if (stan == "Reaguje" && t >= koniec) Graj("Plywa", 1e9f, .4f);
        Plywanie(dt);
    }
    float Pysk(Vector3 p, Vector3 q) { return (q - (p + transform.forward * 1.7f * sk)).magnitude; }
    void Odplyn() { tryb = Tryb.Odplywa; czas = Random.Range(3f, 5f); var a = Przod(); cel = transform.position + (Quaternion.Euler(0f, Random.Range(-60f, 60f), 0f) * a) * 40f; cel.y = poziomWody - glebokoscMax * .7f; Predkosc(predkoscSzybka * .8f); }

    void Plywanie(float dt)
    {
        var p = transform.position; v = Mathf.MoveTowards(v, vCel, dt * (vCel > v ? 4.5f : 2.2f) * sk); var d = cel - p; float chce = Omin(p, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg), roz = Mathf.DeltaAngle(kat, chce), prom = (tryb == Tryb.Gryzie ? .45f : tryb == Tryb.Atak ? .75f : 1.35f) * dlug, najw = v / prom * Mathf.Rad2Deg;
        float s = Mathf.Clamp(roz * 1.1f, -najw, najw); skret = Mathf.MoveTowards(skret, s, dt * Mathf.Max(najw, 12f) * 1.6f); kat += skret * dt;
        float yc = cel.y; if (tryb == Tryb.Pletwa || tryb == Tryb.WokolGracza) yc = poziomWody - .50f * sk; else if (tryb != Tryb.Nabiera) { yc = Mathf.Min(yc, poziomWody - .70f * sk); yc = Mathf.Max(yc, Dno(p + Przod() * dlug * .8f) + nadDnem); }
        float h = new Vector2(d.x, d.z).magnitude, pc = tryb == Tryb.Nabiera && czas <= 3.4f ? 62f : Mathf.Clamp(Mathf.Atan2(yc - p.y, tryb == Tryb.Pletwa || tryb == Tryb.WokolGracza ? dlug * .7f : Mathf.Max(h * .5f, dlug * 1.2f)) * Mathf.Rad2Deg, -32f, 32f); wznios = Mathf.MoveTowards(wznios, pc, dt * (tryb == Tryb.Nabiera || tryb == Tryb.Gryzie ? 70f : 16f + 5f * v)); przechyl = Mathf.Lerp(przechyl, -Mathf.Clamp(skret * .55f, -32f, 32f), 1f - Mathf.Exp(-3f * dt));
        transform.rotation = Quaternion.Euler(-wznios, kat, przechyl); p += transform.forward * v * dt; if (tryb != Tryb.Nabiera && p.y > poziomWody - .48f * sk) p.y = Mathf.MoveTowards(p.y, poziomWody - .48f * sk, dt * 2f); transform.position = p;
    }
    /// Gdy przed pyskiem robi sie plytko, skreca tam, gdzie jest woda
    float Omin(Vector3 p, float chce)
    {
        if (tryb == Tryb.Gryzie || Woda(p + Przod() * dlug * 1.7f)) return chce; float w = Mathf.DeltaAngle(kat, chce) >= 0f ? 1f : -1f;
        for (int i = 1; i <= 4; i++) for (int j = 0; j < 2; j++) { float a = kat + (j == 0 ? w : -w) * i * 40f; if (Woda(p + Quaternion.Euler(0f, a, 0f) * Vector3.forward * dlug * 1.7f)) return a; }
        return kat + 170f;
    }
    void Lot(float dt)
    {
        lot += Vector3.down * 9.81f * dt; var p = transform.position + lot * dt; transform.position = p; wznios = Mathf.MoveTowards(wznios, Mathf.Atan2(lot.y, new Vector2(lot.x, lot.z).magnitude) * Mathf.Rad2Deg, dt * 95f); przechyl = Mathf.MoveTowards(przechyl, 38f, dt * 34f); transform.rotation = Quaternion.Euler(-wznios, kat, przechyl); skret = Mathf.MoveTowards(skret, 0f, dt * 40f);
        if (nadWoda && lot.y < 0f && p.y < poziomWody + .2f) { nadWoda = false; Glos("Plusk", plusk); }
        if (!nadWoda && p.y < poziomWody - 1.2f * sk) { v = Mathf.Max(lot.magnitude * .5f, predkoscPlywania); wznios = Mathf.Max(wznios, -45f); spokoj = 5f; Krazaj(); vCel = predkoscPlywania; }
    }

    // na zakrecie cialo ulozy sie wzdluz luku, po ktorym plynie
    protected virtual void LateUpdate()
    {
        if (kregi == null) return; float naKregu = Mathf.Clamp(skret / Mathf.Max(v, .3f), -26f, 26f) * .196f * sk; var os = transform.up;
        foreach (int i in doginane)
        {
            var k = kregi[i]; if (!k) continue; var q = k.localRotation; if (Quaternion.Dot(q, ostatnia[i]) > .9999999f && jest[i]) q = baza[i];      // klip nie ruszyl kosci w tej klatce
            baza[i] = q; k.localRotation = q; k.rotation = Quaternion.AngleAxis(i < 5 ? naKregu : -naKregu, os) * k.rotation; ostatnia[i] = k.localRotation; jest[i] = true;
        }
    }
}
