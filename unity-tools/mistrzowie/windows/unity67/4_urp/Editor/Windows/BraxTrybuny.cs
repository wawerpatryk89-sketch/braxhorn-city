#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// PIECZENIE PUBLICZNOŚCI: bierze gotowe postacie (najpierw widz_01… od wykonawcy, a dopóki ich nie ma, zwykłych mieszkańców miasta), nagrane ruchy z biblioteki i zapisuje pozy do tekstury.
// Postaci w mieście to nie zmienia. Wynik: Assets/Windows/Zycie/Resources/Arena/Trybuny.asset i folder TrybunyDane obok.
public static class BraxTrybuny
{
    const string Kat = "Assets/Windows/Zycie/Resources/Arena", Dane = "Assets/Windows/Zycie/TrybunyDane"; const float Fps = 15f;
    static readonly (string n, bool siedzi, float s)[] Ruchy = { ("Siedzi", true, 5f), ("SiedziMowi", true, 5f), ("SiedziKibic", true, 5f), ("SiedziPije", true, 5f), ("Wiwat", false, 4.5f), ("Klaszcze", false, 3.6f), ("Klaszcze2", false, 3.6f), ("Swietuje", false, 4.5f), ("Macha", false, 3.6f), ("Oglada", false, 5f) };
    [MenuItem("MIASTO MISTRZÓW/Publiczność na trybuny", false, 40)] static void Menu() => Debug.Log("BRAX_TRYBUNY " + Zapiecz(12));

