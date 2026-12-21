using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Generowane wyłącznie podczas podziału świata. Skan nie ma skryptów gry, świateł,
// kolizji ani zależności od atlasów wnętrza. Siatka pozostaje w układzie świata.
public static partial class BraxChampionsPodzial
{
    const int LimitSkanu = 96 * 96;
    const float MinimumSkanu = .6f;

    static Material MaterialSkanu(bool szklo = false)
    {
        string path = Folder + (szklo ? "/SkanSzklo.mat" : "/Skan.mat");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m) return m;
        var sh = Shader.Find("Braxhorn/MM127/Skan");
        if (!sh) throw new InvalidOperationException("Brak shadera skanu MM");
        m = new Material(sh);
        if (szklo)
        {
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Mesh ZapiszSkan(string id, List<Vector3> v, List<Vector3> n, List<Color32> c, List<int> t, List<int> szklo = null)
    {
        var m = new Mesh { name = id, indexFormat = v.Count > 65534 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        m.SetVertices(v); m.SetColors(c);
        m.subMeshCount = szklo != null && szklo.Count > 0 ? 2 : 1;
        m.SetTriangles(t, 0, false);
        if (m.subMeshCount > 1) m.SetTriangles(szklo, 1, false);
        if (n != null) m.SetNormals(n); else m.RecalculateNormals();
        m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, Folder + "/" + id + ".asset");
        m.UploadMeshData(true);
        EditorUtility.SetDirty(m);
        return m;
    }

    static MeshRenderer PokazSkan(Transform parent, Mesh mesh)
    {
        var go = new GameObject(mesh.name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = mesh.subMeshCount == 1 ? new[] { MaterialSkanu() } : new[] { MaterialSkanu(), MaterialSkanu(true) };
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.lightProbeUsage = LightProbeUsage.Off;
        mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return mr;
    }

    static GameObject KorzenSkanu(Scene main, string scena, IEnumerable<Mesh> siatki)
    {
        var go = new GameObject("Skan | " + scena);
        SceneManager.MoveGameObjectToScene(go, main);
        try
        {
            var zd = go.AddComponent<BraxChampionsObszarZDaleka>();
            zd.scena = scena;
            zd.renderery = siatki.Select(m => (Renderer)PokazSkan(go.transform, m)).ToArray();
            return go;
        }
        catch { UnityEngine.Object.DestroyImmediate(go); throw; }
    }

    // Osobny budżet wyposażenia. Pierwsza połowa należy do elementów widocznych
    // w pięciu rzutach. Druga zachowuje wyposażenie za ścianami i przeszkleniami.
    static Mesh Skan(string id, List<Zrodlo> zr, List<Kawalek> czesci, Dictionary<Mesh, Dane> cache, int limit)
    {
        if (czesci.Count == 0) return null;
        var wybrane = new List<Kawalek>();
        int zostalo = limit;
        var kandydaci = czesci.OrderByDescending(Priorytet).ToList();
        foreach (var k in kandydaci)
        {
            if (k.piksele == 0 || k.tri.Count > zostalo - limit / 2) continue;
            wybrane.Add(k); zostalo -= k.tri.Count;
        }
        var zajete = new HashSet<Kawalek>(wybrane);
        foreach (var k in kandydaci.Where(k => !zajete.Contains(k)).OrderBy(k => k.piksele > 0))
        {
            if (k.tri.Count > zostalo) continue;
            wybrane.Add(k); zostalo -= k.tri.Count;
            if (zostalo == 0) break;
        }
        var kubly = Zloz(zr, wybrane, cache, out long tris);
        var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color32>(); var t = new List<int>();
        foreach (var b in kubly.Values)
        {
            // Nie zamieniaj przezroczystej witryny na nieprzezroczystą ścianę.
            if (b.mat.renderQueue >= 3000 || Alfa(b.mat)) continue;
            var kolor = b.mat.HasProperty("_Color") ? b.mat.GetColor("_Color") : Color.white;
            bool vertex = b.kolory != null && (!b.mat.HasProperty("_VertexTint") || b.mat.GetFloat("_VertexTint") > 0f);
            int start = v.Count;
            v.AddRange(b.v); n.AddRange(b.n);
            for (int i = 0; i < b.v.Count; i++) c.Add(vertex ? kolor * b.kolory[i] : kolor);
            foreach (var i in b.i) t.Add(start + i);
        }
        if (t.Count == 0) return null;
        Debug.Log("A1_SKAN " + id + " czesci=" + wybrane.Count + "/" + czesci.Count + " tris=" + t.Count / 3 + "/" + limit);
        return ZapiszSkan("Skan_" + id, v, n, c, t);
    }

    static GameObject SkanWnetrza(Scene main, string scena, List<Transform> wezly, ref long suma, string strefa = null)
    {
        var zr = Zbierz(wezly, new HashSet<Renderer>(), true);
        if (zr.Count == 0) return null;
        var granice = zr[0].r.bounds;
        foreach (var z in zr) granice.Encapsulate(z.r.bounds);
        var obrys = new Obrys(granice);
        var cache = new Dictionary<Mesh, Dane>();
        var czesci = new List<Kawalek>();
        for (int i = 0; i < zr.Count; ++i)
            Kawalki(zr[i], i, Czytaj(zr[i].m, cache), czesci, obrys, true);
        obrys.Policz();
        var m = Skan(strefa ?? scena, zr, czesci, cache, LimitSkanu);
        if (!m) return null;
        suma += Tris(m);
        var go = KorzenSkanu(main, scena, new[] { m });
        var podglad = go.GetComponent<BraxChampionsObszarZDaleka>();
        podglad.strefa = strefa;
        // Wspólna scena budynku ma oddzielny sygnał z konkretnej sali.
        podglad.osobneWnetrze = string.IsNullOrEmpty(strefa);
        return go;
    }

    static void SkanSal(Scene main, string scena, List<Transform> wezly, GameObject budynek, ref long suma)
    {
        // Powłoka i sala mają niezależne momenty włączenia. Odrębny skan
        // m.in. dla trybun areny i pokoi hotelu, pomijanych przy wyborze ścian.
        int nr = 0;
        foreach (var strefa in wezly.SelectMany(w => w.GetComponentsInChildren<BraxWidocznoscWnetrza>(true)).Distinct())
        {
            if (!strefa.enabled || wezly.Contains(strefa.transform) || !strefa.GetComponentInChildren<MeshRenderer>(true)) continue;
            string id = scena + "_sala_" + (++nr);
            try
            {
                var g = SkanWnetrza(main, scena, new List<Transform> { strefa.transform }, ref suma, id);
                if (!g) { BraxBuildQuality.Warn("A1_SKAN brak siatki " + id); continue; }
                g.transform.SetParent(budynek.transform, true);
                strefa.skanMM = id;
                EditorUtility.SetDirty(strefa);
            }
            catch (Exception e) { BraxBuildQuality.Warn("A1_SKAN " + id + " " + e.Message); }
        }
    }

    static Vector3[] Wejscia(Scene main, Plan plan)
    {
        // Zapisujemy wyłącznie pozycje, nigdy odwołania do obiektów innej sceny.
        var punkty = new HashSet<Vector3>();
        foreach (var w in Wezly(main, new Plan { poczatek = plan.poczatek }))
        {
            foreach (var d in w.GetComponentsInChildren<BraxCityDoor>(true)) punkty.Add(d.transform.position);
            foreach (var d in w.GetComponentsInChildren<BraxChampionsD2DrzwiPociagu>(true)) punkty.Add(d.transform.position);
            foreach (var d in w.GetComponentsInChildren<BraxDrzwiAutomatyczne>(true)) punkty.Add(d.transform.position);
        }
        return punkty.ToArray();
    }
}
