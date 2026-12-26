// Zolw morski: na plazy pelza (Czworonog), w wodzie plywa sam po okolicy. Liczby zgodne z animacjami w ZolwMorski.glb
using UnityEngine;

public class ZolwMorski : Czworonog
{
    static readonly float[] Chod = { 0f, .04f }, Bieg = { 0f, .05f };
    static readonly Odglos[] Je = new[] { new Odglos(0.8f, "Kes", 1f), new Odglos(1.7f, "Kes", 1f), new Odglos(2.55f, "Kes", 1f), new Odglos(3.9f, "Kes", 0.6f), new Odglos(4.7f, "Kes", 0.6f) };
    static readonly Odglos[] Reakcja = new[] { new Odglos(0.5f, "Oddech", 1f), new Odglos(0.98f, "Krok", 0.7f), new Odglos(1.7f, "Krok", 0.7f) };
    static readonly Odglos[] Patrzenie = new[] { new Odglos(1.2f, "Oddech", 0.8f), new Odglos(4.6f, "Oddech", 0.7f) };

    [Header("Plywanie")]
    [Tooltip("Zaznacz dla zolwia w wodzie. Odznaczony pelza po plazy")] public bool wWodzie = false;
    [Tooltip("Wysokosc lustra wody w swiecie")] public float poziomWody = 0f;
    [Tooltip("Jak gleboko plywa, metry pod lustrem wody")] public float glebokoscMin = .6f, glebokoscMax = 4f;
    public float predkoscPlywania = 0.6f, predkoscSzybka = 1.6f;
    [Range(0f, 1f)] public float plusk = .5f;
    float ostatni;

    public ZolwMorski()
    {
        predkoscChodu = 0.14f; predkoscBiegu = 0.36f; zwrotChod = 14f; zwrotBieg = 28f;
        zauwaza = 3.5f; ucieka = 1.6f; promien = 8f;
    }
    protected override float CyklChodu { get { return 2.2f; } }
    protected override float CyklBiegu { get { return 0.85f; } }
    protected override float[] FazyChodu { get { return Chod; } }
    protected override float[] FazyBiegu { get { return Bieg; } }
    protected override float CzasPatrzy { get { return 7f; } }
    protected override float CzasJe { get { return 6.5f; } }
    protected override float CzasReaguje { get { return 3.4f; } }
    protected override Odglos[] PrzyJedzeniu { get { return Je; } }
    protected override Odglos[] PrzyReakcji { get { return Reakcja; } }
    protected override Odglos[] PrzyPatrzeniu { get { return Patrzenie; } }

    protected override void Awake()
    {
        base.Awake(); if (!enabled) return;
        predkoscPlywania *= transform.localScale.y; predkoscSzybka *= transform.localScale.y; if (wWodzie) { cel = NowyCel(); Graj("Plywa", Random.Range(10f, 25f), 0f); }
    }

    // Do wywolania z innych skryptow
    public void DoWody(bool tak) { wWodzie = tak; if (tak) Plyn(NowyCel()); else Stoj(); }
    public void Plyn(Vector3 dokad) { wWodzie = true; cel = dokad; Graj("Plywa", 30f, .60f); }
    public void PlynSzybko(Vector3 dokad) { wWodzie = true; cel = dokad; Graj("Plywa_szybko", 6f, .35f); }

    Vector3 NowyCel()
    {
        var k = Random.insideUnitCircle * promien; var p = dom + new Vector3(k.x, 0f, k.y); p.y = poziomWody - Random.Range(glebokoscMin, glebokoscMax);
        RaycastHit h; if (Physics.Raycast(new Vector3(p.x, poziomWody, p.z), Vector3.down, out h, glebokoscMax + 5f, podloze, QueryTriggerInteraction.Ignore) && !h.transform.IsChildOf(transform)) p.y = Mathf.Max(p.y, h.point.y + .5f);
        p.y = Mathf.Min(p.y, poziomWody - .4f); return p;
    }

    protected override void Zachowanie(float dt)
    {
        if (!wWodzie) { base.Zachowanie(dt); return; }
        bool szybko = stan == "Plywa_szybko"; if (!szybko && stan != "Plywa") { Plyn(NowyCel()); return; }
        float cykl = szybko ? 1.05f : 2.4f, c = Mathf.Repeat(t, cykl); if (c < ostatni) Glos("Plusk", plusk * (szybko ? 1f : .6f)); ostatni = c;
        var g = samodzielne ? Gracz() : null;
        if (g && spokoj <= 0f && (g.position - transform.position).magnitude < ucieka + 1f)
        {
            var od = transform.position - g.position; od.y *= .3f; var p = transform.position + od.normalized * promien; p.y = Mathf.Clamp(p.y, poziomWody - glebokoscMax, poziomWody - glebokoscMin); spokoj = 6f; PlynSzybko(p); return;
        }
        var d = cel - transform.position;
        if (d.magnitude < .8f || t > koniec) { if (szybko || samodzielne) Plyn(samodzielne ? NowyCel() : transform.position + transform.forward * 5f); return; }
        var kier = d.normalized; kier.y = Mathf.Clamp(kier.y, -.45f, .45f); var obrot = Quaternion.LookRotation(kier); float skret = Quaternion.Angle(transform.rotation, obrot);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, obrot, Mathf.Min(szybko ? 70f : 26f, 8f + skret) * dt);
        var q = transform.position + transform.forward * (szybko ? predkoscSzybka : predkoscPlywania) * dt; q.y = Mathf.Min(q.y, poziomWody - .3f); transform.position = q;
    }
}
