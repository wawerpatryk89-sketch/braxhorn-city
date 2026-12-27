// Wspolne zachowanie wezy. Glowa rysuje slad, a kazdy kreg jedzie dokladnie po tym sladzie, wiec cialo sie nie slizga ani na ziemi, ani na drzewie.
// Waz pelza, wspina sie po pniu dowolnej grubosci, zawraca na gorze, schodzi, zwija sie do snu, a przed graczem syczy i kasa.
// Z klipow GLB biora sie tylko: oddech, jezyk i szczeka. Bez "samodzielne" graja zwykle klipy w miejscu.
using System.Collections.Generic;
using UnityEngine;

public abstract class Waz : Zwierze
{
    [Header("Predkosci, m/s")] public float predkoscChodu = .25f; public float predkoscBiegu = .7f;
    [Header("Drzewa")]
    [Tooltip("Pnie, po ktorych waz moze wchodzic. Puste = sam szuka w poblizu obiektow z CapsuleCollider")] public Transform[] drzewa;
    [Tooltip("Promien pnia w metrach. 0 = z CapsuleCollider")] public float promienPnia = 0f;
    [Tooltip("Jak wysoko wchodzi, w metrach. 0 = z CapsuleCollider, najwyzej 4 m")] public float wysokosc = 0f;
    [Range(0f, 1f), Tooltip("Jak czesto wybiera drzewo zamiast ziemi")] public float lubiDrzewa = .5f;
    [Tooltip("Zaznacz, jesli waz ma lezec owiniety na galezi. Prefab ustaw w osi galezi, galaz wzdluz osi Z")] public bool naGalezi = false;
    [Header("Kazda sztuka troche inna")] [Range(0f, .25f)] public float rozrzutWielkosci = .12f;
    [Header("Glosnosci")] [Range(0f, 1f)] public float glos = .5f; [Range(0f, 1f)] public float szelest = .25f;

    protected abstract float Dlugosc { get; }
    /// Odleglosc kregow K00, K01... od czubka pyska i wysokosc srodka ciala nad podlozem w tych miejscach
    protected abstract float[] Kregi { get; }
    protected abstract float[] Promienie { get; }
    protected abstract float StawGlowy { get; }
    /// true: straszy i kasa, false: ucieka
    protected virtual bool Straszy { get { return true; } }

    enum Tryb { Ziemia, DoDrzewa, WGore, Nawrot, WDol, Zwija, NaZwoju, Rozwija }
    struct Pien { public Vector3 os; public float r, h; }
    const float Kat = 30f;

    Tryb tryb; Pien pien; readonly List<Vector3> S = new List<Vector3>(), O = new List<Vector3>(); readonly List<Pien> pnie = new List<Pien>();
    Transform[] kregi; Quaternion[] spoczynek; Transform glowa; Quaternion spGlowy; Vector3[] C, F, U; float[] dk, gk; float L, gm, krok, sk, sG;
    float pozycja, v, vCel, kurs, faza, ampl, falaS, fi, wys, beta, strona, odPnia, rZwoju, dZwoju, zapas, patrzP, patrzS; Vector3 radOst; bool idzie, gotowy; int srodek; AudioSource auSzelest;
    int nrGlosu; float ruchliwy = .5f;      // usposobienie tej jednej sztuki, stale (z miejsca, w ktorym mieszka)

