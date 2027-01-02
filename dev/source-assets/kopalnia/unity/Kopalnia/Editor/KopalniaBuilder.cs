using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Elektrocieplownia;

namespace Kopalnia.EditorTools
{
    /// <summary>Import, materiały pod aktywny render pipeline, prefab kopalni, dopasowanie terenu i kontrola ustawienia. Menu: Tools > Kopalnia.</summary>
    public static class KopalniaBuilder
    {
        const string Root = "Assets/Kopalnia/", Tex = Root + "Textures/", Mod = Root + "Models/", Mat = Root + "Materials/", Aud = Root + "Audio/", EC = "Assets/Elektrocieplownia/", PrefabPath = Root + "Kopalnia_BRAXHORN.prefab", ScenePath = Root + "Demo_Kopalnia.unity", Title = "Kopalnia";
        static bool urp; static string error;

        struct Def
        {
            public string name, tex; public Color tint, emission; public float metallic, smooth, bump; public bool cut;
            public Def(string n, string t, float r = 1, float g = 1, float b = 1, float bump = 1) { name = n; tex = t; tint = new Color(r, g, b); metallic = 0; smooth = 1; emission = Color.black; this.bump = bump; cut = false; }
            public static Def Flat(string n, float r, float g, float b, float smooth, float metal = 0, float er = 0, float eg = 0, float eb = 0) { return new Def(n, null, r, g, b) { smooth = smooth, metallic = metal, emission = new Color(er, eg, eb) }; }
        }

        // Nazwy jak w modelach. Kolory liniowe. Tekstury ze skanów: najpierw folder kopalni, potem elektrowni.
        static readonly Def[] Defs =
        {
            new Def("RockWall", "RockWall", 1, 1, 1, 1.2f), new Def("CoalSeam", "CoalSeam", 1, 1, 1, 1.2f), new Def("MineFloor", "MineFloor"), new Def("DirtRoad", "DirtRoad"), new Def("RoadEdge", "RoadEdge"), new Def("ForestFloor", "ForestFloor"), new Def("Timber", "Timber"), new Def("Planks", "Planks"), new Def("Bark", "Bark", 1, 1, 1, 1.2f),
            new Def("Roof", "Roof"), new Def("Siding", "Siding"), new Def("BrickOld", "BrickOld"), new Def("Rust", "Rust"), new Def("ConcreteOld", "ConcreteOld"), new Def("TreadPlate", "TreadPlate"), new Def("Belt", "Belt"), new Def("BeltLoad", "Coal", 1, 1, 1, 1.3f), new Def("Coal", "Coal", 1, 1, 1, 1.3f),
            new Def("SheetGreen", "Sheet", .16f, .27f, .20f), new Def("SheetGrey", "Sheet", .55f, .57f, .58f), new Def("SheetSand", "Sheet", .62f, .52f, .36f), new Def("DuctYellow", "CabCloth", 1f, .63f, .08f),
            new Def("SteelGrey", "Steel", .62f, .65f, .67f), new Def("SteelYellow", "Steel", .95f, .66f, .08f), new Def("SteelGreen", "Steel", .24f, .40f, .33f), new Def("SteelRed", "Steel", .62f, .13f, .09f), new Def("PlasticBlack", "CabLeather", .056f, .056f, .06f), new Def("CabSeat", "CabCloth", .5f, .51f, .54f),
            new Def("MineSigns", "MineSigns") { smooth = .5f }, new Def("Netting", "Netting") { smooth = .3f, metallic = .6f, cut = true },
            Def.Flat("Alu", .58f, .60f, .62f, .68f, 1), Def.Flat("AluPolished", .74f, .75f, .77f, .86f, 1), Def.Flat("LampTrim", .20f, .21f, .22f, .80f, 1), Def.Flat("LampMine", .9f, .88f, .8f, .85f, 0, 7f, 5.2f, 3.2f), Def.Flat("LampYard", .9f, .88f, .8f, .85f, 0, .02f, .015f, .01f),
            Def.Flat("MineWindow", .022f, .027f, .028f, .94f, 0, .1f, .07f, .04f), Def.Flat("ScreenGlow", .02f, .03f, .03f, .8f, 0, .5f, 1.4f, 1.1f), Def.Flat("BeaconGlass", .45f, .02f, .015f, .85f, 0, 2f, .05f, .03f), Def.Flat("SignalRed", .35f, .02f, .015f, .85f, 0, 6f, .3f, .2f), Def.Flat("SignalGreen", .02f, .22f, .06f, .85f, 0, .001f, .02f, .006f)
        };

        /// <summary>Skany narzędzi i sprzętu (Poly Haven, CC0). Każdy ma własny model KOP_R_ i materiał R_.</summary>
        static readonly string[] Rzeczy = { "Apteczka", "Beczka", "Imadlo", "Kilof", "Lista", "Lopata", "Mlot", "Paczka", "Skrzynia", "Skrzynka", "Wiadro", "Wozek_reczny" };
        /// <summary>Co gdzie stoi: miejsce w układzie kopalni (wschód, wysokość, północ) i obrót.</summary>
        static readonly object[,] Ustawienie =
        {
            { "Kilof", new Vector3(108.62f, -15f, 59.3f), new Vector3(0f, 70f, 12f) }, { "Lopata", new Vector3(112.9f, -14.95f, 60.3f), new Vector3(-16f, 20f, 0f) }, { "Mlot", new Vector3(108.78f, -15f, 56.45f), new Vector3(0f, 0f, -13f) },
            { "Wiadro", new Vector3(109.7f, -15f, 55.7f), new Vector3(0f, 40f, 0f) }, { "Imadlo", new Vector3(78.6f, -14.11f, -6.52f), new Vector3(0f, 0f, 0f) }, { "Skrzynka", new Vector3(80.95f, -14.11f, -6.35f), new Vector3(0f, 12f, 0f) },
            { "Apteczka", new Vector3(80.3f, -14.11f, -6.3f), new Vector3(0f, -8f, 0f) }, { "Beczka", new Vector3(82.45f, -15f, -10.7f), new Vector3(0f, 30f, 0f) }, { "Beczka", new Vector3(81.85f, -15f, -11.25f), new Vector3(0f, 200f, 0f) },
            { "Wozek_reczny", new Vector3(77.7f, -15f, -11f), new Vector3(0f, 150f, 0f) }, { "Wiadro", new Vector3(61f, -15f, -10.9f), new Vector3(0f, 10f, 0f) }, { "Lopata", new Vector3(61.15f, -15f, -11.3f), new Vector3(-14f, 0f, 0f) },
            { "Skrzynka", new Vector3(59.75f, -14.52f, -16.6f), new Vector3(0f, 185f, 0f) }, { "Beczka", new Vector3(50.9f, 0f, -41.2f), new Vector3(0f, 0f, 0f) }, { "Beczka", new Vector3(50.3f, 0f, -40.7f), new Vector3(0f, 120f, 0f) },
            { "Beczka", new Vector3(50.25f, 0f, -41.45f), new Vector3(0f, 70f, 0f) }, { "Wozek_reczny", new Vector3(50.55f, 0f, -9.3f), new Vector3(0f, -60f, 0f) }, { "Lopata", new Vector3(50.95f, 0f, -10.3f), new Vector3(0f, 90f, 14f) }
        };
        static readonly string[] Podziemne = { "Podszybie", "Chodnik_1", "Chodnik_2", "Chodnik_3", "Chodnik_4", "Wysyp", "Chodnik_5", "Chodnik_6", "Przodek", "Upadowa_0", "Upadowa_1", "Upadowa_2", "Upadowa_3", "Tasma_dol", "Wysyp_stal", "Przodek_wegiel", "Warsztat", "Szyb", "Podszybie_stal" };
        static readonly string[] Naziemne = { "Plac", "Nasyp", "Portal", "Oswietlenie", "Most_tasmy", "Silos", "Wieza", "Nadszybie", "Maszynownia", "Laznia", "Skladowisko", "Waga", "Wentylator", "Ogrodzenie", "Drewno" };

