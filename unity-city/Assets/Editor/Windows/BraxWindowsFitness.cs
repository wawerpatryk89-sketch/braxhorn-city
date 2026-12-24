#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Braxhorn.FitnessV5;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// CENTRUM FITNESS H4 V5 na działce „SIŁA / RUCH” (90 × 40 m, środek X 1030, Z 380, wejście ku malejącemu Z, posadzka +0,16 m). Wersja V5 zaakceptowana
// przez właściciela 22.12.2026; V3 z kolejki wykonawcy nie jest wstawiana.
public static class BraxWindowsFitness
{
    public const string Folder = "Assets/Windows/Modele/Fitness/", Scena = "Mistrzowie_H4_Fitness", Nazwa = "MIASTO MISTRZÓW | CENTRUM FITNESS H4";
    const float X = 1030f, Z = 380f, Posadzka = .16f;
    static float K => BraxClaudeOsiedle.K;

    static T Plik<T>(string f) where T : UnityEngine.Object
    {
        var a = AssetDatabase.LoadAssetAtPath<T>(Folder + f);
        return a ? a : throw new FileNotFoundException("Siłownia: brak " + Folder + f);
    }

    public static void Wstaw(Scene main)
    {
        if (main.GetRootGameObjects().Any(g => g.name == Nazwa)) throw new InvalidOperationException("Siłownia już stoi");
        // teren w metrach świata: działka, dojście do chodnika i cokoły byków przed wejściem
        Rect R(float x0, float z0, float x1, float z1) => Rect.MinMaxRect(x0 * K, z0 * K, x1 * K, z1 * K);
        var teren = new[] { R(985f, 360f, 1075f, 400f), R(1026.9f, 347f, 1033.1f, 360f), R(1020.9f, 350.4f, 1025.9f, 360f), R(1034.1f, 350.4f, 1039.1f, 360f) };
        BraxWindowsDzialka.Zwolnij(main, teren, "H4");
        BraxWindowsDzialka.Trawa(main, teren);

        var root = new GameObject(Nazwa); SceneManager.MoveGameObjectToScene(root, main);
        root.transform.SetPositionAndRotation(new Vector3(X * K, Posadzka * K, Z * K), Quaternion.Euler(0f, 180f, 0f)); root.transform.localScale = Vector3.one * K;
        var bryla = (GameObject)PrefabUtility.InstantiatePrefab(Plik<GameObject>("Fitness.glb"), main); bryla.name = "Budynek i sprzęt"; bryla.transform.SetParent(root.transform, false);
        var wezel = bryla.GetComponentsInChildren<Transform>(true).First(t => t.Find("Bench_01") && t.Find("CurtainWall"));
        // przód ku malejącemu Z: drzwi wejściowe muszą być bliżej ulicy niż środek działki
        var drzwi = wezel.Find("Door_Entrance_L"); if (!drzwi || drzwi.position.z > (Z - 12f) * K) throw new InvalidOperationException("Siłownia stoi tyłem: drzwi z=" + (drzwi ? (drzwi.position.z / K).ToString("F1") : "brak"));

        var f = root.AddComponent<H4Fitness>(); f.stationsJson = Plik<TextAsset>("H4_Stations.json"); f.collidersJson = Plik<TextAsset>("H4_Colliders.json");
        root.AddComponent<H4Optics>();
        root.AddComponent<BraxFitnessDrzwi>().json = Plik<TextAsset>("H4_Doors.json");
        root.AddComponent<BraxFitnessTrening>().sprzet = f;
        Swiatla(root.transform);

        // wnętrze: bez cieni od każdej hantli (słońca nie ma pod dachem); bryła budynku rzuca cień na plac
        string[] zewn = { "Masonry_", "CurtainWall", "Crown", "Shell", "Bull_Statue", "Bull_Plinths", "Entrance", "Forecourt", "Foliage", "H4_Plinth" };
        int rysowane = 0;
        foreach (var r in bryla.GetComponentsInChildren<MeshRenderer>(true))
        {
            rysowane++; var gora = r.transform; while (gora.parent && gora.parent != wezel) gora = gora.parent;
            bool z = zewn.Any(n => gora.name.StartsWith(n, StringComparison.Ordinal));
            r.shadowCastingMode = z ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (z) GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.ReflectionProbeStatic);
        }

