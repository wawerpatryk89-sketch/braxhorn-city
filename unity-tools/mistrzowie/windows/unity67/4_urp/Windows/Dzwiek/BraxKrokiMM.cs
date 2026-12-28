#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// KROKI I SZELEST W CAŁEJ GRZE (właściciel 28.12.2026, 15:59: „jak biegnie też słychać powinno być… jak przez liście biegnie, też powinien być ten szelest”).
// Same prawdziwe nagrania CC0 (spis: Resources/DzwiekMM/ZRODLA.txt). Moment kroku podaje BraxMokrzyMM (stopa naprawdę dotyka ziemi), podłoże rozpoznaje się po terenie i materiale pod butem.
// Szelest: ciało gracza wchodzi w krzak, paproć albo wysoką trawę, więc słychać dokładnie ten krzak, którego dotyka.
[DefaultExecutionOrder(270)]
public sealed class BraxKrokiMM : MonoBehaviour
{
    public enum P { Trawa, Liscie, Piasek, Ziemia, Drewno, Kamien, Woda } static readonly string[] Pliki = { "trawa", "liscie", "piasek", "ziemia", "drewno", "kamien", "woda" };
    static readonly float[] Glosno = { .55f, .60f, .50f, .55f, .62f, .46f, .80f };
    public static BraxKrokiMM Jest { get; private set; } readonly AudioClip[][] klipy = new AudioClip[7][]; AudioClip[] szelest, skrzyp; AudioSource[] gl; int ostD = -1; float nastSkrzyp; int nast, ostK = -1, ostS = -1; bool gotowe; float nastSprawdz; readonly System.Random los = new System.Random(); float L() => (float)los.NextDouble(); static int krokow, szelestow; static string ost = "-";
    readonly Dictionary<Collider, P> pamiec = new Dictionary<Collider, P>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Boot() { var g = new GameObject("BRAXHORN kroki i szelest"); DontDestroyOnLoad(g); g.AddComponent<BraxKrokiMM>(); krokow = szelestow = 0; ost = "-"; }
    void Awake()
    {
        Jest = this; int ile = 0; for (int i = 0; i < 7; i++) klipy[i] = Wczytaj(Pliki[i], 12, ref ile); szelest = Wczytaj("szelest", 16, ref ile); skrzyp = Wczytaj("skrzyp", 12, ref ile); gotowe = ile > 20;
        gl = new AudioSource[14]; for (int i = 0; i < gl.Length; i++) { var g = new GameObject("krok " + i); g.transform.SetParent(transform, false); var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 1f; a.minDistance = 4.5f; a.maxDistance = 34f; a.rolloffMode = AudioRolloffMode.Linear; a.dopplerLevel = 0f; a.spread = 40f; a.priority = 70; gl[i] = a; }
        SceneManager.sceneLoaded += Nowa; SceneManager.sceneUnloaded += Stara;
    }
    void OnDestroy() { SceneManager.sceneLoaded -= Nowa; SceneManager.sceneUnloaded -= Stara; if (Jest == this) Jest = null; }
    void Nowa(Scene s, LoadSceneMode m) { nastSprawdz = 0f; } void Stara(Scene s) { pamiec.Clear(); siec.Clear(); drzewa.Clear(); spis = null; }
    static AudioClip[] Wczytaj(string n, int maks, ref int ile) { var l = new List<AudioClip>(); for (int i = 1; i <= maks; i++) { var c = Resources.Load<AudioClip>("DzwiekMM/" + n + i); if (c) l.Add(c); } ile += l.Count; return l.ToArray(); }
    public static string Opis() => !Jest ? "nie ma" : "kroków " + krokow + ", szelestów " + szelestow + ", ostatni " + ost + ", krzaków w sieci " + Jest.siec.Count + " kratek, nagrań " + (Jest.gotowe ? "komplet" : "BRAK");

    void Graj(AudioClip[] z, ref int o, Vector3 p, float moc, float ton) { if (z == null || z.Length == 0 || moc < .01f) return; int n = los.Next(z.Length); if (n == o) n = (n + 1) % z.Length; o = n; var a = gl[nast++ % gl.Length]; a.transform.position = p; a.clip = z[n]; a.pitch = ton; a.volume = Mathf.Clamp01(moc); a.Play(); }

