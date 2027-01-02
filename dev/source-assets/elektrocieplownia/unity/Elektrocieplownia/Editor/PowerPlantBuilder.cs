using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Elektrocieplownia.EditorTools
{
    /// <summary>Ustawia import, tworzy materiały pod aktywny render pipeline, składa prefab i scenę z misją.</summary>
    public static class PowerPlantBuilder
    {
        const string Root = "Assets/Elektrocieplownia/", Tex = Root + "Textures/", Mod = Root + "Models/", Mat = Root + "Materials/", Aud = Root + "Audio/";
        const string TruckPath_ = Root + "Ciezarowka_BRAXHORN.prefab", PrefabPath = Root + "Elektrocieplownia.prefab", ScenePath = Root + "Demo_MisjaNocna.unity", Title = "Elektrociepłownia";
        static bool urp; static string error;

        struct Def
        {
            public string name, tex; public Color tint; public float metallic, smooth; public Color emission; public Vector2 detail; public float bump, alpha;
            public Def(string n, string t, float r = 1, float g = 1, float b = 1, float bump = 1) { name = n; tex = t; tint = new Color(r, g, b); metallic = 0; smooth = 1; emission = Color.black; detail = Vector2.zero; this.bump = bump; alpha = 1f; }
            public static Def Flat(string n, float r, float g, float b, float smooth, Color? e = null) { var d = new Def(n, null, r, g, b); d.smooth = smooth; d.emission = e ?? Color.black; return d; }
            /// <summary>Szkło: prześwituje, ale zachowuje pełne odbicia i nie rzuca cienia do środka.</summary>
            public Def Alpha(float v) { alpha = v; return this; }
            public Def Smooth(float v) { smooth = v; return this; }
            public Def Metal(float v) { metallic = v; return this; }
            public Def Detail(float x, float y) { detail = new Vector2(x, y); return this; }
        }

        // Kolory liniowe z modelu źródłowego; Lin() zamienia je na wartości widoczne w Inspectorze.
        static readonly Def[] Defs =
        {
            new Def("Concrete", "Concrete"), new Def("ConcreteDark", "Concrete", .42f, .41f, .40f), new Def("Chimney", "Chimney").Detail(15, 51), new Def("CoolingTower", "CoolingTower").Detail(13, 22),
            new Def("CladdingLight", "Cladding"), new Def("CladdingBlue", "Cladding", .20f, .34f, .46f), new Def("CladdingDark", "Cladding", .33f, .36f, .38f),
            new Def("Windows", "Windows"), new Def("Insulation", "Insulation"), new Def("SteelGrey", "Steel", .62f, .65f, .67f), new Def("SteelYellow", "Steel", .95f, .66f, .08f),
            new Def("SteelGreen", "Steel", .24f, .40f, .33f), new Def("SteelRed", "Steel", .62f, .13f, .09f), new Def("Asphalt", "Asphalt"), new Def("Gravel", "Gravel", 1, 1, 1, 1.2f), new Def("Coal", "Coal", 1, 1, 1, 1.3f),
            new Def("TruckPaint", "TruckPaint", .060f, .068f, .077f), new Def("TruckGreen", "TruckPaint", .20f, .62f, .05f), new Def("TruckTub", "Steel", .13f, .14f, .15f), new Def("TruckDecals", "TruckDecals"), new Def("TruckMark", "TruckDecals").Smooth(.93f), new Def("GrilleMesh", "GrilleMesh").Smooth(.65f),
            new Def("Brick", "Brick"), new Def("Grass", "Grass"), new Def("Signs", "Signs"), new Def("Trees", "Trees"),
            Def.Flat("Void", .006f, .006f, .007f, .1f), Def.Flat("Ceramic", .16f, .07f, .045f, .75f), Def.Flat("RoadPaint", .62f, .62f, .58f, .3f), Def.Flat("Glass", .02f, .028f, .03f, .95f),
            Def.Flat("LampGlass", .9f, .85f, .75f, .6f, new Color(.01f, .01f, .01f)), Def.Flat("BeaconGlass", .45f, .02f, .015f, .85f, new Color(.01f, 0, 0)), Def.Flat("ScreenGlow", .02f, .03f, .03f, .8f, new Color(.5f, 1.4f, 1.1f)),
            new Def("Rubber", "RubberWorn", 0.085f, 0.083f, 0.08f), new Def("PlasticBlack", "CabLeather", 0.056f, 0.056f, 0.06f), Def.Flat("Alu", .58f, .60f, .62f, .68f).Metal(1f), Def.Flat("TruckGlass", .020f, .030f, .028f, .97f).Alpha(.14f), Def.Flat("TruckGlassFar", .012f, .016f, .018f, .96f), Def.Flat("GlassSmoke", .010f, .011f, .012f, .90f).Alpha(.80f),
            Def.Flat("GlossBlack", .008f, .008f, .009f, .93f), Def.Flat("Chrome", .82f, .83f, .85f, .93f).Metal(1f), Def.Flat("AluPolished", .74f, .75f, .77f, .86f).Metal(1f), Def.Flat("Mirror", .80f, .82f, .84f, .985f).Metal(1f), new Def("CabDark", "CabLeather", 0.19f, 0.195f, 0.205f), new Def("CabTrim", "CabLiner", 1f, 0.97f, 0.9f), new Def("CabSeat", "CabCloth", 0.5f, 0.51f, 0.54f),
            Def.Flat("LampLens", .62f, .68f, .74f, .97f, new Color(.01f, .01f, .01f)).Metal(.25f), Def.Flat("LampCover", .90f, .93f, .95f, .98f).Alpha(.03f), Def.Flat("LampBlack", .012f, .012f, .013f, .80f), Def.Flat("LampTrim", .20f, .21f, .22f, .80f).Metal(1f),
            Def.Flat("TruckHead", .75f, .77f, .78f, .9f, new Color(.01f, .01f, .01f)), Def.Flat("TruckTail", .42f, .012f, .010f, .85f, new Color(.01f, 0, 0)), Def.Flat("TruckAmber", .72f, .25f, .02f, .85f, new Color(.01f, .004f, 0)), Def.Flat("TruckReverse", .70f, .72f, .74f, .85f, new Color(.01f, .01f, .01f)),
            Def.Flat("LampHigh", .62f, .68f, .74f, .97f, new Color(.01f, .01f, .01f)).Metal(.25f), Def.Flat("LampFog", .62f, .68f, .74f, .97f, new Color(.01f, .01f, .01f)).Metal(.25f), Def.Flat("LampWork", .62f, .68f, .74f, .97f, new Color(.01f, .01f, .01f)).Metal(.25f), Def.Flat("TruckStop", .42f, .012f, .010f, .85f, new Color(.01f, 0, 0)),
            Def.Flat("TruckBlinkL", .72f, .25f, .02f, .85f, new Color(.01f, .004f, 0)), Def.Flat("TruckBlinkR", .72f, .25f, .02f, .85f, new Color(.01f, .004f, 0)), Def.Flat("TruckBeacon", .72f, .25f, .02f, .85f, new Color(.01f, .004f, 0)),
            Def.Flat("MirrorL", .80f, .82f, .84f, .985f, new Color(.001f, .001f, .001f)).Metal(1f), Def.Flat("MirrorR", .80f, .82f, .84f, .985f, new Color(.001f, .001f, .001f)).Metal(1f), Def.Flat("ScreenDash", .01f, .01f, .01f, .9f, new Color(.01f, .01f, .01f)), Def.Flat("ScreenMid", .01f, .01f, .01f, .9f, new Color(.01f, .01f, .01f))
        };

        // ------------------------------------------------------------------ menu
        [MenuItem("Tools/Elektrociepłownia/Zbuduj scenę demo z misją", priority = 1)]
        static void MenuScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (Prepare()) Run(BuildScene);
        }

        [MenuItem("Tools/Elektrociepłownia/Wstaw do otwartej sceny", priority = 2)]
        static void MenuInsert()
        {
            if (!Prepare()) return;
            Run(() =>
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath); if (!prefab) prefab = BuildPrefab();
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab); Undo.RegisterCreatedObjectUndo(go, "Elektrociepłownia");
                var n = go.GetComponent<PlantNight>(); n.controlSun = false; n.sun = RenderSettings.sun ? RenderSettings.sun : BrightestSun();
                go.GetComponent<PowerPlantMission>().startOnPlay = false; go.GetComponent<PowerPlantMission>().showHud = false;
                // pola, droga i drzewa to tło sceny demo, na mapie gry przykryłyby miasto
                foreach (Transform t in go.transform) if (t.name == "Surroundings" || t.name == "TreeBelts") t.gameObject.SetActive(false);
                Selection.activeGameObject = go; EditorSceneManager.MarkSceneDirty(go.scene);
            });
        }

        [MenuItem("Tools/Elektrociepłownia/Wstaw samą ciężarówkę", priority = 3)]
        static void MenuTruck() { if (Prepare()) Run(() => { var go = (GameObject)PrefabUtility.InstantiatePrefab(BuildTruck()); Undo.RegisterCreatedObjectUndo(go, "Ciężarówka"); Selection.activeGameObject = go; EditorSceneManager.MarkSceneDirty(go.scene); }); }

