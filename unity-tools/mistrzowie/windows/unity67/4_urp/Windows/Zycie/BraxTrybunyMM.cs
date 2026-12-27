#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// PUBLICZNOŚĆ NA TRYBUNACH (punkt 196; właściciel 26.12.2026, 15:36: „tam, gdzie najlepiej widać, postacie z gry, z tyłu lekkie”). Pierwsze rzędy i ludzi przy chodniku sadza BraxWejscieMM (prawdziwi mieszkańcy),
// resztę miejsc wypełnia ta klasa: siedzą, rozmawiają, piją, klaszczą, a gdy coś się dzieje, wstają falą od miejsca, na które patrzą. Wszystkie ruchy to nagrania właściciela.
[DisallowMultipleComponent]
public sealed class BraxTrybunyMM : MonoBehaviour
{
    public struct Fotel { public Vector3 stopa; public float kat, siedzisko; public int rzad; public bool uzyty; }
    struct Widz { public Vector3 siad, stoi; public Quaternion obrot; public float skala, faza, faza2, od, ziarno; public short model, ruch, stary; public bool stal, stoiTeraz; public Color barwa; }
    public static BraxTrybunyMM Jest { get; private set; } public static float Nastroj = .15f; public static Vector3 Ognisko; public static bool MaOgnisko; public static float Obsada = .82f; /// <summary>trwa kręcenie reklamy: publiczność zostaje na miejscach</summary>
    public static bool Zdjecia;
    BraxTrybunyDane dane; Widz[] w = new Widz[0]; int ile, krok, arena; float K = 1.2944444f, sprawdz; Bounds hala; readonly Dictionary<int, int[]> siedzace = new Dictionary<int, int[]>(), stojace = new Dictionary<int, int[]>(); const int Paczka = 480;
    readonly Matrix4x4[] m = new Matrix4x4[Paczka]; readonly Vector4[] r1 = new Vector4[Paczka], r2 = new Vector4[Paczka], br = new Vector4[Paczka]; MaterialPropertyBlock blok; readonly Plane[] pl = new Plane[6]; int[][] kolej; int[] ileB, ileD; public int Widocznych { get; private set; } public int Ile => ile;
    static readonly int IdR = Shader.PropertyToID("_Ruch"), IdS = Shader.PropertyToID("_Stary"), IdB = Shader.PropertyToID("_Barwa");
    void Awake() { Jest = this; blok = new MaterialPropertyBlock(); dane = Resources.Load<BraxTrybunyDane>("Arena/Trybuny"); } void OnDestroy() { if (Jest == this) Jest = null; }