    /// <summary>stopa dotknęła ziemi: szyb w j./s</summary>
    public static void Krok(Vector3 p, RaycastHit gr, float szyb, bool gracz)
    {
        var q = Jest; if (!q || !q.gotowe || AudioListener.pause) return; var po = q.Podloze(gr, p); int i = (int)po; float bieg = Mathf.InverseLerp(1.2f, 7.5f, szyb), moc = Glosno[i] * Mathf.Lerp(.42f, 1f, bieg) * (gracz ? 1f : .55f) * (.88f + .24f * q.L()); if (gracz) { krokow++; ost = po + " " + gr.collider.name; }
        q.Graj(q.klipy[i], ref q.ostK, p, moc, Mathf.Lerp(.94f, 1.05f, bieg) * (.95f + .10f * q.L()));
        // stara deska ugina się i co kilka kroków cicho skrzypnie (właściciel 28.12.2026, 18:40: „po schodach drewnianych też powinien być odgłos desek, lekko”)
        if (po == P.Drewno && BraxWyspaGra.NaWyspie && Time.time > q.nastSkrzyp && q.L() < .38f) { q.nastSkrzyp = Time.time + 1.1f + 1.6f * q.L(); q.Graj(q.skrzyp, ref q.ostD, p, (gracz ? .30f : .16f) * (.7f + .6f * q.L()), .86f + .22f * q.L()); }
        // w trawie po kolana każdy krok ociera się o źdźbła
        if (gracz && (po == P.Trawa || po == P.Liscie)) { float t = q.Wysoka(p); if (t > .05f) { szelestow++; q.Graj(q.szelest, ref q.ostS, p + Vector3.up * .4f, t * Mathf.Lerp(.22f, .62f, bieg), 1.05f + .2f * q.L()); } }
    }

    // ---------------- co jest pod butem ----------------
    static readonly (string s, P p)[] Slowa = {
        ("piasek", P.Piasek), ("piask", P.Piasek), ("sand", P.Piasek), ("plaża", P.Piasek), ("plaza", P.Piasek), ("trawa", P.Trawa), ("trawnik", P.Trawa), ("grass", P.Trawa), ("lawn", P.Trawa), ("murawa", P.Trawa), ("sciolk", P.Liscie), ("ściółk", P.Liscie), ("leaves", P.Liscie),
        ("drewn", P.Drewno), ("desk", P.Drewno), ("wood", P.Drewno), ("plank", P.Drewno), ("parkiet", P.Drewno), ("pomost", P.Drewno), ("molo", P.Drewno), ("kladk", P.Drewno), ("kładk", P.Drewno), ("schod_", P.Drewno), ("schody_drew", P.Drewno), ("podest", P.Drewno), ("poklad", P.Drewno), ("pokład", P.Drewno), ("teak", P.Drewno), ("deck", P.Drewno), ("ring", P.Drewno),
        ("zwir", P.Ziemia), ("żwir", P.Ziemia), ("gravel", P.Ziemia), ("ziemi", P.Ziemia), ("dirt", P.Ziemia), ("droga_grunt", P.Ziemia), ("soil", P.Ziemia) };
    static bool Slowo(string n, out P p) { n = n.ToLowerInvariant(); foreach (var (s, w) in Slowa) if (n.Contains(s)) { p = w; return true; } p = P.Kamien; return false; }
    P Podloze(RaycastHit h, Vector3 p)
    {
        if (BraxWyspaGra.NaWyspie && BraxWyspaGra.Woda(p, out float ta) && ta + (ta < -2.5f ? .13f : .02f) > p.y && ta < p.y + 2.2f) return P.Woda; var c = h.collider; var t = c as TerrainCollider; if (t) return Teren(c.GetComponent<Terrain>(), h.point);
        if (pamiec.TryGetValue(c, out var z)) return z;
        // budowle wyspy mają osobne, niewidoczne bryły do zderzeń bez materiału: decyduje nazwa (sprawdzone w modelach: co ma deski pod nogami, a co kamień albo beton). Wcześniej wszystko grało jak kamień.
        if (c.name.StartsWith("KOL_")) { string n = c.name; bool tw = n.Contains("klif") && !n.Contains("widok") && !n.Contains("taras") && !n.Contains("stopnie") || n.Contains("ruiny") && !n.Contains("stopnie") || n.Contains("szlak") || n.Contains("ladowisko") || n.Contains("toalety") || n.Contains("stary_szyb"); return pamiec[c] = tw ? P.Kamien : P.Drewno; } var mc = c as MeshCollider; var r = c.GetComponent<Renderer>(); if (!r) r = c.GetComponentInParent<Renderer>(); P w; Material[] ma = r ? r.sharedMaterials : null;
        // kilka materiałów na jednej bryle: liczy się ten, na którym stoi but
        if (mc && ma != null && ma.Length > 1 && mc.sharedMesh && h.triangleIndex >= 0) { var f = r.GetComponent<MeshFilter>(); if (f && f.sharedMesh == mc.sharedMesh) { var m = mc.sharedMesh; uint i = (uint)h.triangleIndex * 3; for (int k = 0; k < m.subMeshCount && k < ma.Length; k++) { var s = m.GetSubMesh(k); if (i >= s.indexStart && i < s.indexStart + s.indexCount) return ma[k] && Slowo(ma[k].name, out w) ? w : Slowo(c.name, out w) ? w : P.Kamien; } } }
        w = P.Kamien; bool jest = false; if (ma != null && ma.Length > 0 && ma[0]) jest = Slowo(ma[0].name, out w); if (!jest) jest = Slowo(c.name, out w); if (!jest && c.transform.parent) jest = Slowo(c.transform.parent.name, out w); if (!jest) w = P.Kamien; if (pamiec.Count > 4000) pamiec.Clear(); pamiec[c] = w; return w;
    }
    static P Teren(Terrain t, Vector3 p)
    {
        if (!t) return P.Ziemia; var d = t.terrainData; var q = p - t.transform.position; int a = d.alphamapResolution; if (d.alphamapLayers == 0) return P.Trawa; int x = Mathf.Clamp((int)(q.x / d.size.x * a), 0, a - 1), z = Mathf.Clamp((int)(q.z / d.size.z * a), 0, a - 1); var m = d.GetAlphamaps(x, z, 1, 1); int naj = 0; for (int i = 1; i < d.alphamapLayers; i++) if (m[0, 0, i] > m[0, 0, naj]) naj = i; string n = d.terrainLayers[naj] ? d.terrainLayers[naj].name.ToLowerInvariant() : "";
        return n.Contains("piasek") || n.Contains("sand") ? P.Piasek : n.Contains("sciolka") || n.Contains("las") ? P.Liscie : n.Contains("trawa") || n.Contains("grass") ? P.Trawa : n.Contains("skala") || n.Contains("rock") || n.Contains("asfalt") || n.Contains("beton") ? P.Kamien : P.Ziemia;
    }
    // ile wysokiej trawy rośnie na terenie w tym miejscu, 0..1
    float Wysoka(Vector3 p) { var t = Terrain.activeTerrain; if (!t) return 0f; var d = t.terrainData; int n = d.detailPrototypes.Length; if (n == 0) return 0f; var q = p - t.transform.position; int a = d.detailResolution, x = (int)(q.x / d.size.x * a), z = (int)(q.z / d.size.z * a); if (x < 0 || z < 0 || x >= a || z >= a) return 0f; int s = 0; for (int i = 0; i < n; i++) s += d.GetDetailLayer(x, z, 1, 1, i)[0, 0]; return Mathf.Clamp01(s / 5f); }