#if BRAXHORN_MIASTO
        /// <summary>Ciężarówka jako auto miasta: wsiada się do niej przyciskiem AKCJA, tak jak do pozostałych.</summary>
        [MenuItem("Tools/Elektrociepłownia/Wstaw ciężarówkę jako auto miasta", priority = 4)]
        static void MenuCityTruck()
        {
            if (Prepare()) Run(() =>
            {
                var prefab = BuildTruck(); float K = BraxClaudeOsiedle.K; Vector3 p = SceneView.lastActiveSceneView ? SceneView.lastActiveSceneView.pivot : Vector3.zero; RaycastHit h; if (Physics.Raycast(p + Vector3.up * 50f * K, Vector3.down, out h, 200f * K)) p = h.point;
                var go = CiezarowkaWMiescie.Postaw(prefab, null, p, 0f, K); Undo.RegisterCreatedObjectUndo(go, "Ciężarówka miasta"); Selection.activeGameObject = go; EditorSceneManager.MarkSceneDirty(go.scene);
            });
        }
#endif

        [MenuItem("Tools/Elektrociepłownia/Przebuduj prefab i materiały", priority = 4)]
        static void MenuPrefab() { if (Prepare()) Run(() => BuildPrefab()); }

        [MenuItem("Tools/Elektrociepłownia/Tekstury 4K", priority = 20)] static void Tex4() { Run(() => Textures(4096)); }
        [MenuItem("Tools/Elektrociepłownia/Tekstury 2K (4x mniej pamięci)", priority = 21)] static void Tex2() { Run(() => Textures(2048)); }

        static void Run(System.Action a) { try { a(); } finally { EditorUtility.ClearProgressBar(); AssetDatabase.SaveAssets(); } }

        static bool Prepare()
        {
            var rp = GraphicsSettings.currentRenderPipeline; string n = rp ? rp.GetType().Name : ""; urp = n.Contains("Universal"); error = null;
            if (rp && !urp) { EditorUtility.DisplayDialog(Title, "Paczka obsługuje URP i Built-in. Ten projekt używa: " + n + ".", "OK"); return false; }
            Run(() => { Textures(0); Sounds(); Materials(); Models(); });
            if (error != null) { EditorUtility.DisplayDialog(Title, error, "OK"); return false; }
            return true;
        }

        // ------------------------------------------------------------------ import
        /// <param name="size">0 = zostaw wybraną rozdzielczość (domyślnie 4096)</param>
        static void Textures(int size)
        {
            var files = Directory.GetFiles(Tex);
            for (int i = 0; i < files.Length; i++)
            {
                string f = files[i].Replace('\\', '/'); if (f.EndsWith(".meta")) continue;
                EditorUtility.DisplayProgressBar(Title, "Tekstury: " + Path.GetFileName(f), i / (float)files.Length);
                var t = AssetImporter.GetAtPath(f) as TextureImporter; if (!t) continue;
                const string mark = "EC4K"; bool done = t.userData == mark; int want = size > 0 ? size : done ? t.maxTextureSize : 4096;
                if (done && t.maxTextureSize == want) continue;
                bool normal = f.Contains("_Normal"), linear = f.Contains("_Mask") || f.Contains("SteamAtlas");
                t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                t.sRGBTexture = !normal && !linear; t.maxTextureSize = want; t.mipmapEnabled = true; t.anisoLevel = 8; t.streamingMipmaps = true;
                t.textureCompression = TextureImporterCompression.CompressedHQ; t.wrapMode = f.Contains("SteamAtlas") || f.Contains("Trees") || f.Contains("Glow") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                if (f.Contains("Trees")) { t.alphaIsTransparency = true; t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = .4f; }
                t.userData = mark; t.SaveAndReimport();
            }
        }

        static void Sounds()
        {
            foreach (var file in Directory.GetFiles(Aud, "*.wav"))
            {
                var a = AssetImporter.GetAtPath(file.Replace('\\', '/')) as AudioImporter; if (!a || a.userData == "EC") continue;
                bool loop = file.Contains("petla"); var s = a.defaultSampleSettings; s.loadType = loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = loop ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM; s.quality = .7f; a.defaultSampleSettings = s; a.userData = "EC"; a.SaveAndReimport();
            }
        }

        static AudioClip Clip(string n) { var c = AssetDatabase.LoadAssetAtPath<AudioClip>(Aud + n + ".wav"); if (!c) Debug.LogWarning("Brak dźwięku " + n); return c; }

        static AudioSource Source(Transform parent, Vector3 local, string clip, float blend)
        {
            var g = new GameObject("Dźwięk" + (clip == null ? "" : ": " + clip)); g.transform.SetParent(parent, false); g.transform.localPosition = local;
            var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = blend; a.dopplerLevel = 0f; a.priority = 100; if (clip != null) a.clip = Clip(clip); return a;
        }

        /// <summary>Rozstawia źródła dźwięku. Pozycje są w układzie danego modelu.</summary>
        static void Audio(GameObject root, Dictionary<string, GameObject> mod, List<KeyValuePair<string, SteamPlume>> steam)
        {
            var pa = root.AddComponent<PlantAudio>();
            System.Action<Transform, Vector3, string, PlantSoundKind, float, float, float, float, SteamPlume, bool> add = (p, v, c, k, vol, min, max, pitch, pl, ind) =>
                pa.sounds.Add(new PlantAudio.Sound { source = Source(p, v, c, k == PlantSoundKind.Wiatr ? 0f : 1f), kind = k, volume = vol, minDistance = min, maxDistance = max, pitch = pitch, plume = pl, indoor = ind });
            add(root.transform, Vector3.zero, "petla_wiatr", PlantSoundKind.Wiatr, .75f, 1, 10, 1f, null, false);
            GameObject g;
            if (mod.TryGetValue("TurbineHall", out g))
            {
                pa.hall = g.transform;
                add(g.transform, new Vector3(22, 5, 0), "petla_maszynownia", PlantSoundKind.Zasilanie, .8f, 14, 130, 1f, null, true); add(g.transform, new Vector3(-20, 5, 0), "petla_maszynownia", PlantSoundKind.Zasilanie, .8f, 14, 130, 1.03f, null, true);
                add(g.transform, new Vector3(27, 3, 24.5f), "petla_transformator", PlantSoundKind.Zasilanie, .5f, 4, 55, 1f, null, false); add(g.transform, new Vector3(-15, 3, 24.5f), "petla_transformator", PlantSoundKind.Zasilanie, .5f, 4, 55, 1f, null, false);
            }
            if (mod.TryGetValue("Switchyard", out g)) add(g.transform, new Vector3(0, 3, -14), "petla_transformator", PlantSoundKind.Zasilanie, .7f, 9, 80, 1f, null, false);
            if (mod.TryGetValue("CoolingTower", out g)) add(g.transform, new Vector3(0, 4, 0), "petla_chlodnia_woda", PlantSoundKind.Stale, .8f, 42, 260, 1f, null, false);
            foreach (var s in steam)
            {
                if (s.Key == "PipeBridge") add(s.Value.transform, Vector3.zero, "petla_syk_pary", PlantSoundKind.Para, 1f, 4, 75, 1f, s.Value, false);
                else if (s.Key == "BoilerHouse") add(s.Value.transform, Vector3.zero, "petla_syk_pary", PlantSoundKind.Para, .7f, 9, 170, .8f, s.Value, false);
                else if (s.Key != "CoolingTower") add(s.Value.transform, Vector3.zero, "petla_komin_para", PlantSoundKind.Para, .8f, 30, 420, s.Key == "Chimney_A" ? .9f : 1f, s.Value, false);
            }
            pa.events = Source(root.transform, Vector3.zero, null, 0f);
            if (mod.TryGetValue("BoilerHouse", out g)) pa.siren = Source(g.transform, new Vector3(0, 62, 0), "petla_syrena", 1f);
            pa.valve = Clip("zawor"); pa.powerOff = Clip("zasilanie_wylacz"); pa.powerOn = Clip("zasilanie_wlacz"); pa.objectiveDone = Clip("cel_zaliczony");
        }

        static Texture2D T(string n) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + n); if (!t) error = "Brakuje tekstury " + n + ". Zaimportuj paczkę jeszcze raz."; return t; }
        static Color Lin(Color c) { var g = c.gamma; g.a = 1; return g; }

        static void Materials()
        {
            Directory.CreateDirectory(Mat); AssetDatabase.Refresh();
            var lit = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard"); if (!lit) { error = "Nie znaleziono shadera Lit dla tego pipeline'u."; return; }
            foreach (var d in Defs)
            {
                EditorUtility.DisplayProgressBar(Title, "Materiał: " + d.name, .5f);
                var m = Asset(Mat + "EC_" + d.name + ".mat", lit); m.enableInstancing = true;
                string baseMap = urp ? "_BaseMap" : "_MainTex", baseCol = urp ? "_BaseColor" : "_Color", gloss = urp ? "_Smoothness" : "_Glossiness";
                var tint = Lin(d.tint); tint.a = d.alpha; m.SetColor(baseCol, tint); m.SetFloat("_Metallic", d.metallic); if (d.alpha < 1f) Glass(m);
                bool plates = d.tex == "Signs" || d.tex == "TruckDecals", mesh = d.tex == "GrilleMesh", mapped = d.tex != null && !plates && !mesh && d.tex != "Trees";
                if (d.tex == "Trees") { Cutout(m); m.SetTexture(baseMap, T("Trees.png")); m.SetFloat(gloss, .1f); }
                else if (plates) { m.SetTexture(baseMap, T(d.tex + "_BaseColor.jpg")); m.SetFloat(gloss, d.smooth < 1f ? d.smooth : .5f); }
                else if (mesh) { m.SetTexture(baseMap, T("GrilleMesh_BaseColor.jpg")); m.SetTexture("_BumpMap", T("GrilleMesh_Normal.jpg")); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP"); m.SetFloat(gloss, d.smooth); }
                else if (!mapped) m.SetFloat(gloss, d.smooth);
                if (mapped)
                {
                    m.SetTexture(baseMap, T(d.tex + "_BaseColor.jpg")); m.SetTexture("_BumpMap", T(d.tex + "_Normal.jpg")); m.SetFloat("_BumpScale", d.bump); m.EnableKeyword("_NORMALMAP");
                    var mask = T(d.tex + "_Mask.png"); m.SetTexture("_MetallicGlossMap", mask); m.SetTexture("_OcclusionMap", mask); m.SetFloat("_OcclusionStrength", .8f);
                    if (urp) { m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.EnableKeyword("_OCCLUSIONMAP"); m.SetFloat("_Smoothness", 1f); m.SetFloat("_SmoothnessTextureChannel", 0f); }
                    else { m.EnableKeyword("_METALLICGLOSSMAP"); m.SetFloat("_GlossMapScale", 1f); }
                    if (d.detail != Vector2.zero)
                    {
                        m.SetTexture("_DetailAlbedoMap", T("Concrete_BaseColor.jpg")); m.SetTextureScale("_DetailAlbedoMap", d.detail); m.SetTexture("_DetailNormalMap", T("Concrete_Normal.jpg")); m.SetTextureScale("_DetailNormalMap", d.detail);
                        m.SetFloat("_DetailNormalMapScale", .8f); m.EnableKeyword("_DETAIL_MULX2");
                    }
                }
                bool glow = d.emission.maxColorComponent > 0f || d.name == "Windows";
                if (glow)
                {
                    m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    if (d.name == "Windows") m.SetTexture("_EmissionMap", T("Windows_Emission.jpg")); m.SetColor("_EmissionColor", d.name == "Windows" ? new Color(.1f, .1f, .1f) : d.emission);
                }
                EditorUtility.SetDirty(m);
            }
            var steam = Shader.Find("Elektrocieplownia/Steam"); var glowSh = Shader.Find("Elektrocieplownia/Glow");
            if (!steam || !glowSh) { error = "Shadery pary się nie skompilowały. Sprawdź konsolę."; return; }
            var s = Asset(Mat + "EC_Steam.mat", steam); s.SetTexture("_MainTex", T("SteamAtlas.png")); EditorUtility.SetDirty(s);
            var cd = Asset(Mat + "EC_CoalDust.mat", steam); cd.SetTexture("_MainTex", T("SteamAtlas.png")); cd.SetColor("_Albedo", new Color(.25f, .25f, .255f)); cd.SetFloat("_Back", .25f); cd.SetFloat("_Density", 1.1f); EditorUtility.SetDirty(cd);
            var g = Asset(Mat + "EC_Glow.mat", glowSh); g.SetTexture("_MainTex", T("Glow.png")); EditorUtility.SetDirty(g);
            var skySh = Shader.Find("Skybox/Procedural");
            if (skySh) { var k = Asset(Mat + "EC_Sky.mat", skySh); k.SetFloat("_SunSize", .03f); k.SetFloat("_AtmosphereThickness", 1f); k.SetColor("_GroundColor", new Color(.30f, .30f, .30f)); k.SetFloat("_Exposure", .15f); EditorUtility.SetDirty(k); }
            AssetDatabase.SaveAssets();
        }

        static Material Asset(string path, Shader sh)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); } else if (m.shader != sh) m.shader = sh;
            return m;
        }

        static void Glass(Material m)
        {
            m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent; m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0f); m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            if (urp) { m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_BlendModePreserveSpecular", 1f); m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetFloat("_CastShadows", 0f); m.SetFloat("_ReceiveShadows", 1f); }
            else m.SetFloat("_Mode", 3f);
            m.SetShaderPassEnabled("ShadowCaster", false);
        }

        static void Cutout(Material m)
        {
            m.SetFloat("_Cutoff", .4f); m.EnableKeyword("_ALPHATEST_ON"); m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = (int)RenderQueue.AlphaTest; m.doubleSidedGI = true;
            if (urp) m.SetFloat("_AlphaClip", 1f); else m.SetFloat("_Mode", 1f);
        }

        static Material M(string n) { return AssetDatabase.LoadAssetAtPath<Material>(Mat + "EC_" + n + ".mat"); }

        static void Models()
        {
            if (error != null) return;
            var files = Directory.GetFiles(Mod, "*.fbx");
            for (int i = 0; i < files.Length; i++)
            {
                string f = files[i].Replace('\\', '/'); EditorUtility.DisplayProgressBar(Title, "Model: " + Path.GetFileName(f), i / (float)files.Length);
                var mi = AssetImporter.GetAtPath(f) as ModelImporter; if (!mi) { error = "Nie udało się zaimportować " + f; return; }
                mi.globalScale = 1f; mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None; mi.importCameras = false; mi.importLights = false; mi.importBlendShapes = false;
                mi.importNormals = ModelImporterNormals.Import; mi.importTangents = ModelImporterTangents.CalculateMikk; mi.isReadable = true;
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
                foreach (var d in Defs) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "EC_" + d.name), M(d.name));
                mi.SaveAndReimport();
            }
            var a = AssetDatabase.LoadAssetAtPath<GameObject>(Mod + "EC_Chimney_A.fbx"); var mf = a ? a.GetComponentInChildren<MeshFilter>() : null; float h = mf ? mf.sharedMesh.bounds.size.y * mf.transform.lossyScale.y : 0f;
            if (h < 190f || h > 215f) error = "Komin ma po imporcie " + h.ToString("0.0") + " m zamiast około 203 m. Sprawdź Scale Factor modeli (powinno być 1).";
        }

        // ------------------------------------------------------------------ prefab
        struct Plume { public float r, v, b, rate, life, size, grow, op, ent, turb, output; public Plume(float r, float v, float b, float rate, float life, float size, float grow, float op, float ent, float turb, float output = 1f) { this.r = r; this.v = v; this.b = b; this.rate = rate; this.life = life; this.size = size; this.grow = grow; this.op = op; this.ent = ent; this.turb = turb; this.output = output; } }
        static Plume Preset(string module, string anchor)
        {
            //                                                       promień  v    wypór /s   życie rozm. rozrost krycie porywanie turb.
            if (module == "CoolingTower") return new Plume(19f, 4.2f, 5.2f, 7.5f, 40f, 27f, 2.5f, .42f, .16f, 1.4f);
            if (module == "Chimney_A") return new Plume(3.2f, 13f, 4.2f, 9f, 30f, 8.5f, 6.5f, .46f, .42f, 1.5f);
            if (module == "Chimney_B") return new Plume(2.7f, 12f, 3.8f, 9f, 26f, 7.2f, 6.5f, .44f, .45f, 1.5f);
            if (module == "Absorber") return new Plume(2.1f, 12f, 3.4f, 9f, 20f, 5.6f, 6.5f, .55f, .5f, 1.3f);
            if (module == "BoilerHouse") return new Plume(.6f, 9f, 2.0f, 8f, 7f, 1.7f, 6.5f, .42f, .9f, .9f);
            return new Plume(.35f, .9f, .28f, 11f, 9.5f, 1.3f, 6.5f, .42f, 1.3f, .45f, .8f);      // nieszczelny zawór przy ziemi
        }

        static Light BrightestSun()
        {
            Light best = null;
            foreach (var l in Resources.FindObjectsOfTypeAll<Light>()) if (l.type == LightType.Directional && l.gameObject.scene.IsValid() && (!best || l.intensity > best.intensity)) best = l;
            return best;
        }

        static GameObject BuildPrefab()
        {
            var root = new GameObject("Elektrocieplownia");
            try
            {
                var wind = root.AddComponent<PlantWind>(); var night = root.AddComponent<PlantNight>(); var mission = root.AddComponent<PowerPlantMission>(); var beacons = root.AddComponent<ObstacleLights>();
                var anchors = new Dictionary<string, Transform>(); var plumes = new Dictionary<string, SteamPlume>(); var yard = new List<Light>(); var indoor = new List<Light>();
                var placed = new Dictionary<string, GameObject>(); var steam = new List<KeyValuePair<string, SteamPlume>>();
                var layout = AssetDatabase.LoadAssetAtPath<GameObject>(Mod + "EC_Layout.fbx"); int k = 0, total = layout.transform.childCount;
                foreach (Transform place in layout.transform)
                {
                    string module = place.name.Substring("PLACE_00_".Length); EditorUtility.DisplayProgressBar(Title, "Składanie: " + module, k++ / (float)total);
                    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Mod + "EC_" + module + ".fbx"); if (!asset) { Debug.LogError("Brak modelu " + module); continue; }
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(asset); go.name = module; go.transform.SetParent(root.transform, false); 
                    // obrót o 180 stopni: w prefabie +Z to północ, +X to wschód, front zakładu patrzy na południe
                    Vector3 p = place.localPosition; go.transform.localPosition = new Vector3(-p.x, p.y, -p.z); go.transform.localRotation = Quaternion.Euler(0, 180, 0);
                    Lods(go, module); Colliders(go, module); if (!placed.ContainsKey(module)) placed[module] = go;
                    foreach (var t in go.GetComponentsInChildren<Transform>(true))
                    {
                        if (!t.name.StartsWith("ANCHOR_")) { if (t.GetComponent<MeshRenderer>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.ReflectionProbeStatic); continue; }
                        string a = t.name.Substring("ANCHOR_".Length);
                        if (a.StartsWith("Steam_"))
                        {
                            var q = Preset(module, a); var s = t.gameObject.AddComponent<SteamPlume>(); s.material = M("Steam"); s.nozzleRadius = q.r; s.exitSpeed = q.v; s.buoyancy = q.b; s.rate = q.rate; s.lifetime = q.life;
                            s.startSize = q.size; s.growth = q.grow; s.opacity = q.op; s.entrainment = q.ent; s.turbulence = q.turb; s.output = q.output; plumes[a] = s; steam.Add(new KeyValuePair<string, SteamPlume>(module, s));
                        }
                        else if (a.StartsWith("Beacon"))
                        {
                            var l = new ObstacleLights.Lamp { point = t, flashing = a.StartsWith("BeaconFlash") };
                            if (l.flashing && module.StartsWith("Chimney")) l.light = AddLight(t, LightType.Point, new Color(1f, .07f, .04f), 12f, 3f, Vector3.zero);
                            beacons.lamps.Add(l);
                        }
                        else if (a.StartsWith("Lamp_")) yard.Add(AddLight(t, LightType.Spot, new Color(1f, .74f, .46f), 27f, 1f, new Vector3(90, 0, 0)));
                        else if (a.StartsWith("Hall_") || a.StartsWith("Room_")) indoor.Add(AddLight(t, LightType.Point, a[0] == 'H' ? new Color(1f, .88f, .70f) : new Color(.86f, .95f, 1f), a[0] == 'H' ? 30f : 9f, 1f, Vector3.zero));
                        else anchors[a] = t;
                    }
                }
                wind.transform.position = Vector3.zero;
                beacons.glowMaterial = M("Glow");
                night.yardLights = yard.ToArray(); night.indoorLights = indoor.ToArray();
                // URP liczy spadek z kwadratem odległości, Built-in według zasięgu, stąd inne natężenia.
                night.yardIntensity = urp ? 55f : 2.6f; night.indoorIntensity = urp ? 70f : 1.5f; beacons.lightIntensity = urp ? 6f : 3f;
                night.windowMaterial = M("Windows"); night.lampMaterial = M("LampGlass"); night.beaconMaterial = M("BeaconGlass"); night.screenMaterial = M("ScreenGlow");
                Mission(mission, anchors, plumes); Audio(root, placed, steam); AddTruck(root);
                var saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath); AssetDatabase.SaveAssets(); return saved;
            }
            finally { Object.DestroyImmediate(root); }
        }

        // ------------------------------------------------------------------ ciężarówka
        static SteamPlume Plume_(Transform t, string mat, float r, float v, float b, float rate, float life, float size, float grow, float op, float ent, float turb)
        {
            var s = t.gameObject.AddComponent<SteamPlume>(); s.material = M(mat); s.nozzleRadius = r; s.exitSpeed = v; s.buoyancy = b; s.rate = rate; s.lifetime = life; s.startSize = size; s.growth = grow; s.opacity = op; s.entrainment = ent; s.turbulence = turb; s.output = 0f; s.prewarm = false; return s;
        }

        static GameObject BuildTruck()
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Mod + "EC_Ciezarowka.fbx"); var go = (GameObject)PrefabUtility.InstantiatePrefab(asset); go.name = "Ciezarowka_BRAXHORN";
            try
            {
                Lods(go, "Truck"); var c = go.AddComponent<CoalTruck>(); c.autoRun = false; c.headMaterial = M("TruckHead"); c.tailMaterial = M("TruckTail"); c.amberMaterial = M("TruckAmber"); c.reverseMaterial = M("TruckReverse"); c.lensMaterial = M("LampLens"); c.highMaterial = M("LampHigh"); c.fogMaterial = M("LampFog"); c.workMaterial = M("LampWork"); c.stopMaterial = M("TruckStop"); c.blinkLMaterial = M("TruckBlinkL"); c.blinkRMaterial = M("TruckBlinkR"); c.beaconMaterial = M("TruckBeacon"); c.coalMaterial = M("Coal"); c.headlightIntensity = urp ? 90f : 2.5f;
                var body = go.AddComponent<Rigidbody>(); body.isKinematic = true; body.useGravity = false; var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.95f, 2.05f); box.size = new Vector3(2.5f, 3.2f, 6.2f);
                var cab = go.AddComponent<TruckCab>(); cab.truck = c; cab.mirrorMaterials = new[] { M("MirrorL"), M("MirrorR") }; cab.dashMaterial = M("ScreenDash"); cab.midMaterial = M("ScreenMid"); cab.mirrorPoints = new Transform[2];
                var drv = go.AddComponent<TruckDriver>(); drv.truck = c; drv.cab = cab;
                // Uchwyty nazwane tak jak w autach miasta. Kierownica: +z wzdłuż kolumny, od kierowcy.
                System.Func<string, string, Quaternion, Transform> grip = (n, part, q) => { Transform a = null; foreach (Transform t in go.transform) if (t.name == "TIR_" + part + "_LOD0") a = t; var g = new GameObject(n).transform; g.SetParent(go.transform, false); if (a) g.localPosition = a.localPosition; g.localRotation = q; return g; };
                c.zawiasL = grip("BX_DoorPivot_FL", "Drzwi_L", Quaternion.identity); c.zawiasP = grip("BX_DoorPivot_FR", "Drzwi_P", Quaternion.identity); c.uchwytKierownicy = grip("BX_Kierownica", "Kierownica", Quaternion.LookRotation(new Vector3(0, -.866f, .5f), new Vector3(0, .5f, .866f)));
                var beams = new List<Light>(); var spots = new List<Light>(); var turning = new List<Light>();
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.StartsWith("ANCHOR_Reflektor")) { var l = AddLight(t, LightType.Spot, new Color(1f, .94f, .82f), 48f, 1f, new Vector3(5f, 0, 0)); l.spotAngle = 70f; l.innerSpotAngle = 30f; beams.Add(l); }
                    else if (t.name == "ANCHOR_Robocze") { var l = AddLight(t, LightType.Spot, new Color(1f, .97f, .92f), 30f, 1f, new Vector3(22f, 0, 0)); l.spotAngle = 115f; l.innerSpotAngle = 60f; spots.Add(l); }
                    else if (t.name == "ANCHOR_Kogut") for (int i = 0; i < 2; i++) { var l = AddLight(t, LightType.Spot, new Color(1f, .42f, .04f), 22f, 1f, Vector3.zero); l.spotAngle = 50f; l.innerSpotAngle = 20f; turning.Add(l); }
                    else if (t.name == "ANCHOR_Kierowca") drv.seat = t; else if (t.name == "ANCHOR_Oko") drv.eye = t; else if (t.name == "ANCHOR_Podejscie_L") drv.stepLeft = t; else if (t.name == "ANCHOR_Podejscie_P") drv.stepRight = t; else if (t.name == "ANCHOR_Lusterko_L") cab.mirrorPoints[0] = t; else if (t.name == "ANCHOR_Lusterko_P") cab.mirrorPoints[1] = t;
                    else if (t.name == "ANCHOR_Wydech") c.exhaust = Plume_(t, "Steam", .05f, 1.1f, .5f, 8f, 1.7f, .2f, 5f, .15f, 1.6f, .3f);
                }
                c.headlights = beams.ToArray(); c.workLights = spots.ToArray(); c.beaconLights = turning.ToArray();
                // Sonda przed kabiną: lakier, chrom, lusterka i szyby odbijają to, co auto ma wokół siebie.
                var ro = new GameObject("Odbicia"); ro.transform.SetParent(go.transform, false); ro.transform.localPosition = new Vector3(0, 1.8f, 8.5f); var rp = ro.AddComponent<ReflectionProbe>();
                rp.mode = ReflectionProbeMode.Realtime; rp.refreshMode = ReflectionProbeRefreshMode.ViaScripting; rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces; rp.resolution = 256; rp.hdr = true; rp.nearClipPlane = .3f; rp.farClipPlane = 300f; rp.shadowDistance = 0f; rp.importance = 50; rp.size = new Vector3(9f, 7f, 24f); rp.center = new Vector3(0, .6f, -11f); c.reflections = rp;
                var d = new GameObject("Pył węglowy"); d.transform.SetParent(go.transform, false); c.dust = Plume_(d.transform, "CoalDust", .9f, .35f, .08f, 15f, 5.5f, 1.5f, 3.2f, .24f, 1.1f, .5f);
                System.Func<string, Vector3, float, float, AudioSource> snd = (clip, p, min, max) => { var a = Source(go.transform, p, clip, 1f); a.minDistance = min; a.maxDistance = max; a.rolloffMode = AudioRolloffMode.Linear; a.volume = 0f; return a; };
                Vector3 eng = new Vector3(0, 1f, 3.6f), rear = new Vector3(0, 1f, -8.5f);
                c.idle = snd("petla_silnik_jalowy", eng, 4, 70); c.drive = snd("petla_silnik_jazda", eng, 6, 140); c.roll = snd("petla_toczenie", new Vector3(0, .3f, -3f), 4, 70); c.beeper = snd("petla_cofanie", rear, 5, 90); c.hydraulics = snd("petla_hydraulika", new Vector3(0, 1f, 1.2f), 4, 60); c.pour = snd("petla_wysyp", rear, 6, 100);
                c.oneShot = snd(null, eng, 8, 160); c.oneShot.volume = 1f; c.airBrake = Clip("hamulec_powietrze"); c.horn = Clip("klakson"); c.gateClang = Clip("klapa");
                Vector3 desk = new Vector3(-.62f, 2f, 4.3f); c.relay = snd("petla_kierunkowskaz", desk, .8f, 9f); c.wiperSound = snd("petla_wycieraczki", new Vector3(0, 2.2f, 4.9f), 1.5f, 16f); c.hornLoop = snd("petla_klakson", new Vector3(0, 3.5f, 4.3f), 9, 220); c.doorOpen = Clip("drzwi_otworz"); c.doorClose = Clip("drzwi_zamknij"); c.starter = Clip("rozruch"); c.pilePrefab = PilePrefab();
                return PrefabUtility.SaveAsPrefabAsset(go, TruckPath_);
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Usyp, który zostaje po ręcznym wysypaniu ładunku.</summary>
        static GameObject PilePrefab()
        {
            var h = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Mod + "EC_Usyp.fbx")); h.name = "Usyp_wegla";
            try { Lods(h, "Usyp"); return PrefabUtility.SaveAsPrefabAsset(h, Root + "Usyp_wegla.prefab"); } finally { Object.DestroyImmediate(h); }
        }

        static void AddTruck(GameObject root)
        {
            var t = (GameObject)PrefabUtility.InstantiatePrefab(BuildTruck()); t.transform.SetParent(root.transform, false); var c = t.GetComponent<CoalTruck>(); c.plant = root.transform; c.autoRun = true;
            var heap = AssetDatabase.LoadAssetAtPath<GameObject>(Mod + "EC_Usyp.fbx"); var h = (GameObject)PrefabUtility.InstantiatePrefab(heap); h.name = "Usyp"; h.transform.SetParent(root.transform, false); h.transform.localPosition = new Vector3(-90f, .05f, 76.3f); h.transform.localScale = Vector3.one * .9f; Lods(h, "Usyp"); c.pile = h.transform;
        }

        static void Mission(PowerPlantMission m, Dictionary<string, Transform> a, Dictionary<string, SteamPlume> p)
        {
            Transform A(string n) { Transform t; if (!a.TryGetValue(n, out t)) Debug.LogWarning("Brak punktu misji " + n); return t; }
            SteamPlume leak; p.TryGetValue("Steam_Leak0", out leak);
            m.objectives = new List<MissionObjective>
            {
                new MissionObjective { title = "Przejdź przez bramę nr 1", type = ObjectiveType.Dotrzyj, point = A("Objective_Gate"), radius = 5f },
                new MissionObjective { title = "Odkręć zawór przy rurociągu, para da osłonę", type = ObjectiveType.Uzyj, point = A("Objective_Valve0"), radius = 3f, effect = ObjectiveEffect.UpustPary, steam = leak },
                new MissionObjective { title = "Odetnij zasilanie w rozdzielni", type = ObjectiveType.Uzyj, point = A("Objective_Switchyard"), radius = 3f, effect = ObjectiveEffect.OdetnijZasilanie },
                new MissionObjective { title = "Wejdź do maszynowni", type = ObjectiveType.Dotrzyj, point = A("Objective_Hall"), radius = 5f },
                new MissionObjective { title = "Utrzymaj nastawnię", type = ObjectiveType.Utrzymaj, point = A("Objective_ControlRoom"), radius = 7f, holdSeconds = 15f, effect = ObjectiveEffect.PrzywrocZasilanie },
                new MissionObjective { title = "Opuść teren przez bramę", type = ObjectiveType.Dotrzyj, point = A("Objective_Exit"), radius = 5f }
            };
        }

        static Light AddLight(Transform parent, LightType type, Color c, float range, float intensity, Vector3 euler)
        {
            var g = new GameObject("Light"); g.transform.SetParent(parent, false); g.transform.localRotation = Quaternion.Euler(euler);
            var l = g.AddComponent<Light>(); l.type = type; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None; if (type == LightType.Spot) { l.spotAngle = 140f; l.innerSpotAngle = 70f; }
            return l;
        }

        static void Lods(GameObject go, string module)
        {
            var r = new List<Renderer>[3]; for (int i = 0; i < 3; i++) r[i] = new List<Renderer>();
            foreach (var x in go.GetComponentsInChildren<MeshRenderer>(true)) for (int i = 0; i < 3; i++) if (x.name.EndsWith("_LOD" + i)) r[i].Add(x);
            var g = go.GetComponent<LODGroup>();
            if (r[0].Count == 0 || r[1].Count == 0) { if (g) Object.DestroyImmediate(g); return; }
            if (!g) g = go.AddComponent<LODGroup>();
            bool big = module == "Surroundings" || module == "TreeBelts" || module == "Site";
            g.SetLODs(new[] { new LOD(big ? .12f : .32f, r[0].ToArray()), new LOD(big ? .05f : .10f, r[1].ToArray()), new LOD(module == "LampPost" ? .012f : .002f, r[2].ToArray()) });
            g.RecalculateBounds();
        }

        static void Colliders(GameObject go, string module)
        {
            if (module == "TreeBelts") return;
            if (module == "Ground")
            {
                var b = new Bounds(); bool first = true; foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
                var box = go.AddComponent<BoxCollider>(); box.center = go.transform.InverseTransformPoint(new Vector3(b.center.x, .05f - 1f, b.center.z)); box.size = new Vector3(b.size.x, 2f, b.size.z); return;
            }
            if (module == "LampPost") { var c = go.AddComponent<CapsuleCollider>(); c.radius = .15f; c.height = 9f; c.center = new Vector3(0, 4.5f, 0); return; }
            string want = module == "Surroundings" ? "_LOD0" : "_LOD1";
            foreach (var f in go.GetComponentsInChildren<MeshFilter>(true)) if (f.name.EndsWith(want)) f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
        }

        // ------------------------------------------------------------------ scena
        static void BuildScene()
        {
            var prefab = BuildPrefab(); var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sunGo = new GameObject("Słońce / księżyc"); var sun = sunGo.AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.intensity = .1f; sunGo.transform.rotation = Quaternion.Euler(34, 200, 0);
            RenderSettings.sun = sun; RenderSettings.skybox = M("Sky");
            var plant = (GameObject)PrefabUtility.InstantiatePrefab(prefab); var night = plant.GetComponent<PlantNight>(); night.sun = sun;
            Transform spawn = null, look = null; foreach (var t in plant.GetComponentsInChildren<Transform>(true)) { if (t.name == "ANCHOR_Spawn") spawn = t; if (t.name == "ANCHOR_Objective_Gate") look = t; }
            var player = new GameObject("Gracz (demo)") { tag = "Player" }; player.transform.position = (spawn ? spawn.position : new Vector3(0, 0, 200)) + Vector3.up * .3f;
            if (look) { Vector3 d = look.position - player.transform.position; d.y = 0; player.transform.rotation = Quaternion.LookRotation(d); }
            var cc = player.AddComponent<CharacterController>(); cc.height = 1.8f; cc.radius = .3f; cc.center = new Vector3(0, .9f, 0); cc.stepOffset = .4f; cc.slopeLimit = 50f;
            var head = new GameObject("Kamera") { tag = "MainCamera" }; head.transform.SetParent(player.transform, false); head.transform.localPosition = new Vector3(0, 1.68f, 0);
            var cam = head.AddComponent<Camera>(); cam.fieldOfView = 65f; cam.nearClipPlane = .15f; cam.farClipPlane = 7000f; cam.allowHDR = true; head.AddComponent<AudioListener>();
            var demo = player.AddComponent<DemoPlayer>(); demo.head = head.transform; demo.steps = new[] { Clip("krok_1"), Clip("krok_2"), Clip("krok_3"), Clip("krok_4") }; plant.GetComponent<PowerPlantMission>().player = player.transform;
            // Druga ciężarówka stoi przed bramą i czeka na gracza.
            var parked = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(TruckPath_)); parked.name = "Ciezarowka do jazdy"; parked.transform.position = plant.transform.TransformPoint(new Vector3(-52.5f, .02f, -192f));
            night.Apply(); EditorSceneManager.SaveScene(scene, ScenePath); Selection.activeGameObject = plant;
            EditorUtility.DisplayDialog(Title, "Scena gotowa: " + ScenePath + "\n\nWciśnij Play. WASD i mysz, E użyj, F lot, N dzień/noc, Z/X obrót wiatru.\nPrzed bramą stoi ciężarówka: podejdź do drzwi kierowcy i wciśnij E.", "OK");
        }
    }
}
