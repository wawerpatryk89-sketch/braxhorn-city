#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// SAMOLOT BRAXHORN Z BANEREM „Monika Kocham Cię” (modele właściciela, 22.12.2026). Prywatne zdjęcie: tylko w zaszyfrowanej paczce.
// Przelot, lina i zbliżenie kamery: BraxSamolot. Tu: materiały, ustawienie, pułap ponad najwyższym budynkiem.
public static class BraxWindowsSamolot
{
    public const string Folder = "Assets/Windows/Modele/Samolot/", Nazwa = "MIASTO MISTRZÓW | SAMOLOT Z BANEREM";
    static float K => BraxClaudeOsiedle.K;

    static T Plik<T>(string f) where T : UnityEngine.Object { var a = AssetDatabase.LoadAssetAtPath<T>(Folder + f); return a ? a : throw new FileNotFoundException("Samolot: brak " + Folder + f); }
    static Shader Cieniowanie(string n) { var s = Resources.Load<Shader>("SamolotMM/" + n); return s && !ShaderUtil.ShaderHasError(s) ? s : throw new InvalidOperationException("Samolot: błąd materiału " + n); }

    static Texture2D Obraz(string f)
    {
        var t = AssetImporter.GetAtPath(Folder + f) as TextureImporter; if (!t) throw new FileNotFoundException("Samolot: brak " + f);
        t.textureType = TextureImporterType.Default; t.sRGBTexture = true; t.mipmapEnabled = true; t.streamingMipmaps = false; t.anisoLevel = 16; t.filterMode = FilterMode.Trilinear; t.npotScale = TextureImporterNPOTScale.None; t.isReadable = false;
        t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = 4096, format = TextureImporterFormat.BC7, compressionQuality = 100 });
        EditorUtility.SetDirty(t); t.SaveAndReimport(); return Plik<Texture2D>(f);
    }

    // nazwa z modelu → barwa (liniowa, jak w pliku), metal, gładkość, świecenie
    static readonly (string nazwa, float r, float g, float b, float metal, float gladki, float swieci)[] Mat =
    {
        ("BRAXHORN custom livery", 1f, 1f, 1f, .41f, .72f, 0f), ("Polished titanium", .655f, .706f, .757f, .84f, .76f, 0f), ("Recess and seals", .031f, .047f, .067f, .15f, .45f, 0f),
        ("Smoked blue laminated glass", .02f, .035f, .05f, .3f, .94f, 0f), ("Cockpit dark smoked glass - flight", .02f, .035f, .05f, .3f, .94f, 0f), ("Obsidian composite paint", .125f, .145f, .18f, .48f, .71f, 0f),
        ("Brushed engine alloy", .357f, .4f, .447f, .75f, .62f, 0f), ("Champagne anodized alloy", .776f, .592f, .294f, .78f, .73f, 0f), ("Charcoal composite", .067f, .078f, .098f, .25f, .53f, 0f),
        ("Port navigation light", .95f, .015f, .02f, 0f, .7f, 6f), ("Starboard navigation light", .015f, .9f, .24f, 0f, .7f, 6f), ("Warm LED diffuser", .9f, .7f, .44f, 0f, .7f, 6f),
    };

    static Dictionary<string, Material> Materialy()
    {
        string kat = Folder + "Materialy/"; Directory.CreateDirectory(kat); AssetDatabase.Refresh(); var d = new Dictionary<string, Material>(); var st = Shader.Find("Standard"); if (!st) throw new InvalidOperationException("Samolot: brak shadera Standard");
        foreach (var o in Mat)
        {
            var c = new Color(o.r, o.g, o.b); var m = new Material(st) { color = c.gamma }; m.SetFloat("_Metallic", o.metal); m.SetFloat("_Glossiness", o.gladki);
            if (o.nazwa == "BRAXHORN custom livery") m.mainTexture = Obraz("_tekstury_glb_m/Samolot/Samolot_00.png");
            if (o.swieci > 0f) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; m.SetColor("_EmissionColor", c * o.swieci); }
            Zapisz(d, m, o.nazwa, kat);
        }
        var bs = Cieniowanie("Baner"); var druk = new Material(bs) { mainTexture = Obraz("_tekstury_glb_m/Baner/Baner_00.png") }; Zapisz(d, druk, "Fabric - Monika and Patryk print", kat);
        Zapisz(d, new Material(bs) { color = new Color(.89f, .86f, .81f).gamma }, "Hem - warm white", kat);
        var li = new Material(st) { color = new Color(.42f, .45f, .48f).gamma }; li.SetFloat("_Metallic", .7f); li.SetFloat("_Glossiness", .52f); Zapisz(d, li, "Leading batten - aluminium", kat);
        var tl = new Material(Cieniowanie("Lina")); Zapisz(d, tl, "Tow line - dark woven fibre", kat); return d;
    }
    static void Zapisz(Dictionary<string, Material> d, Material m, string n, string kat) { m.name = n; AssetDatabase.CreateAsset(m, kat + n + ".mat"); d[n] = m; }

    public static void Wstaw(Scene main)
    {
        if (!Directory.Exists(Folder)) { Debug.LogWarning("BRAX_WINDOWS SAMOLOT POMINIĘTY: nie ma paczki"); return; }
        if (main.GetRootGameObjects().Any(g => g.name == Nazwa)) throw new InvalidOperationException("Samolot już jest");
        var ob = main.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BraxChampionsObszary>(true)).FirstOrDefault(); if (!ob || ob.obszary.Length == 0) throw new InvalidOperationException("Samolot: nie ma spisu dzielnic");
        // miasto i najwyższy budynek (góry na horyzoncie i morze to wielkie siatki, pomijane)
        var bud = ob.obszary.Where(o => o != null).Select(o => o.granice).Concat(main.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>(true)).Select(r => r.bounds)).Where(b => b.size.x < 330f && b.size.z < 330f && b.size.y < 700f).ToArray();
        var miasto = ob.obszary.First(o => o != null).granice; foreach (var o in ob.obszary) if (o != null && o.granice.size.x < 900f && o.granice.size.z < 900f) miasto.Encapsulate(o.granice);
        float szczyt = bud.Where(b => miasto.Contains(new Vector3(b.center.x, miasto.center.y, b.center.z))).Max(b => b.max.y), pulap = Mathf.Clamp(szczyt + 45f, 190f, 450f);

        var mat = Materialy(); var root = new GameObject(Nazwa); SceneManager.MoveGameObjectToScene(root, main); root.transform.position = new Vector3(miasto.center.x, pulap, miasto.center.z);
        var jet = new GameObject("Samolot").transform; jet.SetParent(root.transform, false); jet.localScale = Vector3.one * K; Model("Samolot.glb", main, jet, Quaternion.identity, mat, true);
        // w pliku baner ciągnie się wzdłuż X; za samolotem ma się ciągnąć do tyłu
        var ban = new GameObject("Baner").transform; ban.SetParent(root.transform, false); ban.localPosition = Vector3.back * 34f; var bm = Model("Baner.glb", main, ban, Quaternion.Euler(0f, -90f, 0f), mat, true); bm.localScale = Vector3.one * BraxSamolot.Skala;
        foreach (var r in bm.GetComponentsInChildren<MeshRenderer>(true)) if (r.name.StartsWith("TowCable", StringComparison.Ordinal) || r.name.StartsWith("Bridle", StringComparison.Ordinal)) r.enabled = false;      // cienkie linki z modelu zastępuje gruba lina

        // sprawdzenie ustawienia: dziób do przodu, tył banera z tyłu, nic po drodze się nie obróciło
        Bounds Obrys(Transform t) { var rs = t.GetComponentsInChildren<MeshRenderer>(true); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }
        Bounds js = Obrys(jet), bs = Obrys(ban); Vector3 jp = jet.position, bp = ban.position;
        if (Mathf.Abs(js.size.z - 25.8f * K) > 1.5f || Mathf.Abs(js.size.x - 27.3f * K) > 1.5f || js.max.y - jp.y < 6f) throw new InvalidDataException("Samolot źle ustawiony " + js.size);
        if (bs.min.z - bp.z > -33f || bs.max.z - bp.z > 2f || bs.size.x > 3f || bs.size.y < 8f || bs.size.y > 11f) throw new InvalidDataException("Baner źle ustawiony " + bs.size + " " + (bs.min.z - bp.z));

        var s = root.AddComponent<BraxSamolot>(); s.samolot = jet; s.baner = ban; s.miasto = miasto; s.pulap = pulap; s.zaczep = new Vector3(0f, .66f, -12.95f);
        var cz = jet.GetComponentsInChildren<Transform>(true); s.wentylatorL = cz.First(t => t.name == "Wentylator_L"); s.wentylatorP = cz.First(t => t.name == "Wentylator_P");
        LineRenderer L(string n) { var l = new GameObject(n).AddComponent<LineRenderer>(); l.transform.SetParent(root.transform, false); l.sharedMaterial = mat["Tow line - dark woven fibre"]; l.useWorldSpace = true; l.numCapVertices = 2; l.alignment = LineAlignment.View; l.shadowCastingMode = ShadowCastingMode.Off; l.receiveShadows = false; l.lightProbeUsage = LightProbeUsage.Off; return l; }
        s.hol = L("Lina"); s.uzdaG = L("Linka górna"); s.uzdaD = L("Linka dolna");
        Debug.Log("BRAX_WINDOWS samolot z banerem: najwyższy budynek " + szczyt.ToString("F0") + ", pułap " + pulap.ToString("F0") + ", miasto " + miasto.size);
    }

    static Transform Model(string f, Scene main, Transform rodzic, Quaternion q, Dictionary<string, Material> mat, bool cien)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(Plik<GameObject>(f), main); g.transform.SetParent(rodzic, false); g.transform.localRotation = q;
        foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true))
        {
            r.sharedMaterials = r.sharedMaterials.Select(m => mat.TryGetValue(m ? m.name : "", out var x) ? x : throw new InvalidDataException("Samolot: nieznany materiał " + (m ? m.name : "brak"))).ToArray();
            r.shadowCastingMode = cien ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Simple; r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
        }
        return g.transform;
    }
}
#endif
