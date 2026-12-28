// SCHODY WYSPY OD NOWA (właściciel 28.12.2026, 20:39: „kpina, śmiechowa te schody są”; 19:59–20:00: zasypane ziemią, Brax stoi po pas): lite kamienne stopnie osadzone w ziemi, słupki z liną po obu stronach, gładkie podejście do chodzenia.
// Przyczyna zapadania: nakładki (droga z koleinami, dno jezior, linia przypływu) zostały na starej wysokości, gdy ziemię pod nimi obniżono. Krok „zwyspa schody”.
#if UNITY_EDITOR && BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class BraxWyspaSchody
{
    const string R = "Assets/WyspaZwierzat/", KA = R + "Przejscia/"; const float K = 1.2944444f, Bok = 1024f; const int N = 4097; static readonly Vector3 Poz = new Vector3(700f, -2.59f, -6500f);
    static string Pilot(string n) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "pilot", n));
    public static string Gotowy => R + "Dane/teren_gotowy.bytes";
    static float H(byte[] r, int x, int z) { x = Mathf.Clamp(x, 0, N - 1); z = Mathf.Clamp(z, 0, N - 1); int i = (z * N + x) * 2; return (r[i] | (r[i + 1] << 8)) / 65535f * 250f - 50f; }
    static float G(byte[] r, float x, float z) { float a = (x + Bok) * 2f, b = (z + Bok) * 2f; int i = Mathf.FloorToInt(a), k = Mathf.FloorToInt(b); float u = a - i, w = b - k; return Mathf.Lerp(Mathf.Lerp(H(r, i, k), H(r, i + 1, k), u), Mathf.Lerp(H(r, i, k + 1), H(r, i + 1, k + 1), u), w); }

    public static string Zrob(Scene s) => Wysokosci(s) + " | " + Nakladki(s) + " | " + Kamienne(s);

    /// <summary>teren policzony i sprawdzony poza Unity: łagodne brzegi przy schodach, pod stopniami 17 cm niżej, nic nie wchodzi do budynków</summary>
    public static string Wysokosci(Scene s)
    {
        if (!File.Exists(Gotowy)) return "nie ma teren_gotowy.bytes"; var r = File.ReadAllBytes(Gotowy); if (r.Length != N * N * 2) return "zły plik terenu"; File.WriteAllBytes(R + "Teren/wysokosc_4097_16bit.raw", r); var te = s.GetRootGameObjects().Select(x => x.GetComponent<Terrain>()).FirstOrDefault(x => x); if (!te) return "nie ma terenu"; var d = te.terrainData; const int Pas = 256;
        for (int z0 = 0; z0 < N; z0 += Pas) { int ile = Mathf.Min(Pas, N - z0); var h = new float[ile, N]; for (int z = 0; z < ile; z++) for (int x = 0; x < N; x++) { int i = ((z0 + z) * N + x) * 2; h[z, x] = (r[i] | (r[i + 1] << 8)) / 65535f; } d.SetHeightsDelayLOD(0, z0, h); } d.SyncHeightmap(); EditorUtility.SetDirty(d); return "teren wczytany";
    }
    /// <summary>droga z koleinami, dno jezior i linia przypływu leżą na ziemi, a nie tam, gdzie była przed zmianami; kamyki dna nie wychodzą na trawę</summary>
    public static string Nakladki(Scene s)
    {
        string fs = Pilot("wysokosc_przed_przejsciami.raw"), fn = R + "Teren/wysokosc_4097_16bit.raw"; if (!File.Exists(fs)) return "nie ma starych wysokości"; var st = File.ReadAllBytes(fs); var no = File.ReadAllBytes(fn); int n = 0, pu = 0, wy = 0, bez = 0; float naj = 0f; if (!AssetDatabase.IsValidFolder(KA.TrimEnd('/'))) AssetDatabase.CreateFolder(R.TrimEnd('/'), "Przejscia");
        var jez = s.GetRootGameObjects().Select(g => g.GetComponentInChildren<BraxWyspaJeziora>(true)).FirstOrDefault(x => x); float Tafla(Vector3 w) { float naj = 14f * 14f, y = 1e9f; if (jez) foreach (var j in jez.jeziora) { if (j.brzeg == null || Mathf.Abs(j.tafla - w.y) > 9f) continue; bool wn = false; for (int i = 0, k = j.brzeg.Length - 1; i < j.brzeg.Length; k = i++) { var a = j.brzeg[i]; var b = j.brzeg[k]; if (a.y > w.z != b.y > w.z && w.x < (b.x - a.x) * (w.z - a.y) / (b.y - a.y) + a.x) wn = !wn; float d = (a.x - w.x) * (a.x - w.x) + (a.y - w.z) * (a.y - w.z); if (d < naj) { naj = d; y = j.tafla; } } if (wn) return j.tafla; } return y; }
        var wz = new Dictionary<string, Mesh>(); foreach (var f in new[] { "drogi_koleiny", "dno_jezior", "linia_przyplywu" }) foreach (var m in AssetDatabase.LoadAllAssetsAtPath(R + "Modele/skaly/" + f + ".glb").OfType<Mesh>()) wz[f + ":" + m.name] = m;
        foreach (var mf in s.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<MeshFilter>(true)).ToList())
        {
            if (!mf.sharedMesh) continue; var zr = PrefabUtility.GetCorrespondingObjectFromOriginalSource(mf); var m0 = zr ? zr.sharedMesh : mf.sharedMesh; string sc = AssetDatabase.GetAssetPath(m0); if (sc.StartsWith(KA + "nakladka_")) { if (!wz.TryGetValue(m0.name, out m0)) { bez++; continue; } sc = AssetDatabase.GetAssetPath(m0); } string pl = Path.GetFileNameWithoutExtension(sc); if (!wz.ContainsKey(pl + ":" + m0.name) || !sc.StartsWith(R + "Modele/skaly/")) continue; bool dno = pl == "dno_jezior";
            var v = m0.vertices; var l2 = mf.transform.localToWorldMatrix; var w2 = mf.transform.worldToLocalMatrix; bool zm = false; var wys = new float[v.Length]; for (int i = 0; i < v.Length; i++) { var p = (l2.MultiplyPoint3x4(v[i]) - Poz) / K; float a = G(st, p.x, p.z), b = G(no, p.x, p.z); wys[i] = b; if (Mathf.Abs(a - b) < .012f) continue; float nad = Mathf.Clamp(p.y - a, .015f, .13f); float y = b + nad; naj = Mathf.Max(naj, Mathf.Abs(p.y - y)); p.y = y; v[i] = w2.MultiplyPoint3x4(Poz + p * K); zm = true; pu++; }
            var nm = Object.Instantiate(m0); nm.name = pl + ":" + m0.name; if (zm) { nm.vertices = v; }
            // droga nie wchodzi na skarpę usypaną pod schody: ślady opon i kałuże zostają na płaskim (zdjęcie 28.12.2026, 21:22)
            if (pl == "drogi_koleiny") for (int k = 0; k < m0.subMeshCount; k++) { var t = m0.GetTriangles(k); var o = new List<int>(t.Length); for (int i = 0; i < t.Length; i += 3) { var a = (l2.MultiplyPoint3x4(v[t[i]]) - Poz) / K; var b = (l2.MultiplyPoint3x4(v[t[i + 1]]) - Poz) / K; var c = (l2.MultiplyPoint3x4(v[t[i + 2]]) - Poz) / K; var q = Vector3.Cross(b - a, c - a); float zmiana = Mathf.Max(G(no, a.x, a.z) - G(st, a.x, a.z), Mathf.Max(G(no, b.x, b.z) - G(st, b.x, b.z), G(no, c.x, c.z) - G(st, c.x, c.z))); if (q.sqrMagnitude > 1e-12f && zmiana > .12f && Mathf.Abs(q.normalized.y) < .90f) { wy++; continue; } o.Add(t[i]); o.Add(t[i + 1]); o.Add(t[i + 2]); } if (o.Count != t.Length) { nm.SetTriangles(o, k); zm = true; } }
            if (dno) for (int k = 0; k < m0.subMeshCount; k++) { var t = m0.GetTriangles(k); var o = new List<int>(t.Length); for (int i = 0; i < t.Length; i += 3) { var a = (l2.MultiplyPoint3x4(v[t[i]]) - Poz) / K; var b = (l2.MultiplyPoint3x4(v[t[i + 1]]) - Poz) / K; var c = (l2.MultiplyPoint3x4(v[t[i + 2]]) - Poz) / K; var q = Vector3.Cross(b - a, c - a); if (q.sqrMagnitude > 1e-12f && Mathf.Abs(q.normalized.y) < .80f || (a.y + b.y + c.y) / 3f > (Tafla(Poz + a * K) - Poz.y) / K + .07f) { wy++; continue; } o.Add(t[i]); o.Add(t[i + 1]); o.Add(t[i + 2]); } if (o.Count != t.Length) { nm.SetTriangles(o, k); zm = true; } }
            if (!zm) { Object.DestroyImmediate(nm); if (AssetDatabase.GetAssetPath(mf.sharedMesh).StartsWith(KA)) mf.sharedMesh = m0; continue; } nm.RecalculateNormals(); nm.RecalculateBounds(); string pa = KA + "nakladka_" + pl + "_" + string.Concat(mf.name.Where(q => char.IsLetterOrDigit(q) || q == '_')) + "_" + mf.transform.GetSiblingIndex() + ".asset"; AssetDatabase.DeleteAsset(pa); AssetDatabase.CreateAsset(nm, pa); mf.sharedMesh = nm; EditorUtility.SetDirty(mf); n++;
        }
        return "nakładek ułożonych " + n + ", punktów " + pu + ", najdalej " + naj.ToString("F2") + " m, stromych trójkątów zdjętych " + wy + (bez > 0 ? ", bez wzoru " + bez : "");
    }
    static string Kamienne(Scene s)
    {
        var glb = Directory.GetFiles(R + "Modele/skaly", "schody_kamienne_*.glb").Select(x => x.Replace('\\', '/')).OrderBy(x => x).ToArray(); if (glb.Length == 0) return "nie ma schody_kamienne";
        // materiały: ta sama skała co klify, tylko drobniejszy kafel; słupki i lina jak przy innych poręczach
        var sk = AssetDatabase.FindAssets("Wyspa_Skala t:Material").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Material>).FirstOrDefault(m => m && m.name == "Wyspa_Skala"); if (!sk) return "nie ma materiału Wyspa_Skala";
        string pk = KA + "schody_kamien.mat"; var ka = AssetDatabase.LoadAssetAtPath<Material>(pk); if (!ka) { ka = new Material(sk); AssetDatabase.CreateAsset(ka, pk); } ka.shader = sk.shader; ka.CopyPropertiesFromMaterial(sk); ka.SetFloat("_Kafel", 3.1f * K); ka.SetFloat("_Mech", .30f); ka.SetFloat("_Relief", 1.5f); ka.SetColor("_Color", new Color(.86f, .84f, .80f)); EditorUtility.SetDirty(ka);
        var li = AssetDatabase.LoadAssetAtPath<Material>(KA + "lina_konopna.mat"); var dr = BraxWyspaWyglad.Budowlany(R + "Modele/budowle/4_dzungla_i_gory.glb", "bal") ?? BraxWyspaWyglad.Budowlany(R + "Modele/budowle/1_przystan.glb", "bal"); var sz = BraxWyspaWyglad.Budowlany(R + "Modele/budowle/9_skoki_i_nowe_miejsca.glb", "drewno_szare") ?? dr; if (!li || !dr) return "nie ma materiału " + (li ? "drewna" : "liny");
        // stare schody, ich poręcze, liny i bryły znikają
        int st = 0; foreach (var g in s.GetRootGameObjects()) foreach (var t in g.GetComponentsInChildren<Transform>(true)) { if (!t || !t.gameObject.activeSelf) continue; string n = t.name.ToLowerInvariant(); bool lin = n.StartsWith("liny ") || n.StartsWith("poręcz ") || n.StartsWith("porecz "); if (n.StartsWith("schody_szlak_") || n.StartsWith("stopnie_") || n.StartsWith("kol_schody_szlak_") || n.StartsWith("kol_stopnie_") || lin && (n.Contains("schody_szlak_") || n.Contains("stopnie_"))) { t.gameObject.SetActive(false); EditorUtility.SetDirty(t.gameObject); st++; } }
        foreach (var x in s.GetRootGameObjects().Where(x => x.name == "Wyspa | kamienne schody").ToList()) Object.DestroyImmediate(x); var kor = new GameObject("Wyspa | kamienne schody").transform; SceneManager.MoveGameObjectToScene(kor.gameObject, s); kor.position = Poz; kor.localScale = Vector3.one * K; int cz = 0, ko = 0; long tr = 0;
        foreach (var gp in glb)
        {
            var z = AssetDatabase.LoadAssetAtPath<GameObject>(gp); if (!z) return "nie wczytał się " + gp; var el = new Dictionary<string, Transform>(); foreach (var mf in z.GetComponentsInChildren<MeshFilter>(true)) { var u = mf.transform; el[u.name] = u; }
            // siatka z kilkoma materiałami może mieć kilka obiektów pod jednym węzłem: bierze się cały węzeł
            Transform Wezel(string n) => z.GetComponentsInChildren<Transform>(true).FirstOrDefault(q => q.name == n);
            GameObject Daj(string n) { var w = Wezel(n); if (!w) return null; var o = Object.Instantiate(w.gameObject, kor, false); o.name = n; o.transform.localPosition = z.transform.InverseTransformPoint(w.position); o.transform.localRotation = Quaternion.Inverse(z.transform.rotation) * w.rotation; o.transform.localScale = Vector3.one; foreach (var r in o.GetComponentsInChildren<MeshRenderer>(true)) { r.sharedMaterials = r.sharedMaterials.Select(m => m && m.name.Contains("szare") ? sz : m && m.name.Contains("lina") ? li : m && m.name.Contains("drewno") ? dr : ka).ToArray(); r.shadowCastingMode = ShadowCastingMode.On; tr += r.GetComponent<MeshFilter>().sharedMesh.triangles.LongLength / 3; } return o; }
            foreach (var n in z.GetComponentsInChildren<Transform>(true).Select(q => q.name).Where(q => q.StartsWith("ks_") && q.EndsWith("_LOD0")).Distinct().ToList())
            {
                var a = Daj(n); var b = Daj(n.Replace("_LOD0", "_LOD1")); if (!a || !b) continue; var o = new GameObject(n.Replace("_LOD0", "")).transform; o.SetParent(kor, false); o.localPosition = a.transform.localPosition; a.transform.SetParent(o, true); b.transform.SetParent(o, true); foreach (var x in o.GetComponentsInChildren<Transform>()) x.gameObject.isStatic = false; var ra = a.GetComponentsInChildren<Renderer>(); var rb = b.GetComponentsInChildren<Renderer>();
                var lg = o.gameObject.AddComponent<LODGroup>(); lg.SetLODs(new[] { new LOD(.5f, ra), new LOD(.01f, rb) }); lg.RecalculateBounds(); float wi = lg.size * K; float Pr(float d) => Mathf.Clamp(wi / ((wi * .35f + d) * 1.1547f), .003f, .97f); float p0 = Pr(20f * K); lg.SetLODs(new[] { new LOD(p0, ra), new LOD(Mathf.Min(p0 - .01f, Pr(230f)), rb) }); cz++;
            }
            foreach (var n in z.GetComponentsInChildren<Transform>(true).Select(q => q.name).Where(q => q.StartsWith("KOL_kamienne_")).Distinct().ToList()) { var o = Daj(n); if (!o) continue; foreach (var mf in o.GetComponentsInChildren<MeshFilter>()) { var c = mf.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = mf.sharedMesh; Object.DestroyImmediate(mf.GetComponent<MeshRenderer>()); ko++; } }
        }
        return "kamienne schody: odcinków " + cz + ", brył do chodzenia " + ko + ", trójkątów " + tr / 1000 + " tys., starych części schowanych " + st;
    }
}
#endif
