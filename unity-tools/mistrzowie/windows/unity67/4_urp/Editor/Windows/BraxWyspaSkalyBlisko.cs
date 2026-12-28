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
            if (!mf.sharedMesh || !mf.name.StartsWith("klif_") || !mf.name.EndsWith("_LOD0")) continue; var mr = mf.GetComponent<MeshRenderer>(); if (!mr) continue; var m = mf.sharedMesh; string sc = AssetDatabase.GetAssetPath(m);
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
}
#endif