        var ludzie = (GameObject)PrefabUtility.InstantiatePrefab(Plik<GameObject>("Recepcja.glb"), main); ludzie.name = "Recepcja | obsługa"; ludzie.transform.SetParent(root.transform, false);
        var rec = root.AddComponent<BraxFitnessRecepcja>(); var kosci = ludzie.GetComponentsInChildren<Transform>(true);
        rec.aneta = kosci.First(t => t.name == "NPC_Recepcja_Aneta"); rec.kulturysta = kosci.First(t => t.name == "NPC_Recepcja_Kulturysta");
        rec.ruchy = Ruchy(ludzie, Folder + "Recepcja.glb", "Recepcja_", 9);
        foreach (var s in ludzie.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { s.updateWhenOffscreen = false; var b = s.localBounds; b.Expand(b.size.magnitude * .25f); s.localBounds = b; }
        Matowo(ludzie);

        Sprawdz(root.transform, wezel);
        Debug.Log("BRAX_WINDOWS siłownia: rysowanych siatek " + rysowane + ", wejście z=" + (drzwi.position.z / K).ToString("F1"));
        BraxChampionsPodzial.DodajBudynek(main, root.transform, Scena, 160f, 290f, 60000);
    }

    /// <summary>standard właściciela dla każdej postaci („6 bez odblasku”): połysk 0, metal 0, faktura 1,3; materiał z GLB czytałby połysk i metal z mapy</summary>
    static void Matowo(GameObject ludzie)
    {
        string kat = Folder + "Klipy"; Directory.CreateDirectory(kat); var gotowe = new Dictionary<Material, Material>(); foreach (var s in ludzie.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var ma = s.sharedMaterials; for (int i = 0; i < ma.Length; i++)
            {
                if (!ma[i]) continue; if (!gotowe.TryGetValue(ma[i], out var m))
                {
                    m = new Material(ma[i]) { name = ma[i].name + "_matowy" }; void F(string n, float v) { if (m.HasProperty(n)) m.SetFloat(n, v); } F("metallicFactor", 0f); F("roughnessFactor", 1f); F("_Metallic", 0f); F("_Glossiness", 0f); F("normalTexture_scale", BraxPostacGlobalna.SilaNormalnych); F("_BumpScale", BraxPostacGlobalna.SilaNormalnych);
                    foreach (var n in new[] { "metallicRoughnessTexture", "_MetallicGlossMap" }) if (m.HasProperty(n)) m.SetTexture(n, null); m.DisableKeyword("_METALLICGLOSSMAP"); AssetDatabase.CreateAsset(m, AssetDatabase.GenerateUniqueAssetPath(kat + "/Matowy_" + gotowe.Count + ".mat")); gotowe[ma[i]] = m;
                }
                ma[i] = m;
            }
            s.sharedMaterials = ma;
        }
        Debug.Log("BRAX_WINDOWS siłownia: matowych materiałów ludzi " + gotowe.Count);
    }

    /// <summary>Klipy z GLB jako zwykłe klipy Animation (kopie w projekcie, legacy), wszystkie na jednym komponencie.</summary>
    public static Animation Ruchy(GameObject wzor, string glb, string przedrostek, int ile)
    {
        var a = wzor.GetComponent<Animation>(); if (!a) a = wzor.AddComponent<Animation>();
        foreach (var an in wzor.GetComponentsInChildren<Animator>(true)) UnityEngine.Object.DestroyImmediate(an);
        foreach (AnimationState s in a.Cast<AnimationState>().ToArray()) a.RemoveClip(s.clip);
        string kat = Path.GetDirectoryName(glb).Replace('\\', '/') + "/Klipy"; Directory.CreateDirectory(kat); int n = 0;
        foreach (var c in AssetDatabase.LoadAllAssetsAtPath(glb).OfType<AnimationClip>().Where(c => c.name.StartsWith(przedrostek, StringComparison.Ordinal)))
        {
            var k = UnityEngine.Object.Instantiate(c); k.name = c.name; k.legacy = true; k.wrapMode = WrapMode.Loop;
            AssetDatabase.CreateAsset(k, kat + "/" + c.name + ".anim"); a.AddClip(k, c.name); n++;
        }
        if (n != ile) throw new InvalidDataException("Ruchy z " + glb + ": " + n + ", miało być " + ile);
        a.playAutomatically = false; a.clip = null; EditorUtility.SetDirty(a);
        return a;
    }