    // ---------------- krzaki, których dotyka gracz ----------------
    BraxRoslinySpis spis; const float Kr = 4f; readonly Dictionary<Vector2Int, List<Vector4>> siec = new Dictionary<Vector2Int, List<Vector4>>(); readonly Dictionary<Vector2, float> dotkniete = new Dictionary<Vector2, float>(); Vector3 byl; float nastKrzak, pr;
    /// <summary>czy tuż przed ciałem (do ok. 1,3 m) jest krzak albo wysoka trawa; strona &lt; 0 = z lewej</summary>
    public static bool KrzakPrzed(Vector3 p, Vector3 przod, out float strona)
    {
        strona = 0f; var q = Jest; if (!q || q.siec.Count == 0) return false; przod.y = 0f; przod.Normalize(); var c = p + przod * .85f; var bok = new Vector2(przod.z, -przod.x); int cx = Mathf.FloorToInt(c.x / Kr), cz = Mathf.FloorToInt(c.z / Kr); float naj = 0f; bool jest = false;
        for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (q.siec.TryGetValue(new Vector2Int(cx + i, cz + j), out var l)) foreach (var a in l) { if (Mathf.Abs(a.y - p.y) > 1.8f) continue; float dx = a.x - c.x, dz = a.z - c.z, d = Mathf.Sqrt(dx * dx + dz * dz), ro = a.w * 1.15f + .45f; if (d > ro) continue; float w = 1f - d / ro; strona += (dx * bok.x + dz * bok.y) * w; if (w > naj) naj = w; jest = true; }
        return jest && naj > .08f;
    }
    static float Promien(string n) => n.StartsWith("krzew") || n.Contains("krzak") ? .95f : n.StartsWith("dz_sredni") ? .9f : n.StartsWith("paproc") || n.StartsWith("s_paprotka") || n.StartsWith("s_podszyt") || n.StartsWith("podszyt") ? .75f : n.StartsWith("banan") ? .8f : n.StartsWith("papirus") || n.StartsWith("trzcina") ? .8f : n.StartsWith("trawa_sucha") ? .7f : n.StartsWith("namorzyn") ? 1.1f : 0f;
    void Siec(BraxRoslinySpis s)
    {
        siec.Clear(); drzewa.Clear(); spis = s; if (!s || s.rodzaje == null) return; foreach (var r in s.rodzaje) if (r.detal < 0 && Drzewo(r.nazwa)) for (int i = r.pierwszy; i < r.pierwszy + r.ile && i * 2 < s.sztuki.Length; i++) { var a = s.sztuki[i * 2]; var k = new Vector2Int(Mathf.FloorToInt(a.x / KrD), Mathf.FloorToInt(a.z / KrD)); drzewa.TryGetValue(k, out float n); drzewa[k] = n + 1f; } foreach (var r in s.rodzaje) { float ro = Promien(r.nazwa); if (ro <= 0f || r.detal >= 0) continue; for (int i = r.pierwszy; i < r.pierwszy + r.ile && i * 2 < s.sztuki.Length; i++) { var a = s.sztuki[i * 2]; var k = new Vector2Int(Mathf.FloorToInt(a.x / Kr), Mathf.FloorToInt(a.z / Kr)); if (!siec.TryGetValue(k, out var l)) siec[k] = l = new List<Vector4>(2); l.Add(new Vector4(a.x, a.y, a.z, ro * a.w)); } }
    }
    // gęstość drzew dookoła, 0..1 (dla BraxNaturaMM: ptaki i owady słychać tam, gdzie jest las)
    const float KrD = 16f; readonly Dictionary<Vector2Int, float> drzewa = new Dictionary<Vector2Int, float>(); static bool Drzewo(string n) => n.StartsWith("dz_") || n.StartsWith("namorzyn") || n.StartsWith("palma") || n.StartsWith("lipa") || n.StartsWith("las_") || n.StartsWith("drzewo");
    public static float Las(Vector3 o, float r) { var q = Jest; if (!q || q.drzewa.Count == 0) return 0f; int c = Mathf.CeilToInt(r / KrD), x = Mathf.FloorToInt(o.x / KrD), z = Mathf.FloorToInt(o.z / KrD); float s = 0f; for (int i = -c; i <= c; i++) for (int j = -c; j <= c; j++) if (q.drzewa.TryGetValue(new Vector2Int(x + i, z + j), out float n)) s += n; float pole = (2 * c + 1) * (2 * c + 1) * KrD * KrD; return Mathf.Clamp01(s / pole * 90f); }
    readonly List<Vector2> stare = new List<Vector2>();
    void Update()
    {
        if (!gotowe) return; if (Time.unscaledTime > nastSprawdz) { nastSprawdz = Time.unscaledTime + 3f; BraxKroki.Cisza = true; /* dawne kroki były liczone w grze, nie nagrane */ var r = BraxRoslinyMM.Jest; var s = r ? r.spis : null; if (s != spis) Siec(s); stare.Clear(); foreach (var q in dotkniete) if (Time.time - q.Value > 3f) stare.Add(q.Key); foreach (var q in stare) dotkniete.Remove(q); }
        var g = BraxChampionsGry.Gracz; if (!g || siec.Count == 0) return; var p = g.transform.position; float dt = Mathf.Max(Time.deltaTime, 1e-4f), v = Mathf.Min(new Vector2(p.x - byl.x, p.z - byl.z).magnitude / dt, 30f); byl = p; pr = Mathf.Lerp(pr, v, 1f - Mathf.Exp(-dt * 8f)); if (pr < .5f || pr > 16f || Time.time < nastKrzak) return;
        int cx = Mathf.FloorToInt(p.x / Kr), cz = Mathf.FloorToInt(p.z / Kr); for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (siec.TryGetValue(new Vector2Int(cx + i, cz + j), out var l)) foreach (var a in l)
        {
            if (Mathf.Abs(a.y - p.y) > 1.8f) continue; float dx = a.x - p.x, dz = a.z - p.z, ro = a.w * 1.1f + .34f; if (dx * dx + dz * dz > ro * ro) continue; var id = new Vector2(a.x, a.z); if (dotkniete.TryGetValue(id, out float kiedy) && Time.time - kiedy < Mathf.Lerp(.6f, .30f, Mathf.InverseLerp(1f, 6f, pr))) continue; dotkniete[id] = Time.time; nastKrzak = Time.time + .07f; float b = Mathf.InverseLerp(.8f, 7.5f, pr); szelestow++; ost = "krzak";
            Graj(szelest, ref ostS, new Vector3(Mathf.Lerp(p.x, a.x, .5f), p.y + 1f, Mathf.Lerp(p.z, a.z, .5f)), Mathf.Lerp(.34f, 1f, b) * (.82f + .3f * L()), Mathf.Lerp(.86f, 1.12f, b) * (.94f + .12f * L())); return;
        }
    }
}
#endif