    protected override void Awake()
    {
        base.Awake(); if (!enabled) return; ruchliwy = (float)new System.Random(Mathf.RoundToInt(transform.position.x * 13f + transform.position.z * 7f) + GetType().Name.Length).NextDouble();
        transform.localScale *= Random.Range(1f - rozrzutWielkosci, 1f + rozrzutWielkosci * .5f); sk = transform.lossyScale.x;
        var smr = GetComponentsInChildren<SkinnedMeshRenderer>(true); if (smr.Length == 0) return; var b = smr[0].bones; var bp = smr[0].sharedMesh.bindposes; int n = Kregi.Length; kregi = new Transform[n]; spoczynek = new Quaternion[n]; C = new Vector3[n]; F = new Vector3[n]; U = new Vector3[n]; dk = new float[n]; gk = new float[n];
        for (int i = 0; i < b.Length; i++)
        {
            if (!b[i]) continue; string s = b[i].name; var q = bp[i].inverse.rotation;
            if (s == "Glowa") { glowa = b[i]; spGlowy = q; }
            else if (s.Length == 3 && s[0] == 'K') { int k; if (int.TryParse(s.Substring(1), out k) && k < n) { kregi[k] = b[i]; spoczynek[k] = q; } }
        }
        if (!glowa) return; for (int i = 0; i < n; i++) if (!kregi[i]) return;
        for (int i = 0; i < n; i++) if (kregi[i].parent && kregi[i].parent.name[0] != 'K') srodek = i;
        L = Dlugosc * sk; for (int i = 0; i < n; i++) { dk[i] = Kregi[i] * sk; gk[i] = Promienie[i] * sk; gm = Mathf.Max(gm, gk[i]); }
        sG = StawGlowy * sk; krok = L / 160f; predkoscChodu *= sk; predkoscBiegu *= sk;
        foreach (var r in smr) r.localBounds = new Bounds(Vector3.zero, Vector3.one * Dlugosc * 1.6f);
        if (Klipy("Szelest") != null) { auSzelest = gameObject.AddComponent<AudioSource>(); auSzelest.clip = Klipy("Szelest")[0]; auSzelest.loop = true; auSzelest.playOnAwake = false; auSzelest.spatialBlend = 1; auSzelest.minDistance = .6f; auSzelest.maxDistance = 12; auSzelest.volume = 0; }
        if (naGalezi || !samodzielne) { Graj(naGalezi ? "Na_galezi" : "Stoi", 1e9f, 0f); return; }
        SzukajDrzew(); var f = transform.forward; kurs = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; cel = transform.position + f * L * 4f; ampl = 46f; falaS = .60f * L;
        var p = Ziemia(transform.position - f * L * .5f); S.Add(p); O.Add(Vector3.up); int ile = Mathf.CeilToInt(L * 1.02f / krok) + 6; for (int i = 0; i < ile; i++) Dodaj(); pozycja = S.Count - 3; gotowy = true; Odpocznij(Random.Range(1f, 6f));
    }