    static void Swiatla(Transform root)
    {
        var g = new GameObject("Światła wnętrza").transform; g.SetParent(root, false);
        void L(float x, float y, float z, float r, float i, Color c)
        {
            var o = new GameObject("lampa"); o.transform.SetParent(g, false); o.transform.localPosition = new Vector3(x, y, z);
            var l = o.AddComponent<Light>(); l.type = LightType.Point; l.range = r * K; l.intensity = i; l.color = c; l.shadows = LightShadows.None; l.renderMode = LightRenderMode.Auto;
        }
        var bialy = new Color(1f, .955f, .90f); var czerw = new Color(1f, .22f, .16f);
        for (float x = -28f; x <= 28.1f; x += 14f) foreach (float z in new[] { -9f, 6f }) L(x, 3.5f, z, 12f, 1.05f, bialy);
        for (float x = -26f; x <= 26.1f; x += 17.3f) L(x, 8.2f, -1f, 14f, .95f, bialy);
        L(0f, 3.1f, 10.5f, 8f, 1.1f, bialy); L(0f, 4.2f, -13f, 9f, 1.2f, bialy); L(-9.5f, 2.6f, 14f, 6f, 1.1f, czerw); L(9.5f, 2.6f, 14f, 6f, 1.1f, czerw);
        foreach (var (p, s) in new[] { (new Vector3(0f, 3.4f, 4f), new Vector3(30f, 11f, 30f)), (new Vector3(24f, 3.4f, 0f), new Vector3(24f, 11f, 32f)), (new Vector3(-24f, 3.4f, 0f), new Vector3(24f, 11f, 32f)) })
        {
            var o = new GameObject("odbicia"); o.transform.SetParent(g, false); o.transform.localPosition = p;
            var r = o.AddComponent<ReflectionProbe>(); r.mode = ReflectionProbeMode.Realtime; r.refreshMode = ReflectionProbeRefreshMode.OnAwake; r.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            r.resolution = 128; r.boxProjection = true; r.size = s * K; r.center = new Vector3(0f, 2f * K, 0f); r.farClipPlane = 120f; r.hdr = true; r.importance = 2; r.shadowDistance = 0f;
        }
    }

    static void Sprawdz(Transform root, Transform wezel)
    {
        var braki = new System.Collections.Generic.List<string>();
        var st = JsonUtility.FromJson<H4Fitness.Index>(Plik<TextAsset>("H4_Stations.json").text).stations;
        foreach (var s in st) { var t = wezel.Find(s.id); if (!t) { braki.Add(s.id); continue; } foreach (var p in s.parts) if (!t.Find(p)) braki.Add(s.id + "/" + p); }
        var dz = JsonUtility.FromJson<BraxFitnessDrzwi.Spis>(Plik<TextAsset>("H4_Doors.json").text).doors; foreach (var d in dz) if (!wezel.Find(d.node)) braki.Add(d.node);
        foreach (var n in new[] { "Masonry_Front", "Masonry_Rear", "Masonry_Left", "Masonry_Right", "Bull_Statue_L", "Bull_Statue_R", "Bull_Hanging", "Reception_Screens", "Nutrition_R1", "Nutrition_Stock", "Bull_Trophy_1", "Bull_Trophy_2" }) if (!wezel.Find(n)) braki.Add(n);
        if (st.Length != 119 || dz.Length != 16 || braki.Count > 0) throw new InvalidDataException("Siłownia V5 niekompletna: stanowisk " + st.Length + ", drzwi " + dz.Length + ", brak: " + string.Join(", ", braki));
        var ob = wezel.GetComponentsInChildren<Renderer>(true).Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
        var sz = ob.size / K; if (Mathf.Abs(sz.x - 90f) > 1.5f || sz.z < 50f || sz.z > 55f || Mathf.Abs(ob.center.x / K - X) > .5f) throw new InvalidDataException("Siłownia: zły wymiar albo miejsce " + sz.ToString("F1") + " środek " + (ob.center / K).ToString("F1"));
        foreach (var r in wezel.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (!m || !m.shader || ShaderUtil.ShaderHasError(m.shader)) throw new InvalidDataException("Siłownia: brak materiału na " + r.name);
        Debug.Log("BRAX_WINDOWS siłownia V5 kompletna: 119 stanowisk, 16 skrzydeł drzwi, wymiar " + sz.ToString("F1"));
    }
}
#endif