        /// <summary>W którą stronę patrzy punkt: 0 północ, 90 wschód.</summary>
        static readonly Dictionary<string, float> Kierunki = new Dictionary<string, float> { { "Gornik_Wysyp", 180 }, { "Gornik_Przodek_0", 355 }, { "Gornik_Przodek_1", 5 }, { "Gornik_Przodek_2", 250 }, { "Gornik_Warsztat", 0 }, { "Gornik_Podszybie", 250 }, { "Silos_Operator", 180 }, { "Gornik_Winda", 150 }, { "Maszynista", 0 }, { "Gornik_Laznia", 30 }, { "Koparka", 340 }, { "Brama_Wjazd", 0 }, { "Brama_Wyjazd", 180 }, { "Droga", 0 } };

        // ------------------------------------------------------------------ menu
        [MenuItem("Tools/Kopalnia/1. Wstaw kopalnię do otwartej sceny", priority = 1)]
        static void MenuWstaw()
        {
            if (!Prepare()) return;
            Run(() =>
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath); if (!prefab) prefab = BuildPrefab(); var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab); Undo.RegisterCreatedObjectUndo(go, Title);
                var v = SceneView.lastActiveSceneView; if (v) { Vector3 p = v.pivot; RaycastHit h; if (Physics.Raycast(p + Vector3.up * 200f, Vector3.down, out h, 500f)) p = h.point; go.transform.position = p; }
                Selection.activeGameObject = go; EditorSceneManager.MarkSceneDirty(go.scene);
            });
            EditorUtility.DisplayDialog(Title, "Kopalnia stoi w scenie i jest zaznaczona.\n\n1. Przesuń ją w las: punkt zerowy to środek placu, niebieska strzałka to północ, droga dochodzi od południa.\n2. Ustaw wysokość Y = poziom placu.\n3. Tools > Kopalnia > 2. Dopasuj teren.\n4. Tools > Kopalnia > 3. Sprawdź ustawienie.", "OK");
        }

        [MenuItem("Tools/Kopalnia/2. Dopasuj teren pod zaznaczoną kopalnią", priority = 2)]
        static void MenuTeren()
        {
            var k = Zaznaczona(); if (!k) return; int n = 0; foreach (var t in Terrain.activeTerrains) if (DopasujTeren(t, k.transform)) n++;
            EditorUtility.DisplayDialog(Title, n > 0 ? "Teren wyrównany pod placem, wycięte otwory nad szybem i upadową, drzewa z placu usunięte. Ctrl+Z cofa zmiany." : "Pod kopalnią nie ma obiektu Terrain. Jeśli teren jest siatką, wyrównaj go i wytnij otwory według README: prostokąt x 50,5-70 / z 20,2-26 i koło o promieniu 2,7 m w punkcie x 56, z -14.", "OK");
        }

        [MenuItem("Tools/Kopalnia/3. Sprawdź ustawienie", priority = 3)]
        static void MenuSprawdz() { var k = Zaznaczona(); if (!k) return; string r = Sprawdz(k.transform); Debug.Log("[Kopalnia] Kontrola ustawienia\n" + r, k); EditorUtility.DisplayDialog("Kontrola ustawienia", r, "OK"); }

        [MenuItem("Tools/Kopalnia/4. Dodaj ciężarówkę z automatycznym kursem", priority = 4)]
        static void MenuKurs() { var k = Zaznaczona(); if (!k) return; var t = DodajCiezarowke(k.transform); if (!t) return; Undo.RegisterCreatedObjectUndo(t, "Ciężarówka"); Selection.activeGameObject = t; EditorSceneManager.MarkSceneDirty(t.scene); EditorUtility.DisplayDialog(Title, "Ciężarówka stoi na drodze przed kopalnią. W komponencie Kurs Wegla wskaż elektrownię i punkty drogi (Droga Tam). Bez nich auto jeździ tylko po kopalni.", "OK"); }

        [MenuItem("Tools/Kopalnia/Zbuduj scenę demo", priority = 20)]
        static void MenuDemo() { if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; if (Prepare()) Run(BuildScene); }
        [MenuItem("Tools/Kopalnia/Przebuduj prefab i materiały", priority = 21)] static void MenuPrefab() { if (Prepare()) Run(() => BuildPrefab()); }
        [MenuItem("Tools/Kopalnia/Tekstury 4K", priority = 40)] static void Tex4() { Run(() => Textures(4096)); }
        [MenuItem("Tools/Kopalnia/Tekstury 2K (4x mniej pamięci)", priority = 41)] static void Tex2() { Run(() => Textures(2048)); }

        static KopalniaWegla Zaznaczona()
        {
            var g = Selection.activeGameObject; var k = g ? g.GetComponentInParent<KopalniaWegla>() : null;
            if (!k) foreach (var q in Resources.FindObjectsOfTypeAll<KopalniaWegla>()) if (q.gameObject.scene.IsValid()) { k = q; break; }
            if (!k) EditorUtility.DisplayDialog(Title, "W scenie nie ma kopalni. Najpierw: Tools > Kopalnia > 1. Wstaw kopalnię.", "OK"); return k;
        }
        static void Run(System.Action a) { try { a(); } finally { EditorUtility.ClearProgressBar(); AssetDatabase.SaveAssets(); } }

        static bool Prepare()
        {
            var rp = GraphicsSettings.currentRenderPipeline; string n = rp ? rp.GetType().Name : ""; urp = n.Contains("Universal"); error = null;
            if (rp && !urp) { EditorUtility.DisplayDialog(Title, "Paczka obsługuje URP i Built-in. Ten projekt używa: " + n + ".", "OK"); return false; }
            if (!File.Exists(EC + "Textures/Steel_BaseColor.jpg")) { EditorUtility.DisplayDialog(Title, "Kopalnia korzysta z tekstur stali, węgla i z ciężarówki z paczki Elektrocieplownia. Zaimportuj najpierw Elektrocieplownia.unitypackage.", "OK"); return false; }
            Run(() => { Textures(0); Sounds(); Materials(); Models(); }); if (error != null) { EditorUtility.DisplayDialog(Title, error, "OK"); return false; } return true;
        }

        // ------------------------------------------------------------------ import
        static void Textures(int size)
        {
            var pliki = new List<string>(Directory.GetFiles(Tex)); foreach (var t in new[] { "Steel", "Coal", "CabCloth", "CabLeather" }) foreach (var e in new[] { "_BaseColor.jpg", "_Normal.jpg", "_Mask.png" }) pliki.Add(EC + "Textures/" + t + e); pliki.Add(EC + "Textures/SteamAtlas.png");
            for (int i = 0; i < pliki.Count; i++)
            {
                string f = pliki[i].Replace('\\', '/'); if (f.EndsWith(".meta")) continue; EditorUtility.DisplayProgressBar(Title, "Tekstury: " + Path.GetFileName(f), i / (float)pliki.Count); var t = AssetImporter.GetAtPath(f) as TextureImporter; if (!t) continue;
                const string mark = "EC4K"; bool done = t.userData == mark; if (f.StartsWith(EC) && done) continue; int want = size > 0 ? size : done ? t.maxTextureSize : 4096; if (done && t.maxTextureSize == want) continue;
                bool normal = f.Contains("_Normal"), linear = f.Contains("_Mask") || f.Contains("SteamAtlas"); t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; t.sRGBTexture = !normal && !linear; t.maxTextureSize = want; t.mipmapEnabled = true; t.anisoLevel = 8; t.streamingMipmaps = true; t.textureCompression = TextureImporterCompression.CompressedHQ; t.wrapMode = f.Contains("SteamAtlas") || f.Contains("MineSigns") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                if (f.EndsWith("Netting.png")) { t.alphaIsTransparency = true; t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = .4f; } t.userData = mark; t.SaveAndReimport();
            }
        }

        static void Sounds()
        {
            foreach (var file in Directory.GetFiles(Aud, "*.wav"))
            {
                var a = AssetImporter.GetAtPath(file.Replace('\\', '/')) as AudioImporter; if (!a || a.userData == "EC") continue; bool loop = file.Contains("petla"); var s = a.defaultSampleSettings; s.loadType = loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = loop ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM; s.quality = .7f; a.defaultSampleSettings = s; a.userData = "EC"; a.SaveAndReimport();
            }
        }
        static AudioClip Clip(string n) { var c = AssetDatabase.LoadAssetAtPath<AudioClip>(Aud + n + ".wav"); if (!c) Debug.LogWarning("Brak dźwięku " + n); return c; }
        static AudioSource Source(Transform parent, Vector3 local, string clip, float min, float max, float blend = 1f)
        {
            var g = new GameObject("Dźwięk" + (clip == null ? "" : ": " + clip)); g.transform.SetParent(parent, false); g.transform.localPosition = local; var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = blend; a.dopplerLevel = 0f; a.minDistance = min; a.maxDistance = max; if (clip != null) a.clip = Clip(clip);
            var c = new AnimationCurve(); for (int i = 0; i <= 12; i++) { float u = i / 12f; u *= u; c.AddKey(u, Mathf.Min(1f, min / Mathf.Max(min, u * max)) * (1f - u * u)); } a.rolloffMode = AudioRolloffMode.Custom; a.SetCustomCurve(AudioSourceCurveType.CustomRolloff, c); return a;
        }

        static Texture2D T(string n) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + n); if (!t) t = AssetDatabase.LoadAssetAtPath<Texture2D>(EC + "Textures/" + n); if (!t) error = "Brakuje tekstury " + n + ". Zaimportuj obie paczki jeszcze raz."; return t; }
        static Material M(string n) { return AssetDatabase.LoadAssetAtPath<Material>(Mat + "KOP_" + n + ".mat"); }
        static Material Asset(string path, Shader sh) { var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); } else if (m.shader != sh) m.shader = sh; return m; }

        static void Materials()
        {
            Directory.CreateDirectory(Mat); AssetDatabase.Refresh(); var lit = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard"); if (!lit) { error = "Nie znaleziono shadera Lit dla tego pipeline'u."; return; }
            var wszystkie = new List<Def>(Defs); foreach (var r in Rzeczy) wszystkie.Add(new Def("R_" + r, "R_" + r));
            foreach (var d in wszystkie)
            {
                var m = Asset(Mat + "KOP_" + d.name + ".mat", lit); m.enableInstancing = true; string baseMap = urp ? "_BaseMap" : "_MainTex", gloss = urp ? "_Smoothness" : "_Glossiness"; var tint = d.tint.gamma; tint.a = 1f; m.SetColor(urp ? "_BaseColor" : "_Color", tint); m.SetFloat("_Metallic", d.metallic);
                if (d.cut)
                {
                    m.SetTexture(baseMap, T("Netting.png")); m.SetTexture("_BumpMap", T("Netting_Normal.jpg")); m.EnableKeyword("_NORMALMAP"); m.SetFloat(gloss, d.smooth); m.SetFloat("_Cutoff", .4f); m.EnableKeyword("_ALPHATEST_ON"); m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = (int)RenderQueue.AlphaTest; if (urp) m.SetFloat("_AlphaClip", 1f); else m.SetFloat("_Mode", 1f);
                }
                else if (d.tex == "MineSigns") { m.SetTexture(baseMap, T("MineSigns_BaseColor.jpg")); m.SetFloat(gloss, d.smooth); }
                else if (d.tex == null) m.SetFloat(gloss, d.smooth);
                else
                {
                    m.SetTexture(baseMap, T(d.tex + "_BaseColor.jpg")); m.SetTexture("_BumpMap", T(d.tex + "_Normal.jpg")); m.SetFloat("_BumpScale", d.bump); m.EnableKeyword("_NORMALMAP"); var mask = T(d.tex + "_Mask.png"); m.SetTexture("_MetallicGlossMap", mask); m.SetTexture("_OcclusionMap", mask); m.SetFloat("_OcclusionStrength", .85f);
                    if (urp) { m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.EnableKeyword("_OCCLUSIONMAP"); m.SetFloat("_Smoothness", 1f); m.SetFloat("_SmoothnessTextureChannel", 0f); } else { m.EnableKeyword("_METALLICGLOSSMAP"); m.SetFloat("_GlossMapScale", 1f); }
                }
                if (d.emission.maxColorComponent > 0f) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; m.SetColor("_EmissionColor", d.emission); } EditorUtility.SetDirty(m);
            }
            var steam = Shader.Find("Elektrocieplownia/Steam"); if (!steam) { error = "Brakuje shadera Elektrocieplownia/Steam. Zaimportuj paczkę Elektrocieplownia."; return; }
            var c = Asset(Mat + "KOP_CoalDust.mat", steam); c.SetTexture("_MainTex", T("SteamAtlas.png")); c.SetColor("_Albedo", new Color(.25f, .25f, .255f)); c.SetFloat("_Back", .25f); c.SetFloat("_Density", 1.1f); EditorUtility.SetDirty(c); AssetDatabase.SaveAssets();
        }

        static void Models()
        {
            if (error != null) return; var files = Directory.GetFiles(Mod, "*.fbx");
            for (int i = 0; i < files.Length; i++)
            {
                string f = files[i].Replace('\\', '/'); EditorUtility.DisplayProgressBar(Title, "Model: " + Path.GetFileName(f), i / (float)files.Length); var mi = AssetImporter.GetAtPath(f) as ModelImporter; if (!mi) { error = "Nie udało się zaimportować " + f; return; }
                mi.globalScale = 1f; mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None; mi.importCameras = false; mi.importLights = false; mi.importBlendShapes = false; mi.importNormals = ModelImporterNormals.Import; mi.importTangents = ModelImporterTangents.CalculateMikk; mi.isReadable = true;
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.materialLocation = ModelImporterMaterialLocation.InPrefab; foreach (var d in Defs) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "EC_" + d.name), M(d.name)); foreach (var r in Rzeczy) if (f.EndsWith("KOP_R_" + r + ".fbx")) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "EC_R_" + r), M("R_" + r)); mi.SaveAndReimport();
            }
            var a = AssetDatabase.LoadAssetAtPath<GameObject>(Mod + "KOP_Wieza.fbx"); var mf = a ? a.GetComponentInChildren<MeshFilter>() : null; float h = mf ? mf.sharedMesh.bounds.size.y * mf.transform.lossyScale.y : 0f; if (h < 19f || h > 24f) error = "Wieża szybowa ma po imporcie " + h.ToString("0.0") + " m zamiast około 21,5 m. Sprawdź Scale Factor modeli (powinno być 1).";
        }

        // ------------------------------------------------------------------ prefab
        static Light Lampa(Transform p, Vector3 v, LightType type, Color c, float range, float moc, Vector3 euler) { var g = new GameObject("Światło"); g.transform.SetParent(p, false); g.transform.localPosition = v; g.transform.localRotation = Quaternion.Euler(euler); var l = g.AddComponent<Light>(); l.type = type; l.color = c; l.range = range; l.intensity = moc; l.shadows = LightShadows.None; if (type == LightType.Spot) { l.spotAngle = 130f; l.innerSpotAngle = 60f; } return l; }

        static void Lods(GameObject go, float a, float b, float c)
        {
            var r = new List<Renderer>[3]; for (int i = 0; i < 3; i++) r[i] = new List<Renderer>(); foreach (var x in go.GetComponentsInChildren<MeshRenderer>(true)) for (int i = 0; i < 3; i++) if (x.name.EndsWith("_LOD" + i)) r[i].Add(x);
            var g = go.GetComponent<LODGroup>(); if (r[0].Count == 0 || r[1].Count == 0) { if (g) Object.DestroyImmediate(g); return; } if (!g) g = go.AddComponent<LODGroup>();
            g.SetLODs(r[2].Count > 0 ? new[] { new LOD(a, r[0].ToArray()), new LOD(b, r[1].ToArray()), new LOD(c, r[2].ToArray()) } : new[] { new LOD(a, r[0].ToArray()), new LOD(b * .5f, r[1].ToArray()) }); g.RecalculateBounds();
        }

        /// <summary>Ruchoma część: pusty obiekt w osi obrotu, a w nim siatki trzech poziomów szczegółu. obrot: jak siatka z pliku leży w układzie części.</summary>
        static Transform Wezel(GameObject plik, string czesc, Transform rodzic, Vector3 os, float obrot, string nazwa = null, float a = .22f, float b = .07f, float c = .004f)
        {
            var g = new GameObject(nazwa ?? czesc); g.transform.SetParent(rodzic, false); g.transform.localPosition = os;
            foreach (var t in plik.GetComponentsInChildren<Transform>(true))
            {
                int k = t.name.LastIndexOf("_LOD", System.StringComparison.Ordinal); if (k < 0 || t.name.Substring(0, k) != czesc) continue; var q = new GameObject(t.name); q.transform.SetParent(g.transform, false); q.transform.localRotation = Quaternion.Euler(0, obrot, 0) * t.localRotation; q.transform.localScale = t.localScale; q.AddComponent<MeshFilter>().sharedMesh = t.GetComponent<MeshFilter>().sharedMesh; q.AddComponent<MeshRenderer>().sharedMaterials = t.GetComponent<MeshRenderer>().sharedMaterials;
            }
            if (g.transform.childCount == 0) Debug.LogError("Brak części " + czesc); else Lods(g, a, b, c); return g.transform;
        }

        static BoxCollider Pudlo(Transform t, Vector3 c, Vector3 s) { var b = t.gameObject.AddComponent<BoxCollider>(); b.center = c; b.size = s; return b; }
        static void Sztywny(Transform t) { var r = t.gameObject.AddComponent<Rigidbody>(); r.isKinematic = true; r.useGravity = false; }
        static SypkiWegiel Strumien(Transform p, Vector3 v, string nazwa, Vector2 pol, Vector2 pchnij, float glebokosc, float ile, float bryla, uint z) { var g = new GameObject(nazwa); g.transform.SetParent(p, false); g.transform.localPosition = v; var s = g.AddComponent<SypkiWegiel>(); s.material = M("Coal"); s.polowa = pol; s.pchniecie = pchnij; s.glebokosc = glebokosc; s.brylNaSekunde = ile; s.najwieksza = bryla; s.ziarno = z; return s; }
        static SteamPlume Kurz(Transform p, Vector3 v, float r, float rate, float size, float op) { var g = new GameObject("Pył"); g.transform.SetParent(p, false); g.transform.localPosition = v; var s = g.AddComponent<SteamPlume>(); s.material = M("CoalDust"); s.nozzleRadius = r; s.exitSpeed = .3f; s.buoyancy = .05f; s.rate = rate; s.lifetime = 4f; s.startSize = size; s.growth = 2.6f; s.opacity = op; s.entrainment = .4f; s.turbulence = .4f; s.output = 0f; s.prewarm = false; return s; }

        static GameObject BuildPrefab()
        {
            var root = new GameObject("Kopalnia_BRAXHORN");
            try
            {
                var kop = root.AddComponent<KopalniaWegla>(); var winda = root.AddComponent<KopalniaWinda>(); var silos = root.AddComponent<KopalniaSilos>(); var sw = root.AddComponent<KopalniaSwiatlo>(); var pod = new List<Light>(); var plac = new List<Light>(); var skaly = new List<Renderer>(); var kotwy = new Dictionary<string, Transform>();
                var dol = new GameObject("Podziemie").transform; dol.SetParent(root.transform, false); var gora = new GameObject("Powierzchnia").transform; gora.SetParent(root.transform, false); int nr = 0, ile = Podziemne.Length + Naziemne.Length; Color cieple = new Color(1f, .78f, .52f);
                foreach (var nazwa in Podziemne) Modul(nazwa, dol, true); foreach (var nazwa in Naziemne) Modul(nazwa, gora, false);
                void Modul(string nazwa, Transform rodzic, bool podziemny)
                {
                    EditorUtility.DisplayProgressBar(Title, "Składanie: " + nazwa, nr++ / (float)ile); var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Mod + "KOP_" + nazwa + ".fbx"); if (!asset) { Debug.LogError("Brak modelu " + nazwa); return; }
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(asset); go.name = nazwa; go.transform.SetParent(rodzic, false); go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.Euler(0, 180, 0);      // +Z północ, +X wschód
                    bool duzy = nazwa == "Plac" || nazwa == "Ogrodzenie" || nazwa == "Most_tasmy" || nazwa == "Drewno" || nazwa == "Oswietlenie" || nazwa == "Skladowisko"; Lods(go, podziemny ? .30f : duzy ? .22f : .28f, podziemny ? .10f : .07f, podziemny ? .01f : .004f);
                    string col = nazwa == "Plac" ? "_LOD0" : "_LOD1"; foreach (var f in go.GetComponentsInChildren<MeshFilter>(true)) if (f.name.EndsWith(col)) f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
                    foreach (var t in go.GetComponentsInChildren<Transform>(true))
                    {
                        var r = t.GetComponent<MeshRenderer>(); if (r) { GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic); if (podziemny) { skaly.Add(r); r.shadowCastingMode = t.name.EndsWith("_LOD2") ? ShadowCastingMode.Off : ShadowCastingMode.On; } }
                        if (!t.name.StartsWith("ANCHOR_")) continue; string a = t.name.Substring(7); kotwy[a] = t;
                        if (a.StartsWith("KLampa")) pod.Add(Lampa(t, Vector3.zero, LightType.Point, cieple, 9f, 1f, Vector3.zero)); else if (a.StartsWith("ZLampa")) plac.Add(Lampa(t, Vector3.zero, LightType.Point, cieple, 24f, 1f, Vector3.zero));
                    }
                }
                Transform A(string n) { Transform t; if (!kotwy.TryGetValue(n, out t)) Debug.LogWarning("Brak punktu " + n); return t; }
                Transform Punkt(string nazwa, string kotwa) { var t = A(kotwa); var g = new GameObject(nazwa).transform; g.SetParent(root.transform, false); float y; if (t) g.position = t.position; g.localRotation = Quaternion.Euler(0, Kierunki.TryGetValue(kotwa, out y) ? y : 0f, 0); return g; }

                // ---- część ruchoma
                var R = AssetDatabase.LoadAssetAtPath<GameObject>(Mod + "KOP_Ruchome.fbx"); var W = AssetDatabase.LoadAssetAtPath<GameObject>(Mod + "KOP_Kolejka.fbx"); var ruch = new GameObject("Ruchome").transform; ruch.SetParent(root.transform, false);
                var tasma = Wezel(R, "Tasma", ruch, Vector3.zero, 180, null, .22f, .07f, .002f); kop.tasma = tasma.GetComponentsInChildren<Renderer>(); kop.powtorzenieTasmy = 2.6f; kop.tasmaWegiel = Wezel(R, "Tasma_wegiel", ruch, new Vector3(-1.7f, 15.16887f, 22f), 180, null, .22f, .07f, .002f); kop.powtorzenieWegla = 1.8f; kop.kierunekTasmy = new Vector3(-.965926f, .258819f, 0f);
                float[] tor = { 110.70f, -14.84f, 21.8f, 109.75f, -14.84f, 21.8f, 106.35f, -12.868f, 21.8f }; kop.zgrzeblo = tor; const int N = 10; kop.podzialka = new Lamana(tor).Dlugosc / N; kop.listwy = new Transform[N]; kop.listwyWegiel = new GameObject[N]; var zg = new GameObject("Przenośnik zgrzebłowy").transform; zg.SetParent(ruch, false);
                for (int i = 0; i < N; i++) { kop.listwy[i] = Wezel(R, "Listwa", zg, new Vector3(110.15f, -14.84f, 21.8f), 90, "Listwa " + i, .05f, .015f, .003f); kop.listwyWegiel[i] = Wezel(R, "Listwa_wegiel", kop.listwy[i], Vector3.zero, 90, "Węgiel", .05f, .015f, .003f).gameObject; }
                kop.kupka = Wezel(R, "Kupka", ruch, new Vector3(110.15f, -14.84f, 21.8f), 180);
                // kolejka: lokomotywa od południa, trzy wózki za nią
                const float TX = 111.55f, TY = -14.835f; var pociag = new GameObject("Kolejka").transform; pociag.SetParent(ruch, false); pociag.localRotation = Quaternion.identity; var poziom = new GameObject("Tor").transform; poziom.SetParent(pociag, false);
                Transform Przod(Transform t) { t.localRotation = Quaternion.Euler(0, 180, 0); return t; }      // przód części (+Z) na południe
                kop.torX = TX; kop.torY = TY; kop.lok = Przod(Wezel(W, "Lok", poziom, new Vector3(TX, TY, 53f), 90)); kop.lokOsie = new[] { Wezel(W, "Lok_os", kop.lok, new Vector3(0, .22f, .52f), 90), Wezel(W, "Lok_os", kop.lok, new Vector3(0, .22f, -.52f), 90) }; Pudlo(kop.lok, new Vector3(0, .95f, 0), new Vector3(1f, 1.8f, 2.9f)); Sztywny(kop.lok);
                kop.wozki = new Transform[3]; kop.wozkiOsie = new Transform[6]; kop.wanny = new Transform[3]; kop.wegielWozkow = new Transform[3];
                for (int i = 0; i < 3; i++)
                {
                    var w = Przod(Wezel(W, "Wozek", poziom, new Vector3(TX, TY, 55.6f + i * 2.14f), 90, "Wózek " + (i + 1))); kop.wozki[i] = w; for (int q = 0; q < 2; q++) kop.wozkiOsie[2 * i + q] = Wezel(W, "Wozek_os", w, new Vector3(0, .215f, q == 0 ? .42f : -.42f), 90); kop.wanny[i] = Wezel(W, "Wozek_wanna", w, new Vector3(.33f, .60f, 0), 90, "Wanna"); kop.wegielWozkow[i] = Wezel(W, "Wozek_wegiel", kop.wanny[i], Vector3.zero, 90, "Węgiel"); Pudlo(w, new Vector3(0, .75f, 0), new Vector3(1f, 1.3f, 1.9f)); Sztywny(w);
                }
                var lokS = Lampa(kop.lok, new Vector3(0, .78f, 1.5f), LightType.Spot, new Color(1f, .93f, .8f), 30f, urp ? 60f : 2.4f, new Vector3(4, 0, 0)); lokS.spotAngle = 70f; lokS.innerSpotAngle = 25f; var lokT = Lampa(kop.lok, new Vector3(0, 1.1f, -1.5f), LightType.Spot, new Color(1f, .93f, .8f), 20f, urp ? 25f : 1.4f, new Vector3(8, 180, 0)); lokT.spotAngle = 80f; kop.reflektoryLok = new[] { lokS, lokT };

                // ---- szyb
                winda.klatka = Wezel(R, "Klatka", ruch, new Vector3(56f, .06f, -14f), 180); var kl = winda.klatka; Pudlo(kl, new Vector3(0, -.05f, 0), new Vector3(1.5f, .10f, 2.5f)); Pudlo(kl, new Vector3(0, 1.2f, 1.25f), new Vector3(1.5f, 2.4f, .06f)); Pudlo(kl, new Vector3(0, 1.2f, -1.25f), new Vector3(1.5f, 2.4f, .06f)); Pudlo(kl, new Vector3(0, 2.55f, 0), new Vector3(1.5f, .08f, 2.5f)); Sztywny(kl); pod.Add(Lampa(kl, new Vector3(0, 2.2f, .9f), LightType.Point, cieple, 7f, 1f, Vector3.zero));
                winda.bramaDol = Wezel(R, "Brama_Dol", ruch, new Vector3(57.42f, -15f, -14f), 180); winda.bramaGora = Wezel(R, "Brama_Gora", ruch, new Vector3(54.58f, .06f, -14f), 180); foreach (var b in new[] { winda.bramaDol, winda.bramaGora }) { Pudlo(b, new Vector3(0, 1.15f, 0), new Vector3(.08f, 2.3f, 2.6f)); Sztywny(b); }
                winda.kola = new[] { Wezel(R, "Kolo_0", ruch, new Vector3(55.7f, 17.2f, -15.15f), 180), Wezel(R, "Kolo_1", ruch, new Vector3(56.3f, 17.2f, -15.15f), 180) }; winda.beben = Wezel(R, "Beben", ruch, new Vector3(56f, 1.75f, -35.6f), 180); winda.lina = M("Rust"); winda.punktDol = A("Winda_Dol"); winda.punktGora = A("Winda_Gora");
                // strona szybu bez bramy jest zamknięta barierą klatki
                Transform bariera = new GameObject("Bariera szybu").transform; bariera.SetParent(ruch, false); bariera.localPosition = new Vector3(56f, 0, -14f); Pudlo(bariera, new Vector3(1.55f, 1.1f, 0), new Vector3(.1f, 2.2f, 4.2f)); Pudlo(bariera, new Vector3(-1.1f, 1.1f, 1.9f), new Vector3(.9f, 2.2f, 1.1f)); Pudlo(bariera, new Vector3(-1.1f, 1.1f, -1.9f), new Vector3(.9f, 2.2f, 1.1f));

                // ---- silos i waga
                silos.wylot = Punkt("Wylot silosu", "Silos_Wylot"); silos.szczeki = new[] { Wezel(R, "Zasuwa_0", ruch, new Vector3(-2f, 5.62f, 22f), 180), Wezel(R, "Zasuwa_1", ruch, new Vector3(-2f, 5.62f, 22f), 180) }; silos.strumien = Strumien(silos.wylot, Vector3.zero, "Węgiel z silosu", new Vector2(.34f, .42f), Vector2.zero, 3.2f, 190f, .20f, 11); silos.strumien.liczba = 170; silos.pyl = Kurz(silos.wylot, new Vector3(0, -2.2f, 0), .9f, 12f, 1.3f, .22f);
                silos.waga = Punkt("Waga", "Waga"); silos.czerwone = M("SignalRed"); silos.zielone = M("SignalGreen"); silos.swiatloCzerwone = Lampa(A("Waga_Czerwone"), Vector3.zero, LightType.Point, new Color(1f, .08f, .05f), 5f, urp ? 3f : 1.2f, Vector3.zero); silos.swiatloZielone = Lampa(A("Waga_Zielone"), Vector3.zero, LightType.Point, new Color(.1f, 1f, .3f), 5f, urp ? 3f : 1.2f, Vector3.zero); silos.sypanie = Source(silos.wylot, new Vector3(0, -1.5f, 0), "petla_sypanie", 5f, 70f); silos.zdarzenia = Source(silos.wylot, Vector3.zero, null, 5f, 70f); silos.zasuwa = Clip("zasuwa");
                kop.wirnik = Wezel(R, "Wirnik", ruch, new Vector3(62.6f, 1.75f, -4.2f), 180);

                // ---- strumienie, pył, dźwięki
                kop.strumienZaladunek = Strumien(ruch, new Vector3(111.55f, -13.1f, 55.6f), "Węgiel z leja", new Vector2(.28f, .24f), Vector2.zero, .95f, 90f, .15f, 3); kop.strumienWysyp = Strumien(ruch, new Vector3(110.86f, -13.95f, 21.8f), "Węgiel z wózka", new Vector2(.12f, .66f), new Vector2(-1.1f, 0), .72f, 120f, .17f, 5); kop.strumienTasma = Strumien(ruch, new Vector3(106.25f, -12.75f, 21.8f), "Węgiel na taśmę", new Vector2(.10f, .32f), new Vector2(-.25f, 0), .72f, 38f, .12f, 7); kop.strumienTasma.liczba = 50; kop.strumienSilosGora = Strumien(ruch, new Vector3(-1.55f, 14.75f, 22f), "Węgiel do silosu", new Vector2(.08f, .34f), new Vector2(-1.3f, 0), 1.6f, 38f, .12f, 9); kop.strumienSilosGora.liczba = 50;
                kop.pylZaladunek = Kurz(ruch, new Vector3(111.55f, -13.6f, 55.6f), .4f, 8f, .7f, .16f); kop.pylWysyp = Kurz(ruch, new Vector3(110.2f, -14.1f, 21.8f), .6f, 10f, .8f, .2f); kop.pylTasma = Kurz(ruch, new Vector3(106.2f, -13.3f, 21.8f), .3f, 6f, .5f, .12f);
                kop.aKolejka = Source(kop.lok, new Vector3(0, .5f, 0), "petla_kolejka", 4f, 60f); kop.aZdarzenia = Source(kop.lok, new Vector3(0, .8f, -2f), null, 5f, 70f); kop.wozekWysyp = Clip("wozek_wysyp"); kop.wozekZaladunek = Clip("wozek_zaladunek"); kop.szarpniecie = Clip("szarpniecie"); kop.dzwonek = Clip("dzwonek"); kop.mlot = Clip("mlot_pneumatyczny"); kop.wentylatorStop = Clip("wentylator_stop"); kop.aMlot = Source(root.transform, new Vector3(110.5f, -13.5f, 61f), null, 5f, 75f);
                kop.aTasma = Source(root.transform, new Vector3(104f, -13f, 22f), "petla_tasma", 5f, 60f); kop.aTasmaGora = Source(root.transform, new Vector3(2f, 14f, 22f), "petla_tasma", 7f, 80f); kop.aWentylator = Source(root.transform, new Vector3(62.6f, 2.5f, -1f), "petla_wentylator", 6f, 95f); kop.aSypanie = Source(root.transform, new Vector3(108.5f, -13.6f, 21.8f), "petla_sypanie", 3f, 35f);
                winda.dzwiek = Source(root.transform, new Vector3(56f, 1.5f, -14f), null, 5f, 60f); winda.maszyna = Source(root.transform, new Vector3(56f, 2f, -35.6f), "petla_maszyna_wyciagowa", 7f, 90f); winda.dzwonek = Clip("dzwonek"); winda.bramaOtworz = Clip("brama_otworz"); winda.bramaZamknij = Clip("brama_zamknij");

                // ---- światło
                sw.lampyPodZiemia = pod.ToArray(); sw.lampyNaPlacu = plac.ToArray(); foreach (var t in new[] { poziom, zg, kop.kupka, winda.bramaDol }) skaly.AddRange(t.GetComponentsInChildren<Renderer>(true)); sw.podziemie = skaly.ToArray();
                sw.szkloLamp = M("LampMine"); sw.szkloNaPlacu = M("LampYard"); sw.okna = M("MineWindow"); sw.szyb = winda.punktGora; sw.upadowa = Punkt("Upadowa", "Upadowa"); var up = sw.upadowa.localPosition; up.z = 23.1f; sw.upadowa.localPosition = up; if (urp) { sw.mocPodZiemia = 9f; sw.mocNaPlacu = 32f; sw.mocCzolowki = 38f; } sw.krople = Source(root.transform, Vector3.zero, "petla_krople", 1f, 10f, 0f); sw.las = Source(root.transform, Vector3.zero, "petla_las", 1f, 10f, 0f);
                var so = new GameObject("Odbicia pod ziemią"); so.transform.SetParent(root.transform, false); so.transform.localPosition = new Vector3(84f, -9.6f, 24f); var rp = so.AddComponent<ReflectionProbe>(); rp.mode = ReflectionProbeMode.Custom; rp.customBakedTexture = Czarna(); rp.size = new Vector3(76f, 16.5f, 94f); rp.importance = 100; rp.blendDistance = 2f; rp.boxProjection = false;

                // ---- stanowiska górników, koparka, wjazd
                var st = new GameObject("Stanowiska górników").transform; st.SetParent(root.transform, false); foreach (var kv in kotwy) if (kv.Key.StartsWith("Gornik_") || kv.Key == "Maszynista" || kv.Key == "Silos_Operator") { var p = Punkt(kv.Key, kv.Key); p.SetParent(st, true); } var lo = new GameObject("Maszynista_lokomotywy").transform; lo.SetParent(kop.lok, false); lo.localPosition = new Vector3(0, .78f, -1.08f);
                Punkt("Miejsce na koparkę", "Koparka"); Punkt("Połączenie z drogą", "Droga"); Punkt("Brama wjazdowa", "Brama_Wjazd"); Punkt("Brama wyjazdowa", "Brama_Wyjazd");
                // ---- sprzęt i misja
                var rz = new GameObject("Sprzęt").transform; rz.SetParent(root.transform, false); Transform Rzecz(string n, Vector3 v, Vector3 e, bool pudlo) { var plik = AssetDatabase.LoadAssetAtPath<GameObject>(Mod + "KOP_R_" + n + ".fbx"); if (!plik) { Debug.LogError("Brak modelu " + n); return new GameObject(n).transform; } var t = Wezel(plik, n, rz, v, 180, null, .06f, .02f, .004f); t.localRotation = Quaternion.Euler(e); if (pudlo) { var m = t.GetComponentInChildren<MeshFilter>().sharedMesh.bounds; Pudlo(t, new Vector3(-m.center.x, m.center.y, -m.center.z), m.size); } return t; }
                for (int i = 0; i < Ustawienie.GetLength(0); i++) { string n = (string)Ustawienie[i, 0]; var t = Rzecz(n, (Vector3)Ustawienie[i, 1], (Vector3)Ustawienie[i, 2], n == "Beczka" || n == "Wozek_reczny" || n == "Wiadro"); if (((Vector3)Ustawienie[i, 1]).y < -5f) skaly.AddRange(t.GetComponentsInChildren<Renderer>(true)); }
                var skrz = Rzecz("Skrzynia", new Vector3(115.1f, -15f, 57.65f), new Vector3(0, 90, 0), true); var wieko = Wezel(AssetDatabase.LoadAssetAtPath<GameObject>(Mod + "KOP_R_Skrzynia.fbx"), "Skrzynia_wieko", skrz, new Vector3(0f, 0.413f, 0.235f), 180, "Wieko", .06f, .02f, .004f); var pacz = new List<GameObject>(); foreach (float z in new[] { 57.38f, 57.92f }) pacz.Add(Rzecz("Paczka", new Vector3(115.1f, -14.93f, z), Vector3.zero, false).gameObject); var spis = Rzecz("Lista", new Vector3(79.75f, -14.11f, -6.5f), new Vector3(0, 25, 0), false); foreach (var t in new[] { skrz, pacz[0].transform, pacz[1].transform, spis }) skaly.AddRange(t.GetComponentsInChildren<Renderer>(true)); sw.podziemie = skaly.ToArray();
                var mis = root.AddComponent<KopalniaMisja>(); mis.szyb = winda.punktGora; mis.lista = spis; mis.skrzynia = skrz; mis.wieko = wieko; mis.towar = pacz.ToArray(); mis.wyjscie = sw.upadowa; var wyj = new GameObject("Koniec misji").transform; wyj.SetParent(root.transform, false); wyj.localPosition = new Vector3(-34f, 0, -74f); mis.wyjazd = wyj; mis.zrodlo = Source(root.transform, Vector3.zero, null, 12f, 260f); mis.alarm = Source(root.transform, new Vector3(108f, -12.5f, 24f), "dzwonek_ciagly", 8f, 130f); mis.papier = Clip("papier"); mis.skrzyniaOtworz = Clip("skrzynia_otworz"); mis.wstrzas = Clip("wstrzas"); mis.wybuch = Clip("wybuch");
                mis.odpryski = Strumien(root.transform, new Vector3(84, -12, -14), "Odpryski ze stropu", new Vector2(1.3f, 1.3f), Vector2.zero, 3.1f, 55f, .14f, 13); mis.odpryski.material = M("RockWall"); SteamPlume Chmura(Vector3 v, float r, float w) { var c = Kurz(root.transform, v, r, 16f, 2.6f, .5f); c.exitSpeed = w; c.lifetime = 9f; c.growth = 4.5f; c.buoyancy = .5f; c.transform.name = "Kurz po wybuchu"; return c; } mis.kurzPoWybuchu = new[] { Chmura(new Vector3(50.5f, 1.8f, 23.1f), 1.8f, 3f), Chmura(new Vector3(56f, 2f, -14f), 1.9f, 4.5f) };

                var saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath); AssetDatabase.SaveAssets(); return saved;
            }
            finally { Object.DestroyImmediate(root); }
        }

        static Cubemap Czarna()
        {
            const string p = Root + "Materials/KOP_ciemno.cubemap"; var c = AssetDatabase.LoadAssetAtPath<Cubemap>(p); if (c) return c; c = new Cubemap(16, TextureFormat.RGBA32, true); var px = new Color[256]; for (int i = 0; i < 256; i++) px[i] = new Color(.022f, .018f, .014f, 1f); foreach (CubemapFace f in new[] { CubemapFace.PositiveX, CubemapFace.NegativeX, CubemapFace.PositiveY, CubemapFace.NegativeY, CubemapFace.PositiveZ, CubemapFace.NegativeZ }) c.SetPixels(px, f); c.Apply(true); AssetDatabase.CreateAsset(c, p); return c;
        }

        // ------------------------------------------------------------------ teren
        /// <summary>Zarys placu i drogi w układzie kopalni (x, z).</summary>
        static readonly Vector2[] Zarys = { new Vector2(-27, -38), new Vector2(20, -38), new Vector2(40, -43), new Vector2(66, -43), new Vector2(66, 10), new Vector2(52, 16), new Vector2(52, 33), new Vector2(30, 33), new Vector2(12, 31), new Vector2(-16, 31), new Vector2(-27, 14) };
        static readonly Vector2[] Pas = { new Vector2(-30.5f, -78), new Vector2(-30.5f, 8), new Vector2(-16.5f, 22), new Vector2(12, 22), new Vector2(26, 8), new Vector2(26, -40), new Vector2(12, -54), new Vector2(-20, -54), new Vector2(-34, -68), new Vector2(-34, -78) };
        static float DoOdcinka(Vector2 p, Vector2 a, Vector2 b) { Vector2 d = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(1e-6f, d.sqrMagnitude)); return (p - a - d * t).magnitude; }
        /// <summary>Odległość od placu i drogi, ujemna w środku.</summary>
        static float Odleglosc(Vector2 p)
        {
            bool w = false; float d = 1e9f; int n = Zarys.Length; for (int i = 0, j = n - 1; i < n; j = i++) { Vector2 a = Zarys[i], b = Zarys[j]; if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) w = !w; d = Mathf.Min(d, DoOdcinka(p, a, b)); } if (w) d = -d;
            for (int i = 1; i < Pas.Length; i++) d = Mathf.Min(d, DoOdcinka(p, Pas[i - 1], Pas[i]) - 4.2f);
            d = Mathf.Min(d, Mathf.Max(Mathf.Abs(p.x - 64f) - 15f, Mathf.Abs(p.y - 22.8f) - 12.6f)); return d;      // nasyp nad upadową też stoi na równym
        }
        static bool Otwor(Vector2 p) { return (p.x > 50.5f && p.x < 70f && p.y > 20.2f && p.y < 26f) || (p - new Vector2(56f, -14f)).magnitude < 2.7f; }

        public static bool DopasujTeren(Terrain t, Transform k)
        {
            if (!t || !t.terrainData) return false; var d = t.terrainData; Vector3 o = t.transform.position, s = d.size; float K = k.lossyScale.y; const float skarpa = 22f;
            float r = 150f * K; if (o.x > k.position.x + r || o.z > k.position.z + r || o.x + s.x < k.position.x - r || o.z + s.z < k.position.z - r) return false; Undo.RegisterCompleteObjectUndo(d, "Teren pod kopalnią");
            Vector2 W(float x, float z) { Vector3 q = k.InverseTransformPoint(new Vector3(x, k.position.y, z)); return new Vector2(q.x, q.z); }
            int n = d.heightmapResolution; var h = d.GetHeights(0, 0, n, n); float poziom = (k.position.y - o.y) / s.y, rowek = .12f * K / s.y; bool zmiana = false;
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
            {
                float e = Odleglosc(W(o.x + j * s.x / (n - 1), o.z + i * s.z / (n - 1))); if (e > skarpa) continue; float cel = poziom - rowek * Mathf.Clamp01(.35f - e * .5f); float w = e <= 1f ? 1f : Mathf.SmoothStep(1f, 0f, (e - 1f) / (skarpa - 1f)); h[i, j] = Mathf.Clamp01(Mathf.Lerp(h[i, j], cel, w)); zmiana = true;
            }
            if (!zmiana) return false; d.SetHeights(0, 0, h);
            int m = d.holesResolution; var dz = d.GetHoles(0, 0, m, m); for (int i = 0; i < m; i++) for (int j = 0; j < m; j++) if (Otwor(W(o.x + (j + .5f) * s.x / m, o.z + (i + .5f) * s.z / m))) dz[i, j] = false; d.SetHoles(0, 0, dz);
            var drzewa = new List<TreeInstance>(d.treeInstances); int bylo = drzewa.Count; drzewa.RemoveAll(q => Odleglosc(W(o.x + q.position.x * s.x, o.z + q.position.z * s.z)) < 3.5f); if (drzewa.Count != bylo) d.SetTreeInstances(drzewa.ToArray(), true);
            for (int l = 0; l < d.detailPrototypes.Length; l++) { var g = d.GetDetailLayer(0, 0, d.detailWidth, d.detailHeight, l); for (int i = 0; i < d.detailHeight; i++) for (int j = 0; j < d.detailWidth; j++) if (g[i, j] > 0 && Odleglosc(W(o.x + (j + .5f) * s.x / d.detailWidth, o.z + (i + .5f) * s.z / d.detailHeight)) < 1f) g[i, j] = 0; d.SetDetailLayer(0, 0, l, g); }
            t.Flush(); EditorUtility.SetDirty(d); return true;
        }

        // ------------------------------------------------------------------ kontrola
        public static string Sprawdz(Transform k)
        {
            var b = new StringBuilder(); float K = k.lossyScale.y; int zle = 0; Physics.SyncTransforms(); void Wiersz(bool ok, string s) { b.AppendLine((ok ? "OK     " : "POPRAW ") + s); if (!ok) zle++; } bool Obcy(Collider c) { return c && !c.transform.IsChildOf(k); } Vector3 P(float x, float y, float z) { return k.TransformPoint(new Vector3(x, y, z)); }
            Wiersz(Vector3.Angle(k.up, Vector3.up) < .1f, "kopalnia stoi w pionie (obrót tylko wokół osi Y)"); Vector3 sk = k.lossyScale; Wiersz(Mathf.Abs(sk.x - sk.y) < .001f && Mathf.Abs(sk.y - sk.z) < .001f, "skala równa w trzech osiach: " + K.ToString("0.###"));
            float nad = 0f, pod = 0f; foreach (var q in new[] { new Vector2(-20, -20), new Vector2(0, -25), new Vector2(20, 0), new Vector2(40, -25), new Vector2(45, 5), new Vector2(-10, 10), new Vector2(-30.5f, -60), new Vector2(0, -54) }) foreach (var h in Physics.RaycastAll(P(q.x, 30, q.y), Vector3.down, 60f * K)) if (Obcy(h.collider)) { float y = k.InverseTransformPoint(h.point).y; if (h.collider is TerrainCollider || h.normal.y > .5f) { nad = Mathf.Max(nad, y); pod = Mathf.Min(pod, y); } }
            Wiersz(nad < .03f, "teren nie wystaje ponad plac (najwyżej " + (nad * 100f).ToString("0") + " cm)"); Wiersz(pod > -.6f, "teren nie opada pod placem (najniżej " + (pod * 100f).ToString("0") + " cm)");
            bool dziura(float x, float z, float dno) { foreach (var h in Physics.RaycastAll(P(x, 8, z), Vector3.down, 22f * K)) if (Obcy(h.collider) && k.InverseTransformPoint(h.point).y > dno) return false; return true; }
            Wiersz(dziura(56f, -12.2f, -14f) && dziura(54.2f, -14f, -14f), "otwór w terenie nad szybem (x 56, z -14, promień 2,7 m)"); Wiersz(dziura(56f, 22f, -14f) && dziura(60f, 24.5f, -14f) && dziura(66f, 23f, -14f), "otwór w terenie nad upadową (x 50,5-70, z 20,2-26)");
            var obce = new HashSet<string>(); for (int i = 1; i < Pas.Length; i++) { Vector2 a = Pas[i - 1], c = Pas[i], m = (a + c) * .5f, dd = c - a; foreach (var h in Physics.OverlapBox(P(m.x, 2.4f, m.y), new Vector3(1.9f, 2f, dd.magnitude * .5f) * K, k.rotation * Quaternion.LookRotation(new Vector3(dd.x, 0, dd.y)), ~0, QueryTriggerInteraction.Ignore)) if (Obcy(h) && !(h is TerrainCollider) && !h.GetComponentInParent<CoalTruck>()) obce.Add(h.name); } Wiersz(obce.Count == 0, obce.Count == 0 ? "pas dla ciężarówki wolny" : "na pasie dla ciężarówki stoi: " + string.Join(", ", new List<string>(obce).GetRange(0, Mathf.Min(6, obce.Count)).ToArray()));
            obce.Clear(); foreach (var q in new[] { new Vector3(84, -13, -14), new Vector3(112, -13, 24), new Vector3(80, -7.5f, 23) }) foreach (var h in Physics.OverlapBox(k.TransformPoint(q), (q.y > -10 ? new Vector3(28, 7, 3) : q.x < 100 ? new Vector3(30, 2.2f, 4) : new Vector3(4, 2.2f, 40)) * K, k.rotation, ~0, QueryTriggerInteraction.Ignore)) if (Obcy(h) && !(h is TerrainCollider) && !(h is CharacterController)) obce.Add(h.name); Wiersz(obce.Count == 0, obce.Count == 0 ? "pod ziemią nic obcego" : "w chodnikach tkwi: " + string.Join(", ", new List<string>(obce).GetRange(0, Mathf.Min(6, obce.Count)).ToArray()));
            float droga = float.NaN; foreach (var h in Physics.RaycastAll(P(-32.25f, 10, -79.5f), Vector3.down, 40f * K)) if (Obcy(h.collider)) { float y = k.InverseTransformPoint(h.point).y; if (float.IsNaN(droga) || y > droga) droga = y; } Wiersz(!float.IsNaN(droga) && Mathf.Abs(droga) < .15f, float.IsNaN(droga) ? "za końcem drogi (x -32,25, z -78) nie ma podłoża: doprowadź tam drogę" : "droga dochodzi równo (różnica " + (droga * 100f).ToString("0") + " cm)");
            b.Insert(0, zle == 0 ? "Wszystko w porządku.\n\n" : "Do poprawy: " + zle + "\n\n"); return b.ToString();
        }

        // ------------------------------------------------------------------ ciężarówka i scena demo
        static GameObject DodajCiezarowke(Transform k)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(EC + "Ciezarowka_BRAXHORN.prefab"); if (!p) { EditorUtility.DisplayDialog(Title, "Nie ma prefabu ciężarówki. Najpierw: Tools > Elektrociepłownia > Przebuduj prefab i materiały.", "OK"); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(p); go.name = "Ciężarówka: kurs z węglem"; go.transform.localScale = Vector3.one * k.lossyScale.y; go.transform.SetPositionAndRotation(k.TransformPoint(new Vector3(-30.5f, .05f, -62f)), k.rotation); var c = go.GetComponent<CoalTruck>(); c.autoRun = false; var kurs = go.AddComponent<KursWegla>(); kurs.truck = c; kurs.kopalnia = k; kurs.silos = k.GetComponent<KopalniaSilos>(); return go;
        }

        static void BuildScene()
        {
            var prefab = BuildPrefab(); var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var sunGo = new GameObject("Słońce / księżyc"); var sun = sunGo.AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.intensity = 1.1f; sunGo.transform.rotation = Quaternion.Euler(34, 200, 0); RenderSettings.sun = sun; var niebo = AssetDatabase.LoadAssetAtPath<Material>(EC + "Materials/EC_Sky.mat"); if (niebo) RenderSettings.skybox = niebo;
            var pora = new GameObject("Pora dnia").AddComponent<PlantNight>(); pora.sun = sun; pora.hour = 10f;
            // teren demo: lekko pofałdowana polana, wyrównana i wycięta tym samym narzędziem, którego użyjesz w grze
            var td = new TerrainData { heightmapResolution = 513, size = new Vector3(420, 40, 420) }; var h = new float[513, 513]; for (int i = 0; i < 513; i++) for (int j = 0; j < 513; j++) h[i, j] = .45f + .10f * Mathf.PerlinNoise(i * .012f, j * .012f) + .02f * Mathf.PerlinNoise(i * .07f + 9, j * .07f); td.SetHeights(0, 0, h);
            var lw = new TerrainLayer { diffuseTexture = T("ForestFloor_BaseColor.jpg"), normalMapTexture = T("ForestFloor_Normal.jpg"), tileSize = new Vector2(4, 4) }; AssetDatabase.DeleteAsset(Root + "Demo_warstwa.terrainlayer"); AssetDatabase.DeleteAsset(Root + "Demo_teren.asset"); AssetDatabase.CreateAsset(lw, Root + "Demo_warstwa.terrainlayer"); AssetDatabase.CreateAsset(td, Root + "Demo_teren.asset"); td.terrainLayers = new[] { lw };
            var ter = Terrain.CreateTerrainGameObject(td).GetComponent<Terrain>(); ter.transform.position = new Vector3(-200, -20, -210); if (urp) { var tl = Shader.Find("Universal Render Pipeline/Terrain/Lit"); if (tl) { var tm = Asset(Root + "Materials/KOP_Teren.mat", tl); ter.materialTemplate = tm; } }
            var k = (GameObject)PrefabUtility.InstantiatePrefab(prefab); k.transform.position = Vector3.zero; DopasujTeren(ter, k.transform);
            var player = new GameObject("Gracz (demo)") { tag = "Player" }; player.transform.position = new Vector3(-35.5f, .3f, -70); player.transform.rotation = Quaternion.Euler(0, 10, 0); var cc = player.AddComponent<CharacterController>(); cc.height = 1.8f; cc.radius = .3f; cc.center = new Vector3(0, .9f, 0); cc.stepOffset = .4f; cc.slopeLimit = 50f;
            var head = new GameObject("Kamera") { tag = "MainCamera" }; head.transform.SetParent(player.transform, false); head.transform.localPosition = new Vector3(0, 1.68f, 0); var cam = head.AddComponent<Camera>(); cam.fieldOfView = 65f; cam.nearClipPlane = .1f; cam.farClipPlane = 3000f; cam.allowHDR = true; head.AddComponent<AudioListener>(); var demo = player.AddComponent<DemoPlayer>(); demo.head = head.transform; var kroki = new List<AudioClip>(); for (int i = 1; i < 5; i++) { var q = AssetDatabase.LoadAssetAtPath<AudioClip>(EC + "Audio/krok_" + i + ".wav"); if (q) kroki.Add(q); } demo.steps = kroki.ToArray();
            DodajCiezarowke(k.transform); var p = AssetDatabase.LoadAssetAtPath<GameObject>(EC + "Ciezarowka_BRAXHORN.prefab"); if (p) { var g = (GameObject)PrefabUtility.InstantiatePrefab(p); g.name = "Ciężarówka do jazdy"; g.transform.SetPositionAndRotation(new Vector3(39f, .05f, 4f), Quaternion.Euler(0, 205, 0)); var mi = k.GetComponent<KopalniaMisja>(); mi.ciezarowka = g.GetComponent<CoalTruck>(); mi.startNaPlay = true; }
            EditorSceneManager.SaveScene(scene, ScenePath); Selection.activeGameObject = k; EditorUtility.DisplayDialog(Title, "Scena gotowa: " + ScenePath + "\n\nPlay: WASD i mysz albo pad, E (pad Y) użyj, N dzień/noc.\nSzyb stoi na wschodzie placu: wejdź do klatki i zjedź na dół.\n\n" + Sprawdz(k.transform), "OK");
        }
    }
}
