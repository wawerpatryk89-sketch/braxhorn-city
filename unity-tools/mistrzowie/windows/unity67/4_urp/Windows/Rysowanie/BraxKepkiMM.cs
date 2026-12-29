#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// MIASTO Z DALEKA W KĘPKACH (29.12.2026, właściciel 18:43: „prędzej miałem ponad 50 klatek”, „ma wszystko śmigać tak samo”).
// Pomiar: z ulicy w stronę portu gra zlecała karcie 57 tysięcy rysunków na klatkę (95 ms), bo 11 jachtów i 10 motorówek to prawie 7 tysięcy osobnych części, a promenada i wille drugie tyle. Większość z nich jest z daleka mniejsza niż piksel.
// Tutaj po wczytaniu każdej sceny rzeczy leżące blisko siebie (albo na jednym jachcie, w jednym aucie) dostają wspólną siatkę: te same trójkąty i te same materiały, tylko jedno zlecenie na materiał.
// Blisko (do 50 j. od kępki) widać oryginały, więc drzwi, koła i wszystko, czym ruszają skrypty, działa jak zawsze. Dalej widać kępkę, a z niej tylko to, co ma na ekranie co najmniej 3 piksele.
// Oryginały z daleka są wyłączone (enabled), bo samo ukrycie nie wystarcza: Unity dalej przeliczało co klatkę tysiące części na kołyszących się łodziach. Włączają i wyłączają się po trochu, żeby nie było przycięcia. Kępka jest dzieckiem tego, co się rusza, więc płynie razem z jachtem; gdy jakaś część ruszy się sama, kępka sama się rozwiązuje.
// Pilot w czasie gry: „kepki” (stan), „kepki 0” (jak dawniej), „kepki 1”.
[DefaultExecutionOrder(6000)]
public sealed class BraxKepkiMM : MonoBehaviour
{
    public static BraxKepkiMM Jest { get; private set; } public static bool Wlaczone = true;
    const float Blisko = 50f, Zapas = 6f, Srednio = 230f, Daleko = 900f;      // odległości w jednostkach gry (1 m = 1,29 j.)
    const float Drobne = .15f, Male = .66f, Duze = 2.6f;                       // przekątna części: przy 50, 230 i 900 j. to 3 piksele na ekranie 1080p
    const float Pole = 110f; const int NajmniejWKepce = 4;

    sealed class Kepka
    {
        public Transform wl; public Vector3 c, e; public Renderer[] ory; public Material[][] mat; public readonly List<MeshRenderer>[] kl = { new List<MeshRenderer>(), new List<MeshRenderer>(), new List<MeshRenderer>() };
        public int stan, proby; public bool gotowa, martwa; public Transform[] pr; public Matrix4x4[] prM; public int zadan; public GameObject go; public string nazwa; public bool[] byl; public int wyl; public bool wToku;
    }
    struct Samotna { public Renderer r; public Vector3 c; public float d2; public bool schowana; }
    struct Drobiazg { public Renderer r; public Transform t; public float d2; public bool schowany; }      // oczy, zęby, guziki i sprzęt noszony przez ludzi: ruszają się co klatkę, a z daleka ich nie widać
    readonly List<Drobiazg> drobiazgi = new List<Drobiazg>(); int krokD, ludzi; readonly List<Kepka> wToku = new List<Kepka>();
    readonly List<Kepka> kepki = new List<Kepka>(); readonly List<Samotna> same = new List<Samotna>(); readonly HashSet<Renderer> znane = new HashSet<Renderer>(); readonly Dictionary<Mesh, int> nrSiatki = new Dictionary<Mesh, int>(); readonly Queue<(Scene s, float kiedy, bool pierwszy)> kolej = new Queue<(Scene, float, bool)>(); Camera kam; int krok, krokS; bool bylo = true; string opis = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Start0() { if (Jest) return; var g = new GameObject("BRAXHORN kępki"); DontDestroyOnLoad(g); Jest = g.AddComponent<BraxKepkiMM>(); }
    void OnEnable() { Jest = this; SceneManager.sceneLoaded += Doszla; SceneManager.sceneUnloaded += Odeszla; } void OnDisable() { SceneManager.sceneLoaded -= Doszla; SceneManager.sceneUnloaded -= Odeszla; Dokoncz(true); }
    // skrypty scen zdążą najpierw poustawiać swoje rzeczy (pokłady, ekrany, auta), dopiero potem łączę
    void Doszla(Scene s, LoadSceneMode m) { if (s.name.StartsWith("Mistrzowie_") && s.name != "Mistrzowie_Start") kolej.Enqueue((s, Time.realtimeSinceStartup + (s.name == "Mistrzowie_Explore" ? 6f : 2.5f), true)); }
    void Odeszla(Scene s) { kepki.RemoveAll(k => k.ory.Length == 0 || !k.ory[0]); same.RemoveAll(x => !x.r); drobiazgi.RemoveAll(x => !x.r); wToku.RemoveAll(k => k.ory.Length == 0 || !k.ory[0]); znane.RemoveWhere(x => !x); }

