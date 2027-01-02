using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Crimson.EditorTools
{
    /// <summary>
    /// Turns the imported files into a drivable prefab: import settings, materials for the active render pipeline
    /// (URP, HDRP or Built-in), wheel colliders, LODs, lights, sound and a demo scene. Runs once on its own after the import.
    /// </summary>
    public static class RoadsterBuilder
    {
        const string Menu = "Tools/Crimson Roadster/";
        static string root;
        static string Root
        {
            get
            {
                if (!string.IsNullOrEmpty(root) && AssetDatabase.IsValidFolder(root)) return root;
                var g = AssetDatabase.FindAssets("CrimsonRoadster t:Model").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase));
                return root = g == null ? null : Path.GetDirectoryName(Path.GetDirectoryName(g)).Replace('\\', '/');
            }
        }
        static string Fbx => Root + "/Models/CrimsonRoadster.fbx";
        static string PrefabPath => Root + "/Prefabs/CrimsonRoadster.prefab";
        static string ScenePath => Root + "/Scenes/Roadster_Demo.unity";

        enum Pipe { BuiltIn, Urp, Hdrp }
        static Pipe Pipeline
        {
            get
            {
                var rp = GraphicsSettings.currentRenderPipeline; if (!rp) return Pipe.BuiltIn;
                return rp.GetType().Name.Contains("HD") ? Pipe.Hdrp : Pipe.Urp;
            }
        }

        [InitializeOnLoadMethod]
        static void Auto()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || Application.isBatchMode) return;
                if (Root != null && !File.Exists(PrefabPath) && !SessionState.GetBool("CrimsonRoadsterBuilt", false)) { SessionState.SetBool("CrimsonRoadsterBuilt", true); BuildAll(); }
            };
        }

        [MenuItem(Menu + "1. Zbuduj prefab i scene demo", priority = 1)]
        public static void BuildAll()
        {
            if (Root == null) { Debug.LogError("Crimson Roadster: nie znaleziono CrimsonRoadster.fbx"); return; }
            try
            {
                foreach (var d in new[] { "Materials", "Prefabs", "Scenes" }) if (!AssetDatabase.IsValidFolder(Root + "/" + d)) AssetDatabase.CreateFolder(Root, d);
                EditorUtility.DisplayProgressBar("Crimson Roadster", "Tekstury i dzwiek...", 0.1f); ImportSettings();
                EditorUtility.DisplayProgressBar("Crimson Roadster", "Materialy...", 0.55f); var mats = Materials();
                EditorUtility.DisplayProgressBar("Crimson Roadster", "Model...", 0.65f); Model(mats);
                EditorUtility.DisplayProgressBar("Crimson Roadster", "Prefab...", 0.85f); var prefab = Prefab();
                EditorUtility.DisplayProgressBar("Crimson Roadster", "Scena demo...", 0.95f); Demo(prefab);
                Debug.Log("Crimson Roadster gotowy: " + PrefabPath + ". Otworz " + ScenePath + " i nacisnij Play.", prefab);
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        [MenuItem(Menu + "2. Otworz scene demo", priority = 2)]
        static void OpenDemo() { if (File.Exists(ScenePath) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath); }

        [MenuItem(Menu + "3. Odswiez materialy (po zmianie URP, HDRP, Built-in)", priority = 3)]
        static void Refresh() { if (Root != null) { Materials(); AssetDatabase.SaveAssets(); } }

        // ------------------------------------------------------------------ import settings
        static void ImportSettings()
        {
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Textures" }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g); if (!(AssetImporter.GetAtPath(p) is TextureImporter t)) continue;
                bool normal = p.Contains("_Normal"), data = p.Contains("_MetallicSmoothness") || p.Contains("_Mask");
                var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (t.textureType == type && t.sRGBTexture == !(normal || data) && t.maxTextureSize == 4096 && t.anisoLevel == 8) continue;
                t.textureType = type; t.sRGBTexture = !(normal || data); t.maxTextureSize = 4096; t.anisoLevel = 8; t.mipmapEnabled = true; t.streamingMipmaps = true;
                t.alphaIsTransparency = p.Contains("T_Smoke") || p.Contains("T_Flame"); t.textureCompression = TextureImporterCompression.CompressedHQ; t.SaveAndReimport();
            }
            foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "/Audio" }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g); if (!(AssetImporter.GetAtPath(p) is AudioImporter a)) continue;
                var s = a.defaultSampleSettings; if (s.loadType == AudioClipLoadType.DecompressOnLoad && s.compressionFormat == AudioCompressionFormat.PCM && a.forceToMono) continue;
                s.loadType = AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.PCM; a.defaultSampleSettings = s; a.forceToMono = true; a.SaveAndReimport();
            }
        }

        // ------------------------------------------------------------------ materials
        class M
        {
            public Color color = Color.white; public float metal, smooth = 0.5f, bump = 1, tile = 1, coat, alpha = 1; public string albedo, normal, mask, emissionMap, detail; public float detailTile = 1, detailBump = 1, occlusion; public Color emission = Color.black; public bool doubleSided;
        }
        static Color C(float r, float g, float b) => new Color(r, g, b, 1);

        static Dictionary<string, M> Specs() => new Dictionary<string, M>
        {
            ["Paint"] = new M { color = C(0.46f, 0.012f, 0.026f), metal = 0.62f, smooth = 1, coat = 1, mask = "T_Paint_Mask.png", occlusion = 0.9f, detail = "T_PaintFlake_Normal.jpg", detailTile = 40, detailBump = 0.3f },
            ["Chrome"] = new M { color = C(0.93f, 0.93f, 0.94f), metal = 1, smooth = 0.95f }, ["Mirror"] = new M { color = C(0.97f, 0.97f, 0.97f), metal = 1, smooth = 1 },
            ["Alu"] = new M { color = C(0.86f, 0.86f, 0.86f), metal = 1, smooth = 1, normal = "T_BrushedAluminium_Normal.jpg", mask = "T_BrushedAluminium_MetallicSmoothness.png", bump = 0.6f },
            ["Steel"] = new M { color = C(0.62f, 0.62f, 0.63f), metal = 1, smooth = 0.58f, normal = "T_BrushedAluminium_Normal.jpg", bump = 0.6f }, ["CastIron"] = new M { color = C(0.30f, 0.30f, 0.31f), metal = 0.6f, smooth = 0.42f },
            ["Nickel"] = new M { color = C(0.80f, 0.78f, 0.755f), metal = 1, smooth = 0.80f }, ["Graphite"] = new M { color = C(0.30f, 0.305f, 0.315f), metal = 0.9f, smooth = 0.68f },
            ["BrakeDisc"] = new M { color = C(0.70f, 0.70f, 0.71f), metal = 1, smooth = 0.62f }, ["Caliper"] = new M { color = C(0.58f, 0.04f, 0.06f), metal = 0.2f, smooth = 0.75f }, ["Copper"] = new M { color = C(0.85f, 0.58f, 0.42f), metal = 1, smooth = 0.7f },
            ["HeaderPipe"] = new M { color = C(0.77f, 0.73f, 0.70f), metal = 1, smooth = 0.72f }, ["Radiator"] = new M { color = C(0.19f, 0.19f, 0.19f), metal = 0.7f, smooth = 0.45f },
            ["DashMetal"] = new M { metal = 1, smooth = 1, albedo = "T_DashMetal_Albedo.jpg", normal = "T_DashMetal_Normal.jpg", mask = "T_DashMetal_MetallicSmoothness.png" }, ["WheelDisc"] = new M { metal = 1, smooth = 1, albedo = "T_WheelDisc_Albedo.jpg", normal = "T_WheelDisc_Normal.jpg", mask = "T_WheelDisc_MetallicSmoothness.png", bump = 0.7f },
            ["LeatherCream"] = new M { smooth = 1, albedo = "T_LeatherCream_Albedo.jpg", normal = "T_Leather_Normal.jpg", mask = "T_Leather_MetallicSmoothness.png" }, ["LeatherRed"] = new M { smooth = 1, albedo = "T_LeatherBurgundy_Albedo.jpg", normal = "T_Leather_Normal.jpg", mask = "T_Leather_MetallicSmoothness.png" },
            ["StitchCream"] = new M { color = C(0.88f, 0.83f, 0.76f), smooth = 0.25f }, ["Webbing"] = new M { color = C(0.70f, 0.65f, 0.61f), smooth = 0.2f }, ["Carpet"] = new M { smooth = 0.06f, albedo = "T_Carpet_Albedo.jpg", normal = "T_Carpet_Normal.jpg" },
            ["Tyre"] = new M { smooth = 0.24f, albedo = "T_Tyre_Albedo.jpg", normal = "T_Tyre_Normal.jpg" }, ["Rubber"] = new M { color = C(0.10f, 0.10f, 0.10f), smooth = 0.2f }, ["BeltRubber"] = new M { color = C(0.11f, 0.11f, 0.11f), smooth = 0.3f },
            ["BlackPlastic"] = new M { color = C(0.11f, 0.11f, 0.115f), smooth = 0.5f, doubleSided = true }, ["BlackMesh"] = new M { color = C(0.07f, 0.07f, 0.075f), smooth = 0.35f, doubleSided = true }, ["Underbody"] = new M { color = C(0.11f, 0.11f, 0.115f), smooth = 0.22f, doubleSided = true },
            ["CrackleRed"] = new M { color = C(0.44f, 0.05f, 0.075f), metal = 0.15f, smooth = 0.5f, normal = "T_Leather_Normal.jpg", bump = 1.5f }, ["WireRed"] = new M { color = C(0.62f, 0.08f, 0.08f), smooth = 0.6f }, ["Needle"] = new M { color = C(0.95f, 0.16f, 0.08f), smooth = 0.5f, emission = C(0.5f, 0.03f, 0.01f) },
            ["Gauge"] = new M { smooth = 0.3f, albedo = "T_Gauges_Albedo.png", emissionMap = "T_Gauges_Emission.png", emission = C(0.55f, 0.52f, 0.45f) }, ["Plate"] = new M { color = C(0.15f, 0.15f, 0.155f), smooth = 0.6f },
            ["LampBucket"] = new M { color = C(0.50f, 0.50f, 0.51f), metal = 1, smooth = 0.72f, doubleSided = true }, ["LampBucketRed"] = new M { color = C(0.28f, 0.03f, 0.03f), metal = 0.7f, smooth = 0.7f, doubleSided = true },
            ["Glass"] = new M { color = C(0.80f, 0.84f, 0.84f), smooth = 0.98f, alpha = 0.14f, doubleSided = true }, ["LampGlass"] = new M { smooth = 0.98f, alpha = 0.06f }, ["GaugeGlass"] = new M { smooth = 0.97f, alpha = 0.03f }, ["TailGlass"] = new M { color = C(0.75f, 0.03f, 0.03f), smooth = 0.97f, alpha = 0.34f },
            ["LightHead"] = new M { color = C(0.9f, 0.88f, 0.84f), smooth = 0.7f, emission = C(3f, 2.5f, 1.9f) }, ["LightTail"] = new M { color = C(0.7f, 0.1f, 0.08f), smooth = 0.7f, emission = C(1.4f, 0.05f, 0.03f) }, ["LightBrake"] = new M { color = C(0.7f, 0.1f, 0.08f), smooth = 0.7f, emission = C(1.1f, 0.04f, 0.02f) },
            ["LightTurn_L"] = new M { color = C(0.9f, 0.55f, 0.2f), smooth = 0.7f, emission = C(0.01f, 0.004f, 0) }, ["LightTurn_R"] = new M { color = C(0.9f, 0.55f, 0.2f), smooth = 0.7f, emission = C(0.01f, 0.004f, 0) }, ["LightReverse_L"] = new M { color = C(0.9f, 0.9f, 0.9f), smooth = 0.7f, emission = C(0.01f, 0.01f, 0.01f) }, ["LightReverse_R"] = new M { color = C(0.9f, 0.9f, 0.9f), smooth = 0.7f, emission = C(0.01f, 0.01f, 0.01f) },
        };

        static Texture2D T(string f) => string.IsNullOrEmpty(f) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/" + f);
        static Shader Find(params string[] names) { foreach (var n in names) { var s = Shader.Find(n); if (s) return s; } return Shader.Find("Standard"); }

        static Dictionary<string, Material> Materials()
        {
            var pipe = Pipeline; var res = new Dictionary<string, Material>();
            foreach (var kv in Specs())
            {
                string path = Root + "/Materials/" + kv.Key + ".mat"; var s = kv.Value; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                var shader = pipe == Pipe.Hdrp ? Find("HDRP/Lit") : pipe == Pipe.Urp ? (s.coat > 0 ? Find("Universal Render Pipeline/Complex Lit", "Universal Render Pipeline/Lit") : Find("Universal Render Pipeline/Lit")) : Find("Standard");
                if (!m) { m = new Material(shader) { name = kv.Key }; AssetDatabase.CreateAsset(m, path); } else m.shader = shader;
                Fill(m, s, pipe); EditorUtility.SetDirty(m); res[kv.Key] = m;
            }
            Particle("Exhaust_Smoke", "T_Smoke.png", false); Particle("Exhaust_Flame", "T_Flame.png", true);
            AssetDatabase.SaveAssets(); return res;
        }

        /// <summary>Unlit, vertex coloured particle material: alpha blended smoke or additive flame.</summary>
        static Material Particle(string n, string tex, bool additive)
        {
            string path = Root + "/Materials/" + n + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); var pipe = Pipeline;
            var sh = pipe == Pipe.Urp ? Find("Universal Render Pipeline/Particles/Unlit") : pipe == Pipe.Hdrp ? Find("HDRP/Unlit") : Find("Particles/Standard Unlit", "Legacy Shaders/Particles/Alpha Blended");
            if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); } else m.shader = sh;
            var t = T(tex); Tx(m, "_BaseMap", t); Tx(m, "_MainTex", t); Tx(m, "_UnlitColorMap", t); Color tint = additive ? new Color(3f, 2.4f, 1.8f, 1) : pipe == Pipe.Hdrp ? new Color(1, 1, 1, 0.12f) : Color.white;
            foreach (var p in new[] { "_BaseColor", "_Color", "_UnlitColor" }) if (m.HasProperty(p)) m.SetColor(p, tint);
            F(m, "_Surface", 1); F(m, "_SurfaceType", 1); F(m, "_Blend", additive ? 2 : 0); F(m, "_BlendMode", additive && pipe == Pipe.Hdrp ? 1 : 0); F(m, "_Mode", additive ? 4 : 2); F(m, "_ColorMode", 0); F(m, "_Cull", 0);
            F(m, "_SrcBlend", 5); F(m, "_DstBlend", additive ? 1 : 10); F(m, "_SrcBlendAlpha", 1); F(m, "_DstBlendAlpha", additive ? 1 : 10); F(m, "_ZWrite", 0);
            Key(m, "_SURFACE_TYPE_TRANSPARENT", true); Key(m, "_ALPHABLEND_ON", !additive); Key(m, "_ALPHAPREMULTIPLY_ON", false); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent + (additive ? 20 : 10); m.SetShaderPassEnabled("ShadowCaster", false);
            if (pipe == Pipe.Hdrp) Type.GetType("UnityEngine.Rendering.HighDefinition.HDMaterial, Unity.RenderPipelines.HighDefinition.Runtime")?.GetMethod("ValidateMaterial")?.Invoke(null, new object[] { m });
            EditorUtility.SetDirty(m); return m;
        }

        static void Key(Material m, string k, bool on) { if (on) m.EnableKeyword(k); else m.DisableKeyword(k); }
        static void F(Material m, string p, float v) { if (m.HasProperty(p)) m.SetFloat(p, v); }
        static void Tx(Material m, string p, Texture t, float tile = 1) { if (!m.HasProperty(p)) return; m.SetTexture(p, t); m.SetTextureScale(p, Vector2.one * tile); }

        static void Fill(Material m, M s, Pipe pipe)
        {
            bool tr = s.alpha < 1, emits = s.emission.maxColorComponent > 0; var col = new Color(s.color.r, s.color.g, s.color.b, s.alpha); m.enableInstancing = true;
            m.globalIlluminationFlags = emits ? MaterialGlobalIlluminationFlags.BakedEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            if (pipe == Pipe.Hdrp)
            {
                m.SetColor("_BaseColor", col); Tx(m, "_BaseColorMap", T(s.albedo)); Tx(m, "_NormalMap", T(s.normal)); F(m, "_NormalScale", s.bump); Tx(m, "_MaskMap", T(s.mask)); F(m, "_Metallic", s.metal); F(m, "_Smoothness", s.smooth); F(m, "_CoatMask", s.coat);
                if (s.mask == "T_Paint_Mask.png") { F(m, "_AORemapMin", 1 - s.occlusion); F(m, "_AORemapMax", 1); }
                m.SetColor("_EmissiveColor", s.emission * 900f); Tx(m, "_EmissiveColorMap", T(s.emissionMap)); F(m, "_SurfaceType", tr ? 1 : 0); F(m, "_BlendMode", 0); F(m, "_EnableBlendModePreserveSpecularLighting", 1); F(m, "_DoubleSidedEnable", s.doubleSided ? 1 : 0);
                Key(m, "_NORMALMAP", s.normal != null); Key(m, "_NORMALMAP_TANGENT_SPACE", true); Key(m, "_MASKMAP", s.mask != null); Key(m, "_EMISSIVE_COLOR_MAP", s.emissionMap != null); Key(m, "_MATERIAL_FEATURE_CLEAR_COAT", s.coat > 0); Key(m, "_SURFACE_TYPE_TRANSPARENT", tr); Key(m, "_DOUBLESIDED_ON", s.doubleSided);
                var t = Type.GetType("UnityEngine.Rendering.HighDefinition.HDMaterial, Unity.RenderPipelines.HighDefinition.Runtime"); t?.GetMethod("ValidateMaterial")?.Invoke(null, new object[] { m }); return;
            }
            bool urp = pipe == Pipe.Urp; m.SetColor(urp ? "_BaseColor" : "_Color", col); if (urp && m.HasProperty("_Color")) m.SetColor("_Color", col);
            Tx(m, urp ? "_BaseMap" : "_MainTex", T(s.albedo)); Tx(m, "_BumpMap", T(s.normal)); F(m, "_BumpScale", s.bump); Key(m, "_NORMALMAP", s.normal != null || s.detail != null);
            Tx(m, "_MetallicGlossMap", T(s.mask)); Key(m, urp ? "_METALLICSPECGLOSSMAP" : "_METALLICGLOSSMAP", s.mask != null); F(m, "_Metallic", s.metal); F(m, "_Smoothness", s.smooth); F(m, "_Glossiness", s.smooth); F(m, "_GlossMapScale", s.smooth); F(m, "_SmoothnessTextureChannel", 0);
            bool ao = s.occlusion > 0; Tx(m, "_OcclusionMap", ao ? T(s.mask) : null); F(m, "_OcclusionStrength", ao ? s.occlusion : 1); Key(m, "_OCCLUSIONMAP", ao);
            if (s.detail != null) { Tx(m, "_DetailAlbedoMap", null, s.detailTile); Tx(m, "_DetailNormalMap", T(s.detail)); F(m, "_DetailNormalMapScale", s.detailBump); Key(m, "_DETAIL_MULX2", true); }
            m.SetColor("_EmissionColor", s.emission); Tx(m, "_EmissionMap", T(s.emissionMap)); Key(m, "_EMISSION", emits);
            if (urp)
            {
                F(m, "_Surface", tr ? 1 : 0); F(m, "_Blend", 0); F(m, "_Cull", s.doubleSided ? 0 : 2); F(m, "_BlendModePreserveSpecular", 1); m.doubleSidedGI = s.doubleSided;
                F(m, "_ClearCoat", s.coat > 0 ? 1 : 0); F(m, "_ClearCoatMask", s.coat); F(m, "_ClearCoatSmoothness", 0.97f); Key(m, "_CLEARCOAT", s.coat > 0); Key(m, "_SURFACE_TYPE_TRANSPARENT", tr); Key(m, "_ALPHAPREMULTIPLY_ON", tr);
            }
            else F(m, "_Mode", tr ? 3 : 0);
            F(m, "_SrcBlend", 1); F(m, "_DstBlend", tr ? 10 : 0); F(m, "_SrcBlendAlpha", 1); F(m, "_DstBlendAlpha", tr ? 10 : 0); F(m, "_ZWrite", tr ? 0 : 1); if (!urp) Key(m, "_ALPHAPREMULTIPLY_ON", tr);
            m.SetOverrideTag("RenderType", tr ? "Transparent" : "Opaque"); m.renderQueue = tr ? (int)RenderQueue.Transparent : (int)RenderQueue.Geometry; m.SetShaderPassEnabled("ShadowCaster", !tr);
        }

        // ------------------------------------------------------------------ model
        static void Model(Dictionary<string, Material> mats)
        {
            var i = (ModelImporter)AssetImporter.GetAtPath(Fbx);
            i.globalScale = 1; i.useFileScale = true; i.bakeAxisConversion = true; i.importAnimation = false; i.animationType = ModelImporterAnimationType.None; i.importCameras = false; i.importLights = false; i.importBlendShapes = false; i.isReadable = true;
            i.importNormals = ModelImporterNormals.Import; i.importTangents = ModelImporterTangents.CalculateMikk; i.meshCompression = ModelImporterMeshCompression.Off; i.indexFormat = ModelImporterIndexFormat.Auto; i.preserveHierarchy = true; i.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; i.materialLocation = ModelImporterMaterialLocation.InPrefab;
            foreach (var kv in mats) { var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key); i.RemoveRemap(id); i.AddRemap(id, kv.Value); }
            i.SaveAndReimport();
        }

        // ------------------------------------------------------------------ prefab
        static AudioClip A(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/" + n + ".wav");

        static GameObject Prefab()
        {
            var car = new GameObject("CrimsonRoadster");
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Fbx)); PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                model.name = "Model"; model.transform.SetParent(car.transform, false);
                var all = new Dictionary<string, Transform>(); foreach (var t in model.GetComponentsInChildren<Transform>(true)) all[t.name] = t;
                Transform N(string n) { if (all.TryGetValue(n, out var t)) return t; throw new Exception("Brak czesci w FBX: " + n); }
                // the nose has to look along +Z and the driver has to sit on the left
                Vector3 fl = N("Hub_FL").position, rl = N("Hub_RL").position; if (fl.z < rl.z) model.transform.rotation = Quaternion.Euler(0, 180, 0) * model.transform.rotation;
                if (N("Hub_FL").position.x > 0) Debug.LogWarning("Crimson Roadster: lewa i prawa strona sa zamienione, sprawdz ustawienia importu FBX.");

                var rb = car.AddComponent<Rigidbody>(); rb.mass = 1380; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; SetDrag(rb);
                var input = car.AddComponent<RoadsterInput>(); var ctl = car.AddComponent<RoadsterController>(); ctl.input = input; ctl.centerOfMass = N("CenterOfMass");

                // ---- colliders
                var cols = new GameObject("Colliders").transform; cols.SetParent(car.transform, false);
                foreach (var t in all.Values.Where(t => t.name.StartsWith("COL_")).ToArray())
                {
                    var mf = t.GetComponent<MeshFilter>(); var mc = t.gameObject.AddComponent<MeshCollider>(); mc.convex = true; mc.sharedMesh = mf.sharedMesh;
                    UnityEngine.Object.DestroyImmediate(t.GetComponent<MeshRenderer>()); UnityEngine.Object.DestroyImmediate(mf); t.SetParent(cols, true);
                }
                float[] radius = { 0.36f, 0.36f, 0.372f, 0.372f }; string[] id = { "FL", "FR", "RL", "RR" }; const float spring = 70000, travel = 0.15f, target = 0.42f; float load = rb.mass * 9.81f / 4, rest = (1 - target) * travel - load / spring;
                ctl.wheels = new RoadsterController.Wheel[4];
                for (int i = 0; i < 4; i++)
                {
                    bool front = i < 2; var hub = N("Hub_" + id[i]); var g = new GameObject("WheelCollider_" + id[i]); g.transform.SetParent(cols, false); g.transform.position = hub.position + Vector3.up * rest;
                    var w = g.AddComponent<WheelCollider>(); w.radius = radius[i]; w.mass = front ? 26 : 30; w.suspensionDistance = travel; w.forceAppPointDistance = 0.12f; w.wheelDampingRate = 0.35f;
                    w.suspensionSpring = new JointSpring { spring = spring, damper = 4600, targetPosition = target };
                    w.forwardFriction = new WheelFrictionCurve { extremumSlip = 0.22f, extremumValue = 1.0f, asymptoteSlip = 0.75f, asymptoteValue = 0.72f, stiffness = front ? 1.55f : 1.75f };
                    w.sidewaysFriction = new WheelFrictionCurve { extremumSlip = 0.18f, extremumValue = 1.0f, asymptoteSlip = 0.5f, asymptoteValue = 0.74f, stiffness = front ? 1.50f : 1.62f };
                    ctl.wheels[i] = new RoadsterController.Wheel { collider = w, hub = hub, wheel = N("Wheel_" + id[i]), front = front, left = i % 2 == 0 };
                }

                // ---- LOD
                var rs = model.GetComponentsInChildren<MeshRenderer>(true); var lod = car.AddComponent<LODGroup>();
                Renderer[] Of(int l) => rs.Where(r => l == 0 ? !r.name.Contains("_LOD") : r.name.EndsWith("_LOD" + l)).Cast<Renderer>().ToArray();
                lod.fadeMode = LODFadeMode.None; lod.SetLODs(new[] { new LOD(0.28f, Of(0)), new LOD(0.09f, Of(1)), new LOD(0.008f, Of(2)) }); lod.RecalculateBounds();

                // ---- sound
                var au = new GameObject("Audio"); au.transform.SetParent(car.transform, false); var snd = au.AddComponent<RoadsterAudio>(); snd.car = ctl; snd.input = input;
                int[] rpm = { 850, 1500, 2250, 3000, 4000, 5000, 6000, 7000 }; snd.engine = rpm.Select(r => new RoadsterAudio.RpmClip { rpm = r, on = A("Engine_On_" + r.ToString("0000")), off = A("Engine_Off_" + r.ToString("0000")) }).ToArray();
                snd.starter = A("Engine_Start"); snd.stop = A("Engine_Stop"); snd.skid = A("Tyre_Skid"); snd.wind = A("Wind_Loop"); snd.road = A("Road_Loop"); snd.horn = A("Horn_Loop"); snd.shift = A("Gear_Shift"); snd.pops = new[] { A("Exhaust_Pop_1"), A("Exhaust_Pop_2"), A("Exhaust_Pop_3") };
                snd.exhausts = new[] { N("Exhaust_L"), N("Exhaust_R") }; snd.engineBay = N("Engine");

                // ---- exhaust fumes
                var ex = car.AddComponent<RoadsterExhaust>(); ex.car = ctl; ex.sound = snd; ex.pipes = new[] { N("Exhaust_L"), N("Exhaust_R") };
                ex.smoke = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Exhaust_Smoke.mat"); ex.flame = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Exhaust_Flame.mat");

                // ---- moving parts; axes in car space (x right, y up, z forward)
                var p = car.AddComponent<RoadsterParts>(); p.car = ctl; p.sound = snd; p.doorOpen = A("Door_Open"); p.doorClose = A("Door_Close"); p.hoodMove = A("Hood_Move");
                RoadsterParts.Part P(string n, Vector3 axis) => new RoadsterParts.Part { t = N(n), axis = axis };
                p.steeringWheel = P("SteeringWheel", new Vector3(0, -0.3746f, 0.9272f));
                p.needleSpeed = P("Needle_Speed", new Vector3(0.2109f, 0.3147f, -0.9255f));
                p.needleRpm = P("Needle_RPM", new Vector3(0.0744f, 0.3210f, -0.9441f));
                p.needleFuel = P("Needle_Fuel", new Vector3(0.1348f, 0.3190f, -0.9381f));
                p.clockHour = P("Clock_Hour", new Vector3(0.0000f, 0.3219f, -0.9468f));
                p.clockMinute = P("Clock_Minute", new Vector3(0.0000f, 0.3219f, -0.9468f));
                p.clockSecond = P("Clock_Second", new Vector3(0.0000f, 0.3219f, -0.9468f));
                p.pedalThrottle = P("Pedal_Throttle", Vector3.left); p.pedalBrake = P("Pedal_Brake", Vector3.left); p.pedalClutch = P("Pedal_Clutch", Vector3.left); p.shifter = P("Shifter", Vector3.right);
                p.engine = P("Engine", Vector3.forward); p.fan = P("Fan", Vector3.forward); p.pulleys = new[] { P("Pulley_Crank", Vector3.forward), P("Pulley_Pump", Vector3.forward), P("Pulley_Alternator", Vector3.forward), P("Pulley_Idler", Vector3.forward) }; p.pulleyRatio = new[] { 1f, 1.32f, 2.18f, 2.47f };
                p.doorLeft = P("Door_L", Vector3.up); p.doorRight = P("Door_R", Vector3.up); p.hood = P("Hood", Vector3.right);

                // ---- lights
                var li = car.AddComponent<RoadsterLights>(); li.car = ctl; li.sound = snd; li.tick = A("Indicator_Tick"); li.renderers = rs.Where(r => r.sharedMaterials.Any(m => m && m.name.StartsWith("Light"))).Cast<Renderer>().ToArray(); float k = Pipeline == Pipe.Hdrp ? 900f : Pipeline == Pipe.Urp ? 6f : 0.25f;
                Light L(string n, LightType ty, Color c, float inten, float range, Quaternion r) { var g = new GameObject("Light"); g.transform.SetParent(N(n), false); g.transform.position = N(n).position; g.transform.rotation = r; var l = g.AddComponent<Light>(); l.type = ty; l.color = c; l.intensity = inten * k; l.range = range; l.shadows = LightShadows.None; l.spotAngle = 68; l.innerSpotAngle = 22; return l; }
                li.headLights = new[] { L("Light_Head_L", LightType.Spot, new Color(1, 0.91f, 0.78f), 14, 75, Quaternion.Euler(4, -2, 0)), L("Light_Head_R", LightType.Spot, new Color(1, 0.91f, 0.78f), 14, 75, Quaternion.Euler(4, 2, 0)) };
                li.tailLights = new[] { L("Light_Tail_L", LightType.Point, new Color(1, 0.05f, 0.03f), 0.6f, 3, Quaternion.identity), L("Light_Tail_R", LightType.Point, new Color(1, 0.05f, 0.03f), 0.6f, 3, Quaternion.identity) };
                foreach (var l in li.headLights) l.transform.position += Vector3.forward * 0.25f; foreach (var l in li.tailLights) l.transform.position += Vector3.back * 0.3f;

                var prefab = PrefabUtility.SaveAsPrefabAsset(car, PrefabPath); return prefab;
            }
            finally { UnityEngine.Object.DestroyImmediate(car); }
        }

        static void SetDrag(Rigidbody rb)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearDamping = 0.01f; rb.angularDamping = 0.1f;