    public static string Zapiecz(int ile)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "najpierw stop"; var z = UnityEngine.Object.FindObjectsByType<BraxZycie>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(); if (!z) return "otwórz Mistrzowie_Explore"; var shader = AssetDatabase.LoadAssetAtPath<Shader>(Kat + "/Widz.shader"); if (!shader || ShaderUtil.ShaderHasError(shader)) return "shader Widz ma błąd"; if (!AssetDatabase.IsValidFolder(Dane)) AssetDatabase.CreateFolder("Assets/Windows/Zycie", "TrybunyDane");
        var wzory = new List<(string n, BraxCialo c)>(); var byly = new HashSet<string>();
        var bez = new HashSet<string> { "bella", "marek", "olek", "filip", "igor", "kacper", "dawid", "mateusz", "zbych", "czeslaw", "lekarz3", "kaptur" }; foreach (var o in z.osoby.Where(q => q && !bez.Contains(q.id) && (q.rola == "mieszkaniec" || q.rola == "impreza" || q.rola == "zadymiarz" || q.id == "salon1" || q.id == "salon2" || q.id == "bankier" || q.id == "dyrektor" || q.id == "kulturysta" || q.id == "fitness" || q.id == "trener" || q.id == "kasjerd" || q.id == "sprzedawczyni" || q.id == "krupierka" || q.id == "szofer" || q.id == "cutman" || q.id == "animatorka" || q.id == "lodziarz" || q.id == "barmanka" || q.id == "krupier") && q.stMiasto >= 0 && q.stMiasto < q.ciala.Length && q.ciala[q.stMiasto] && !q.ciala[q.stMiasto].model.StartsWith("ms_")).OrderBy(q => (q.id.GetHashCode() & 1023))) { var c = o.ciala[o.stMiasto]; if (byly.Add(c.model)) wzory.Add((o.id, c)); }
        // na zmianę kobiety i mężczyźni
        var ko = wzory.Where(q => z.osoby.First(o => o && o.id == q.n).glos.StartsWith("k")).ToList(); var me = wzory.Except(ko).ToList(); var lista = new List<(string n, BraxCialo c)>(); for (int i = 0; lista.Count < ile && (i < ko.Count || i < me.Count); i++) { if (i < me.Count) lista.Add(me[i]); if (i < ko.Count && lista.Count < ile) lista.Add(ko[i]); } if (lista.Count == 0) return "nie ma z kogo zrobić publiczności";
        var wyn = new List<BraxTrybunyDane.Model>(); var op = new System.Text.StringBuilder(); var ps = EditorSceneManager.NewPreviewScene(); try { for (int i = 0; i < lista.Count; i++) { EditorUtility.DisplayProgressBar("Publiczność", lista[i].n, i / (float)lista.Count); try { var m = Jeden(lista[i].n, lista[i].c, shader, ps, z.K, out string s); wyn.Add(m); op.AppendLine(s); } catch (Exception e) { op.AppendLine(lista[i].n + " BŁĄD " + e.Message + " " + e.StackTrace.Split('\n')[0]); } } } finally { EditorUtility.ClearProgressBar(); EditorSceneManager.ClosePreviewScene(ps); }
        string p = Kat + "/Trybuny.asset"; var d = AssetDatabase.LoadAssetAtPath<BraxTrybunyDane>(p); if (!d) { d = ScriptableObject.CreateInstance<BraxTrybunyDane>(); AssetDatabase.CreateAsset(d, p); } d.modele = wyn.ToArray(); EditorUtility.SetDirty(d); AssetDatabase.SaveAssets(); File.WriteAllText(Path.Combine(Application.dataPath, "../../pilot/trybuny.txt"), op.ToString()); return "wzorów " + wyn.Count + " z " + lista.Count + " | " + op.ToString().Replace("\n", " | ").Replace("\r", "");
    }

    sealed class Siatka { public List<Vector3> p = new List<Vector3>(), n = new List<Vector3>(); public List<Vector2> u = new List<Vector2>(); public List<Vector4> k = new List<Vector4>(), w = new List<Vector4>(); public List<List<int>> t = new List<List<int>>(); public int Tr => t.Sum(q => q.Count) / 3; }
    static BraxTrybunyDane.Model Jeden(string n, BraxCialo wz, Shader shader, UnityEngine.SceneManagement.Scene ps, float K, out string opis)
    {
        var kor = new GameObject("widz " + n); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(kor, ps); var skala = wz.transform.lossyScale; var g = UnityEngine.Object.Instantiate(wz.gameObject, kor.transform, false); g.SetActive(true); g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; g.transform.localScale = skala; var c = g.GetComponent<BraxCialo>(); c.dokladnosc = 2;
        // najlżejsza wersja, która jeszcze wygląda jak człowiek
        var wsz = g.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(s => s.sharedMesh).ToList(); int Poz(SkinnedMeshRenderer s) { int i = s.name.IndexOf("_LOD"); return i < 0 || i + 4 >= s.name.Length ? 0 : s.name[i + 4] - '0'; } var grupy = wsz.GroupBy(Poz).OrderByDescending(q => q.Key).ToList(); var wyb = grupy.LastOrDefault(q => q.Sum(s => Trojk(s.sharedMesh)) <= 60000) ?? grupy.First();
        var kosci = new List<(Transform t, Matrix4x4 b)>(); var kl = new Dictionary<Transform, List<int>>(); var mat = new List<Material>(); var si = new Siatka();
        foreach (var s in wyb)
        {
            var me = s.sharedMesh; var bp = me.bindposes; var bo = s.bones; var mapa = new int[bo.Length]; for (int i = 0; i < bo.Length; i++) { mapa[i] = -1; if (!bo[i] || i >= bp.Length) continue; if (!kl.TryGetValue(bo[i], out var jest)) kl[bo[i]] = jest = new List<int>(); foreach (int j in jest) if (Rowne(kosci[j].b, bp[i])) mapa[i] = j; if (mapa[i] < 0) { mapa[i] = kosci.Count; jest.Add(kosci.Count); kosci.Add((bo[i], bp[i])); } }
            int baza = si.p.Count; var pp = me.vertices; var nn = me.normals; var uu = me.uv; var ww = me.boneWeights; if (ww.Length != pp.Length) continue; for (int i = 0; i < pp.Length; i++) { si.p.Add(pp[i]); si.n.Add(i < nn.Length ? nn[i] : Vector3.up); si.u.Add(i < uu.Length ? uu[i] : Vector2.zero); var b = ww[i]; int M(int q) => q < mapa.Length && mapa[q] >= 0 ? mapa[q] : 0; si.k.Add(new Vector4(M(b.boneIndex0), M(b.boneIndex1), M(b.boneIndex2), M(b.boneIndex3))); float suma = b.weight0 + b.weight1 + b.weight2 + b.weight3; if (suma < 1e-4f) suma = 1f; si.w.Add(new Vector4(b.weight0, b.weight1, b.weight2, b.weight3) / suma); }
            for (int k = 0; k < me.subMeshCount; k++) { var ma = k < s.sharedMaterials.Length ? s.sharedMaterials[k] : s.sharedMaterials.LastOrDefault(); if (!ma) continue; int nr = mat.IndexOf(ma); if (nr < 0) { nr = mat.Count; mat.Add(ma); si.t.Add(new List<int>()); } foreach (int i in me.GetTriangles(k)) si.t[nr].Add(i + baza); }
        }
        if (si.p.Count == 0) throw new InvalidDataException("bez siatki ze szkieletem"); int zr = si.Tr; var caly = si; si = Lzej(caly, 15000); var dal = Lzej(caly, 4200);
        // pozy: te same nagrania i ten sam kod, którym ruszają się mieszkańcy
        var ruchy = new List<BraxTrybunyDane.RuchT>(); var kla = new List<Matrix4x4[]>(); Transform bio = c.kosc.Length > 0 ? c.kosc[0] : null; foreach (var (rn, siedzi, sek) in Ruchy)
        {
            var r = BraxRuchy.R(c.model, rn) ?? BraxRuchy.R(rn); if (r == null) continue; c.Graj(rn, 0f, 1f, true, 0f); for (int i = 0; i < 25; i++) c.Krok(1e-4f); c.Graj(rn, 0f, 1f, true, 0f); float dl = r.petla ? Mathf.Min(r.Czas, 9f) : Mathf.Min(r.Czas, sek); int k = Mathf.Clamp(Mathf.RoundToInt(dl * Fps), 8, 135), start = kla.Count; Vector3 sb = Vector3.zero; bool pelna = r.petla && r.Czas <= 9f; for (int i = 0; i < k; i++) { c.Krok(i == 0 ? 1e-5f : dl / k); kla.Add(kosci.Select(q => q.t.localToWorldMatrix * q.b).ToArray()); if (bio) sb += bio.position; }
            // ruch bez pętli: koniec przechodzi w początek przez ostatnie pół sekundy
            if (!pelna) { int zak = Mathf.Min(8, k / 3); for (int i = 0; i < zak; i++) { float u = (i + 1f) / (zak + 1f); var a = kla[start + k - zak + i]; var b = kla[start]; for (int j = 0; j < a.Length; j++) a[j] = Miesz(a[j], b[j], u); } } ruchy.Add(new BraxTrybunyDane.RuchT { nazwa = rn, start = start, klatek = k, fps = k / dl, siedzi = siedzi, biodra = sb / k });
        }
        UnityEngine.Object.DestroyImmediate(kor); if (ruchy.Count == 0) throw new InvalidDataException("bez ruchów"); int kb = kosci.Count, h = kla.Count; if (kb * 3 > 8192) throw new InvalidDataException("za dużo kości " + kb); var tx = new Texture2D(kb * 3, h, TextureFormat.RGBAHalf, false, true) { name = n + " pozy", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; var px = new Color[kb * 3 * h]; for (int y = 0; y < h; y++) for (int i = 0; i < kb; i++) for (int j = 0; j < 3; j++) { var v = kla[y][i].GetRow(j); px[y * kb * 3 + i * 3 + j] = new Color(v.x, v.y, v.z, v.w); } tx.SetPixels(px); tx.Apply(false, false);
        var mo = new BraxTrybunyDane.Model { nazwa = n, ruchy = ruchy.ToArray(), kosci = Zapisz(tx, n + "_pozy.asset"), blisko = Zapisz(Mesh_(si, n + " blisko"), n + "_blisko.asset"), daleko = Zapisz(Mesh_(dal, n + " daleko"), n + "_daleko.asset") }; mo.mat = mat.Select((q, i) => Zapisz(Material_(q, shader, mo.kosci, n + " " + i), n + "_" + i + ".mat")).ToArray(); opis = n + ": z " + zr + " do " + si.Tr + " i " + dal.Tr + " trójkątów, kości " + kb + ", klatek " + h + ", materiałów " + mat.Count + ", ruchów " + ruchy.Count; return mo;
    }
    // lżejsza siatka z generatora Unity (Mesh LOD): zachowuje twarz, dłonie i szwy tekstury; dawne sklejanie w sześciany zostaje tylko jako ratunek
    static Siatka Lzej(Siatka s, int ile)
    {
        if (s.Tr <= ile * 1.15f) return s; var w = new Siatka(); var nowy = new Dictionary<int, int>(); int Daj(int i) { if (nowy.TryGetValue(i, out int j)) return j; j = w.p.Count; nowy[i] = j; w.p.Add(s.p[i]); w.n.Add(s.n[i]); w.u.Add(s.u[i]); w.k.Add(s.k[i]); w.w.Add(s.w[i]); return j; }
        float cz = ile / (float)s.Tr; try
        {
            for (int k = 0; k < s.t.Count; k++)
            {
                w.t.Add(new List<int>()); if (s.t[k].Count < 3) continue; var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(s.p); m.SetNormals(s.n); m.SetUVs(0, s.u); m.SetTriangles(s.t[k], 0, false); m.RecalculateBounds(); MeshLodUtility.GenerateMeshLods(m, 9); int start = (int)m.GetSubMesh(0).indexStart; int[] ind; using (var dane = Mesh.AcquireReadOnlyMeshData(m)) { var b = dane[0].GetIndexData<int>(); ind = b.ToArray(); }
                int cel = Mathf.Max(60, Mathf.RoundToInt(s.t[k].Count * cz)); var pz = m.GetLods(0); MeshLodRange naj = pz[0]; foreach (var q in pz) { if (Mathf.Abs((int)q.indexCount - cel) < Mathf.Abs((int)naj.indexCount - cel)) naj = q; } for (int i = 0; i < naj.indexCount; i++) w.t[k].Add(Daj(ind[start + (int)naj.indexStart + i])); UnityEngine.Object.DestroyImmediate(m);
            }
            return w;
        }
        catch (Exception e) { Debug.LogWarning("BRAX_TRYBUNY generator siatek: " + e.Message); return Uprosc(s, Cel(s, ile)); }
    }
    static int Trojk(Mesh m) { long n = 0; for (int i = 0; i < m.subMeshCount; i++) n += m.GetIndexCount(i); return (int)(n / 3); }
    static bool Rowne(Matrix4x4 a, Matrix4x4 b) { for (int i = 0; i < 16; i++) if (Mathf.Abs(a[i] - b[i]) > 1e-4f * (1f + Mathf.Abs(a[i]))) return false; return true; }
    static Matrix4x4 Miesz(Matrix4x4 a, Matrix4x4 b, float u) { var m = new Matrix4x4(); for (int i = 0; i < 16; i++) m[i] = Mathf.Lerp(a[i], b[i], u); return m; }
    static T Zapisz<T>(T o, string plik) where T : UnityEngine.Object { string p = Dane + "/" + plik; var st = AssetDatabase.LoadAssetAtPath<T>(p); if (st) { EditorUtility.CopySerialized(o, st); st.name = Path.GetFileNameWithoutExtension(plik); EditorUtility.SetDirty(st); UnityEngine.Object.DestroyImmediate(o); return st; } AssetDatabase.CreateAsset(o, p); return o; }
    static Mesh Mesh_(Siatka s, string n) { var m = new Mesh { name = n, indexFormat = s.p.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; m.SetVertices(s.p); m.SetNormals(s.n); m.SetUVs(0, s.u); m.SetUVs(3, s.k); m.SetUVs(7, s.w); m.subMeshCount = s.t.Count; for (int i = 0; i < s.t.Count; i++) m.SetTriangles(s.t[i], i, false); m.bounds = new Bounds(Vector3.up * 1.2f, Vector3.one * 5f); m.UploadMeshData(false); return m; }
    static Material Material_(Material z, Shader sh, Texture2D kosci, string n)
    {
        Texture T(params string[] nn) { foreach (var q in nn) if (z.HasProperty(q) && z.GetTexture(q)) return z.GetTexture(q); return null; } Color C(params string[] nn) { foreach (var q in nn) if (z.HasProperty(q)) return z.GetColor(q); return Color.white; } var m = new Material(sh) { name = n, enableInstancing = true }; var t = T("_BaseMap", "_MainTex", "baseColorTexture", "_Albedo", "_ColorMap"); if (!t) foreach (var q in z.GetTexturePropertyNames()) if (z.GetTexture(q) && !q.ToLowerInvariant().Contains("bump") && !q.ToLowerInvariant().Contains("norm")) { t = z.GetTexture(q); break; } if (t) m.SetTexture("_MainTex", t); var b = T("_BumpMap", "normalTexture", "_NormalMap"); if (b) { m.SetTexture("_BumpMap", b); m.SetFloat("_MaNormalne", 1f); } var k = C("_BaseColor", "_Color", "baseColorFactor"); k.a = 1f; m.SetColor("_Kolor", k); m.SetTexture("_Kosci", kosci);
        bool wl = z.IsKeywordEnabled("_ALPHATEST_ON") || z.renderQueue >= 2450 || z.shader.name.Contains("Wlosy") || z.shader.name.Contains("Włosy"); if (wl) { m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = 2450; m.SetFloat("_Ciecie", .38f); } string nz = (z.name + n).ToLowerInvariant(); m.SetFloat("_Gladkosc", nz.Contains("skor") || nz.Contains("skin") || nz.Contains("twarz") ? .38f : .24f); return m;
    }

    // ---------------- upraszczanie: wierzchołki z jednej kratki stają się jednym; osobno dla każdej wyspy tekstury, więc kolory się nie rozciągają, a pozycja jest wspólna, więc nie ma szpar ----------------
    static float Cel(Siatka s, int ile) { float a = .004f, b = .09f; if (s.Tr <= ile) return 0f; var bo = new Bounds(s.p[0], Vector3.zero); foreach (var q in s.p) bo.Encapsulate(q); float wz = Mathf.Max(bo.size.x, Mathf.Max(bo.size.y, bo.size.z)); for (int i = 0; i < 9; i++) { float c = (a + b) * .5f; if (Uprosc(s, c * wz).Tr > ile) a = c; else b = c; } return b * wz; }
    static Siatka Uprosc(Siatka s, float kr)
    {
        if (kr <= 0f) return s; (int, int, int) Kratka(Vector3 v) => (Mathf.FloorToInt(v.x / kr), Mathf.FloorToInt(v.y / kr), Mathf.FloorToInt(v.z / kr)); var sr = new Dictionary<(int, int, int), (Vector3 s, int n)>(); foreach (var v in s.p) { var k = Kratka(v); sr.TryGetValue(k, out var q); sr[k] = (q.s + v, q.n + 1); }
        var w = new Siatka(); var nowe = new Dictionary<((int, int, int), int, int), int>(); var mapa = new int[s.p.Count]; for (int i = 0; i < mapa.Length; i++) { var k = Kratka(s.p[i]); var kk = (k, Mathf.FloorToInt(s.u[i].x * 14f), Mathf.FloorToInt(s.u[i].y * 14f)); if (!nowe.TryGetValue(kk, out int j)) { j = w.p.Count; nowe[kk] = j; var q = sr[k]; w.p.Add(q.s / q.n); w.n.Add(s.n[i]); w.u.Add(s.u[i]); w.k.Add(s.k[i]); w.w.Add(s.w[i]); } else w.n[j] += s.n[i]; mapa[i] = j; } for (int i = 0; i < w.n.Count; i++) w.n[i] = w.n[i].normalized;
        foreach (var t in s.t) { var l = new List<int>(); var bylo = new HashSet<(int, int, int)>(); for (int i = 0; i + 2 < t.Count; i += 3) { int a = mapa[t[i]], b = mapa[t[i + 1]], c = mapa[t[i + 2]]; if (a == b || b == c || a == c || (w.p[a] - w.p[b]).sqrMagnitude < 1e-12f || (w.p[b] - w.p[c]).sqrMagnitude < 1e-12f || (w.p[a] - w.p[c]).sqrMagnitude < 1e-12f) continue; int mn = Mathf.Min(a, Mathf.Min(b, c)); var kl = mn == a ? (a, b, c) : mn == b ? (b, c, a) : (c, a, b); if (bylo.Add(kl)) { l.Add(a); l.Add(b); l.Add(c); } } w.t.Add(l); } return w;
    }
}
#endif
