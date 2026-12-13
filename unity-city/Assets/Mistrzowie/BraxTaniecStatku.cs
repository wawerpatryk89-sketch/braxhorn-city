using UnityEngine;

// A local dance partner for each floor. Keep the player's Idle clip running underneath,
// so movement, jumping, travel, water and seated poses keep their normal controls.
[DefaultExecutionOrder(200)]
public sealed class BraxTaniecStatku : MonoBehaviour, IBraxInterakcja
{
    public BraxDyskotekaStatku klub;
    public BraxDJStatku dj;
    public Bounds parkiet; // relative to the club, including its own deck scale
    public float jednostka = 1f;

    BraxGymPlayer gracz;
    AudioSource muzyka;
    Vector3 poczatek, pozycjaBioder;
    float waga, takt;
    bool taniec, zmienionaPoza;
    // Hips, Spine, Head, then six bones per side. Resolve once when the player starts.
    readonly Transform[] kosci = new Transform[15];
    readonly Quaternion[] obroty = new Quaternion[15];

    void OnEnable() { BraxInterakcje.Dodaj(this); }
    void OnDisable() { BraxInterakcje.Usun(this); Przywroc(); Koniec(); }

    bool NaParkiecie(Vector3 p) => parkiet.Contains(transform.InverseTransformPoint(p));

    static bool Wolny(BraxGymPlayer g) => g && g.visual && g.clips && g.body && g.body.enabled &&
        !g.Martwy && !g.Swimming && !g.vessel && !g.seat && !g.championsCar &&
        (!g.waterMotion || !g.waterMotion.Busy) && g.clips.IsPlaying("Idle");

    public string Kontekst(Vector3 p)
    {
        if (!klub || !klub.isActiveAndEnabled || !NaParkiecie(p)) return "";
        var g = BraxChampionsGry.Gracz;
        if (!Wolny(g) || g.Wstrzymany || (dj && dj.PrzyPulpicie(p))) return "";
        return taniec ? "PRZESTAŃ TAŃCZYĆ" : "TAŃCZ";
    }

    public bool Wykonaj(Vector3 p)
    {
        if (string.IsNullOrEmpty(Kontekst(p))) return false;
        if (taniec) { taniec = false; return true; }
        var g = BraxChampionsGry.Gracz;
        if (gracz != g && !Szkielet(g.visual)) return false;
        gracz = g;
        poczatek = transform.InverseTransformPoint(g.transform.position);
        taniec = true;
        return true;
    }

    bool Szkielet(Transform model)
    {
        var wszystkie = model.GetComponentsInChildren<Transform>(true);
        Transform Znajdz(string nazwa)
        {
            foreach (var t in wszystkie)
                if (t.name == nazwa || t.name.EndsWith(":" + nazwa, System.StringComparison.Ordinal)) return t;
            foreach (var t in wszystkie)
                if (t.name.EndsWith(nazwa, System.StringComparison.Ordinal)) return t;
            return null;
        }
        int i = 0;
        foreach (string nazwa in new[] { "Hips", "Spine", "Head" }) kosci[i++] = Znajdz(nazwa);
        foreach (string bok in new[] { "Left", "Right" })
            foreach (string nazwa in new[] { "UpLeg", "Leg", "Foot", "Arm", "ForeArm", "Hand" })
                kosci[i++] = Znajdz(bok + nazwa);
        foreach (var k in kosci) if (!k) return false;
        return true;
    }

    void Koniec() { gracz = null; taniec = false; waga = 0f; }

    // Undo only our previous additive pose before Unity evaluates the next animation.
    void Update() { Przywroc(); }
    void Przywroc()
    {
        if (!zmienionaPoza) return;
        zmienionaPoza = false;
        if (kosci[0]) kosci[0].localPosition = pozycjaBioder;
        for (int i = 0; i < kosci.Length; i++) if (kosci[i]) kosci[i].localRotation = obroty[i];
    }