#else
            rb.drag = 0.01f; rb.angularDrag = 0.1f;
#endif
        }

        // ------------------------------------------------------------------ demo scene
        static Material Simple(string n, Color c, float smooth)
        {
            string path = Root + "/Materials/" + n + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); var pipe = Pipeline; var sh = pipe == Pipe.Hdrp ? Find("HDRP/Lit") : pipe == Pipe.Urp ? Find("Universal Render Pipeline/Lit") : Find("Standard");
            if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); } else m.shader = sh; Fill(m, new M { color = c, smooth = smooth }, pipe); EditorUtility.SetDirty(m); return m;
        }

        static void Demo(GameObject prefab)
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Material asphalt = Simple("Demo_Asphalt", C(0.27f, 0.265f, 0.26f), 0.28f), line = Simple("Demo_Line", C(0.85f, 0.85f, 0.82f), 0.3f), block = Simple("Demo_Ramp", C(0.55f, 0.52f, 0.48f), 0.3f), cone = Simple("Demo_Cone", C(0.95f, 0.38f, 0.08f), 0.4f);
            GameObject Box(string n, Vector3 pos, Vector3 size, Quaternion r, Material m) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; g.transform.SetPositionAndRotation(pos, r); g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = m; g.isStatic = true; return g; }
            Box("Asfalt", new Vector3(0, -0.5f, 250), new Vector3(400, 1, 1200), Quaternion.identity, asphalt);
            for (int i = 0; i < 90; i++) { var l = Box("Linia", new Vector3(-3.5f, 0.003f, i * 12 - 250), new Vector3(0.15f, 0.006f, 4), Quaternion.identity, line); UnityEngine.Object.DestroyImmediate(l.GetComponent<Collider>()); }
            for (int i = 0; i < 12; i++) { var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder); c.name = "Pacholek"; c.transform.position = new Vector3(12 + (i % 2) * 4, 0.35f, 25 + i * 14); c.transform.localScale = new Vector3(0.35f, 0.35f, 0.35f); c.GetComponent<Renderer>().sharedMaterial = cone; c.AddComponent<Rigidbody>().mass = 2; }
            Box("Rampa", new Vector3(-22, 0.55f, 90), new Vector3(8, 0.5f, 14), Quaternion.Euler(-9, 0, 0), block); for (int i = 0; i < 8; i++) Box("Nierownosc", new Vector3(32, -0.02f, 30 + i * 5), new Vector3(7, 0.16f, 0.7f), Quaternion.identity, block);
            var sun = new GameObject("Slonce").AddComponent<Light>(); sun.type = LightType.Directional; sun.color = new Color(1, 0.95f, 0.86f); sun.intensity = Pipeline == Pipe.Hdrp ? 90000 : 1.35f; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(38, -35, 0); RenderSettings.sun = sun;
            var sky = Shader.Find("Skybox/Procedural"); if (sky && Pipeline != Pipe.Hdrp) { string sp = Root + "/Materials/Demo_Sky.mat"; var sm = AssetDatabase.LoadAssetAtPath<Material>(sp); if (!sm) { sm = new Material(sky); AssetDatabase.CreateAsset(sm, sp); } sm.SetFloat("_AtmosphereThickness", 0.85f); sm.SetFloat("_Exposure", 1.15f); sm.SetColor("_GroundColor", C(0.35f, 0.33f, 0.31f)); RenderSettings.skybox = sm; RenderSettings.ambientMode = AmbientMode.Skybox; }
            var probe = new GameObject("Odbicia").AddComponent<ReflectionProbe>(); probe.transform.position = new Vector3(0, 2, 0); probe.size = new Vector3(2000, 200, 2000); probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.OnAwake; probe.resolution = 256;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab); go.transform.position = new Vector3(0, 0.05f, 0); var ctl = go.GetComponent<RoadsterController>();
            var cam = new GameObject("Kamera") { tag = "MainCamera" }; var cc = cam.AddComponent<Camera>(); cc.fieldOfView = 52; cc.nearClipPlane = 0.05f; cc.farClipPlane = 2500; cc.allowHDR = true; cam.AddComponent<AudioListener>(); cam.transform.SetPositionAndRotation(new Vector3(-4.2f, 1.7f, 3.9f), Quaternion.LookRotation(new Vector3(4.2f, -1.15f, -5.2f)));
            var rc = cam.AddComponent<RoadsterCamera>(); rc.car = ctl; rc.driverEye = go.GetComponentsInChildren<Transform>(true).First(t => t.name == "DriverEye"); var hud = cam.AddComponent<RoadsterHud>(); hud.car = ctl;
            EditorSceneManager.SaveScene(sc, ScenePath);
        }
    }
}
