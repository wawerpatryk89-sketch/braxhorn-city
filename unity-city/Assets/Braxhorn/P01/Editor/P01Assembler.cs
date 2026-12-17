using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using Object = UnityEngine.Object;

namespace Braxhorn.P01.EditorTools
{
    // Explicit menu command. Importing the package never edits an open scene.
    public static class P01Assembler
    {
        const string Root = "Assets/Braxhorn/P01";
        const string Model = Root + "/BRAXHORN_P01.fbx";

        struct Finish
        {
            public Color tint;
            public float metal, rough, emission, coat;
            public Finish(string hex, float m, float r, float alpha, float e, float cc)
            {
                Color c;
                if (!ColorUtility.TryParseHtmlString("#" + hex, out c)) throw new ArgumentException(hex);
                c.a = alpha; tint = c; metal = m; rough = r; emission = e; coat = cc;
            }
        }
        static readonly Dictionary<string, Finish> Finishes = new Dictionary<string, Finish>
        {
            { "Gelcoat", new Finish("F5F7FF", 0.1f, 0.21f, 1.0f, 0.0f, 0.55f) },
            { "Cobalt", new Finish("0638A6", 0.32f, 0.205f, 1.0f, 0.0f, 0.5f) },
            { "DeepV", new Finish("0B162F", 0.29f, 0.23f, 1.0f, 0.0f, 0.4f) },
            { "Aqua", new Finish("09CEF8", 0.25f, 0.22f, 1.0f, 0.35f, 0.0f) },
            { "Decal", new Finish("FFFFFF", 0.04f, 0.26f, 1.0f, 0.0f, 0.0f) },
            { "Rubber", new Finish("10131B", 0.015f, 0.48f, 1.0f, 0.0f, 0.0f) },
            { "Steel", new Finish("D3DBE5", 0.96f, 0.15f, 1.0f, 0.0f, 0.0f) },
            { "Aluminium", new Finish("A6AFBC", 0.84f, 0.29f, 1.0f, 0.0f, 0.0f) },
            { "Frames", new Finish("10141F", 0.46f, 0.185f, 1.0f, 0.0f, 0.0f) },
            { "Carbon", new Finish("232935", 0.27f, 0.33f, 1.0f, 0.0f, 0.0f) },
            { "Graphite", new Finish("343746", 0.68f, 0.205f, 1.0f, 0.0f, 0.6f) },
            { "Seat", new Finish("1D202A", 0.04f, 0.54f, 1.0f, 0.0f, 0.0f) },
            { "Trim", new Finish("124AFF", 0.24f, 0.29f, 1.0f, 0.0f, 0.0f) },
            { "Deck", new Finish("595C64", 0.0f, 0.66f, 1.0f, 0.0f, 0.0f) },
            { "Shield", new Finish("145159", 0.24f, 0.105f, 0.61f, 0.0f, 0.0f) },
            { "Smoked", new Finish("182834", 0.48f, 0.12f, 1.0f, 0.0f, 0.0f) },
            { "SapphireLens", new Finish("0419BB", 0.3f, 0.16f, 1.0f, 0.24f, 0.0f) },
            { "PoliceLED", new Finish("0F63FF", 0.05f, 0.2f, 1.0f, 14.0f, 0.0f) },
            { "CoreLED", new Finish("4BC4FF", 0.0f, 0.23f, 1.0f, 8.0f, 0.0f) },
            { "Starboard", new Finish("00FF8A", 0.08f, 0.22f, 1.0f, 4.0f, 0.0f) },
            { "Port", new Finish("FF1614", 0.05f, 0.25f, 1.0f, 4.0f, 0.0f) },
            { "Aft", new Finish("F7FCFF", 0.05f, 0.2f, 1.0f, 3.0f, 0.0f) },
            { "MFD", new Finish("086297", 0.17f, 0.2f, 1.0f, 0.48f, 0.0f) },
            { "Bathymetry", new Finish("90CEE4", 0.19f, 0.36f, 1.0f, 0.46f, 0.0f) },
            { "Track", new Finish("FFBD43", 0.08f, 0.28f, 1.0f, 0.63f, 0.0f) },
        };
        static void Set(Material m, string key, float value)
        {
            if (m.HasProperty(key)) m.SetFloat(key, value);
        }
        static Material NewMaterial(string key, Shader shader, bool urp, string dir)
        {
            Finish f = Finishes[key];
            var m = new Material(shader) { name = key };
            m.SetColor(urp ? "_BaseColor" : "_Color", f.tint);
            Set(m, "_Metallic", f.metal);
            Set(m, urp ? "_Smoothness" : "_Glossiness", 1f - f.rough);
            Set(m, "_ClearCoatMask", f.coat);
            Set(m, "_ClearCoatSmoothness", .855f);
            if (f.emission > 0f)
            {
                m.EnableKeyword("_EMISSION");
                Color radiance = f.tint.linear * f.emission;
                radiance.a = 1;
                m.SetColor("_EmissionColor", radiance);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (f.tint.a < 1f)
            {
                Set(m, "_Surface", 1); Set(m, "_Mode", 2);
                Set(m, "_Blend", 0); Set(m, "_ZWrite", 0);
                Set(m, "_SrcBlend", (float)BlendMode.SrcAlpha);
                Set(m, "_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                Set(m, "_SrcBlendAlpha", (float)BlendMode.One);
                Set(m, "_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                m.SetOverrideTag("RenderType", "Transparent");
                m.DisableKeyword("_ALPHATEST_ON"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                m.EnableKeyword(urp ? "_SURFACE_TYPE_TRANSPARENT" : "_ALPHABLEND_ON");
                Set(m, "_Cull", (float)CullMode.Off);
                m.SetShaderPassEnabled("ShadowCaster", false);
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            else if (key == "Frames" || key == "Gelcoat" || key == "Decal" || key == "DeepV")
                Set(m, "_Cull", (float)CullMode.Off);
            var path = dir + "/" + key + ".mat";
            var old = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (old)
            {
                EditorUtility.CopySerialized(m, old);
                EditorUtility.SetDirty(old);
                Object.DestroyImmediate(m);
                return old;
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static Transform Child(Transform parent, string key, Vector3 position)
        {
            Transform t = new GameObject(key).transform;
            t.SetParent(parent, false); t.localPosition = position;
            return t;
        }

        static Transform Find(Transform parent, string name)
        {
            foreach (var t in parent.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            throw new InvalidDataException("Brak węzła " + name);
        }

        static AudioSource Speaker(Transform parent, string clip, Vector3 point, float volume)
        {
            var a = Child(parent, clip, point).gameObject.AddComponent<AudioSource>();
            a.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/" + clip + ".wav");
            if (!a.clip) throw new InvalidDataException("Brak nagrania " + clip + ".wav");
            a.playOnAwake = false; a.spatialBlend = 1f;
            a.loop = true; a.volume = volume; a.minDistance = 4f; a.maxDistance = 82f;
            a.dopplerLevel = .25f;
            return a;
        }
        static Light Lamp(Transform parent, string key, float side)
        {
            var l = Child(parent, key, new Vector3(.58f * side, 1.86f, -.69f)).gameObject.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(.027f, .212f, 1f);
            l.range = 3.3f; l.intensity = 1.8f; l.shadows = LightShadows.None;
            l.enabled = false;
            return l;
        }

        // Recover forward, up, handedness and units from four physical mounting points
        // so that importer axis conversion does not change the waterline or shaft axis.
        static void Orient(Transform pivot)
        {
            var pl = Find(pivot, "Prop_L"); var pr = Find(pivot, "Prop_R");
            var ll = Find(pivot, "Flash_L"); var lr = Find(pivot, "Flash_R");
            var w = Find(pivot, "Wheel");
            Vector3 centre = (pl.position + pr.position) * 0.5f;
            Vector3 right = pr.position - pl.position;
            if (right.magnitude < 1e-6f) throw new InvalidDataException("Brak rozstawu śrub.");
            Vector3 a = (ll.position + lr.position) * .5f - centre;
            Vector3 b = w.position - centre - right * (.508f / .764f);
            Vector3 forward = (2.023f * b - 1.015f * a).normalized;
            Vector3 up = (4.747f * a - 4.303f * b).normalized;
            float scale = .764f / right.magnitude;
            pivot.localScale = Vector3.one * scale;
            pivot.rotation = Quaternion.Inverse(Quaternion.LookRotation(forward, up));
            if ((pr.position - pl.position).x < 0f)
            {
                var mirror = Child(pivot.parent, "AxisCorrection", Vector3.zero);
                pivot.SetParent(mirror, true);
                mirror.localScale = new Vector3(-1f, 1f, 1f);
            }
            centre = (pl.position + pr.position) * .5f;
            pivot.position += new Vector3(0, -.263f, -4.992f) - centre;
            Vector3 desired = new Vector3(.508f, .752f, -.245f);
            if ((w.position - desired).magnitude > .012f ||
                (lr.position - new Vector3(.58f,1.76f,-.689f)).magnitude > .012f)
                throw new InvalidDataException("Niezgodna skala, orientacja lub osie FBX.");
        }

        [MenuItem("BRAXHORN/P-01/Utwórz prefab")]
        public static void Create() => Build(false);

        [MenuItem("BRAXHORN/P-01/Patrol na sygnale")]
        public static void CreatePatrol() => Build(true);

        public static GameObject Build(bool patrol, bool inCity = false)
        {
            var pipeline = GraphicsSettings.currentRenderPipeline;
            bool urp = pipeline != null;
            if (urp && !pipeline.GetType().Name.Contains("Universal"))
                throw new NotSupportedException("Wymagany URP lub Built-in Render Pipeline.");
            Shader shader = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
            if (!shader) throw new InvalidOperationException("Brak shadera Lit lub Standard.");
            var importer = AssetImporter.GetAtPath(Model) as ModelImporter;
            if (!importer) throw new FileNotFoundException(Model);
            if (importer.materialImportMode == ModelImporterMaterialImportMode.None)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.SaveAndReimport();
            }
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            if (!asset) throw new InvalidDataException("Nie udało się wczytać FBX.");
            var stage = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            string assetName = patrol ? "BRAXHORN_P01_Patrol" : "BRAXHORN_P01";
            var root = new GameObject(assetName);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, stage);
            try
            {
                var pivot = Child(root.transform, "Hull", Vector3.zero);
                var body = Object.Instantiate(asset, pivot, false);
                body.name = "P01";
                Orient(pivot);
                var rig = root.AddComponent<P01Patrol>();
                rig.portProp = Find(pivot,"Prop_L");
                rig.starboardProp = Find(pivot,"Prop_R");
                rig.wheel = Find(pivot,"Wheel");
                rig.portLED = Find(pivot,"Flash_L").GetComponent<Renderer>();
                rig.starboardLED = Find(pivot,"Flash_R").GetComponent<Renderer>();
                rig.portNav = Find(pivot,"Nav_L").GetComponent<Renderer>();
                rig.starboardNav = Find(pivot,"Nav_R").GetComponent<Renderer>();
                if (!rig.portLED || !rig.starboardLED || !rig.portNav || !rig.starboardNav)
                    throw new InvalidDataException("Brak siatki światła.");
                rig.portLED.enabled = true; rig.starboardLED.enabled = false;
                rig.portLight = Lamp(root.transform, "PortGlow", -1);
                rig.starboardLight = Lamp(root.transform, "StarboardGlow", 1);
                rig.SetSiren(patrol);
                rig.sirenSound = Speaker(root.transform, "P01_Syrena", new Vector3(0,1.725f,-.688f), patrol ? .145f : .36f);
                rig.motors = Speaker(root.transform, patrol ? "P01_Motors_Patrol" : "P01_Motors",
                    new Vector3(0,.417f,-4.829f), patrol ? .65f : .52f);
                rig.cameraAnchor = Child(root.transform, "PilotView", new Vector3(.475f, 1.326f, -.955f));
                rig.cameraAnchor.localRotation = Quaternion.Euler(8f, 0, 0);
                string dir = Root + "/Stanowisko";
                if (!inCity || !AssetDatabase.IsValidFolder(dir))
                {
                    var folder = AssetDatabase.CreateFolder(Root, inCity ? "Stanowisko" : (patrol ? "Prefab_Patrol" : "Prefab"));
                    dir = AssetDatabase.GUIDToAssetPath(folder);
                }
                if (String.IsNullOrEmpty(dir)) throw new IOException("Brak katalogu wynikowego.");
                var library = new Dictionary<string, Material>();
                foreach (var renderer in body.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var slots = renderer.sharedMaterials;
                    for (int i=0;i<slots.Length;i++)
                    {
                        if (!slots[i]) throw new InvalidDataException("Brak materiału " + renderer.name);
                        string key = slots[i].name;
                        if (!Finishes.ContainsKey(key))
                        {
                            var match = Finishes.Keys.FirstOrDefault(k => key.EndsWith("-" + k, StringComparison.Ordinal)
                                || key.EndsWith("::" + k, StringComparison.Ordinal));
                            if (match == null) throw new InvalidDataException("Nierozpoznany materiał " + key);
                            key = match;
                        }
                        if (!library.TryGetValue(key, out var replacement))
                        {
                            replacement = NewMaterial(key, shader, urp, dir);
                            library[key] = replacement;
                        }
                        slots[i] = replacement;
                    }
                    renderer.sharedMaterials = slots;
                }
                string path = dir + "/" + assetName + ".prefab";
                var prefab = PrefabUtility.SaveAsPrefabAsset(root,path);
                if (!prefab) throw new IOException("Brak zapisu prefabu.");
                AssetDatabase.SaveAssets();
                if (!inCity && !Application.isBatchMode)
                {
                    Selection.activeObject = prefab;
                    EditorGUIUtility.PingObject(prefab);
                }
                Debug.Log("P-01 | " + path + " | Materiały " + library.Count);
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(stage);
            }
        }
    }
}