    void LateUpdate()
    {
        if (!taniec && waga <= 0f) return;
        if (!Wolny(gracz) || !klub || !klub.isActiveAndEnabled || !NaParkiecie(gracz.transform.position) ||
            (gracz.transform.position - transform.TransformPoint(poczatek)).sqrMagnitude > .0225f * jednostka * jednostka)
        { Koniec(); return; }

        if (!gracz.Wstrzymany)
        {
            waga = Mathf.MoveTowards(waga, taniec ? 1f : 0f, Time.deltaTime * 4f);
            if (!muzyka && klub.muzyka) muzyka = klub.muzyka.GetComponent<AudioSource>();
            takt = muzyka && muzyka.isPlaying
                ? BraxChampionsPulsSwiatla.Uderzenie(muzyka.time, klub.bpmMapy, klub.mapa)
                : takt + Time.deltaTime * klub.bpm / 60f;
        }
        if (waga <= 0f) { if (!taniec) Koniec(); return; }

        for (int i = 0; i < kosci.Length; i++) obroty[i] = kosci[i].localRotation;
        var biodra = kosci[0];
        pozycjaBioder = biodra.localPosition;
        zmienionaPoza = true;
        var lewa = kosci[5].position; var prawa = kosci[11].position;
        var obrotL = kosci[5].rotation; var obrotP = kosci[11].rotation;
        var przod = BraxChampionsGry.Przod(gracz);
        var bok = Vector3.Cross(Vector3.up, przod);
        float faza = Mathf.PI * Mathf.Repeat(takt, 16f);
        float balans = Mathf.Sin(faza), puls = .5f + .5f * Mathf.Cos(2f * faza);
        float refren = Mathf.SmoothStep(0f, 1f, .5f - 2f * Mathf.Sin(faza / 8f));
        biodra.position += (bok * (.074f * balans) - Vector3.up * (.036f + .079f * puls)) * (jednostka * waga);
        biodra.rotation = Quaternion.AngleAxis(12f * waga * balans, Vector3.up) * biodra.rotation;
        kosci[1].rotation = Quaternion.AngleAxis(-21f * waga * balans, Vector3.up) *
            Quaternion.AngleAxis(-7f * waga * balans, przod) * kosci[1].rotation;
        kosci[2].rotation = Quaternion.AngleAxis(9f * waga * puls, bok) * kosci[2].rotation;
        Strona(3, -1f, lewa, obrotL, bok, przod, balans, puls, refren);
        Strona(9, 1f, prawa, obrotP, bok, przod, balans, puls, refren);
    }

    static void Celuj(Transform kosc, Transform koniec, Vector3 cel, float w)
    {
        var od = koniec.position - kosc.position;
        if (od.sqrMagnitude < 1e-7f || cel.sqrMagnitude < 1e-7f) return;
        var q = Quaternion.FromToRotation(od, cel);
        kosc.rotation = Quaternion.Slerp(Quaternion.identity, q, w) * kosc.rotation;
    }

    void Strona(int i, float znak, Vector3 stopa, Quaternion obrot, Vector3 bok, Vector3 przod,
                float balans, float puls, float refren)
    {
        float krok = Mathf.Max(0f, -znak * balans);
        Vector3 naBok = bok * znak;
        // Fix the loaded foot to the floor. Bend the other knee and lift the opposite foot.
        stopa += (Vector3.up * .10f + przod * .105f + naBok * .057f) * (krok * krok * jednostka * waga);
        var udo = kosci[i]; var kolano = kosci[i + 1]; var but = kosci[i + 2];
        float a = Vector3.Distance(udo.position, kolano.position), b = Vector3.Distance(kolano.position, but.position);
        var droga = stopa - udo.position;
        if (a > .01f && b > .01f && droga.sqrMagnitude > .0001f)
        {
            float d = Mathf.Clamp(droga.magnitude, Mathf.Abs(a - b) + .001f, a + b - .001f);
            float x = (a * a + d * d - b * b) / (2f * d);
            var os = droga.normalized;
            var zgiecie = Vector3.ProjectOnPlane(przod + naBok * .18f, os).normalized;
            Celuj(udo, kolano, os * x + zgiecie * Mathf.Sqrt(Mathf.Max(0f, a * a - x * x)), waga);
            Celuj(kolano, but, stopa - kolano.position, waga);
            but.rotation = obrot;
        }
        float unies = refren * (.5f + .5f * znak * balans);
        Celuj(kosci[i + 3], kosci[i + 4], naBok * .56f + przod * (.2f + .48f * krok)
              + Vector3.up * (-.84f + 1.33f * unies + .25f * puls), waga);
        Celuj(kosci[i + 4], kosci[i + 5], przod * (.84f - .47f * unies) - naBok * .34f
              + Vector3.up * (.16f + .85f * unies + .48f * puls), waga);
    }
}