    // ---------------- miejsca: te same wymiary, z których zbudowano halę ----------------
    /// <summary>fotele Champion Areny; ex, ez = osie hali, srodek = środek maty (0,6 m nad podłogą)</summary>
    public static List<Fotel> FoteleA1(Vector3 srodek, Vector3 ex, Vector3 ez, float K)
    {
        var l = new List<Fotel>(2400); const int rz = 16; const float bokP = 24f, koniecP = 15f; void Daj(float x, float z, int k, Vector3 f) => l.Add(new Fotel { stopa = srodek + (ex * x + ez * z + Vector3.up * (.4f * (k + 1) - .6f)) * K, kat = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, siedzisko = .52f * K, rzad = k });
        void Blok(bool wzdluzX, float front, float s, float a0, float a1) { for (int k = 0; k < rz; k++) for (float a = a0 + .45f; a < a1 - .3f; a += .68f) { float p = front - s * (k * 1.05f + .525f); if (wzdluzX) Daj(a, p, k, ez * s); else Daj(p, a, k, ex * s); } }
        foreach (var (a, b) in new[] { (-koniecP, -9f), (-7f, 7f), (9f, koniecP) }) { Blok(false, -bokP, 1f, a, b); Blok(false, bokP, -1f, a, b); } foreach (var (a, b) in new[] { (-bokP, -13f), (-11f, -3f), (3f, 11f), (13f, bokP) }) { Blok(true, -koniecP, 1f, a, b); Blok(true, koniecP, -1f, a, b); }
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) for (int k = 0; k < rz; k++) { float rs = k * 1.05f + .525f, luk = Mathf.PI * .5f * rs; if (luk < 1.36f) continue; int n = Mathf.FloorToInt((luk - .68f) / .68f) + 1; for (int j = 0; j < n; j++) { float a = (.34f + j * .68f + (luk - .68f * n) * .5f) / luk * Mathf.PI * .5f; float dx = sx * Mathf.Cos(a), dz = sz * Mathf.Sin(a); Daj(sx * bokP + dx * rs, sz * koniecP + dz * rs, k, -(ex * dx + ez * dz)); } } return l;
    }
    public static List<Fotel> FoteleA2(float K) { var l = new List<Fotel>(); foreach (var a in FindObjectsByType<BraxArena2Miejsca>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (a.miejsca != null) foreach (var f in a.miejsca) l.Add(new Fotel { stopa = a.transform.TransformPoint(f.stopa), kat = (a.transform.rotation * Quaternion.Euler(0f, f.kat, 0f)).eulerAngles.y, siedzisko = f.VIP ? .505f : .477f, rzad = f.rzad }); return l; }

    /// <summary>sadza publiczność na wolnych fotelach (uzyty = zajęty przez prawdziwego mieszkańca)</summary>
    public string Posadz(int nr, List<Fotel> fotele, float k)
    {
        if (!dane || dane.modele.Length == 0) return "nie ma zapieczonej publiczności"; K = k; arena = nr; var los = new System.Random(nr * 71 + BraxZycie.Dzien); var l = new List<Widz>(fotele.Count); siedzace.Clear(); stojace.Clear(); for (int i = 0; i < dane.modele.Length; i++) { var s = new List<int>(); var t = new List<int>(); for (int j = 0; j < dane.modele[i].ruchy.Length; j++) (dane.modele[i].ruchy[j].siedzi ? s : t).Add(j); siedzace[i] = s.ToArray(); stojace[i] = t.ToArray(); }
        float R() => (float)los.NextDouble(); int ostatni = -1; bool pierwszy = true;
        foreach (var f in fotele)
        {
            if (f.uzyty || R() > Obsada - f.rzad * .012f) continue; int mo; do mo = los.Next(dane.modele.Length); while (mo == ostatni && dane.modele.Length > 1); ostatni = mo; var q = Quaternion.Euler(0f, f.kat + (R() - .5f) * 16f, 0f); float sk = .95f + R() * .1f; var ruch = siedzace[mo].Length > 0 ? siedzace[mo][los.Next(siedzace[mo].Length)] : 0; var bi = dane.modele[mo].ruchy[ruch].biodra;
            var o = new Widz { obrot = q, skala = sk, model = (short)mo, ruch = (short)ruch, stary = (short)ruch, faza = R(), faza2 = R(), od = -9f, ziarno = R(), stoi = f.stopa + q * Vector3.forward * .36f * K }; o.siad = f.stopa + Vector3.up * (f.siedzisko + .085f * K - bi.y * sk) - q * new Vector3(bi.x, 0f, bi.z) * sk - q * Vector3.forward * .06f * K; float j = .84f + R() * .24f; o.barwa = new Color(j * (.96f + R() * .08f), j * (.96f + R() * .08f), j * (.96f + R() * .08f)); l.Add(o); if (pierwszy) { hala = new Bounds(f.stopa, Vector3.one); pierwszy = false; } hala.Encapsulate(f.stopa + Vector3.up * 2f * K);
        }
        w = l.ToArray(); ile = w.Length; hala.Expand(3f); kolej = new int[dane.modele.Length * 2][]; for (int i = 0; i < kolej.Length; i++) kolej[i] = new int[ile]; ileB = new int[dane.modele.Length]; ileD = new int[dane.modele.Length]; return "publiczność " + ile + " z " + fotele.Count + " miejsc, wzorów " + dane.modele.Length;
    }
    public void Zwolnij() { w = new Widz[0]; ile = 0; arena = 0; MaOgnisko = false; Nastroj = .15f; }

    void Zmien(ref Widz o, bool wstan, bool zywo, float teraz)
    {
        var t = wstan ? stojace[o.model] : siedzace[o.model]; if (t.Length == 0) return; int n = -1; for (int p = 0; p < 5; p++) { int k = t[Random.Range(0, t.Length)]; string nz = dane.modele[o.model].ruchy[k].nazwa; bool glosny = nz == "SiedziKibic" || nz == "Wiwat" || nz == "Swietuje" || nz == "Klaszcze" || nz == "Klaszcze2"; if (glosny == zywo || p == 4) { n = k; break; } } if (n == o.ruch && wstan == o.stoiTeraz) return;
        o.stary = o.ruch; o.faza2 = o.faza; o.stal = o.stoiTeraz; o.ruch = (short)n; o.stoiTeraz = wstan; o.faza = Random.value; o.od = teraz;
    }
    void LateUpdate()
    {
        float teraz = Time.time; Gala(); if (ile == 0) return; var cam = Camera.main; if (!cam) return; var kp = cam.transform.position; if (hala.SqrDistance(kp) > 60f * 60f) return; GeometryUtility.CalculateFrustumPlanes(cam, pl);
        // co klatkę dziesiąta część ludzi zastanawia się, co robić: im głośniej i bliżej ogniska, tym więcej wstaje
        for (int i = krok; i < ile; i += 10) { ref var o = ref w[i]; if (teraz - o.od < 1.6f + o.ziarno * 5f) continue; float n = Nastroj; if (MaOgnisko) { float d = Vector3.Distance(o.stoi, Ognisko) / K; n = Mathf.Clamp01(n + .55f * Mathf.Clamp01(1.3f - d / 13f)); } bool wstan = o.ziarno * .75f + .12f < n - .22f; if (wstan != o.stoiTeraz || Random.value < .25f) Zmien(ref o, wstan, Random.value < n * 1.15f, teraz); } krok = (krok + 1) % 10;
        System.Array.Clear(ileB, 0, ileB.Length); System.Array.Clear(ileD, 0, ileD.Length); int wid = 0; float bl2 = 21f * 21f * K * K;
        for (int i = 0; i < ile; i++) { ref var o = ref w[i]; var c = o.stoi + Vector3.up * .9f * K; bool jest = true; for (int p = 0; p < 6; p++) if (pl[p].GetDistanceToPoint(c) < -1.3f * K) { jest = false; break; } if (!jest) continue; wid++; int g = o.model; if ((c - kp).sqrMagnitude < bl2) kolej[g * 2][ileB[g]++] = i; else kolej[g * 2 + 1][ileD[g]++] = i; } Widocznych = wid;
        for (int g = 0; g < dane.modele.Length; g++) { var mo = dane.modele[g]; Rysuj(mo, mo.blisko, kolej[g * 2], ileB[g], teraz, ShadowCastingMode.On); Rysuj(mo, mo.daleko ? mo.daleko : mo.blisko, kolej[g * 2 + 1], ileD[g], teraz, ShadowCastingMode.Off); }
    }
    void Rysuj(BraxTrybunyDane.Model mo, Mesh s, int[] kto, int n, float teraz, ShadowCastingMode cien)
    {
        if (!s) return; for (int a = 0; a < n; a += Paczka)
        {
            int c = Mathf.Min(Paczka, n - a); for (int i = 0; i < c; i++) { ref var o = ref w[kto[a + i]]; float u = Mathf.Clamp01((teraz - o.od) / .7f); u = u * u * (3f - 2f * u); var p = o.stal == o.stoiTeraz ? o.stoiTeraz ? o.stoi : o.siad : Vector3.Lerp(o.stal ? o.stoi : o.siad, o.stoiTeraz ? o.stoi : o.siad, u); m[i] = Matrix4x4.TRS(p, o.obrot, Vector3.one * o.skala); var q = mo.ruchy[o.ruch]; var st = mo.ruchy[o.stary]; r1[i] = new Vector4(q.start, q.klatek, q.fps * (.92f + o.ziarno * .16f), o.faza); r2[i] = new Vector4(st.start, st.klatek, st.fps * (.92f + o.ziarno * .16f), o.faza2); br[i] = new Vector4(o.barwa.r, o.barwa.g, o.barwa.b, u); }
            blok.Clear(); blok.SetVectorArray(IdR, r1); blok.SetVectorArray(IdS, r2); blok.SetVectorArray(IdB, br); for (int k = 0; k < s.subMeshCount && k < mo.mat.Length; k++) if (mo.mat[k]) { var rp = new RenderParams(mo.mat[k]) { matProps = blok, worldBounds = hala, shadowCastingMode = cien, receiveShadows = true, layer = 0 }; Graphics.RenderMeshInstanced(rp, s, k, m, c); }
        }
    }

    // ---------------- zwykła gala bez filmu: publiczność schodzi się i siedzi, gdy gracz jest w pobliżu ----------------
    void Gala()
    {
        sprawdz -= Time.deltaTime; if (sprawdz > 0f || BraxWejscieMM.Trwa || Zdjecia) return; sprawdz = 1.5f; var li = BraxLigaMM.Jest; var z = BraxZycie.Jest; var g = BraxChampionsGry.Gracz; if (!li || !z || !g) return; float h = BraxZycie.Godzina; int nr = 0; for (int i = 0; i < 3; i++) if (li.GalaDzis(i) && h > BraxLigaMM.GodzinaGali(i) - .5f && h < BraxLigaMM.GodzinaGali(i) + .7f) { var mi = z.M(BraxLigaMM.ArenaGali(i)); if (mi != null && Vector3.Distance(mi.srodek, g.transform.position) < 70f * z.K) nr = BraxLigaMM.ArenaGali(i) == "ARENA1" ? 1 : 2; }
        if (nr == 0 && arena != 0 && !BraxWalkaMM.Aktywna && !BraxWejscieMM.Kibicuja) { Zwolnij(); return; } if (nr != 0 && nr != arena && BraxWejscieMM.Jest) { var f = BraxWejscieMM.Jest.Fotele(nr); if (f != null) Debug.Log("BRAX_TRYBUNY " + Posadz(nr, f, z.K)); }
    }
}
#endif
