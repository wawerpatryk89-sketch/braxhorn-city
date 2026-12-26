// MIGOTANIE W CAŁYM MIEŚCIE (właściciel 25.12 i 26.12, 05:01; punkty 5 i 168). Najczęstsza przyczyna: dwie powierzchnie leżą dokładnie w tym samym miejscu (linie parkingu na asfalcie,
// szyld na ścianie, chodnik na płycie) i karta co klatkę rysuje raz jedną, raz drugą. Narzędzie obchodzi wszystkie sceny miasta, znajduje takie pary co do pół milimetra i podnosi mniejszą o 3 mm.
// Oryginalne modele zostają: zmieniona siatka to osobny plik w Assets/Windows/Poprawki/Migotanie. Kopia każdej zmienianej sceny idzie do BRAXHORN\Kopie.
//   migotanie szukaj          tylko raport (pilot\migotanie.txt)
//   migotanie napraw          raport i poprawka
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class BraxMigotanie
{
    struct Tr { public Vector3 a, b, c; public int w, nr; }                 // w: właściciel (bryła i materiał), nr: numer trójkąta w części siatki
    sealed class Wl { public int scena, id, sub; public string sciezka, mat; public Dictionary<long, int> wyzej; }
    const float Skok = .003f, Tol = .0006f, MinPole = .006f; const string Kat = "Assets/Windows/Poprawki/Migotanie/";
    static readonly string[] Pomin = { "leaves", "lisc", "flora32_blades", "trawa", "grass", "woda", "water", "morze", "chmur", "sky", "skan" };

    static List<string> sceny; static List<Wl> wl; static List<Tr> tr;
    static string Sc(Transform t) { var s = new StringBuilder(); while (t) { s.Insert(0, "/" + t.name + "#" + t.GetSiblingIndex()); t = t.parent; } return s.ToString(); }
    static IEnumerable<MeshRenderer> Bryly(UnityEngine.SceneManagement.Scene s)
    {
        foreach (var g in s.GetRootGameObjects())
        {
            if (g.name.Contains("z daleka") || g.name.StartsWith("Skan |") || g.name.Contains("HORIZON") || g.name.Contains("ŻYCIE MIASTA")) continue; var niskie = new HashSet<Renderer>(); foreach (var l in g.GetComponentsInChildren<LODGroup>(true)) { var ls = l.GetLODs(); for (int i = 1; i < ls.Length; i++) foreach (var r in ls[i].renderers) if (r) niskie.Add(r); if (ls.Length > 0) foreach (var r in ls[0].renderers) niskie.Remove(r); }
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true)) if (r.enabled && !niskie.Contains(r)) { var f = r.GetComponent<MeshFilter>(); if (f && f.sharedMesh) yield return r; }
        }
    }
    static bool Omijany(Material m) { if (!m) return true; string n = (m.name + " " + m.shader.name).ToLowerInvariant(); foreach (var p in Pomin) if (n.Contains(p)) return true; return false; }

    static void Zbierz(UnityEngine.SceneManagement.Scene s, int nrSceny)
    {
        foreach (var r in Bryly(s))
        {
            var m = r.GetComponent<MeshFilter>().sharedMesh; var ms = r.sharedMaterials; using var zr = MeshUtility.AcquireReadOnlyMeshData(m); var d = zr[0]; if (d.vertexCount == 0 || !d.HasVertexAttribute(VertexAttribute.Position)) continue; var v = new NativeArray<Vector3>(d.vertexCount, Allocator.TempJob); NativeArray<int> ix = default;
            try
            {
                d.GetVertices(v); var l = r.transform.localToWorldMatrix; bool odwr = l.determinant < 0f; string sc = null; for (int k = 0; k < d.subMeshCount; k++)
                {
                    if (k >= ms.Length || Omijany(ms[k])) continue; var op = d.GetSubMesh(k); if (op.topology != MeshTopology.Triangles || op.indexCount < 3) continue; ix = new NativeArray<int>(op.indexCount, Allocator.TempJob); d.GetIndices(ix, k, true); int w = -1; for (int i = 0; i + 2 < ix.Length; i += 3)
                    {
                        var a = l.MultiplyPoint3x4(v[ix[i]]); var b = l.MultiplyPoint3x4(v[ix[i + 1]]); var c = l.MultiplyPoint3x4(v[ix[i + 2]]); if (Vector3.Cross(b - a, c - a).sqrMagnitude < 4f * MinPole * MinPole) continue; if (w < 0) { sc ??= Sc(r.transform); w = wl.Count; wl.Add(new Wl { scena = nrSceny, sub = k, sciezka = sc, mat = ms[k].name }); } tr.Add(odwr ? new Tr { a = a, b = c, c = b, w = w, nr = i / 3 } : new Tr { a = a, b = b, c = c, w = w, nr = i / 3 });
                    }
                    ix.Dispose(); ix = default;
                }
            }
            finally { v.Dispose(); if (ix.IsCreated) ix.Dispose(); }
        }
    }
    static long Klucz(in Tr t, float przes) { var n = Vector3.Cross(t.b - t.a, t.c - t.a).normalized; float d = Vector3.Dot(n, (t.a + t.b + t.c) / 3f); long x = Mathf.RoundToInt(n.x * 400f) + 512, y = Mathf.RoundToInt(n.y * 400f) + 512, z = Mathf.RoundToInt(n.z * 400f) + 512, q = (long)Math.Floor(d / (Tol * 2f) + przes) + (1L << 30); return x | y << 10 | z << 20 | q << 30; }
    static bool Zachodza(Vector2[] p, Vector2[] q)
    {
        for (int s = 0; s < 2; s++) { var o = s == 0 ? p : q; for (int i = 0; i < 3; i++) { var e = o[(i + 1) % 3] - o[i]; float l = e.magnitude; if (l < 1e-5f) return false; var n = new Vector2(e.y, -e.x) / l; float a0 = float.MaxValue, a1 = float.MinValue, b0 = float.MaxValue, b1 = float.MinValue; for (int k = 0; k < 3; k++) { float u = Vector2.Dot(n, p[k]), w = Vector2.Dot(n, q[k]); a0 = Mathf.Min(a0, u); a1 = Mathf.Max(a1, u); b0 = Mathf.Min(b0, w); b1 = Mathf.Max(b1, w); } if (a1 < b0 + .004f || b1 < a0 + .004f) return false; } }
        return true;
    }

    public static string Wykonaj(bool napraw)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "najpierw stop"; var zegar = System.Diagnostics.Stopwatch.StartNew(); wl = new List<Wl>(); tr = new List<Tr>(2000000); var glowna = AssetDatabase.FindAssets("Mistrzowie_Explore t:Scene").Select(AssetDatabase.GUIDToAssetPath).First(q => Path.GetFileNameWithoutExtension(q) == "Mistrzowie_Explore"); sceny = new List<string> { glowna }; sceny.AddRange(BraxChampionsPodzial.Sceny().Where(p => p != glowna));
        for (int i = sceny.Count - 1; i >= 0; i--) { var s = EditorSceneManager.OpenScene(sceny[i], OpenSceneMode.Single); Zbierz(s, i); if (i % 10 == 0) { EditorUtility.UnloadUnusedAssetsImmediate(); File.WriteAllText(Path.Combine(BraxWindowsPraca.Katalog, "migotanie_postep.txt"), "scena " + i + ", trójkątów " + tr.Count + ", " + zegar.Elapsed.TotalMinutes.ToString("F1") + " min"); } }
        var pola = new Dictionary<(int, int), float>(); int grup = 0; for (int obieg = 0; obieg < 2; obieg++) grup += Szukaj(obieg * .5f, pola);
        var dz = new StringBuilder(); dz.AppendLine("trójkątów " + tr.Count + ", brył " + wl.Count + ", wspólnych płaszczyzn " + grup + ", par " + pola.Count + ", czas " + zegar.Elapsed.TotalMinutes.ToString("F1") + " min"); foreach (var p in pola.OrderByDescending(p => p.Value).Take(4000)) { Wl a = wl[p.Key.Item1], b = wl[p.Key.Item2]; dz.AppendLine(p.Value.ToString("F2") + " m² | " + Nazwa(a) + "  NA  " + Nazwa(b)); }
        File.WriteAllText(Path.Combine(BraxWindowsPraca.Katalog, "migotanie.txt"), dz.ToString()); string w = "par " + pola.Count + ", trójkątów " + tr.Count; tr = null; GC.Collect(); if (!napraw) { wl = null; return w; }

        int siatek = 0, scen = 0; for (int i = 0; i < sceny.Count; i++) { var tu = wl.Where(q => q.scena == i && q.wyzej != null).GroupBy(q => q.sciezka).ToDictionary(g => g.Key, g => g.ToList()); if (tu.Count == 0) continue; var s = EditorSceneManager.OpenScene(sceny[i], OpenSceneMode.Single); int n; AssetDatabase.StartAssetEditing(); try { n = Popraw(s, tu); } finally { AssetDatabase.StopAssetEditing(); } if (n == 0) continue; siatek += n; scen++; BraxWyspy.Kopia(s); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s); File.WriteAllText(Path.Combine(BraxWindowsPraca.Katalog, "migotanie_postep.txt"), "poprawiona scena " + i + " " + sceny[i] + ", siatek " + siatek); }
        wl = null; return w + ", poprawionych siatek " + siatek + " w scenach " + scen + ", " + zegar.Elapsed.TotalMinutes.ToString("F1") + " min";
    }
    static string Nazwa(Wl a) => Path.GetFileNameWithoutExtension(sceny[a.scena]).Replace("Mistrzowie_", "") + ": " + string.Join("/", a.sciezka.Split('/').Reverse().Take(2).Reverse().Select(x => x.Split('#')[0])) + " [" + a.mat + "]";

    static int Szukaj(float przes, Dictionary<(int, int), float> pola)
    {
        var pierwszy = new Dictionary<long, int>(tr.Count / 2); var wspolne = new Dictionary<long, List<int>>(); for (int i = 0; i < tr.Count; i++) { long k = Klucz(tr[i], przes); if (!pierwszy.TryGetValue(k, out int w)) pierwszy[k] = tr[i].w; else if (w != tr[i].w && w >= 0) { pierwszy[k] = -1; wspolne[k] = new List<int>(); } }
        for (int i = 0; i < tr.Count; i++) { long k = Klucz(tr[i], przes); if (wspolne.TryGetValue(k, out var l)) l.Add(i); } pierwszy = null; var P = new Vector2[3]; var Q = new Vector2[3];
        foreach (var kv in wspolne)
        {
            var l = kv.Value; var n = Vector3.Cross(tr[l[0]].b - tr[l[0]].a, tr[l[0]].c - tr[l[0]].a).normalized; int os = Mathf.Abs(n.x) > .6f ? 0 : Mathf.Abs(n.y) > .6f ? 1 : 2; Vector2 R(Vector3 v) => os == 0 ? new Vector2(v.y, v.z) : os == 1 ? new Vector2(v.x, v.z) : new Vector2(v.x, v.y);
            Vector2 mn = Vector2.one * float.MaxValue, mx = Vector2.one * float.MinValue; var pole = new Dictionary<int, float>(); foreach (int i in l) { var t = tr[i]; foreach (var q in new[] { R(t.a), R(t.b), R(t.c) }) { mn = Vector2.Min(mn, q); mx = Vector2.Max(mx, q); } pole.TryGetValue(t.w, out float p); pole[t.w] = p + Vector3.Cross(t.b - t.a, t.c - t.a).magnitude * .5f; }
            int B = Mathf.Clamp((int)Mathf.Sqrt(l.Count / 2f), 1, 400); var krok = (mx - mn) / B + Vector2.one * 1e-4f; var kr = new Dictionary<int, List<int>>(); foreach (int i in l) { var t = tr[i]; Vector2 a = R(t.a), b = R(t.b), c = R(t.c), lo = Vector2.Min(a, Vector2.Min(b, c)), hi = Vector2.Max(a, Vector2.Max(b, c)); int x0 = (int)((lo.x - mn.x) / krok.x), x1 = (int)((hi.x - mn.x) / krok.x), y0 = (int)((lo.y - mn.y) / krok.y), y1 = (int)((hi.y - mn.y) / krok.y); for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) { if (!kr.TryGetValue(y * 1000 + x, out var z)) kr[y * 1000 + x] = z = new List<int>(); z.Add(i); } }
            var pary = new Dictionary<(int, int), float>(); foreach (var z in kr.Values) { if (z.Count > 6000) continue; for (int i = 0; i < z.Count; i++) { var t = tr[z[i]]; bool jest = false; for (int j = i + 1; j < z.Count; j++) { var u = tr[z[j]]; if (u.w == t.w) continue; var klucz = Mniejszy(pole, t.w, u.w); if (pary.TryGetValue(klucz, out float pp) && pp > 4f) continue; if (!jest) { P[0] = R(t.a); P[1] = R(t.b); P[2] = R(t.c); jest = true; } Q[0] = R(u.a); Q[1] = R(u.b); Q[2] = R(u.c); if (!Zachodza(P, Q)) continue; float po = Mathf.Min(Vector3.Cross(t.b - t.a, t.c - t.a).magnitude, Vector3.Cross(u.b - u.a, u.c - u.a).magnitude) * .5f; pary[klucz] = pp + po; } } }
            if (pary.Count == 0) continue; var pietro = new Dictionary<int, int>(); foreach (var o in pole.OrderByDescending(q => q.Value).ThenBy(q => q.Key)) { int nad = 0; foreach (var p in pary) if (p.Key.Item1 == o.Key) nad = Mathf.Max(nad, 1 + (pietro.TryGetValue(p.Key.Item2, out int pt) ? pt : 0)); pietro[o.Key] = nad; }
            foreach (var p in pary) { pola.TryGetValue(p.Key, out float x); pola[p.Key] = Mathf.Max(x, p.Value); } foreach (int i in l) { var t = tr[i]; int nad = pietro[t.w]; if (nad == 0) continue; var w = wl[t.w]; w.wyzej ??= new Dictionary<long, int>(); w.wyzej.TryGetValue(t.nr, out int st); w.wyzej[t.nr] = Mathf.Max(st, Mathf.Min(nad, 4)); }
        }
        return wspolne.Count;
    }
    // krzywe litery: lico napisu złożone z trójkątów, które zachodzą na siebie (zalane oczka w A, B, R). Obchodzi wszystkie sceny i spisuje, gdzie to jest.
    public static string Litery()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "najpierw stop"; var glowna = AssetDatabase.FindAssets("Mistrzowie_Explore t:Scene").Select(AssetDatabase.GUIDToAssetPath).First(q => Path.GetFileNameWithoutExtension(q) == "Mistrzowie_Explore"); var lista = BraxChampionsPodzial.Sceny().Where(p => p != glowna).ToList(); lista.Add(glowna); var w = new List<(float ile, string opis)>(); var P = new Vector2[3]; var Q = new Vector2[3]; var bylo = new Dictionary<string, int>();
        foreach (var sciezka in lista)
        {
            var sc = EditorSceneManager.OpenScene(sciezka, OpenSceneMode.Single); foreach (var r in Bryly(sc))
            {
                var m = r.GetComponent<MeshFilter>().sharedMesh; var ms = r.sharedMaterials; using var zr = MeshUtility.AcquireReadOnlyMeshData(m); var d = zr[0]; if (d.vertexCount < 30) continue; var v = new NativeArray<Vector3>(d.vertexCount, Allocator.TempJob); try
                {
                    d.GetVertices(v); var l = r.transform.localToWorldMatrix; for (int k = 0; k < d.subMeshCount && k < ms.Length; k++)
                    {
                        if (Omijany(ms[k])) continue; var op = d.GetSubMesh(k); if (op.topology != MeshTopology.Triangles || op.indexCount < 60 || op.indexCount > 400000) continue; string kl = m.GetEntityId() + "/" + k; if (bylo.ContainsKey(kl)) { bylo[kl]++; continue; } bylo[kl] = 1; var ix = new NativeArray<int>(op.indexCount, Allocator.TempJob); try
                        {
                            d.GetIndices(ix, k, true); var pl = new Dictionary<long, List<Tr>>(); for (int i = 0; i + 2 < ix.Length; i += 3) { var t = new Tr { a = l.MultiplyPoint3x4(v[ix[i]]), b = l.MultiplyPoint3x4(v[ix[i + 1]]), c = l.MultiplyPoint3x4(v[ix[i + 2]]), nr = i / 3 }; if (Vector3.Cross(t.b - t.a, t.c - t.a).sqrMagnitude < 4e-8f) continue; long q = Klucz(t, 0f); if (!pl.TryGetValue(q, out var z)) pl[q] = z = new List<Tr>(); z.Add(t); }
                            int zlych = 0, razem = 0; Bounds o = default; foreach (var z in pl.Values)
                            {
                                if (z.Count < 12 || z.Count > 12000) continue; var n = Vector3.Cross(z[0].b - z[0].a, z[0].c - z[0].a).normalized; int os = Mathf.Abs(n.x) > .6f ? 0 : Mathf.Abs(n.y) > .6f ? 1 : 2; Vector2 R(Vector3 x) => os == 0 ? new Vector2(x.y, x.z) : os == 1 ? new Vector2(x.x, x.z) : new Vector2(x.x, x.y); z.Sort((x, y) => Mathf.Min(R(x.a).x, Mathf.Min(R(x.b).x, R(x.c).x)).CompareTo(Mathf.Min(R(y.a).x, Mathf.Min(R(y.b).x, R(y.c).x)))); razem += z.Count; var zle = new bool[z.Count]; long prob = 0;
                                for (int i = 0; i < z.Count && prob < 3000000; i++) { P[0] = R(z[i].a); P[1] = R(z[i].b); P[2] = R(z[i].c); float mx = Mathf.Max(P[0].x, Mathf.Max(P[1].x, P[2].x)); for (int j = i + 1; j < z.Count; j++) { Q[0] = R(z[j].a); Q[1] = R(z[j].b); Q[2] = R(z[j].c); if (Mathf.Min(Q[0].x, Mathf.Min(Q[1].x, Q[2].x)) > mx) break; prob++; if (!Zachodza(P, Q)) continue; zle[i] = zle[j] = true; } }
                                for (int i = 0; i < z.Count; i++) if (zle[i]) { var q = new Bounds(z[i].a, Vector3.zero); q.Encapsulate(z[i].b); q.Encapsulate(z[i].c); if (zlych == 0) o = q; else o.Encapsulate(q); zlych++; }
                            }
                            if (zlych >= 6) w.Add((zlych, Path.GetFileNameWithoutExtension(sciezka).Replace("Mistrzowie_", "") + " | " + BraxWyspy.Sciezka(r.transform) + " | " + ms[k].name + " | złych " + zlych + " z " + razem + " | środek " + o.center.ToString("F2") + " rozmiar " + o.size.ToString("F2") + " | siatka " + kl));
                        }
                        finally { ix.Dispose(); }
                    }
                }
                finally { v.Dispose(); }
            }
            File.WriteAllLines(Path.Combine(BraxWindowsPraca.Katalog, "litery.txt"), w.OrderByDescending(x => x.ile).Select(x => x.opis));
        }
        return "podejrzanych napisów i lic " + w.Count;
    }
    static (int, int) Mniejszy(Dictionary<int, float> pole, int a, int b) { float x = pole[a], y = pole[b]; return x < y || (x == y && a > b) ? (a, b) : (b, a); }

    static int Popraw(UnityEngine.SceneManagement.Scene s, Dictionary<string, List<Wl>> tu)
    {
        Directory.CreateDirectory(Kat); int n = 0; var gotowe = new Dictionary<string, Mesh>(); foreach (var r in Bryly(s).ToList())
        {
            if (!tu.TryGetValue(Sc(r.transform), out var cz)) continue; var f = r.GetComponent<MeshFilter>(); var m = f.sharedMesh; var sk = r.transform.lossyScale; float skala = Mathf.Max(1e-4f, (Mathf.Abs(sk.x) + Mathf.Abs(sk.y) + Mathf.Abs(sk.z)) / 3f); long pod = 17; foreach (var c in cz.OrderBy(c => c.sub)) foreach (var t in c.wyzej.OrderBy(t => t.Key)) pod = pod * 1000003 + c.sub * 31 + t.Key * 7 + t.Value; string id = m.GetEntityId() + "_" + skala.ToString("F3") + "_" + pod; if (gotowe.TryGetValue(id, out var g)) { f.sharedMesh = g; n++; continue; }
            var nowa = Podnies(m, cz, Skok / skala, r.transform.localToWorldMatrix.determinant < 0f); if (!nowa) continue; string plik = Kat + s.name.Replace("Mistrzowie_", "") + "_" + gotowe.Count + ".asset"; plik = AssetDatabase.GenerateUniqueAssetPath(plik); AssetDatabase.CreateAsset(nowa, plik); gotowe[id] = nowa; f.sharedMesh = nowa; n++;
        }
        return n;
    }
    // podnosi wskazane trójkąty wzdłuż ich normalnej; wierzchołki dzielone z innymi trójkątami jadą razem, więc nie robią się szpary
    static Mesh Podnies(Mesh m, List<Wl> cz, float o, bool odwr)
    {
        using var zr = MeshUtility.AcquireReadOnlyMeshData(m); var d = zr[0]; var at = m.GetVertexAttributes(); var pa = at.First(a => a.attribute == VertexAttribute.Position); if (pa.format != VertexAttributeFormat.Float32 || pa.dimension != 3) return null; int st = pa.stream, skok = m.GetVertexBufferStride(st), off = m.GetVertexAttributeOffset(VertexAttribute.Position); var v = new NativeArray<Vector3>(d.vertexCount, Allocator.Temp); d.GetVertices(v); var prz = new Dictionary<int, Vector3>();
        foreach (var c in cz) { if (c.sub >= d.subMeshCount) continue; var ix = new NativeArray<int>(d.GetSubMesh(c.sub).indexCount, Allocator.Temp); d.GetIndices(ix, c.sub, true); foreach (var t in c.wyzej) { int i = (int)t.Key * 3; if (i + 2 >= ix.Length) continue; var nn = Vector3.Cross(v[ix[i + 1]] - v[ix[i]], v[ix[i + 2]] - v[ix[i]]).normalized * (o * t.Value); for (int k = 0; k < 3; k++) { int j = ix[i + k]; if (!prz.TryGetValue(j, out var p)) prz[j] = nn; else if (Vector3.Dot(p, nn) < .9f * nn.sqrMagnitude) prz[j] = p + nn; else if (nn.sqrMagnitude > p.sqrMagnitude) prz[j] = nn; } } ix.Dispose(); }
        if (prz.Count == 0) return null; var cel = Mesh.AllocateWritableMeshData(1); var q = cel[0]; q.SetVertexBufferParams(d.vertexCount, at); for (int k = 0; k < d.vertexBufferCount; k++) q.GetVertexData<byte>(k).CopyFrom(d.GetVertexData<byte>(k)); var by = q.GetVertexData<byte>(st); foreach (var p in prz) by.ReinterpretStore(p.Key * skok + off, v[p.Key] + p.Value);
        var fi = m.indexFormat; if (fi == IndexFormat.UInt16) { var a = d.GetIndexData<ushort>(); q.SetIndexBufferParams(a.Length, fi); q.GetIndexData<ushort>().CopyFrom(a); } else { var a = d.GetIndexData<uint>(); q.SetIndexBufferParams(a.Length, fi); q.GetIndexData<uint>().CopyFrom(a); }
        q.subMeshCount = d.subMeshCount; for (int k = 0; k < d.subMeshCount; k++) q.SetSubMesh(k, d.GetSubMesh(k), MeshUpdateFlags.DontValidateIndices); var n = new Mesh { name = m.name }; Mesh.ApplyAndDisposeWritableMeshData(cel, n); n.RecalculateBounds(); return n;
    }
}