    public static string Polecenie(string co) { if (!Jest) return "kępki działają tylko w grze"; if (co == "0" || co == "1") Wlaczone = co == "1"; return Jest.Stan(); }
    string Stan() { int d = 0, m = 0, r = 0, w = 0, sch = 0; foreach (var k in kepki) { if (k.martwa) { m++; continue; } if (k.stan > 0) { d++; w += k.ory.Length; for (int i = 0; i < 3; i++) if (i <= 3 - k.stan) r += k.kl[i].Count; } } foreach (var s in same) if (s.schowana) sch++; return (Wlaczone ? "WŁĄCZONE" : "wyłączone") + ", kępek " + kepki.Count + " (rozwiązanych " + m + "), z daleka " + d + ": zamiast " + w + " rzeczy " + r + " siatek; samotnych " + same.Count + ", za małych teraz " + sch + "; drobiazgów na ludziach " + drobiazgi.Count + ", ludzi liczonych tylko w kadrze " + ludzi + "; w pracy " + praca.Count + " | " + opis; }

    // ---------------- co z czym ----------------
    static readonly HashSet<string> Shadery = new HashSet<string> { "Universal Render Pipeline/Lit", "Universal Render Pipeline/Simple Lit", "Universal Render Pipeline/Complex Lit", "Universal Render Pipeline/Unlit", "Braxhorn/ChampionsPBR", "Braxhorn/CityStaticPBR", "Braxhorn/GymDetailPBR", "Shader Graphs/glTF-pbrMetallicRoughness", "Shader Graphs/glTF-pbrMetallicRoughness-Clearcoat", "Shader Graphs/glTF-pbrSpecularGlossiness", "Shader Graphs/glTF-unlit" };
    static readonly string[] Liscie = { "palm", "leaf", "leaves", "lisc", "liść", "liśc", "frond", "foliage", "bamboo", "bambus", "krzew", "krzak", "banana", "strelic", "drzew", "tree", "branch", "gałąz", "galaz", "monstera", "hibis", "bougain", "grass", "trawa", "flora", "roslin", "roślin" };
    // te skrypty zmieniają wygląd swoich części także wtedy, gdy gracz jest daleko, albo same decydują, czy je widać
    static readonly HashSet<string> Zostaw = new HashSet<string> { "BraxSwiatloDrogowe", "BraxTelewizor", "BraxWidocznoscWnetrza", "BraxChampionsObszarZDaleka", "BraxChampionsLatarnie", "BraxChampionsTelebim", "BraxChampionsKino", "BraxGymPlanarMirror", "BraxFlagaMM", "BraxGymPlayer", "BraxChampionsNiebo", "BraxFauna", "BraxChampionsRafa", "BraxChampionsFontanna", "BraxChampionsWater", "BraxChampionsPodWoda", "BraxIsolaSurface", "BraxChampionsD2Tablice", "BraxCityDoor", "BraxChampionsMirrorCamera", "BraxZagleV6", "BraxChampionsObrot" };
    readonly Dictionary<Material, int> dobre = new Dictionary<Material, int>();      // 0 = nie, 1 = tak
    bool Dobry(Material m)
    {
        if (!m) return false; if (dobre.TryGetValue(m, out int d)) return d == 1; bool ok = m.shader && Shadery.Contains(m.shader.name) && m.renderQueue <= 2500; if (ok && m.HasProperty("_BraxLisc") && m.GetFloat("_BraxLisc") > .01f) ok = false; string n = m.name.ToLowerInvariant();
        if (ok && (m.IsKeywordEnabled("_ALPHATEST_ON") || m.HasProperty("_AlphaClip") && m.GetFloat("_AlphaClip") > .5f)) foreach (var l in Liscie) if (n.Contains(l)) { ok = false; break; } if (ok) foreach (var w in BraxNocMM.Fasady) if (n.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0) { ok = false; break; } if (ok && n.StartsWith("mfd")) ok = false; dobre[m] = ok ? 1 : 0; return ok;
    }
    struct Wezel { public bool zostaw; public Transform wl; public int glebiej; }
    // te skrypty same wożą swoje dzieci: właścicielem kępki jest dopiero jedno auto albo jeden tramwaj (liczba = ile pięter niżej)
    static readonly Dictionary<string, int> Wozace = new Dictionary<string, int> { { "BraxZycie", 2 }, { "BraxLiniaMM", 1 }, { "BraxPojazdyMM", 1 }, { "BraxPatrolMiasta", 1 } };
    readonly Dictionary<Transform, Wezel> wezly = new Dictionary<Transform, Wezel>(); readonly List<Component> skl = new List<Component>(); readonly Dictionary<Transform, int> ileW = new Dictionary<Transform, int>();
    // idzie w górę: czy trzeba zostawić w spokoju i co jest właścicielem (najwyższa rzecz, która może się ruszać jako całość)
    Wezel Droga(Transform t)
    {
        if (!t) return default; if (wezly.TryGetValue(t, out var w)) return w; w = Droga(t.parent); if (!w.zostaw)
        {
            t.GetComponents(skl); bool cos = false, wozi = false; if (w.glebiej > 0 && --w.glebiej == 0 && !w.wl) w.wl = t; foreach (var k in skl) { if (!k || k is Transform || k is Renderer || k is MeshFilter || k is Collider || k is AudioSource || k is Light) continue; if (k is LODGroup || k is ParticleSystem || k is TextMesh || k is CharacterController) { w.zostaw = true; break; } if (k is Animation an && an.GetClipCount() == 0) continue; if (k is MonoBehaviour && Zostaw.Contains(k.GetType().Name)) { w.zostaw = true; break; } if (k is MonoBehaviour && Wozace.TryGetValue(k.GetType().Name, out int pie)) { wozi = true; w.glebiej = pie; continue; } cos = true; }
            if (cos && !wozi && w.glebiej == 0 && !w.wl && ileW.TryGetValue(t, out int ile) && ile <= 1500) w.wl = t;
        }
        return wezly[t] = w;
    }
    struct Klucz : IEquatable<Klucz> { public Transform wl; public int x, z; public bool Equals(Klucz k) => wl == k.wl && x == k.x && z == k.z; public override bool Equals(object o) => o is Klucz k && Equals(k); public override int GetHashCode() => ((wl ? wl.GetHashCode() : 7) * 397 ^ x) * 397 ^ z; }
    struct Kosz : IEquatable<Kosz> { public Material m; public int warstwa, klasa, flagi; public uint maska; public bool Equals(Kosz k) => m == k.m && warstwa == k.warstwa && klasa == k.klasa && flagi == k.flagi && maska == k.maska; public override bool Equals(object o) => o is Kosz k && Equals(k); public override int GetHashCode() => ((m.GetHashCode() * 397 ^ warstwa) * 397 ^ klasa * 31 ^ flagi) * 397 ^ (int)maska; }
    struct Czesc { public MeshRenderer r; public Mesh me; public int sub, nr; }

