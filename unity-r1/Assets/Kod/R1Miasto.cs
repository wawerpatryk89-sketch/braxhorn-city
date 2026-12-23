using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Text;
using System.Threading;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// Nowe Miasto R1 z paczek. Zasady (właściciel 23.12: Portowa się nie dorysowywała, jazda po zielonym):
//   - widok z daleka całego miasta stoi od startu, sektor znika z daleka dopiero w klatce, w której stoi już pełny;
//   - czytanie w dwóch wątkach, z wyprzedzeniem w kierunku jazdy, niezależnie od liczby klatek;
//   - kolizje sektora, na którym stoi gracz, zawsze pierwsze; bez nich gracz czeka, nie jedzie po pustce.
public sealed class R1Miasto : MonoBehaviour
{
    [Serializable] public sealed class Material1 { public int t, n, e; public float[] kol, emi; public float alfa, wyc, szor, met, sk, box; }
    [Serializable] public sealed class Tekstura1 { public int bok; public bool wspolna; public float[] sr; }
    [Serializable] public sealed class Warstwa { public string k; public int b, tr, w; public float[] lo, hi; public int[] mat; }
    [Serializable] public sealed class Sektor { public int x, z; public Warstwa[] w; }
    [Serializable] public sealed class Spis { public string id; public float bok; public Material1[] materialy; public Tekstura1[] tekstury; public Sektor[] sektory; }

    sealed class Kawalek
    {
        public Sektor s; public Warstwa w; public string nazwa; public Vector3 sr; public Bounds gr; public char rodzaj;
        public volatile int stan;                    // 0 nic, 1 w kolejce, 2 przeczytany, 3 w grze, 4 błąd
        public GameObject go; public Mesh mesh; public Texture2DArray a2, a3; public Material[] mats; public long bajty;
        public Dane d; public float waga;
    }
    sealed class Dane { public byte[] wierzch; public int nw, nt, i0; public int[] ile = new int[3]; public byte[] surowe; public List<int> t512, t1024; public byte[][] tex512, tex1024; public Vector3[] kw; public int[] ki; }