    void SzukajDrzew()
    {
        pnie.Clear();
        if (drzewa != null) foreach (var d in drzewa) if (d) DodajPien(d, d.GetComponentInChildren<CapsuleCollider>());
        if (pnie.Count == 0) foreach (var c in Physics.OverlapSphere(dom, promien, podloze, QueryTriggerInteraction.Ignore)) { var k = c as CapsuleCollider; if (k && !k.transform.IsChildOf(transform) && k.direction == 1 && !k.GetComponentInParent<CharacterController>() && !k.GetComponentInParent<Rigidbody>() && !k.GetComponentInParent<Zwierze>()) DodajPien(k.transform, k); }
    }
    void DodajPien(Transform d, CapsuleCollider k)
    {
        Pien p; p.os = d.position; p.r = promienPnia; p.h = wysokosc;
        if (k) { var s = k.transform.lossyScale; var c = k.transform.TransformPoint(k.center); p.os = new Vector3(c.x, d.position.y, c.z); if (p.r <= 0) p.r = k.radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z)); if (p.h <= 0) p.h = Mathf.Min(4f, k.height * Mathf.Abs(s.y) * .8f); }
        if (p.r <= 0) p.r = .15f; if (p.h <= 0) p.h = 3f; if (p.r > gm * .8f && p.r < 1.2f && p.h > 1.2f * gm + .25f * L) pnie.Add(p);
    }

    // ---- polecenia, takze z innych skryptow
    public void Pelznij(Vector3 dokad, bool szybko = false) { if (!gotowy) return; cel = Ziemia(dokad); if (tryb == Tryb.NaZwoju || tryb == Tryb.Zwija) { tryb = Tryb.Rozwija; dZwoju = 0; } else if (tryb != Tryb.Ziemia && tryb != Tryb.DoDrzewa && tryb != Tryb.Rozwija) { idzie = true; vCel = szybko ? predkoscBiegu : predkoscChodu; return; } else if (tryb == Tryb.DoDrzewa) tryb = Tryb.Ziemia; idzie = true; vCel = szybko ? predkoscBiegu : predkoscChodu; ampl = szybko ? 52f : 46f; Graj("Stoi", 60f, .3f); }
    /// Wejdz na najblizszy pien. Zwraca false, gdy nie ma drzewa w poblizu
    public bool WejdzNaDrzewo()
    {
        if (!gotowy || tryb != Tryb.Ziemia) return false; if (pnie.Count == 0) SzukajDrzew(); if (pnie.Count == 0) return false;
        pien = pnie[Random.Range(0, pnie.Count)]; var a = pien.os - S[S.Count - 1]; a.y = 0; if (a.magnitude < pien.r + .30f * L) return false; strona = Random.value < .5f ? 1f : -1f; tryb = Tryb.DoDrzewa; idzie = true; vCel = predkoscChodu; ampl = 46f; Graj("Stoi", 90f, .3f); return true;
    }
    public void ZwinSie() { if (!gotowy || tryb != Tryb.Ziemia) return; tryb = Tryb.Zwija; var kd = S[S.Count - 1] - S[S.Count - 2]; kurs = Mathf.Atan2(kd.x, kd.z) * Mathf.Rad2Deg; strona = Random.value < .5f ? 1f : -1f; rZwoju = Mathf.Sqrt(Mathf.Pow(1.9f * gm, 2) + .86f * L * 2.08f * gm / Mathf.PI); dZwoju = 0; idzie = true; vCel = predkoscChodu; Graj("Stoi", 120f, .4f); }
    public void Reaguj() { if (!gotowy) { Graj("Reaguje", 4f, .15f); return; } nrGlosu = 0; idzie = false; vCel = 0; Graj("Reaguje", 4f, .10f); }
    public void RozgladajSie() { Graj("Rozglada_sie", 8f, .3f); idzie = false; vCel = 0; }
    public bool NaDrzewie { get { return tryb == Tryb.WGore || tryb == Tryb.Nawrot || tryb == Tryb.WDol; } }
    void Odpocznij(float s) { idzie = false; vCel = 0; Graj("Stoi", s, .4f); }

    // ---- slad: kolejny punkt o jeden krok dalej. S = punkt na powierzchni, O = kierunek, w ktorym cialo od niej odstaje
    void Dodaj()
    {
        var s = S[S.Count - 1]; var o = Vector3.up; faza += krok;
        switch (tryb)
        {
            case Tryb.Ziemia:
            case Tryb.DoDrzewa:
                var c = cel; float a = ampl; float dt = 1e9f;
                if (tryb == Tryb.DoDrzewa) { var w = pien.os - s; w.y = 0; float d = w.magnitude, al = Mathf.Asin(Mathf.Clamp(pien.r / Mathf.Max(d, 1e-4f), 0f, 1f)); dt = Mathf.Sqrt(Mathf.Max(d * d - pien.r * pien.r, 0f)); c = s + Quaternion.AngleAxis(-strona * al * Mathf.Rad2Deg, Vector3.up) * w; a *= Mathf.Clamp01((dt - .10f * L) / (.35f * L)); }
                var k = c - s; float chce = Mathf.Atan2(k.x, k.z) * Mathf.Rad2Deg, skr = krok / (dt < .35f * L ? .04f : .15f) / L * Mathf.Rad2Deg; kurs = Mathf.MoveTowardsAngle(kurs, chce, dt < .06f * L ? 999f : skr);
                s = NaZiemi(s + Kier(kurs + a * Mathf.Sin(faza / falaS * 2f * Mathf.PI)) * krok, s.y);
                if (dt < 4f * gm) { var rd = s - pien.os; rd.y = 0; o += rd.normalized * Mathf.Clamp01(1f - dt / (4f * gm)); }
                if (odPnia > 0f) { odPnia = Mathf.Max(0f, odPnia - krok / (4f * gm)); o += radOst * odPnia; }
                if (dt < krok * 1.2f) { var rd = s - pien.os; rd.y = 0; fi = Mathf.Atan2(rd.x, rd.z); wys = 0; beta = 0; pien.os.y = s.y; tryb = Tryb.WGore; }
                break;
            case Tryb.WGore:
            case Tryb.Nawrot:
            case Tryb.WDol:
                float R = pien.r + gm;
                if (tryb == Tryb.WGore) beta = Mathf.MoveTowards(beta, Kat, krok / (.10f * L) * Mathf.Rad2Deg);
                else if (tryb == Tryb.Nawrot) { float rn = Mathf.Max(.5f * Mathf.PI * R * Mathf.Sin(Kat * Mathf.Deg2Rad), 1.5f * gm); beta += krok / rn * Mathf.Rad2Deg; if (beta >= 180f + Kat) { beta = 180f + Kat; tryb = Tryb.WDol; } }
                else { float rf = .22f * L; beta = 180f + Mathf.Min(Kat, Mathf.Acos(Mathf.Clamp(1f - Mathf.Max(wys, 0f) / rf, -1f, 1f)) * Mathf.Rad2Deg + 1.2f); }
                float be = (beta + (tryb == Tryb.Nawrot ? 0f : 7f * Mathf.Sin(faza / (.21f * L) * 2f * Mathf.PI) * Mathf.Clamp01(wys / (.1f * L)))) * Mathf.Deg2Rad; fi += strona * Mathf.Cos(be) * krok / R; wys += Mathf.Sin(be) * krok;
                var ra = new Vector3(Mathf.Sin(fi), 0f, Mathf.Cos(fi)); s = pien.os + ra * pien.r + Vector3.up * wys; o = ra + Vector3.up * Mathf.Clamp01(1f - wys / (3f * gm));
                if (tryb == Tryb.WDol && wys < .004f * L) { tryb = Tryb.Ziemia; odPnia = 1f; radOst = ra; kurs = Mathf.Atan2(ra.z, -ra.x) * Mathf.Rad2Deg + (strona > 0 ? 180f : 0f); faza = 0; cel = Ziemia(s + Kier(kurs) * L * 1.2f + ra * L * Random.Range(.4f, 1.2f)); s = NaZiemi(s, s.y); }
                break;
            case Tryb.Zwija:
                dZwoju += krok; float rin = 1.9f * gm; bool koniecZ = rZwoju <= rin; if (!koniecZ) { rZwoju -= 2.08f * gm * krok / (2f * Mathf.PI * rZwoju); zapas = 0; } else zapas += krok;
                float wyj = koniecZ ? Mathf.Clamp01(zapas / (.075f * L)) : 0f; kurs += strona * krok / Mathf.Max(rZwoju, rin) * Mathf.Rad2Deg * (1f - wyj); s = NaZiemi(s + Kier(kurs) * krok, s.y); if (koniecZ) s.y += 2.15f * gm * Mathf.SmoothStep(0f, 1f, zapas / (.07f * L)); if (zapas > .085f * L) { tryb = Tryb.NaZwoju; }
                break;
            case Tryb.NaZwoju: case Tryb.Rozwija:
                dZwoju += krok; float ro = Mathf.Sqrt(Mathf.Pow(1.9f * gm, 2) + .86f * L * 2.08f * gm / Mathf.PI) * 1.9f; s = NaZiemi(s + Kier(kurs) * krok, s.y); s.y += 2.15f * gm * (1f - Mathf.SmoothStep(0f, 1f, (dZwoju - ro) / (.12f * L))); if (tryb == Tryb.Rozwija && dZwoju > ro + .13f * L) { tryb = Tryb.Ziemia; faza = 0; }
                break;
        }
        S.Add(s); O.Add(o); int max = Mathf.CeilToInt(L / krok * 1.6f) + 40; if (S.Count > max + 60) { int u = S.Count - max; S.RemoveRange(0, u); O.RemoveRange(0, u); pozycja -= u; }
    }
    static Vector3 Kier(float st) { st *= Mathf.Deg2Rad; return new Vector3(Mathf.Sin(st), 0f, Mathf.Cos(st)); }
    Vector3 NaZiemi(Vector3 p, float y) { float z = Ziemia(new Vector3(p.x, y, p.z)).y; p.y = z; return p; }

    protected override void Graj(string s, float czas, float plynnie = .30f) { nrGlosu = 0; base.Graj(s, czas, plynnie); }

    /// ucieczka przed drapieznikiem; na drzewie waz zostaje na drzewie
    public override void Uciekaj(Vector3 od) { if (!gotowy || NaDrzewie || spokoj > 6f) return; spokoj = 9f; var k = glowa.position - od; k.y = 0f; Pelznij(glowa.position + k.normalized * promien * .7f, true); }
    bool ukasil;

    protected override void Zachowanie(float dt)
    {
        if (!gotowy) { if (stan == "Reaguje" && nrGlosu == 0 && t > .45f) { nrGlosu = 1; Glos("Syk", glos); } if (t >= koniec) Graj(naGalezi ? "Na_galezi" : "Stoi", 1e9f, .4f); return; }
        v = Mathf.MoveTowards(v, idzie ? vCel : 0f, dt * Mathf.Max(predkoscChodu * 1.4f, v)); if (auSzelest) { float gl = szelest * glosnosc * Mathf.Clamp01(v / predkoscChodu); if (gl > .001f && !auSzelest.isPlaying) auSzelest.Play(); auSzelest.volume = gl; auSzelest.pitch = .85f + .25f * v / predkoscBiegu; if (gl <= .001f && auSzelest.isPlaying) auSzelest.Pause(); }
        // glowa jedzie po sladzie
        if (v > 0f)
        {
            int i = Mathf.Clamp((int)pozycja, 0, S.Count - 2); float kr = (S[i + 1] + O[i + 1] * gm - S[i] - O[i] * gm).magnitude; pozycja += v * dt / Mathf.Max(kr, krok * .3f);
            while (pozycja > S.Count - 2) { var przed = tryb; Dodaj(); if (tryb == Tryb.NaZwoju) { idzie = false; v = 0; pozycja = Mathf.Min(pozycja, S.Count - 1.01f); if (przed != Tryb.NaZwoju) Graj("Spi", Random.Range(25f, 70f), 1f); break; } }
        }
        if (stan == "Reaguje") { if (nrGlosu == 0 && t > .45f) { nrGlosu = 1; Glos("Syk", glos); } if (t < 1.9f) ukasil = false; else if (!ukasil && t > 2.05f) { ukasil = true; var gr = Natura.Gracz; if (Straszy && samodzielne && Natura.GraczPieszo && (gr - glowa.position).magnitude < .35f * L + .55f) Natura.Zran(Dlugosc > 2f ? 24f : 14f, glowa.position, "Waz"); } }
        var g = Gracz();
        if (samodzielne && g && spokoj <= 0f && tryb != Tryb.NaZwoju && tryb != Tryb.Zwija && tryb != Tryb.Rozwija)
        {
            var k = g.position - glowa.position; if (Mathf.Abs(k.y) < 2.5f) k.y = 0; float o = k.magnitude;
            if (o < zauwaza)
            {
                spokoj = Straszy ? 5.5f : 9f; if (Straszy && stan != "Reaguje") { zapas = 1f; Reaguj(); return; }
                if (tryb == Tryb.Ziemia || tryb == Tryb.DoDrzewa) { k.y = 0; Pelznij(glowa.position - k.normalized * promien * .7f, true); return; }
            }
        }
        // co dalej
        if (tryb == Tryb.WGore && wys > pien.h) { if (idzie) { Odpocznij(Random.Range(8f, 25f)); } else if (t >= koniec && v <= 0f) { if (stan == "Stoi" && Random.value < .5f) { RozgladajSie(); koniec = 8f; } else { tryb = Tryb.Nawrot; idzie = true; vCel = predkoscChodu; Graj("Stoi", 120f, .3f); } } return; }
        if (idzie) { if (tryb == Tryb.Ziemia) { var r = cel - S[S.Count - 1]; r.y = 0; if (r.magnitude < .22f * L || t > koniec) Odpocznij(Random.Range(3f, 9f)); } return; }
        if (t < koniec) return; if (!samodzielne) return;
        if (tryb != Tryb.Ziemia && tryb != Tryb.NaZwoju) { idzie = true; vCel = predkoscChodu; Graj("Stoi", 120f, .3f); return; }
        // DZIEN WEZA (wlasciciel, 27.12.2026, 00:49: "zeby nie bylo monotonii"): weze sa nocne. W dzien glownie leza zwiniete i tylko czasem sprawdzaja jezykiem powietrze, rano grzeja sie wyciagniete,
        // w upal prawie sie nie ruszaja, o zmierzchu i noca pelzaja i wchodza na drzewa. Kazda sztuka ma swoje usposobienie: ruchliwa pelza czesciej, leniwa przesypia caly dzien.
        float h = Natura.Godzina; bool noc = Natura.Noc, zmierzch = h > 17.5f && !noc, rano = h >= 5.5f && h < 9.5f; float chec = (noc ? 1f : zmierzch ? .85f : rano ? .45f : Natura.Upal ? .12f : .3f) * (.55f + ruchliwy * .9f);
        if (tryb == Tryb.NaZwoju) { if (Random.value > chec) { if (Random.value < .25f) RozgladajSie(); else Graj("Spi", Random.Range(30f, 80f), 1f); return; } Pelznij(Losowe(promien)); return; }
        float x = Random.value; if (x < lubiDrzewa * (noc || zmierzch ? 1.2f : .5f) * (.5f + ruchliwy) && WejdzNaDrzewo()) return; x = Random.value; float p1 = chec * .7f, p2 = p1 + .18f, p3 = p2 + (1f - chec) * .55f;
        if (x < p1) Pelznij(Losowe(promien)); else if (x < p2) RozgladajSie(); else if (x < p3) ZwinSie(); else if (rano) Odpocznij(Random.Range(15f, 40f)); else if (noc && x > .95f) Graj("Je", 8f, .5f); else Odpocznij(Random.Range(4f, 12f));
    }

    // ---- ukladanie kregow na sladzie, po tym jak Unity policzy klipy
    protected virtual void LateUpdate()
    {
        if (!gotowy) return; int n = kregi.Length; float q = pozycja, mam = 0f; int j = Mathf.Clamp((int)q, 1, S.Count - 2); float fr = q - j;
        // od glowy w tyl: odleglosci mierzone po srodku ciala, wiec waz nie rozciaga sie na pniu
        var sP = Vector3.Lerp(S[j], S[j + 1], fr); var oP = Vector3.Lerp(O[j], O[j + 1], fr);
        for (int i = 0; i < n; i++)
        {
            float g = gk[i];
            while (true)
            {
                var a = S[j]; var oa = O[j]; float d = (sP + oP * g - a - oa * g).magnitude;
                if (mam + d >= dk[i] || j == 0) { float u = d > 1e-7f ? Mathf.Clamp01((dk[i] - mam) / d) : 0f; sP = Vector3.Lerp(sP, a, u); oP = Vector3.Lerp(oP, oa, u); mam = dk[i]; break; }
                mam += d; sP = a; oP = oa; j--;
            }
            C[i] = sP + oP * g; U[i] = oP.normalized;
        }
        for (int i = 0; i < n; i++) { var f = (C[Mathf.Max(i - 1, 0)] - C[Mathf.Min(i + 1, n - 1)]).normalized; F[i] = f; U[i] = (U[i] - f * Vector3.Dot(U[i], f)).normalized; }
        float kg = 0, yg = 0, pg = 0; Przod(ref kg, ref yg, ref pg);
        var fg = F[0]; var ug = U[0]; var pG = C[0] + fg * (dk[0] - sG); if (kg > 0f) { fg = Quaternion.AngleAxis(yg, U[0]) * fg; var pr = Vector3.Cross(ug, fg).normalized; var q1 = Quaternion.AngleAxis(-pg, pr); fg = q1 * fg; ug = q1 * ug; }
        // korzen idzie ze srodkiem ciala, zeby poziomy LOD i widocznosc liczyly sie dobrze
        var ks = F[srodek]; ks.y = 0; transform.position = C[srodek] - U[srodek] * gk[srodek]; if (ks.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(ks);
        for (int i = srodek; i >= 0; i--) Ustaw(kregi[i], C[i], F[i], U[i], spoczynek[i]); Ustaw(glowa, pG, fg, ug, spGlowy); for (int i = srodek + 1; i < n; i++) Ustaw(kregi[i], C[i], F[i], U[i], spoczynek[i]);
    }
    static void Ustaw(Transform b, Vector3 p, Vector3 f, Vector3 u, Quaternion sp) { b.SetPositionAndRotation(p, Quaternion.LookRotation(f, u) * sp); }
    static float Sm(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }

    // podniesiony przod: rozgladanie sie, syczenie i kasanie. Te same krzywe co w klipach Rozglada_sie i Reaguje
    void Przod(ref float kg, ref float yg, ref float pg)
    {
        bool re = stan == "Reaguje", ro = stan == "Rozglada_sie"; float k = 0, a = 0, lf = .26f * L, h = .085f * L, y = 0; var g = Gracz();
        if (re) { k = Sm(0, .55f, t) * (1 - Sm(3.1f, 3.95f, t)); a = Sm(1.95f, 2.10f, t) * (1 - Sm(2.22f, 2.9f, t)); lf = .30f * L; h = .085f * L * (1f - .55f * a); }
        else if (ro) { k = Sm(.3f, 1.9f, t) * (1 - Sm(6.1f, 7.7f, t)); y = 34f * Mathf.Sin(2f * Mathf.PI * Mathf.Clamp01((t - 1.7f) / 4.6f)) * k; }
        if (NaDrzewie) h *= .8f; patrzP = Mathf.MoveTowards(patrzP, k, Time.deltaTime * 4f); k = patrzP; if (k <= 0f) return; int ia = 0; while (ia < kregi.Length - 1 && dk[ia] < lf) ia++;
        float dog = 0; if (re && g) { var d = g.position - C[ia]; d -= U[ia] * Vector3.Dot(d, U[ia]); dog = Mathf.Clamp(Vector3.SignedAngle(F[ia], d, U[ia]), -95f, 95f); } patrzS = Mathf.MoveTowardsAngle(patrzS, dog, 260f * Time.deltaTime);
        float st = Mathf.Asin(Mathf.Clamp(h * 1.9f / lf, 0f, .95f)) * Mathf.Rad2Deg * k; var fp = F[ia]; float yo = 0, po = 0; var f0 = F[ia]; var u0 = U[ia];
        for (int i = ia - 1; i >= 0; i--)
        {
            float x = dk[i] / L, u = Mathf.Clamp01(dk[i] / lf), w = 1f - Sm(.20f, .34f, x), s = re ? 78f * Mathf.Sin(2f * Mathf.PI * (x - .02f) / .27f) * Sm(0f, .05f, x) * w * (1f - .94f * a) * k : 0f; yo = s + (re ? patrzS * (1f - u) * k : y * .55f * (1f - Sm(.02f, .26f, x))); po = st * Mathf.Sin(Mathf.PI * Mathf.Clamp01((u - .16f) / .84f));
            var baza = Vector3.Slerp(F[i], f0, re ? k : 0f); var up = Vector3.Slerp(U[i], u0, re ? k : 0f); var f = Quaternion.AngleAxis(yo, up) * baza; var pr = Vector3.Cross(up, f).normalized; var qp = Quaternion.AngleAxis(-po, pr); f = qp * f; C[i] = C[i + 1] + (f + fp).normalized * (dk[i + 1] - dk[i]); fp = f; F[i] = f; U[i] = (qp * up).normalized;
        }
        kg = k; yg = re ? (patrzS * k - yo) * .9f : y * .5f; pg = (re ? 4f * k + 16f * a : -5f * k) - po * .8f;
    }
}