    void Zbierz(Scene s)
    {
        if (!s.isLoaded) return; float t0 = Time.realtimeSinceStartup; var wsz = new List<MeshRenderer>(); var buf = new List<MeshRenderer>(); foreach (var g in s.GetRootGameObjects()) { g.GetComponentsInChildren(false, buf); wsz.AddRange(buf); } wezly.Clear(); ileW.Clear(); foreach (var r in wsz) for (var t = r.transform; t; t = t.parent) { ileW.TryGetValue(t, out int q); ileW[t] = q + 1; }
        var grupy = new Dictionary<Klucz, List<MeshRenderer>>(); int nowe = 0, zost = 0; var ms = new List<Material>();
        foreach (var r in wsz)
        {
            if (!r.enabled || r.forceRenderingOff || !znane.Add(r)) continue; var f = r.GetComponent<MeshFilter>(); var me = f ? f.sharedMesh : null; if (!me || me.vertexCount == 0) continue; var w = Droga(r.transform); var b = r.bounds; float prz = b.size.magnitude; nowe++; bool ok = !w.zostaw && me.isReadable && me.vertexCount < 150000 && !r.HasPropertyBlock() && !r.isPartOfStaticBatch && Mathf.Max(b.size.x, b.size.z) < Pole * 1.6f && !me.HasVertexAttribute(VertexAttribute.TexCoord3) && !me.HasVertexAttribute(VertexAttribute.TexCoord7);
            if (ok) { r.GetSharedMaterials(ms); if (ms.Count != me.subMeshCount) ok = false; else foreach (var m in ms) if (!Dobry(m)) { ok = false; break; } if (ok) for (int i = 0; i < me.subMeshCount; i++) if (me.GetTopology(i) != MeshTopology.Triangles) { ok = false; break; } }
            if (!ok) { zost++; if (!w.zostaw && !w.wl) Samotnie(r, b, prz); continue; }
            var k = new Klucz { wl = w.wl }; if (!w.wl) { k.x = Mathf.FloorToInt(b.center.x / Pole); k.z = Mathf.FloorToInt(b.center.z / Pole); } if (!grupy.TryGetValue(k, out var l)) grupy[k] = l = new List<MeshRenderer>(); l.Add(r);
        }
        Ludzie(s); int kp = 0, zad = 0; foreach (var g in grupy) { if (g.Key.wl && g.Key.wl.GetComponentInChildren<SkinnedMeshRenderer>(true) && g.Value.Count < 200) { foreach (var r in g.Value) { float pz = r.bounds.size.magnitude; if (pz < 1.2f) { float dl = pz * 415f; drobiazgi.Add(new Drobiazg { r = r, t = r.transform, d2 = dl * dl }); } } continue; } if (g.Value.Count < NajmniejWKepce) { if (!g.Key.wl) foreach (var r in g.Value) Samotnie(r, r.bounds, r.bounds.size.magnitude); continue; } zad += Zrob(g.Key, g.Value, s); kp++; }
        opis = s.name + ": " + nowe + " rzeczy, poza kępkami " + zost + ", kępek " + kp + ", siatek " + zad + ", " + ((Time.realtimeSinceStartup - t0) * 1000f).ToString("F0") + " ms"; Debug.Log("BRAX_KEPKI " + opis);
    }
    // człowiek poza kadrem nie musi mieć liczonej skóry. Modele wykonawców miały to włączone na stałe, bo ich granice z pliku są złe: biorę granice policzone z prawdziwej pozy, z zapasem na ruch
    void Ludzie(Scene s)
    {
        foreach (var g in s.GetRootGameObjects()) foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(false))
        {
            if (!r.updateWhenOffscreen || !r.enabled || r.GetComponentInParent<BraxGymPlayer>()) continue; var w = r.bounds.size; float m = w.magnitude; if (m < .2f || m > 9f) continue; var b = r.localBounds; if (b.size.sqrMagnitude < 1e-8f) continue; float sk = Mathf.Max(1e-4f, m / Mathf.Max(1e-6f, b.size.magnitude)); r.updateWhenOffscreen = false; r.localBounds = new Bounds(b.center, b.size * 1.5f + Vector3.one * (1.1f / sk)); ludzi++;
        }
    }
    // rzecz bez kępki znika dopiero, gdy ma na ekranie mniej niż 2,5 piksela
    void Samotnie(Renderer r, Bounds b, float prz) { if (prz > 4f) return; float d = prz * 415f; same.Add(new Samotna { r = r, c = b.center, d2 = d * d }); }

    // ---------------- łączenie: liczą wątki poboczne ----------------
    struct Kaw { public int siatka, sub; public float4x4 m; public float3x3 nm; public byte odw; }
    struct W { public float3 p; public short nx, ny, nz, nw, tx, ty, tz, tw; public float2 u; }
    struct W2 { public uint k; public float2 u1; }
    sealed class Praca { public JobHandle h; public Mesh.MeshDataArray siatki; public NativeArray<Kaw> kaw; public NativeList<W> v; public NativeList<W2> v2; public NativeList<int> ix; public Kepka kep; public Kosz ko; public bool dod; public Vector3 sr; public ShadowCastingMode cien; }
    readonly List<Praca> praca = new List<Praca>();

    [BurstCompile]
    struct Lacz : IJob
    {
        [ReadOnly] public Mesh.MeshDataArray siatki; [ReadOnly] public NativeArray<Kaw> kaw; public bool dod; public NativeList<W> v; public NativeList<W2> v2; public NativeList<int> ix;
        static short S(float f) => (short)math.round(math.clamp(f, -1f, 1f) * 32767f);
        public void Execute()
        {
            int ost = -1; NativeArray<Vector3> p = default, n = default; NativeArray<Vector4> t = default; NativeArray<Vector2> u0 = default, u1 = default; NativeArray<Color32> kol = default; NativeArray<int> mapa = default; bool mN = false, mT = false, m0 = false, m1 = false, mK = false;
            for (int i = 0; i < kaw.Length; i++)
            {
                var k = kaw[i]; var md = siatki[k.siatka]; int ile = md.vertexCount;
                if (k.siatka != ost) { ost = k.siatka; p = new NativeArray<Vector3>(ile, Allocator.Temp); md.GetVertices(p); mN = md.HasVertexAttribute(VertexAttribute.Normal); n = new NativeArray<Vector3>(ile, Allocator.Temp); if (mN) md.GetNormals(n); mT = md.HasVertexAttribute(VertexAttribute.Tangent); t = new NativeArray<Vector4>(ile, Allocator.Temp); if (mT) md.GetTangents(t); m0 = md.HasVertexAttribute(VertexAttribute.TexCoord0); u0 = new NativeArray<Vector2>(ile, Allocator.Temp); if (m0) md.GetUVs(0, u0); if (dod) { m1 = md.HasVertexAttribute(VertexAttribute.TexCoord1); u1 = new NativeArray<Vector2>(ile, Allocator.Temp); if (m1) md.GetUVs(1, u1); mK = md.HasVertexAttribute(VertexAttribute.Color); kol = new NativeArray<Color32>(ile, Allocator.Temp); if (mK) md.GetColors(kol); } mapa = new NativeArray<int>(ile, Allocator.Temp); }
                for (int j = 0; j < ile; j++) mapa[j] = -1; var id = new NativeArray<int>(md.GetSubMesh(k.sub).indexCount, Allocator.Temp); md.GetIndices(id, k.sub, true);
                for (int j = 0; j < id.Length; j++)
                {
                    int r = j % 3, o = id[k.odw != 0 ? j - r + (2 - r) : j], nowy = mapa[o]; if (nowy < 0)
                    {
                        nowy = v.Length; mapa[o] = nowy; float3 nn = mN ? math.normalizesafe(math.mul(k.nm, (float3)n[o]), new float3(0, 1, 0)) : new float3(0, 1, 0); float4 tt = mT ? (float4)t[o] : new float4(1, 0, 0, 1); float3 tw = math.normalizesafe(math.mul((float3x3)k.m, tt.xyz), new float3(1, 0, 0)); float zn = tt.w < 0f ? -1f : 1f; if (k.odw != 0) zn = -zn;
                        v.Add(new W { p = math.transform(k.m, p[o]), nx = S(nn.x), ny = S(nn.y), nz = S(nn.z), nw = 0, tx = S(tw.x), ty = S(tw.y), tz = S(tw.z), tw = S(zn), u = u0[o] }); if (dod) { var c = mK ? kol[o] : new Color32(255, 255, 255, 255); v2.Add(new W2 { k = (uint)(c.r | c.g << 8 | c.b << 16 | c.a << 24), u1 = u1[o] }); }
                    }
                    ix.Add(nowy);
                }
                id.Dispose();
            }
        }
    }

    int Zrob(Klucz g, List<MeshRenderer> l, Scene s)
    {
        var wm = g.wl ? g.wl.worldToLocalMatrix : Matrix4x4.identity; var b = l[0].bounds; foreach (var r in l) b.Encapsulate(r.bounds); var k = new Kepka { wl = g.wl, c = g.wl ? wm.MultiplyPoint3x4(b.center) : b.center, e = g.wl ? new Vector3(Mathf.Max(b.extents.x, b.extents.z), b.extents.y, Mathf.Max(b.extents.x, b.extents.z)) : b.extents, ory = l.ToArray(), nazwa = g.wl ? g.wl.name : "pole " + g.x + "," + g.z }; k.mat = new Material[l.Count][]; k.go = new GameObject("kępka | " + k.nazwa); if (g.wl) k.go.transform.SetParent(g.wl, false); else SceneManager.MoveGameObjectToScene(k.go, s);
        // próbka części z różnych gałęzi: po niej poznaję, że coś ruszyło się samo
        int co = Mathf.Max(1, l.Count / 24); var pr = new List<Transform>(); for (int i = 0; i < l.Count; i += co) pr.Add(l[i].transform); k.pr = pr.ToArray(); k.prM = new Matrix4x4[pr.Count]; for (int i = 0; i < pr.Count; i++) k.prM[i] = wm * pr[i].localToWorldMatrix;
        var kosze = new Dictionary<Kosz, List<Czesc>>(); for (int i = 0; i < l.Count; i++)
        {
            var r = l[i]; var ms = r.sharedMaterials; k.mat[i] = ms; float prz = r.bounds.size.magnitude; if (prz < Drobne) continue; var me = r.GetComponent<MeshFilter>().sharedMesh; if (!nrSiatki.TryGetValue(me, out int nr)) nrSiatki[me] = nr = nrSiatki.Count; int fl = (int)r.shadowCastingMode | (r.receiveShadows ? 8 : 0) | (int)r.reflectionProbeUsage << 4 | (me.HasVertexAttribute(VertexAttribute.Color) ? 256 : 0) | (me.HasVertexAttribute(VertexAttribute.TexCoord1) ? 512 : 0);
            for (int j = 0; j < ms.Length; j++) { var kk = new Kosz { m = Wzorzec(ms[j]), warstwa = r.gameObject.layer, klasa = prz < Male ? 2 : prz < Duze ? 1 : 0, flagi = fl, maska = r.renderingLayerMask }; if (!kosze.TryGetValue(kk, out var q)) kosze[kk] = q = new List<Czesc>(); q.Add(new Czesc { r = r, me = me, sub = j, nr = nr }); }
        }
        int n = 0; foreach (var kv in kosze)
        {
            var q = kv.Value; q.Sort((x, y) => x.nr.CompareTo(y.nr)); int od = 0; while (od < q.Count)
            {
                int ile = 0; long wierz = 0; while (od + ile < q.Count && (ile == 0 || wierz + q[od + ile].me.vertexCount < 600000)) { wierz += q[od + ile].me.vertexCount; ile++; }
                var sm = new List<Mesh>(); var kaw = new NativeArray<Kaw>(ile, Allocator.Persistent); for (int i = 0; i < ile; i++) { var c = q[od + i]; if (sm.Count == 0 || sm[sm.Count - 1] != c.me) sm.Add(c.me); var m = wm * c.r.transform.localToWorldMatrix; kaw[i] = new Kaw { siatka = sm.Count - 1, sub = c.sub, m = m, nm = math.transpose(math.inverse((float3x3)(float4x4)m)), odw = (byte)(m.determinant < 0f ? 1 : 0) }; }
                var p = new Praca { siatki = Mesh.AcquireReadOnlyMeshData(sm), kaw = kaw, v = new NativeList<W>(1024, Allocator.Persistent), v2 = new NativeList<W2>(16, Allocator.Persistent), ix = new NativeList<int>(3072, Allocator.Persistent), kep = k, ko = kv.Key, dod = (kv.Key.flagi & 768) != 0, cien = (ShadowCastingMode)(kv.Key.flagi & 7) };
                p.h = new Lacz { siatki = p.siatki, kaw = kaw, dod = p.dod, v = p.v, v2 = p.v2, ix = p.ix }.Schedule(); praca.Add(p); k.zadan++; n++; od += ile;
            }
        }
        JobHandle.ScheduleBatchedJobs(); kepki.Add(k); if (k.zadan == 0) k.gotowa = true; return n;
    }
    // pliki wykonawców mają te same materiały po wiele razy: jednakowe łączę w jeden wzorzec
    readonly Dictionary<Material, Material> wzorce = new Dictionary<Material, Material>(); readonly Dictionary<long, List<Material>> poSkrocie = new Dictionary<long, List<Material>>();
    Material Wzorzec(Material m)
    {
        if (wzorce.TryGetValue(m, out var w)) return w; long h = m.shader.GetHashCode() * 397L ^ m.renderQueue; foreach (var x in m.shaderKeywords) h = h * 31 ^ x.GetHashCode(); h = h * 1000003 ^ m.ComputeCRC(); foreach (int x in m.GetTexturePropertyNameIDs()) { var tx = m.GetTexture(x); h = h * 31 ^ x ^ (tx ? tx.GetHashCode() * 17L : 0L); } if (!poSkrocie.TryGetValue(h, out var l)) poSkrocie[h] = l = new List<Material>(); w = l.Count > 0 ? l[0] : m; if (l.Count == 0) l.Add(m); return wzorce[m] = w;
    }
    static void Zwolnij(Praca p) { p.siatki.Dispose(); p.kaw.Dispose(); p.v.Dispose(); p.v2.Dispose(); p.ix.Dispose(); }
    void Dokoncz(bool wszystko)
    {
        double do_ = Time.realtimeSinceStartupAsDouble + (wszystko ? 1e9 : .003); const MeshUpdateFlags F = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
        for (int i = praca.Count - 1; i >= 0; i--)
        {
            var p = praca[i]; if (!wszystko && !p.h.IsCompleted) continue; p.h.Complete(); praca.RemoveAt(i); var k = p.kep; k.zadan--; if (k.go && p.v.Length > 0 && p.ix.Length > 0 && !wszystko)
            {
                var me = new Mesh { name = "kępka" }; int nv = p.v.Length; var at = p.dod ? new[] { new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm16, 4), new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm16, 4), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4, 1), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 2, 1) } : new[] { new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm16, 4), new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm16, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2) };
                me.SetVertexBufferParams(nv, at); me.SetVertexBufferData(p.v.AsArray(), 0, 0, nv, 0, F); if (p.dod) me.SetVertexBufferData(p.v2.AsArray(), 0, 0, nv, 1, F); me.SetIndexBufferParams(p.ix.Length, IndexFormat.UInt32); me.SetIndexBufferData(p.ix.AsArray(), 0, 0, p.ix.Length, F); me.subMeshCount = 1; me.SetSubMesh(0, new SubMeshDescriptor(0, p.ix.Length), F); me.RecalculateBounds(); me.UploadMeshData(true); siatekMB += (nv * (long)(p.dod ? 48 : 36) + p.ix.Length * 4L);
                var go = new GameObject("k" + p.ko.klasa + " " + p.ko.m.name); go.layer = p.ko.warstwa; go.transform.SetParent(k.go.transform, false); go.AddComponent<MeshFilter>().sharedMesh = me; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = p.ko.m; r.shadowCastingMode = p.cien; r.receiveShadows = (p.ko.flagi & 8) != 0; r.reflectionProbeUsage = (ReflectionProbeUsage)(p.ko.flagi >> 4 & 3); r.lightProbeUsage = LightProbeUsage.BlendProbes; r.renderingLayerMask = p.ko.maska; r.motionVectorGenerationMode = k.wl ? MotionVectorGenerationMode.Object : MotionVectorGenerationMode.Camera; r.forceRenderingOff = true; k.kl[p.ko.klasa].Add(r); znane.Add(r);
            }
            Zwolnij(p); if (k.zadan == 0) k.gotowa = true; if (Time.realtimeSinceStartupAsDouble > do_) break;
        }
        if (praca.Count == 0 && !zgloszone && kepki.Count > 0) { zgloszone = true; Debug.Log("BRAX_KEPKI gotowe: " + Stan() + ", siatki " + (siatekMB >> 20) + " MB"); }
    }
    long siatekMB; bool zgloszone;

    // ---------------- co klatkę ----------------
    void LateUpdate()
    {
        if (kolej.Count > 0 && Time.realtimeSinceStartup >= kolej.Peek().kiedy) { var q = kolej.Dequeue(); try { zgloszone = false; Zbierz(q.s); } catch (Exception e) { Debug.LogWarning("BRAX_KEPKI " + q.s.name + ": " + e); } if (q.pierwszy && q.s.isLoaded) kolej.Enqueue((q.s, Time.realtimeSinceStartup + 25f, false)); }
        if (praca.Count > 0) Dokoncz(false); if (!kam || !kam.isActiveAndEnabled) { kam = Camera.main; if (!kam) return; } if (!Wlaczone) { if (bylo) { bylo = false; foreach (var k in kepki) Ustaw(k, 0, true); for (int i = 0; i < drobiazgi.Count; i++) { var x = drobiazgi[i]; if (x.schowany && x.r) x.r.enabled = true; x.schowany = false; drobiazgi[i] = x; } for (int i = 0; i < same.Count; i++) { var x = same[i]; if (x.schowana && x.r) x.r.forceRenderingOff = false; x.schowana = false; same[i] = x; } } return; } bylo = true;
        // zbliżenie (celownik samolotu, luneta) powiększa obraz, więc oryginały wracają odpowiednio dalej
        var oko = kam.transform.position; float zbl = Mathf.Max(1f, .5206f / Mathf.Tan(kam.fieldOfView * .5f * Mathf.Deg2Rad)); int n = kepki.Count; if (n > 0) for (int i = 0, ile = Mathf.Min(n, 1 + n / 3); i < ile; i++)
        {
            krok = (krok + 1) % n; var k = kepki[krok]; if (k.martwa || !k.gotowa) continue; if (k.ory[0] == null || !k.go) { k.martwa = true; continue; } var c = k.wl ? k.wl.TransformPoint(k.c) : k.c; var d = oko - c; float dx = Mathf.Max(0f, Mathf.Abs(d.x) - k.e.x), dy = Mathf.Max(0f, Mathf.Abs(d.y) - k.e.y), dz = Mathf.Max(0f, Mathf.Abs(d.z) - k.e.z), od = Mathf.Sqrt(dx * dx + dy * dy + dz * dz) / zbl; float z = k.stan == 0 ? Zapas : 0f; int st = od < Blisko + z ? 0 : od < Srednio + (k.stan <= 1 ? Zapas : -Zapas) ? 1 : od < Daleko + (k.stan <= 2 ? Zapas : -Zapas) ? 2 : 3;
            if (st > 0 && k.stan > 0 && Ruszona(k)) { Ustaw(k, 0, true); k.martwa = true; Debug.Log("BRAX_KEPKI rozwiązana (część ruszyła się sama): " + k.nazwa); continue; } if (st != k.stan) { if (k.stan == 0 && k.wyl > 0) continue; if (k.stan == 0 && Ruszona(k)) { if (++k.proby > 40) { k.martwa = true; Debug.Log("BRAX_KEPKI nie pasuje: " + k.nazwa); } continue; } Ustaw(k, st); }
        }
        Przelaczaj(); int nd = drobiazgi.Count; if (nd > 0) for (int i = 0, ile = Mathf.Min(nd, 250); i < ile; i++) { krokD = (krokD + 1) % nd; var x = drobiazgi[krokD]; if (!x.r) continue; bool ch = (x.t.position - oko).sqrMagnitude > x.d2 * zbl * zbl * (x.schowany ? .9f : 1f); if (ch == x.schowany) continue; if (ch) { if (!x.r.enabled) continue; x.r.enabled = false; } else x.r.enabled = true; x.schowany = ch; drobiazgi[krokD] = x; }
        int m = same.Count; if (m > 0) for (int i = 0, ile = Mathf.Min(m, 700); i < ile; i++) { krokS = (krokS + 1) % m; var x = same[krokS]; bool ch = (x.c - oko).sqrMagnitude > x.d2 * zbl * zbl * (x.schowana ? .94f : 1f); if (ch == x.schowana) continue; if (!x.r) continue; x.schowana = ch; x.r.forceRenderingOff = ch; same[krokS] = x; }
    }
    static bool Ruszona(Kepka k)
    {
        var wm = k.wl ? k.wl.worldToLocalMatrix : Matrix4x4.identity; int i = UnityEngine.Random.Range(0, k.pr.Length); for (int q = 0; q < Mathf.Min(3, k.pr.Length); q++) { int j = (i + q * 7) % k.pr.Length; var t = k.pr[j]; if (!t) return true; var a = wm * t.localToWorldMatrix; var b = k.prM[j]; if (Mathf.Abs(a.m03 - b.m03) + Mathf.Abs(a.m13 - b.m13) + Mathf.Abs(a.m23 - b.m23) > .08f || Mathf.Abs(a.m00 - b.m00) + Mathf.Abs(a.m02 - b.m02) + Mathf.Abs(a.m20 - b.m20) + Mathf.Abs(a.m11 - b.m11) > .06f * (Mathf.Abs(b.m00) + Mathf.Abs(b.m02) + Mathf.Abs(b.m11) + .001f)) return true; }
        return false;
    }
    // 0 = oryginały, 1 = cała kępka, 2 = bez małych, 3 = tylko duże
    void Ustaw(Kepka k, int st, bool odRazu = false)
    {
        if (k.stan == st && !odRazu) return; if (k.stan == 0 && st > 0 && k.wyl == 0)
        {
            // przemalowane albo schowane przez skrypt zostaje oryginałem i nie wchodzi do kępki
            int zm = 0; for (int i = 0; i < k.ory.Length; i++) { var r = k.ory[i]; if (!r) { k.martwa = true; return; } bool inny = !TeSame(r, k.mat[i]); if (!inny && r.enabled && r.gameObject.activeInHierarchy) continue; zm++; if (inny && r.bounds.size.magnitude > Duze || zm > 2 + k.ory.Length / 30) { k.martwa = true; Debug.Log("BRAX_KEPKI zmieniona przez skrypt: " + k.nazwa + " / " + r.name); return; } }
        }
        k.stan = st; if (k.byl == null) k.byl = new bool[k.ory.Length]; if (st > 0) Siatki(k, st); if (!k.wToku) { k.wToku = true; wToku.Add(k); } if (odRazu) { int budzet = int.MaxValue; Krok(k, ref budzet); if (k.wToku) { k.wToku = false; wToku.Remove(k); } }
    }
    static void Siatki(Kepka k, int st) { for (int i = 0; i < 3; i++) { bool w = st > 0 && i <= 3 - st; foreach (var r in k.kl[i]) if (r && r.forceRenderingOff == w) r.forceRenderingOff = !w; } }
    // najwyżej 350 przełączeń na klatkę; przez te kilka klatek widać oryginał i kępkę naraz, a to te same trójkąty w tym samym miejscu
    void Przelaczaj() { int budzet = 350; for (int i = wToku.Count - 1; i >= 0 && budzet > 0; i--) { var k = wToku[i]; Krok(k, ref budzet); if (!k.wToku) wToku.RemoveAt(i); } }
    static void Krok(Kepka k, ref int budzet)
    {
        if (k.stan > 0) { while (k.wyl < k.ory.Length && budzet > 0) { var r = k.ory[k.wyl]; if (r) { k.byl[k.wyl] = r.enabled; if (r.enabled) { r.enabled = false; budzet--; } } k.wyl++; } if (k.wyl >= k.ory.Length) k.wToku = false; }
        else { while (k.wyl > 0 && budzet > 0) { k.wyl--; var r = k.ory[k.wyl]; if (r && k.byl[k.wyl] && !r.enabled) { r.enabled = true; budzet--; } } if (k.wyl <= 0) { Siatki(k, 0); k.wToku = false; } }
    }
    static readonly List<Material> buf2 = new List<Material>(); static bool TeSame(Renderer r, Material[] m) { r.GetSharedMaterials(buf2); if (buf2.Count != m.Length) return false; for (int i = 0; i < m.Length; i++) if (buf2[i] != m[i]) return false; return true; }
}
#endif