    public static R1Miasto Ja;
    public Spis spis; public Transform gracz; public Vector3 predkosc;
    public int Wczytane, WKolejce; public long Pamiec; public string Blad;
    public bool GruntGotowy { get; private set; }
    R1Paczka paczka; Shader shader; Texture2D daneMat; Texture2DArray a0, a1, pusta; int[] kawalekWsp; Material[] daleko;
    readonly List<Kawalek> kaw = new List<Kawalek>(); readonly Dictionary<long, Kawalek> kol = new Dictionary<long, Kawalek>(), zewn = new Dictionary<long, Kawalek>(), dal = new Dictionary<long, Kawalek>();
    readonly List<Kawalek> kolejka = new List<Kawalek>(); readonly ConcurrentQueue<Kawalek> gotowe = new ConcurrentQueue<Kawalek>();
    Thread[] watki; volatile bool koniec; static int pomin; readonly object zamek = new object(); float nast;
    static long Klucz(int x, int z) => ((long)(x + 100000) << 32) | (uint)(z + 100000);
    static readonly VertexAttributeDescriptor[] Uklad = {
        new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm16, 2) };
    const int BW = 28;

    /// <summary>Spis, materiały, tekstury wspólne i widok z daleka. Krok po kroku, żeby pasek startu szedł płynnie.</summary>
    public System.Collections.IEnumerator Start1(R1Paczka p, Action<float, string> postep)
    {
        Ja = this; paczka = p; pomin = R1Ustawienia.PominMip; shader = Shader.Find("R1/Miasto");
        spis = JsonUtility.FromJson<Spis>(Encoding.UTF8.GetString(p.Bajty("miasto.json")));
        if (spis == null || spis.sektory == null || spis.sektory.Length == 0) throw new Exception("Paczka bez miasta.");
        int n = spis.materialy.Length; daneMat = new Texture2D(4, n, TextureFormat.RGBAFloat, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "R1 materiały" };
        var px = new Color[4 * n];
        for (int i = 0; i < n; i++)
        {
            var m = spis.materialy[i]; Color l = new Color(m.kol[0], m.kol[1], m.kol[2]).linear;
            px[i * 4] = new Color(l.r, l.g, l.b, m.alfa); px[i * 4 + 1] = new Color(Mathf.Min(m.emi[0], 3), Mathf.Min(m.emi[1], 3), Mathf.Min(m.emi[2], 3), m.szor); px[i * 4 + 2] = new Color(m.met, 0, 0, 0);
            var sr = m.t >= 0 ? new Color(spis.tekstury[m.t].sr[0], spis.tekstury[m.t].sr[1], spis.tekstury[m.t].sr[2]).linear : Color.white; px[i * 4 + 3] = sr;
        }
        daneMat.SetPixels(px); daneMat.Apply(false, true);
        Shader.SetGlobalTexture("_R1Mat", daneMat); Shader.SetGlobalVector("_R1MatRozm", new Vector4(.25f, 1f / n, 4, n));
        pusta = new Texture2DArray(4, 4, 1, TextureFormat.RGBA32, false); pusta.Apply(false, true);
        // tekstury wspólne
        kawalekWsp = new int[spis.tekstury.Length]; var w512 = new List<int>(); var w1024 = new List<int>();
        for (int i = 0; i < kawalekWsp.Length; i++) { kawalekWsp[i] = -1; var t = spis.tekstury[i]; if (!t.wspolna || t.bok == 0) continue; var l = t.bok == 512 ? w512 : w1024; kawalekWsp[i] = l.Count; l.Add(i); }
        int razem = w512.Count + w1024.Count, zr = 0;
        a0 = Tablica(512, w512.Count); a1 = Tablica(1024, w1024.Count);
        foreach (var (l, a, bok) in new[] { (w512, a0, 512), (w1024, a1, 1024) })
        {
            for (int i = 0; i < l.Count; i++) { Wstaw(a, i, bok, CzytajTekstury(l[i], bok)); if (++zr % 6 == 0) { postep(.05f + .55f * zr / razem, "tekstury miasta " + zr + " / " + razem); yield return null; } }
            if (a) a.Apply(false, true);
        }
        daleko = new[] { Mat(null, null, 0, true) };
        foreach (var s in spis.sektory)
            foreach (var w in s.w)
            {
                var k = new Kawalek { s = s, w = w, rodzaj = w.k[0], nazwa = "s" + s.x + "_" + s.z + "_" + w.k }; var o = new Vector3(s.x * spis.bok, 0, s.z * spis.bok);
                Vector3 lo = o + new Vector3(w.lo[0], w.lo[1], w.lo[2]), hi = o + new Vector3(w.hi[0], w.hi[1], w.hi[2]);
                k.gr.SetMinMax(lo, hi); k.sr = k.gr.center; kaw.Add(k); long q = Klucz(s.x, s.z);
                if (k.rodzaj == 'k') kol[q] = k; else if (k.rodzaj == 'z') zewn[q] = k; else if (k.rodzaj == 'd') dal[q] = k;
            }
        int nr = 0; float t0 = Time.realtimeSinceStartup;
        foreach (var k in dal.Values)
        {
            Przeczytaj(k); Zloz(k); nr++;
            if (Time.realtimeSinceStartup - t0 > .03f) { postep(.6f + .3f * nr / dal.Count, "widok miasta " + nr + " / " + dal.Count); yield return null; t0 = Time.realtimeSinceStartup; }
        }
        watki = new Thread[2]; for (int i = 0; i < watki.Length; i++) { watki[i] = new Thread(Praca) { IsBackground = true, Priority = System.Threading.ThreadPriority.Normal, Name = "R1 miasto " + i }; watki[i].Start(); }
        postep(.92f, "ulica");
    }

    static Texture2DArray Tablica(int bok, int n)
    {
        if (n == 0) return null; int b = bok >> pomin;
        return new Texture2DArray(b, b, n, TextureFormat.ASTC_6x6, true, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = R1Ustawienia.Aniso, name = "R1 " + bok };
    }
    static int RozmiarMip(int b) => ((b + 5) / 6) * ((b + 5) / 6) * 16;
    byte[] CzytajTekstury(int t, int bok) { long p = 0; for (int i = 0; i < pomin; i++) p += RozmiarMip(bok >> i); return paczka.Bajty("t" + t, p); }
    static void Wstaw(Texture2DArray a, int nr, int bok, byte[] b)
    {
        int poz = 0, m = 0; for (int r = bok >> pomin; r >= 1; r >>= 1, m++) { a.SetPixelData(b, m, nr, poz); poz += RozmiarMip(r); }
    }
    Material Mat(Texture2DArray s512, Texture2DArray s1024, int rodz, bool zDaleka)
    {
        var m = new Material(shader); m.SetTexture("_A0", a0 ? a0 : pusta); m.SetTexture("_A1", a1 ? a1 : pusta); m.SetTexture("_A2", s512 ? s512 : pusta); m.SetTexture("_A3", s1024 ? s1024 : pusta);
        if (zDaleka) m.EnableKeyword("_DALEKO");
        if (rodz == 1) { m.EnableKeyword("_WYCINANE"); m.renderQueue = 2450; }
        if (rodz == 2) { m.EnableKeyword("_SZKLO"); m.SetFloat("_Src", (float)BlendMode.SrcAlpha); m.SetFloat("_Dst", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZW", 0); m.renderQueue = 3000; }
        return m;
    }

    // --- wątek czytania ---
    void Praca()
    {
        while (!koniec)
        {
            Kawalek k = null;
            lock (zamek) { if (kolejka.Count > 0) { k = kolejka[0]; kolejka.RemoveAt(0); } }
            if (k == null) { Thread.Sleep(6); continue; }
            try { Przeczytaj(k); } catch (Exception e) { Blad = k.nazwa + ": " + e.Message; k.stan = 4; k.d = null; continue; }
            gotowe.Enqueue(k);
        }
    }

    void Przeczytaj(Kawalek k)
    {
        var b = paczka.Rozpakuj(k.nazwa); var d = new Dane { surowe = b };
        if (k.rodzaj == 'k')
        {
            d.nw = BitConverter.ToInt32(b, 4); d.nt = BitConverter.ToInt32(b, 8); d.kw = new Vector3[d.nw]; d.ki = new int[d.nt * 3];
            for (int i = 0, p = 12; i < d.nw; i++, p += 12) d.kw[i] = new Vector3(BitConverter.ToSingle(b, p), BitConverter.ToSingle(b, p + 4), BitConverter.ToSingle(b, p + 8));
            Buffer.BlockCopy(b, 12 + d.nw * 12, d.ki, 0, d.nt * 12); d.surowe = null; k.d = d; k.stan = 2; return;
        }
        d.nw = BitConverter.ToInt32(b, 4); d.nt = BitConverter.ToInt32(b, 8); for (int i = 0; i < 3; i++) d.ile[i] = BitConverter.ToInt32(b, 12 + i * 4); d.i0 = 24 + d.nw * BW;
        d.t512 = new List<int>(); d.t1024 = new List<int>();
        var mapa = new Dictionary<int, ushort>();
        for (int i = 0, p = 24 + BW - 4; i < d.nw; i++, p += BW)
        {
            int m = b[p] | b[p + 1] << 8;
            if (!mapa.TryGetValue(m, out ushort w))
            {
                int t = spis.materialy[m].t; w = 0xFFFF;
                if (t >= 0 && k.rodzaj != 'd')
                {
                    var x = spis.tekstury[t]; bool duza = x.bok == 1024;
                    if (x.wspolna) w = (ushort)((duza ? 1 : 0) * 16384 + kawalekWsp[t]);
                    else { var l = duza ? d.t1024 : d.t512; int j = l.IndexOf(t); if (j < 0) { j = l.Count; l.Add(t); } w = (ushort)((duza ? 3 : 2) * 16384 + j); }
                }
                mapa[m] = w;
            }
            b[p + 2] = (byte)w; b[p + 3] = (byte)(w >> 8);
        }
        d.tex512 = new byte[d.t512.Count][]; d.tex1024 = new byte[d.t1024.Count][];
        for (int i = 0; i < d.t512.Count; i++) d.tex512[i] = CzytajTekstury(d.t512[i], 512);
        for (int i = 0; i < d.t1024.Count; i++) d.tex1024[i] = CzytajTekstury(d.t1024[i], 1024);
        k.d = d; k.stan = 2;
    }

    void Zloz(Kawalek k)
    {
        var d = k.d; k.d = null; var poz = new Vector3(k.s.x * spis.bok, 0, k.s.z * spis.bok);
        if (k.rodzaj == 'k')
        {
            var m = new Mesh { indexFormat = d.nw > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.vertices = d.kw; m.SetTriangles(d.ki, 0, true); k.mesh = m; int id = m.GetInstanceID();
            k.bajty = d.nw * 12L + d.nt * 24L;
            // gotowanie kolizji poza wątkiem gry, potem jedno podpięcie
            ThreadPool.QueueUserWorkItem(_ => { try { Physics.BakeMesh(id, false); } catch { } doPodpiecia.Enqueue(k); });
            return;
        }
        var mesh = new Mesh { name = k.nazwa }; const MeshUpdateFlags F = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;
        mesh.SetVertexBufferParams(d.nw, Uklad); mesh.SetVertexBufferData(d.surowe, 24, 0, d.nw * BW, 0, F);
        mesh.SetIndexBufferParams(d.nt * 3, IndexFormat.UInt32); mesh.SetIndexBufferData(d.surowe, d.i0, 0, d.nt * 12, F);
        var gr = new Bounds(k.sr - poz, k.gr.size); int nr = 0, od = 0; for (int i = 0; i < 3; i++) if (d.ile[i] > 0) nr++;
        mesh.subMeshCount = nr; k.mats = new Material[nr]; bool dalej = k.rodzaj == 'd';
        if (!dalej)
        {
            k.a2 = Tablica(512, d.tex512.Length); for (int i = 0; i < d.tex512.Length; i++) Wstaw(k.a2, i, 512, d.tex512[i]); if (k.a2) k.a2.Apply(false, true);
            k.a3 = Tablica(1024, d.tex1024.Length); for (int i = 0; i < d.tex1024.Length; i++) Wstaw(k.a3, i, 1024, d.tex1024[i]); if (k.a3) k.a3.Apply(false, true);
            foreach (var t in d.tex512) k.bajty += t.Length; foreach (var t in d.tex1024) k.bajty += t.Length;
        }
        for (int i = 0, j = 0; i < 3; i++) if (d.ile[i] > 0) { mesh.SetSubMesh(j, new SubMeshDescriptor(od * 3, d.ile[i] * 3) { bounds = gr }, F); od += d.ile[i]; k.mats[j++] = dalej ? daleko[0] : Mat(k.a2, k.a3, i, false); }
        mesh.bounds = gr; mesh.UploadMeshData(true); k.mesh = mesh; k.bajty += (long)d.nw * BW + d.nt * 12L;
        var go = new GameObject(k.nazwa); go.transform.SetParent(transform, false); go.transform.position = poz; go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = k.mats; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        k.go = go; k.stan = 3; Pamiec += k.bajty; if (!dalej) Wczytane++;
        if (k.rodzaj == 'z' && dal.TryGetValue(Klucz(k.s.x, k.s.z), out var z) && z.go) z.go.SetActive(false);
    }
    readonly ConcurrentQueue<Kawalek> doPodpiecia = new ConcurrentQueue<Kawalek>();

    void Zwolnij(Kawalek k)
    {
        if (k.rodzaj == 'z' && dal.TryGetValue(Klucz(k.s.x, k.s.z), out var z) && z.go) z.go.SetActive(true);
        if (k.go) Destroy(k.go); if (k.mesh) Destroy(k.mesh); if (k.a2) Destroy(k.a2); if (k.a3) Destroy(k.a3);
        if (k.mats != null) foreach (var m in k.mats) if (m && m != daleko[0]) Destroy(m);
        k.go = null; k.mesh = null; k.a2 = k.a3 = null; k.mats = null; k.stan = 0; Pamiec -= k.bajty; k.bajty = 0; Wczytane--;
    }

    float Zasieg(char r) => r == 'z' ? R1Ustawienia.Zasieg : r == 'w' ? R1Ustawienia.ZasiegWnetrz : 58f;
    static float Odl(Bounds b, Vector3 p) { p.y = Mathf.Clamp(p.y, b.min.y - 40, b.max.y + 40); return Mathf.Sqrt(b.SqrDistance(p)); }

    void Update()
    {
        if (spis == null || watki == null || !gracz) return;
        // najwyżej tyle składania na klatkę, żeby nie szarpało; na starcie szybciej
        float t0 = Time.realtimeSinceStartup, limit = GruntGotowy ? .006f : .05f;
        while (doPodpiecia.TryDequeue(out var c))
        {
            var go = new GameObject(c.nazwa); go.transform.SetParent(transform, false); go.transform.position = new Vector3(c.s.x * spis.bok, 0, c.s.z * spis.bok); go.AddComponent<MeshCollider>().sharedMesh = c.mesh; c.go = go; c.stan = 3; Pamiec += c.bajty; Wczytane++;
            if (Time.realtimeSinceStartup - t0 > limit) break;
        }
        while (Time.realtimeSinceStartup - t0 < limit && gotowe.TryDequeue(out var k)) { try { Zloz(k); } catch (Exception e) { Blad = k.nazwa + ": " + e.Message; k.stan = 4; } }
        var g = gracz.position; int sx = Mathf.FloorToInt(g.x / spis.bok), sz = Mathf.FloorToInt(g.z / spis.bok);
        GruntGotowy = !kol.TryGetValue(Klucz(sx, sz), out var pod) || pod.stan >= 3;
        if (Time.unscaledTime < nast) return; nast = Time.unscaledTime + .15f;
        // z wyprzedzeniem: miejsce, do którego gracz dojedzie w 3 s
        var przed = g + Vector3.ClampMagnitude(new Vector3(predkosc.x, 0, predkosc.z) * 3f, 130f);
        long budzet = (long)R1Ustawienia.BudzetMb << 20; var chce = new List<Kawalek>();
        foreach (var k in kaw)
        {
            if (k.rodzaj == 'd') continue; float a = Odl(k.gr, g), b = Odl(k.gr, przed), o = Mathf.Min(a, b + 6f), z = Zasieg(k.rodzaj);
            k.waga = o * (k.rodzaj == 'k' ? .25f : k.rodzaj == 'z' ? .8f : 1f) + (k.rodzaj == 'k' && a < 1f ? -1000 : 0);
            if (k.stan == 3 && a > z * 1.25f + 24f && b > z * 1.25f) { Zwolnij(k); continue; }
            if (k.stan == 0 && o < z) chce.Add(k);
        }
        chce.Sort((p, q) => p.waga.CompareTo(q.waga));
        lock (zamek)
        {
            foreach (var k in kolejka) if (k.stan == 1) k.stan = 0; kolejka.Clear(); int ile = 0;
            foreach (var k in chce)
            {
                if (ile >= 14) break; if (k.stan != 0) continue;
                if (Pamiec > budzet && k.rodzaj != 'k') { Kawalek naj = null; foreach (var x in kaw) if (x.stan == 3 && x.rodzaj != 'd' && x.rodzaj != 'k' && (naj == null || x.waga > naj.waga)) naj = x; if (naj == null || naj.waga <= k.waga + 12f) continue; Zwolnij(naj); }
                k.stan = 1; kolejka.Add(k); ile++;
            }
            WKolejce = ile;
        }
    }

    /// <summary>Po zmianie jakości tekstur albo zasięgu: wszystko poza widokiem z daleka czyta się od nowa.</summary>
    public void Odswiez() { foreach (var k in kaw) if (k.stan == 3 && k.rodzaj != 'd' && k.rodzaj != 'k') Zwolnij(k); }
    void OnDestroy() { koniec = true; }
}
