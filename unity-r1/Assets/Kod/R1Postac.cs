using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

// Postać z Blendera (unity-tools/r1/postacie.py): siatka, kości i ruch z jednego pliku.
public sealed class R1Postac : MonoBehaviour
{
    [Serializable] public sealed class Klip { public string n; public int k; }
    [Serializable] public sealed class Rozmowa { public string imie, powitanie, klient, odpowiedz; }
    [Serializable] sealed class Glowa { public string nazwa; public int fps, kosci, wierzcholki; public string[] klipN; public int[] klipK, material, trojkaty; public float[] punkt; public float wysokosc; public Rozmowa rozmowa; public string[] nazwy; }
    sealed class Ruch { public float[] a; public int k; }
    readonly Dictionary<string, Ruch> ruchy = new Dictionary<string, Ruch>();
    Transform[] kosci; int fps; public float Wysokosc { get; private set; } public Vector3 Punkt { get; private set; } public Rozmowa Mowa { get; private set; } public string Nazwa { get; private set; }
    public SkinnedMeshRenderer Skora { get; private set; }
    Ruch teraz, przed; float czas, czasPrzed, przejscie = 1, dlugPrzejscia = .15f; public float Tempo = 1; public bool Petla = true; public string Gra { get; private set; }
    public float Dlugosc(string k) => ruchy.TryGetValue(k, out var r) ? (r.k - 1f) / fps : 0;
    public bool Ma(string k) => ruchy.ContainsKey(k);
    public IEnumerable<string> Klipy => ruchy.Keys;

    public static R1Postac Wczytaj(byte[] gz, Func<int, Material> mat, Transform rodzic)
    {
        byte[] b; using (var s = new GZipStream(new MemoryStream(gz), CompressionMode.Decompress)) using (var m = new MemoryStream()) { s.CopyTo(m); b = m.ToArray(); }
        if (Encoding.ASCII.GetString(b, 0, 4) != "R1P2") throw new InvalidDataException("postać");
        int hn = BitConverter.ToInt32(b, 4), p = 8 + hn; var h = JsonUtility.FromJson<Glowa>(Encoding.UTF8.GetString(b, 8, hn));
        float[] F(int n) { var f = new float[n]; Buffer.BlockCopy(b, p, f, 0, n * 4); p += n * 4; return f; }
        int nk = h.kosci, nv = h.wierzcholki; var wz = F(nk * 16); var P = F(nv * 3); var N = F(nv * 3); var U = F(nv * 2);
        var w = new BoneWeight[nv]; int pw = p, pj = p + nv * 4; p = pj + nv * 8;
        for (int i = 0; i < nv; i++) w[i] = new BoneWeight {
            weight0 = b[pw + i * 4] / 255f, weight1 = b[pw + i * 4 + 1] / 255f, weight2 = b[pw + i * 4 + 2] / 255f, weight3 = b[pw + i * 4 + 3] / 255f,
            boneIndex0 = BitConverter.ToUInt16(b, pj + i * 8), boneIndex1 = BitConverter.ToUInt16(b, pj + i * 8 + 2), boneIndex2 = BitConverter.ToUInt16(b, pj + i * 8 + 4), boneIndex3 = BitConverter.ToUInt16(b, pj + i * 8 + 6) };
        var v = new Vector3[nv]; var n = new Vector3[nv]; var u = new Vector2[nv];
        for (int i = 0; i < nv; i++) { v[i] = new Vector3(P[i * 3], P[i * 3 + 1], P[i * 3 + 2]); n[i] = new Vector3(N[i * 3], N[i * 3 + 1], N[i * 3 + 2]); u[i] = new Vector2(U[i * 2], U[i * 2 + 1]); }
        var go = new GameObject(h.nazwa); go.transform.SetParent(rodzic, false); var o = go.AddComponent<R1Postac>(); o.fps = h.fps; o.Wysokosc = h.wysokosc; o.Nazwa = h.nazwa; o.Mowa = h.rozmowa; o.Punkt = new Vector3(h.punkt[0], h.punkt[1], h.punkt[2]);
        o.kosci = new Transform[nk]; var bind = new Matrix4x4[nk];
        for (int i = 0; i < nk; i++) { o.kosci[i] = new GameObject(h.nazwy[i]).transform; o.kosci[i].SetParent(go.transform, false); for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) bind[i][r, c] = wz[i * 16 + r * 4 + c]; }
        var mesh = new Mesh { name = h.nazwa, indexFormat = nv > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        mesh.vertices = v; mesh.normals = n; mesh.uv = u; mesh.boneWeights = w; mesh.bindposes = bind;
        // części o tym samym materiale razem: mniej wywołań rysowania
        var wg = new SortedDictionary<int, List<int>>();
        for (int j = 0; j < h.trojkaty.Length; j++) { if (!wg.TryGetValue(h.material[j], out var l)) wg[h.material[j]] = l = new List<int>(); var t = new int[h.trojkaty[j] * 3]; Buffer.BlockCopy(b, p, t, 0, t.Length * 4); p += t.Length * 4; l.AddRange(t); }
        mesh.subMeshCount = wg.Count; var ms = new Material[wg.Count]; int q = 0; foreach (var kv in wg) { mesh.SetTriangles(kv.Value, q, false); ms[q++] = mat(kv.Key); }
        for (int i = 0; i < h.klipN.Length; i++) o.ruchy[h.klipN[i]] = new Ruch { k = h.klipK[i], a = F(h.klipK[i] * nk * 10) };
        mesh.RecalculateBounds(); mesh.UploadMeshData(true);
        var s1 = go.AddComponent<SkinnedMeshRenderer>(); s1.sharedMesh = mesh; s1.bones = o.kosci; s1.rootBone = go.transform; s1.sharedMaterials = ms; s1.updateWhenOffscreen = false; s1.quality = SkinQuality.Bone4;
        s1.localBounds = new Bounds(new Vector3(0, h.wysokosc * .5f, 0), Vector3.one * h.wysokosc * 2.2f); s1.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; o.Skora = s1;
        { var gr = s1.localBounds; foreach (var r in o.ruchy.Values) for (int i = 0; i < r.a.Length; i += 10) gr.Encapsulate(new Vector3(r.a[i], r.a[i + 1], r.a[i + 2])); s1.localBounds = gr; }
        foreach (var k in o.ruchy.Keys) { o.Graj(k, 0); break; }
        o.Klatka(0); return o;
    }

