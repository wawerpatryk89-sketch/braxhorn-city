// SKAŁY PRZY DROGACH I SCHODACH (właściciel 28.12.2026, 19:21: „tragedia”; stożki i rozciągnięte pasy z bliska): klif z siatki co dwa metry dostaje przy drodze prawdziwe załamania co pół metra.
// Przesunięcie zależy tylko od miejsca w świecie, więc sąsiednie kawałki skały dalej się stykają. Krok „zwyspa skaly2”, po „przejscia”.
#if UNITY_EDITOR && BRAX_WINDOWS
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class BraxWyspaSkalyBlisko
{
    const string R = "Assets/WyspaZwierzat/", KA = R + "Przejscia/"; const float K = 1.2944444f, Kr = 8f; static readonly Vector3 Poz = new Vector3(700f, -2.59f, -6500f); static Dictionary<Vector2Int, List<Vector3>> dr;
    static bool Drogi() { string p = R + "Dane/drogi_punkty.bytes"; if (!File.Exists(p)) return false; dr = new Dictionary<Vector2Int, List<Vector3>>(); using (var b = new BinaryReader(File.OpenRead(p))) { int n = b.ReadInt32(); for (int i = 0; i < n; i++) { var q = new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle()); var k = new Vector2Int(Mathf.FloorToInt(q.x / Kr), Mathf.FloorToInt(q.z / Kr)); if (!dr.TryGetValue(k, out var l)) dr[k] = l = new List<Vector3>(); l.Add(q); } } return true; }
    // odległość do najbliższej drogi, ścieżki albo schodów; wysokość liczy się słabiej, bo skała stoi nad drogą
    static float Od(Vector3 p) { int a = Mathf.FloorToInt(p.x / Kr), b = Mathf.FloorToInt(p.z / Kr); float naj = 900f; for (int i = -3; i <= 3; i++) for (int j = -3; j <= 3; j++) if (dr.TryGetValue(new Vector2Int(a + i, b + j), out var l)) foreach (var q in l) { float x = q.x - p.x, z = q.z - p.z, y = (q.y - p.y) * .55f, d = x * x + z * z + y * y; if (d < naj) naj = d; } return Mathf.Sqrt(naj); }
    static float Hz(int x, int y, int z) { unchecked { uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(z * 83492791); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xffffff) / 8388607.5f - 1f; } }
    static float Sz(float x, float y, float z) { int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y), k = Mathf.FloorToInt(z); float u = x - i, v = y - j, w = z - k; u = u * u * (3f - 2f * u); v = v * v * (3f - 2f * v); w = w * w * (3f - 2f * w); float L(float a, float b, float t) => a + (b - a) * t; return L(L(L(Hz(i, j, k), Hz(i + 1, j, k), u), L(Hz(i, j + 1, k), Hz(i + 1, j + 1, k), u), v), L(L(Hz(i, j, k + 1), Hz(i + 1, j, k + 1), u), L(Hz(i, j + 1, k + 1), Hz(i + 1, j + 1, k + 1), u), v), w); }
    // półki i spękania: szum z ostrymi grzbietami, warstwy lekko pochylone jak w prawdziwym łupku
    static Vector3 Prz(Vector3 p)
    {
        var o = Vector3.zero; float a = .52f, f = .24f; for (int i = 0; i < 4; i++) { float px = p.x * f, py = (p.y * 1.55f + p.x * .22f) * f, pz = p.z * f; float r = 1f - 2f * Mathf.Abs(Sz(px + 91.7f, py + 13.1f, pz + 7.3f)); o.x += a * (Sz(px + 3.1f, py + 47.2f, pz + 11.9f) * .7f + r * .45f * (Hz(i, 5, 9) > 0f ? 1f : -1f)); o.y += a * .55f * Sz(px + 71.3f, py + 5.7f, pz + 31.1f); o.z += a * (Sz(px + 17.9f, py + 23.3f, pz + 53.7f) * .7f + r * .45f * (Hz(i, 7, 3) > 0f ? 1f : -1f)); f *= 2.15f; a *= .47f; } return o;
    }
    public static string Zrob(Scene s)
    {
        if (!Drogi()) return "nie ma drogi_punkty.bytes"; int n = 0, dal = 0; long tr0 = 0, tr1 = 0; int nr = 0; var stare = AssetDatabase.FindAssets("skala_b_ t:Mesh", new[] { KA.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath).ToList(); var uzyte = new HashSet<string>();
        foreach (var mf in s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshFilter>(true)).ToList())
        {
            if (!mf.sharedMesh || !mf.name.StartsWith("klif_") || !mf.name.EndsWith("_LOD0")) continue; var mr = mf.GetComponent<MeshRenderer>(); if (!mr) continue; var m = Zrodlo(mf.sharedMesh); if (!m) continue; string sc = AssetDatabase.GetAssetPath(m);
            if (sc.Contains("/skala_b_")) { string wz = m.name.StartsWith("b|") ? m.name.Substring(2) : ""; var o = wz != "" ? AssetDatabase.LoadAssetAtPath<Mesh>(wz) : null; if (!o) { var zr = PrefabUtility.GetCorrespondingObjectFromOriginalSource(mf); o = zr ? zr.sharedMesh : null; } if (!o) continue; m = o; sc = AssetDatabase.GetAssetPath(m); }
            var l2 = mf.transform.localToWorldMatrix; var w2 = mf.transform.worldToLocalMatrix; var v0 = m.vertices; var t0 = m.triangles; var p = new List<Vector3>(v0.Length * 4); var id = new Dictionary<Vector3Int, int>(); var map = new int[v0.Length]; for (int i = 0; i < v0.Length; i++) { var q = (l2.MultiplyPoint3x4(v0[i]) - Poz) / K; var k = new Vector3Int(Mathf.RoundToInt(q.x * 500f), Mathf.RoundToInt(q.y * 500f), Mathf.RoundToInt(q.z * 500f)); if (!id.TryGetValue(k, out int j)) { id[k] = j = p.Count; p.Add(q); } map[i] = j; }
            var od = p.Select(Od).ToList(); if (od.Min() > 17f) { dal++; continue; } var t = t0.Select(i => map[i]).ToList(); tr0 += t.Count / 3;
            for (int prz = 0; prz < 4; prz++)
            {
                var sr = new Dictionary<long, int>(); int Sr(int a, int b) { long k = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a; if (sr.TryGetValue(k, out int j)) return j; float L = Vector3.Distance(p[a], p[b]), d = (od[a] + od[b]) * .5f, chce = Mathf.Lerp(.55f, 3.2f, Mathf.InverseLerp(9f, 21f, d)); if (L < chce * 1.35f) return sr[k] = -1; var q = (p[a] + p[b]) * .5f; p.Add(q); od.Add(Od(q)); return sr[k] = p.Count - 1; }
                var nt = new List<int>(t.Count * 3); void T(int a, int b, int c) { nt.Add(a); nt.Add(b); nt.Add(c); } bool zm = false;
                for (int i = 0; i < t.Count; i += 3)
                {
                    int a = t[i], b = t[i + 1], c = t[i + 2], ab = Sr(a, b), bc = Sr(b, c), ca = Sr(c, a); int ile = (ab >= 0 ? 1 : 0) + (bc >= 0 ? 1 : 0) + (ca >= 0 ? 1 : 0); if (ile > 0) zm = true;
                    if (ile == 0) T(a, b, c); else if (ile == 3) { T(a, ab, ca); T(ab, b, bc); T(ca, bc, c); T(ab, bc, ca); }
                    else { while (!(ile == 1 ? ab >= 0 : ca < 0)) { int x = a; a = b; b = c; c = x; x = ab; ab = bc; bc = ca; ca = x; } if (ile == 1) { T(a, ab, c); T(ab, b, c); } else { T(ab, b, bc); T(a, ab, bc); T(a, bc, c); } }
                }
                t = nt; if (!zm || t.Count > 210000) break;
            }
            var v1 = new Vector3[p.Count]; for (int i = 0; i < p.Count; i++) { float bl = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.7f, 4.2f, od[i])), dl = 1f - Mathf.InverseLerp(20f, 28f, od[i]); v1[i] = w2.MultiplyPoint3x4(Poz + (p[i] + Prz(p[i]) * (bl * dl)) * K); }
            var nm = new Mesh { name = "b|" + sc, indexFormat = v1.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; nm.vertices = v1; nm.triangles = t.ToArray(); nm.RecalculateNormals(); nm.RecalculateBounds(); nm.uv = new Vector2[v1.Length]; string pa = KA + "skala_b_" + nr++ + ".asset"; AssetDatabase.DeleteAsset(pa); AssetDatabase.CreateAsset(nm, pa); uzyte.Add(pa); mf.sharedMesh = nm; if (mr.sharedMaterials.Length > 1) mr.sharedMaterials = new[] { mr.sharedMaterials.FirstOrDefault(x => x && x.name == "Wyspa_Skala") ?? mr.sharedMaterials[0] }; EditorUtility.SetDirty(mf); n++; tr1 += t.Count / 3;
        }
        foreach (var x in stare) if (!uzyte.Contains(x)) AssetDatabase.DeleteAsset(x); return "skał przy drogach zagęszczonych " + n + ", dalekich bez zmian " + dal + ", trójkątów " + tr0 / 1000 + " → " + tr1 / 1000 + " tys.";
    }

    // ---------------- ŚWIATŁO SCHODÓW (28.12.2026, 21:28): skała wchodziła w bieg schodów, Brax się zacinał i stopni nie było widać ----------------
    // Od nowa 28.12.2026, 22:40 (właściciel: „te skałki trochę lepsze, ale pikseli najebane”): dociskanie starej siatki składało kilka warstw skały w jedno miejsce, stąd kropki, zygzaki i kolce. Teraz stara skała jest przy schodach
    // równo wycięta, a w jej miejsce wchodzi jedna nowa ściana: od stopni łagodnie, dalej stromo, z takimi samymi załamaniami jak reszta klifu. Bryła zderzeń to ta sama siatka. Krok „zwyspa skaly3”, po „skaly2”.
    static Mesh Zrodlo(Mesh m) { if (!m || !m.name.StartsWith("c|")) return m; var c = m.name.Split('|'); return c.Length < 3 ? null : AssetDatabase.LoadAllAssetsAtPath(c[1]).OfType<Mesh>().FirstOrDefault(x => x.name == string.Join("|", c.Skip(2))); }
    const float Gk = .3f, Zas = 8.6f; static Dictionary<long, int> ko1; static List<float> od1, zi1, to1, ts1, d1, ds1; static long Kl(int x, int z) => ((long)x << 32) ^ (uint)z;
    static float Mur(float od, float x, float z) => Mathf.Max(0f, od - 1.5f) * (2.1f + .9f * Sz(x * .55f, od * .3f, z * .55f)) * Mathf.Lerp(1f, 2.4f, Mathf.InverseLerp(4.5f, 7f, od));
    static float Pole(List<float> f, float x, float z, float brak) { x = x / Gk; z = z / Gk; int a = Mathf.FloorToInt(x), b = Mathf.FloorToInt(z); x -= a; z -= b; float V(int i, int j) => ko1.TryGetValue(Kl(i, j), out int k) ? f[k] : brak; return Mathf.Lerp(Mathf.Lerp(V(a, b), V(a + 1, b), x), Mathf.Lerp(V(a, b + 1), V(a + 1, b + 1), x), z); }
    static void Rastr(Mesh m, Matrix4x4 l2, List<float> top)
    {
        var v = m.vertices; var p = new Vector3[v.Length]; for (int i = 0; i < p.Length; i++) p[i] = (l2.MultiplyPoint3x4(v[i]) - Poz) / K; var bl = new bool[p.Length]; for (int i = 0; i < p.Length; i++) bl[i] = ko1.ContainsKey(Kl(Mathf.RoundToInt(p[i].x / Gk), Mathf.RoundToInt(p[i].z / Gk))); for (int q = 0; q < m.subMeshCount; q++) { var t = m.GetTriangles(q); for (int i = 0; i < t.Length; i += 3) { if (!bl[t[i]] && !bl[t[i + 1]] && !bl[t[i + 2]]) continue; Vector3 a = p[t[i]], b = p[t[i + 1]], c = p[t[i + 2]]; float de = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(de) < 1e-6f) continue; int x0 = Mathf.CeilToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) / Gk), x1 = Mathf.FloorToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) / Gk), z0 = Mathf.CeilToInt(Mathf.Min(a.z, Mathf.Min(b.z, c.z)) / Gk), z1 = Mathf.FloorToInt(Mathf.Max(a.z, Mathf.Max(b.z, c.z)) / Gk); for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) { float X = x * Gk, Z = z * Gk, u = ((b.z - c.z) * (X - c.x) + (c.x - b.x) * (Z - c.z)) / de, w = ((c.z - a.z) * (X - c.x) + (a.x - c.x) * (Z - c.z)) / de; if (u < -.001f || w < -.001f || u + w > 1.001f) continue; if (!ko1.TryGetValue(Kl(x, z), out int k)) continue; float y = a.y * u + b.y * w + c.y * (1f - u - w); if (y > top[k]) top[k] = y; } } }
    }
    // odległość (w metrach) do najbliższego wyciętego pola
    static List<float> Odleglosc(Dictionary<int, long> kl, bool[] c, float zas) { var d = Enumerable.Repeat(9f, c.Length).ToList(); int r = Mathf.CeilToInt(zas / Gk); foreach (var q in kl) { if (!c[q.Key]) continue; int x = (int)(q.Value >> 32), z = (int)(q.Value & 0xffffffff); for (int i = -r; i <= r; i++) for (int j = -r; j <= r; j++) if (ko1.TryGetValue(Kl(x + i, z + j), out int k)) { float e = Mathf.Sqrt(i * i + j * j) * Gk; if (e < d[k]) d[k] = e; } } return d; }
    public static string Schody(Scene s)
    {
        string po = R + "Dane/schody_osie.bytes"; if (!File.Exists(po)) return "nie ma schody_osie.bytes"; var te = s.GetRootGameObjects().Select(x => x.GetComponent<Terrain>()).FirstOrDefault(x => x); if (!te) return "nie ma terenu"; float Zie(float x, float z) => (te.SampleHeight(Poz + new Vector3(x, 0f, z) * K) + te.transform.position.y - Poz.y) / K; const float Nic = -999f;
        ko1 = new Dictionary<long, int>(); od1 = new List<float>(); var kl = new Dictionary<int, long>(); int rp = Mathf.CeilToInt(Zas / Gk); using (var b = new BinaryReader(File.OpenRead(po))) { int n = b.ReadInt32(); for (int i = 0; i < n; i++) { float x = b.ReadSingle(); b.ReadSingle(); float z = b.ReadSingle(); b.ReadSingle(); int a = Mathf.RoundToInt(x / Gk), c = Mathf.RoundToInt(z / Gk); for (int j = -rp; j <= rp; j++) for (int k = -rp; k <= rp; k++) { float e = Mathf.Sqrt((x - (a + j) * Gk) * (x - (a + j) * Gk) + (z - (c + k) * Gk) * (z - (c + k) * Gk)); if (e > Zas) continue; long q = Kl(a + j, c + k); if (ko1.TryGetValue(q, out int u)) { if (e < od1[u]) od1[u] = e; } else { ko1[q] = od1.Count; kl[od1.Count] = q; od1.Add(e); } } } }
        int M = od1.Count; to1 = Enumerable.Repeat(Nic, M).ToList(); ts1 = Enumerable.Repeat(Nic, M).ToList(); zi1 = new List<float>(M); for (int i = 0; i < M; i++) { long q = kl[i]; zi1.Add(Zie((int)(q >> 32) * Gk, (int)(q & 0xffffffff) * Gk)); }
        Vector2 Xz(int i) { long q = kl[i]; return new Vector2((int)(q >> 32), (int)(q & 0xffffffff)) * Gk; }
        var wsz = s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Where(t => t.name.StartsWith("klif_") || t.name.StartsWith("skan_klif_") || t.name.StartsWith("KOL_klif_") || t.name.StartsWith("kol_skan_klif_")).ToList();
        foreach (var t in wsz) if (t.name.EndsWith("_LOD0") && t.TryGetComponent(out MeshFilter mf) && mf.sharedMesh) { var z = Zrodlo(mf.sharedMesh); if (!z) continue; bool sk = t.name.StartsWith("skan_"); if (sk) { var o = PrefabUtility.GetCorrespondingObjectFromOriginalSource(mf); if (o && o.sharedMesh && o.sharedMesh.vertexCount == z.vertexCount) z = o.sharedMesh; } Rastr(z, t.localToWorldMatrix, sk ? ts1 : to1); }
        bool[] c1 = new bool[M], c2 = new bool[M]; int wy = 0; for (int i = 0; i < M; i++) { if (od1[i] > 7.2f) continue; var q = Xz(i); float g = zi1[i] + (od1[i] < 1.5f ? -.02f : Mur(od1[i], q.x, q.y)); if (to1[i] > g + .06f) { c1[i] = true; wy++; } if (od1[i] < 6f && ts1[i] > g + (od1[i] < 1.8f ? .02f : .45f)) c2[i] = true; } d1 = Odleglosc(kl, c1, 2.7f); ds1 = Odleglosc(kl, c2, 2.1f);

        // nowa ściana
        foreach (var x in s.GetRootGameObjects().Where(x => x.name == "Wyspa | skarpy schodów").ToList()) Object.DestroyImmediate(x); var kor = new GameObject("Wyspa | skarpy schodów").transform; SceneManager.MoveGameObjectToScene(kor.gameObject, s); var stare = new HashSet<string>(AssetDatabase.FindAssets("skarpa_ t:Mesh", new[] { KA.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath).Concat(AssetDatabase.FindAssets("ciecie_ t:Mesh", new[] { KA.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath))); var mat = AssetDatabase.FindAssets("Wyspa_Skala t:Material", new[] { R.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Material>).FirstOrDefault(x => x && x.name == "Wyspa_Skala"); if (!mat) return "nie ma materiału Wyspa_Skala";
        var wys = new float[M]; for (int i = 0; i < M; i++) { var q = Xz(i); wys[i] = d1[i] > 2.4f ? Nic : od1[i] < 1.5f ? zi1[i] - .35f : to1[i] < Nic + 1f ? zi1[i] - .35f : Mathf.Min(to1[i], zi1[i] + Mur(od1[i], q.x, q.y)); }
        for (int prz = 0; prz < 2; prz++) { var w2 = (float[])wys.Clone(); for (int i = 0; i < M; i++) { if (wys[i] < Nic + 1f || d1[i] > .7f) continue; long q = kl[i]; int x = (int)(q >> 32), z = (int)(q & 0xffffffff); float su = 0f; int n = 0; for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) if (ko1.TryGetValue(Kl(x + a, z + b), out int k) && wys[k] > Nic + 1f) { su += wys[k]; n++; } if (n == 9) w2[i] = Mathf.Lerp(wys[i], su / 9f, .6f); } wys = w2; }
        var poz = new Vector3[M]; for (int i = 0; i < M; i++) { if (wys[i] < Nic + 1f) continue; var q = Xz(i); var p = new Vector3(q.x, wys[i], q.y); long kk = kl[i]; int x = (int)(kk >> 32), z = (int)(kk & 0xffffffff); float Wz(int a, int b) => ko1.TryGetValue(Kl(x + a, z + b), out int k) && wys[k] > Nic + 1f ? wys[k] : wys[i]; var nn = new Vector3(Wz(-1, 0) - Wz(1, 0), 2f * Gk, Wz(0, -1) - Wz(0, 1)).normalized; float br = Mathf.InverseLerp(.75f, 2.2f, d1[i]); p += Prz(p) * (.85f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.75f, 3.8f, od1[i])) * (1f - br)); poz[i] = p - nn * (.20f * br); }
        var kaw = new Dictionary<Vector2Int, List<int>>(); for (int i = 0; i < M; i++) { if (wys[i] < Nic + 1f) continue; long q = kl[i]; int x = (int)(q >> 32), z = (int)(q & 0xffffffff); if (!ko1.TryGetValue(Kl(x + 1, z), out int b) || !ko1.TryGetValue(Kl(x, z + 1), out int c) || !ko1.TryGetValue(Kl(x + 1, z + 1), out int d) || wys[b] < Nic + 1f || wys[c] < Nic + 1f || wys[d] < Nic + 1f) continue; if (wys[i] < zi1[i] - .3f && wys[b] < zi1[b] - .3f && wys[c] < zi1[c] - .3f && wys[d] < zi1[d] - .3f) continue; var kw = new Vector2Int(Mathf.FloorToInt(x * Gk / 26f), Mathf.FloorToInt(z * Gk / 26f)); if (!kaw.TryGetValue(kw, out var l)) kaw[kw] = l = new List<int>(); if (Mathf.Abs(wys[i] - wys[d]) <= Mathf.Abs(wys[b] - wys[c])) l.AddRange(new[] { i, c, d, i, d, b }); else l.AddRange(new[] { i, c, b, b, c, d }); }
        // normalne liczone raz dla całości, więc kawałki stykają się bez szwu
        var no = new Vector3[M]; foreach (var l in kaw.Values) for (int i = 0; i < l.Count; i += 3) { var n = Vector3.Cross(poz[l[i + 1]] - poz[l[i]], poz[l[i + 2]] - poz[l[i]]); no[l[i]] += n; no[l[i + 1]] += n; no[l[i + 2]] += n; }
        int nr = 0; long tr = 0; foreach (var q in kaw) { var na = new Dictionary<int, int>(); var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new int[q.Value.Count]; for (int i = 0; i < t.Length; i++) { int a = q.Value[i]; if (!na.TryGetValue(a, out int b)) { na[a] = b = v.Count; v.Add(poz[a] * K); n.Add(no[a].sqrMagnitude > 1e-12f ? no[a].normalized : Vector3.up); } t[i] = b; } var m = new Mesh { name = "skarpa_" + nr, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.uv = new Vector2[v.Count]; m.RecalculateBounds(); string pa = KA + "skarpa_" + nr++ + ".asset"; AssetDatabase.DeleteAsset(pa); AssetDatabase.CreateAsset(m, pa); stare.Remove(pa); var g = new GameObject("skarpa " + (nr - 1)); g.transform.SetParent(kor, false); g.transform.position = Poz; g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.On; g.AddComponent<MeshCollider>().sharedMesh = m; tr += t.Length / 3; }

        // stara skała: równe cięcie wzdłuż brzegu nowej ściany
        int wid = 0, bry = 0, nc = 0; foreach (var t in wsz)
        {
            string n = t.name; bool sk = n.StartsWith("skan_") || n.StartsWith("kol_skan_"); Mesh Rob(Mesh m, Mesh or, bool br) { var w = Tnij(m, sk && or && or != m && or.vertexCount == m.vertexCount ? or : null, t.localToWorldMatrix, t.worldToLocalMatrix, br, sk); if (!w) return null; string pa = KA + "ciecie_" + nc++ + ".asset"; AssetDatabase.DeleteAsset(pa); AssetDatabase.CreateAsset(w, pa); stare.Remove(pa); return w; }
            if (!n.StartsWith("KOL_") && !n.StartsWith("kol_") && t.TryGetComponent(out MeshFilter mf) && mf.sharedMesh) { var z = Zrodlo(mf.sharedMesh); if (!z) continue; var o = PrefabUtility.GetCorrespondingObjectFromOriginalSource(mf); var w = Rob(z, o ? o.sharedMesh : null, false); if (w) { mf.sharedMesh = w; wid++; EditorUtility.SetDirty(mf); } else if (mf.sharedMesh != z) { mf.sharedMesh = z; EditorUtility.SetDirty(mf); } }
            if (t.TryGetComponent(out MeshCollider mc) && mc.sharedMesh) { var z = Zrodlo(mc.sharedMesh); if (!z) continue; var o = PrefabUtility.GetCorrespondingObjectFromOriginalSource(mc); var w = Rob(z, o ? o.sharedMesh : null, true); if (w) { mc.sharedMesh = w; bry++; EditorUtility.SetDirty(mc); } else if (mc.sharedMesh != z) { mc.sharedMesh = z; EditorUtility.SetDirty(mc); } }
        }
        foreach (var x in stare) AssetDatabase.DeleteAsset(x); ko1 = null; return "ściana przy schodach od nowa: kawałków " + nr + ", trójkątów " + tr / 1000 + " tys., pól wyciętych " + wy + " z " + M + ", starych skał przyciętych " + wid + ", brył " + bry;
    }
    static Mesh Tnij(Mesh m, Mesh or, Matrix4x4 l2, Matrix4x4 w2, bool bryla, bool skan)
    {
        var bw = new Bounds((l2.MultiplyPoint3x4(m.bounds.center) - Poz) / K, m.bounds.size * l2.lossyScale.x / K * 1.8f); var v0 = or ? or.vertices : m.vertices; if (v0.Length == 0) return null; var p = new List<Vector3>(v0.Length); foreach (var q in v0) p.Add((l2.MultiplyPoint3x4(q) - Poz) / K); float[] ru = null; if (or) { var vm = m.vertices; ru = new float[v0.Length]; bool ja = false; for (int i = 0; i < ru.Length; i++) { ru[i] = l2.MultiplyVector(v0[i] - vm[i]).magnitude / K; ja |= ru[i] > .3f; } if (!ja) ru = null; }
        // ujemne pole = wycięte
        float Fu(Vector3 q) { float a = Pole(d1, q.x, q.z, 9f) - (skan ? 1.15f : 1.05f); if (skan) a = Mathf.Min(a, Pole(ds1, q.x, q.z, 9f) - .45f + .28f * Sz(q.x * 1.3f, q.y * 1.3f, q.z * 1.3f)); return a; }
        var f = new List<float>(p.Count); bool jest = false; for (int i = 0; i < p.Count; i++) { float a = Fu(p[i]); if (ru != null) a = Mathf.Min(a, (.30f - ru[i]) * 1.6f); f.Add(a); jest |= a < 2f; } if (!jest) return null;
        List<T> L<T>(T[] a) => !bryla && a.Length == v0.Length ? a.ToList() : null; var zr = or ? or : m; var uv = L(zr.uv); var no = L(zr.normals); var ko = L(zr.colors); int sm = zr.subMeshCount; var tt = Enumerable.Range(0, sm).Select(i => zr.GetTriangles(i).ToList()).ToArray(); bool zmi = false; var bylo = new List<float>(f);
        int Pkt(int a, int b, float t, bool kr) { p.Add(Vector3.Lerp(p[a], p[b], t)); f.Add(kr ? 0f : ru != null ? Mathf.Min(Fu(p[p.Count - 1]), Mathf.Lerp(f[a], f[b], t)) : Fu(p[p.Count - 1])); uv?.Add(Vector2.Lerp(uv[a], uv[b], t)); no?.Add(Vector3.Lerp(no[a], no[b], t).normalized); ko?.Add(Color.Lerp(ko[a], ko[b], t)); return p.Count - 1; }
        for (int prz = 0; prz < 4 && p.Count < 220000; prz++)
        {
            var sr = new Dictionary<long, int>(); bool zm = false; int Sr(int a, int b) { long k = a < b ? Kl(a, b) : Kl(b, a); if (sr.TryGetValue(k, out int j)) return j; if ((p[a] - p[b]).sqrMagnitude < .7f * .7f || Mathf.Min(f[a], f[b]) > 1.5f || Mathf.Max(f[a], f[b]) < -1f) return sr[k] = -1; zm = true; return sr[k] = Pkt(a, b, .5f, false); }
            for (int q = 0; q < sm; q++) { var t = tt[q]; var nt = new List<int>(t.Count * 2); void T(int a, int b, int c) { nt.Add(a); nt.Add(b); nt.Add(c); } for (int i = 0; i < t.Count; i += 3) { int a = t[i], b = t[i + 1], c = t[i + 2], ab = Sr(a, b), bc = Sr(b, c), ca = Sr(c, a); int ile = (ab >= 0 ? 1 : 0) + (bc >= 0 ? 1 : 0) + (ca >= 0 ? 1 : 0); if (ile == 0) T(a, b, c); else if (ile == 3) { T(a, ab, ca); T(ab, b, bc); T(ca, bc, c); T(ab, bc, ca); } else { while (!(ile == 1 ? ab >= 0 : ca < 0)) { int x = a; a = b; b = c; c = x; x = ab; ab = bc; bc = ca; ca = x; } if (ile == 1) { T(a, ab, c); T(ab, b, c); } else { T(ab, b, bc); T(a, ab, bc); T(a, bc, c); } } } tt[q] = nt; }
            if (!zm) break;
        }
        var kra = new Dictionary<long, int>(); int Kra(int a, int b) { long k = a < b ? Kl(a, b) : Kl(b, a); if (kra.TryGetValue(k, out int j)) return j; if (a > b) (a, b) = (b, a); return kra[k] = Pkt(a, b, Mathf.Clamp(f[a] / (f[a] - f[b]), .001f, .999f), true); }
        for (int q = 0; q < sm; q++)
        {
            var t = tt[q]; var nt = new List<int>(t.Count); for (int i = 0; i < t.Count; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2]; int uj = (f[a] < 0f ? 1 : 0) + (f[b] < 0f ? 1 : 0) + (f[c] < 0f ? 1 : 0); if (uj == 0) { nt.Add(a); nt.Add(b); nt.Add(c); continue; } zmi = true; if (uj == 3) continue; while (uj == 1 ? !(f[a] < 0f) : f[a] < 0f) { int x = a; a = b; b = c; c = x; }
                int ab = Kra(a, b), ac = Kra(a, c); if (uj == 2) { nt.Add(a); nt.Add(ab); nt.Add(ac); } else { nt.Add(ab); nt.Add(b); nt.Add(c); nt.Add(ab); nt.Add(c); nt.Add(ac); }
            }
            tt[q] = nt;
        }
        if (!zmi) return null;
        // brzeg skanu chowa się w ścianie za nim, więc nie widać ani krawędzi, ani zębów
        if (skan && no != null) for (int i = 0; i < p.Count; i++) if (f[i] >= 0f && f[i] < .8f) p[i] -= no[i] == Vector3.zero ? Vector3.zero : l2.MultiplyVector(no[i]).normalized * (.42f * (1f - f[i] / .8f));
        // same używane punkty
        var na = new int[p.Count]; for (int i = 0; i < na.Length; i++) na[i] = -1; int ile2 = 0; foreach (var t in tt) for (int i = 0; i < t.Count; i++) { if (na[t[i]] < 0) na[t[i]] = ile2++; t[i] = na[t[i]]; } if (ile2 == 0) { ile2 = 3; na[0] = 0; na[1] = 1; na[2] = 2; tt[0].AddRange(new[] { 0, 0, 0 }); }
        T[] U<T>(List<T> l) { var w = new T[ile2]; for (int i = 0; i < na.Length; i++) if (na[i] >= 0) w[na[i]] = l[i]; return w; } var nm = new Mesh { name = "c|" + AssetDatabase.GetAssetPath(m) + "|" + m.name, indexFormat = ile2 > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; nm.vertices = U(p).Select(q => w2.MultiplyPoint3x4(Poz + q * K)).ToArray(); nm.subMeshCount = sm; for (int q = 0; q < sm; q++) nm.SetTriangles(tt[q], q); if (uv != null) nm.uv = U(uv); if (ko != null) nm.colors = U(ko); if (no != null) nm.normals = U(no); else if (!bryla) nm.RecalculateNormals(); if (!bryla && m.tangents.Length > 0 && uv != null) nm.RecalculateTangents(); nm.RecalculateBounds(); return nm;
    }
}
#endif