    public void Graj(string k, float plynnie = .15f, float tempo = 1, bool petla = true)
    {
        Tempo = tempo; Petla = petla; if (Gra == k && petla) return; if (!ruchy.TryGetValue(k, out var r)) return;
        przed = teraz; czasPrzed = czas; teraz = r; czas = 0; przejscie = plynnie > 0 && przed != null ? 0 : 1; dlugPrzejscia = Mathf.Max(.01f, plynnie); Gra = k;
    }
    void LateUpdate() { if (Skora && Skora.isVisible) Klatka(Time.deltaTime); else czas += Time.deltaTime * Tempo; }

    static void Stan(Ruch r, float t, int f, bool petla, int kosc, int nk, out Vector3 p, out Quaternion q, out Vector3 s)
    {
        float x = t * f; int n = r.k; if (n < 2) x = 0; else if (petla) x = Mathf.Repeat(x, n - 1); else x = Mathf.Min(x, n - 1.001f);
        int i = Mathf.Clamp((int)x, 0, Mathf.Max(0, n - 2)); float u = n < 2 ? 0 : x - i; int a = (i * nk + kosc) * 10, b = n < 2 ? a : a + nk * 10; var d = r.a;
        p = Vector3.LerpUnclamped(new Vector3(d[a], d[a + 1], d[a + 2]), new Vector3(d[b], d[b + 1], d[b + 2]), u);
        q = Quaternion.SlerpUnclamped(new Quaternion(d[a + 3], d[a + 4], d[a + 5], d[a + 6]), new Quaternion(d[b + 3], d[b + 4], d[b + 5], d[b + 6]), u);
        s = new Vector3(d[a + 7], d[a + 8], d[a + 9]);
    }
    void Klatka(float dt)
    {
        if (teraz == null) return; czas += dt * Tempo; if (przejscie < 1) { przejscie = Mathf.Min(1, przejscie + dt / dlugPrzejscia); czasPrzed += dt; }
        for (int i = 0; i < kosci.Length; i++)
        {
            Stan(teraz, czas, fps, Petla, i, kosci.Length, out var p, out var q, out var s);
            if (przejscie < 1) { Stan(przed, czasPrzed, fps, true, i, kosci.Length, out var p0, out var q0, out _); p = Vector3.Lerp(p0, p, przejscie); q = Quaternion.Slerp(q0, q, przejscie); }
            kosci[i].SetLocalPositionAndRotation(p, q); kosci[i].localScale = s;
        }
    }
}
