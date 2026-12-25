using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ShadowQualityUnity = UnityEngine.ShadowQuality;
using Object = UnityEngine.Object;

// PRÓBA URP, KROK 2: mały projekt z samą galerią. Ustawia Unity 6 URP według dokumentacji (Forward+, GPU Resident Drawer, SSAO, odbicia, Vulkan),
// stawia lampy, sondy odbić i Braxa z kamerą, a potem buduje osobną aplikację „Galeria URP" (com.braxhorn.galeriaurp).
public static class BraxUrpBuild
{
    const string Kat = "Assets/Proba/Ustawienia", Wejscie = "Assets/Proba/Zlozone/Galeria.unity", Wyjscie = "Assets/Proba/Zlozone/Start.unity";
    static void Log(string s) => Debug.Log("BRAX_URP " + s);

    public static void Zbuduj()
    {
        try { Wspolne(); Android(); Shadery(); Potoki(); Scena(); Apk(); Log("GOTOWE"); }
        catch (Exception e) { Debug.LogException(e); Log("PRZERWANE " + e.GetType().Name + ": " + e.Message); EditorApplication.Exit(1); throw; }
    }

    // ta sama scena jako program na Linuksa, tylko do zdjęć na GitHubie (GaleriaZdjecia); APK nie powstaje
    public static void Zdjecia()
    {
        try { Wspolne(); Shadery(); Potoki(); Scena(); Linux(); Log("GOTOWE"); }
        catch (Exception e) { Debug.LogException(e); Log("PRZERWANE " + e.GetType().Name + ": " + e.Message); EditorApplication.Exit(1); throw; }
    }
    static void Linux()
    {
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x); PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLCore });
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 720; PlayerSettings.runInBackground = true; string cel = Path.GetFullPath("../build/Zdjecia/galeria.x86_64"); Directory.CreateDirectory(Path.GetDirectoryName(cel));
        var w = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Wyjscie }, locationPathName = cel, target = BuildTarget.StandaloneLinux64, targetGroup = BuildTargetGroup.Standalone, options = BuildOptions.None }); if (w.summary.result != BuildResult.Succeeded || !File.Exists(cel)) throw new BuildFailedException("program do zdjęć: " + w.summary.result + ", błędów " + w.summary.totalErrors);
    }

    static void Wspolne()
    {
        PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.companyName = "Braxhorn"; PlayerSettings.productName = "Galeria URP"; PlayerSettings.gpuSkinning = true; PlayerSettings.stripEngineCode = false; PlayerSettings.bakeCollisionMeshes = true;
        // BatchRendererGroup Variants: Keep All (wymaganie GPU Resident Drawer); w skryptach jest tylko do odczytu, więc przez plik ustawień
        using (var g = new SerializedObject(GraphicsSettings.GetGraphicsSettings())) { Pole(g, "m_BrgStripping").intValue = (int)BatchRendererGroupStrippingMode.KeepAll; g.ApplyModifiedPropertiesWithoutUndo(); }
        AssetDatabase.SaveAssets(); if (EditorGraphicsSettings.batchRendererGroupShaderStrippingMode != BatchRendererGroupStrippingMode.KeepAll) Log("UWAGA BatchRendererGroup Variants: " + EditorGraphicsSettings.batchRendererGroupShaderStrippingMode);
    }
    static void Android()
    {
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.braxhorn.galeriaurp"); PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP); PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft; PlayerSettings.SetMobileMTRendering(NamedBuildTarget.Android, true);
        PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, Il2CppCodeGeneration.OptimizeSpeed); PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Release);
        EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC; EditorUserBuildSettings.buildAppBundle = false; EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
    }
    static void Shadery()
    {
        foreach (string n in new[] { "Braxhorn/ChampionsPBR", "Braxhorn/CityStaticPBR", "Braxhorn/SufitLED", "Braxhorn/ObsadaG/Cialo", "Braxhorn/ObsadaG/Wlosy", "Braxhorn/ObsadaG/Rogowka" })
        {
            var s = Shader.Find(n); if (!s) throw new FileNotFoundException("brak shadera " + n); if (ShaderUtil.ShaderHasError(s)) throw new InvalidDataException("shader z błędem " + n + ": " + string.Join(" | ", ShaderUtil.GetShaderMessages(s).Take(5).Select(m => m.message + " @" + m.line)));
        }
    }

    // ---- dwa zestawy jakości, jak chce właściciel: „czym lepszy telefon, tym lepsza grafika"
    static UniversalRenderPipelineAsset Potok(string nazwa, bool wysoka)
    {
        var d = ScriptableObject.CreateInstance<UniversalRendererData>(); d.name = "Renderer " + nazwa; AssetDatabase.CreateAsset(d, Kat + "/Renderer_" + nazwa + ".asset");
        d.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset"); if (!d.postProcessData) throw new FileNotFoundException("PostProcessData URP");
        d.renderingMode = RenderingMode.ForwardPlus; d.depthPrimingMode = DepthPrimingMode.Disabled; d.copyDepthMode = CopyDepthMode.AfterOpaques; d.shadowTransparentReceive = false;
        var ao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>(); ao.name = "SSAO"; AssetDatabase.AddObjectToAsset(ao, d); AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ao, out string _, out long id);
        var so = new SerializedObject(ao); void I(string p, int v) => Pole(so, "m_Settings." + p).intValue = v; void F(string p, float v) => Pole(so, "m_Settings." + p).floatValue = v; void T(string p, bool v) => Pole(so, "m_Settings." + p).boolValue = v;
        I("AOMethod", 1); T("Downsample", true); T("AfterOpaque", true); I("Source", 0); I("NormalSamples", 1); I("Samples", wysoka ? 1 : 2); I("BlurQuality", wysoka ? 1 : 2); F("Intensity", .9f);          // po narysowaniu sceny zacienienie działa na całe światło, więc słabiej niż na samo rozproszone
        F("Radius", .32f); F("DirectLightingStrength", .2f); F("Falloff", 60f); so.ApplyModifiedPropertiesWithoutUndo();
        var sd = new SerializedObject(d); var l = Pole(sd, "m_RendererFeatures"); l.arraySize = 1; l.GetArrayElementAtIndex(0).objectReferenceValue = ao; var mapa = Pole(sd, "m_RendererFeatureMap"); mapa.arraySize = 1; mapa.GetArrayElementAtIndex(0).longValue = id; sd.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(d);

        var a = UniversalRenderPipelineAsset.Create(d); a.name = "URP " + nazwa; AssetDatabase.CreateAsset(a, Kat + "/URP_" + nazwa + ".asset");
        a.supportsHDR = true; a.msaaSampleCount = 4;          // to samo w obu zestawach: zmiana w trakcie gry odtwarza bufor ekranu (BraxGrafika.Msaa)
         a.renderScale = wysoka ? 1f : .8f; a.upscalingFilter = wysoka ? UpscalingFilterSelection.Auto : UpscalingFilterSelection.FSR; a.supportsCameraDepthTexture = false; a.supportsCameraOpaqueTexture = false;
        a.shadowDistance = wysoka ? 95f : 55f; a.shadowCascadeCount = 2; a.cascadeBorder = .15f; a.shadowDepthBias = .8f; a.shadowNormalBias = .6f; a.useSRPBatcher = true; a.supportsDynamicBatching = false; a.colorGradingMode = ColorGradingMode.HighDynamicRange; a.gpuResidentDrawerMode = GPUResidentDrawerMode.InstancedDrawing; a.gpuResidentDrawerEnableOcclusionCullingInCameras = !wysoka; a.smallMeshScreenPercentage = wysoka ? .15f : .3f;          // rzeczy mniejsze niż 2–3 punkty ekranu nie są rysowane. NISKA: GPU Occlusion Culling (Unity 6): to, co za ścianą, też nie; ŚREDNIA i WYSOKA bez, do porównania na telefonie
        var p = new SerializedObject(a); void B(string n, bool v) => Pole(p, n).boolValue = v; void N(string n, int v) => Pole(p, n).intValue = v;
        N("m_MainLightRenderingMode", (int)LightRenderingMode.PerPixel); B("m_MainLightShadowsSupported", true); N("m_MainLightShadowmapResolution", wysoka ? 2048 : 1024); N("m_AdditionalLightsRenderingMode", (int)LightRenderingMode.PerPixel); B("m_AdditionalLightShadowsSupported", false); N("m_AdditionalLightsPerObjectLimit", 8);
        B("m_ReflectionProbeBlending", true); B("m_ReflectionProbeBoxProjection", true); B("m_SoftShadowsSupported", true); N("m_SoftShadowQuality", wysoka ? (int)SoftShadowQuality.Medium : (int)SoftShadowQuality.Low); B("m_SupportsLightCookies", false); B("m_MixedLightingSupported", false); B("m_UseAdaptivePerformance", false); B("m_SupportDataDrivenLensFlare", false); B("m_SupportScreenSpaceLensFlare", false);
        p.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(a); return a;
    }
    static SerializedProperty Pole(SerializedObject o, string n) => o.FindProperty(n) ?? throw new InvalidDataException("URP nie ma pola " + n + " w " + o.targetObject.GetType().Name);

    static void Potoki()
    {
        AssetDatabase.DeleteAsset(Kat); Directory.CreateDirectory(Kat); AssetDatabase.Refresh(); var niska = Potok("Niska", false); var wysoka = Potok("Wysoka", true); AssetDatabase.SaveAssets();
        GraphicsSettings.defaultRenderPipeline = wysoka; int ile = QualitySettings.names.Length; if (ile < 5) throw new InvalidDataException("poziomów jakości " + ile); int teraz = QualitySettings.GetQualityLevel();
        for (int i = 0; i < ile; i++)
        {
            QualitySettings.SetQualityLevel(i, false); bool w = i >= 3; QualitySettings.renderPipeline = w ? wysoka : niska; QualitySettings.vSyncCount = 0; QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable; QualitySettings.globalTextureMipmapLimit = 0; QualitySettings.lodBias = w ? 1.6f : 1f;
            QualitySettings.streamingMipmapsActive = true; QualitySettings.streamingMipmapsMemoryBudget = w ? 1024 : 512; QualitySettings.streamingMipmapsAddAllCameras = true; QualitySettings.skinWeights = SkinWeights.FourBones; QualitySettings.realtimeReflectionProbes = true;
        }
        QualitySettings.SetQualityLevel(teraz, false); AssetDatabase.SaveAssets(); Log("URP: " + GraphicsSettings.currentRenderPipeline + ", poziomy " + string.Join(", ", QualitySettings.names));
        if (!wysoka.IsGPUResidentDrawerSupportedBySRP(out string czemu, out LogType _)) Log("UWAGA GPU Resident Drawer: " + czemu);
    }

    // Sufity LED (właściciel, 24.12.2026: „miała być panorama LED, droga mleczna zajebista, która się rusza", „w kinie planety, miały się ruszać"):
    // atrium i pasaże dostają płynącą Drogę Mleczną, kino układ planet krążących wokół słońca, strefa restauracyjna zostaje podwodna, szklana podłoga bez zmian.
    const string Panorama = "Assets/Mistrzowie/G1Sufit/g1_sufit_galaktyka.jpg";
    static void Sufity()
    {
        // panorama leży w pliku, który sufity miały od początku (g1_sufit_galaktyka.jpg, ten sam numer Unity): nowa właściwość _Droga z próby 2 wyszła w APK pusta
        var droga = AssetDatabase.LoadAssetAtPath<Texture2D>(Panorama); if (!droga || droga.width != 4096) throw new FileNotFoundException("panorama Drogi Mlecznej " + (droga ? droga.width + " px" : "brak"));
        var led = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).SelectMany(r => r.sharedMaterials).Where(m => m && m.shader && m.shader.name == "Braxhorn/SufitLED").Distinct().ToArray(); var plan = new Dictionary<string, float> { ["atrium"] = 0f, ["gwiazdy"] = 0f, ["niebo"] = 0f, ["ocean"] = 1f, ["kino"] = 5f };
        foreach (var m in led)
        {
            string n = m.name; int i = n.IndexOf("sufit_led_", StringComparison.Ordinal); string k = i < 0 ? "" : n.Substring(i + 10); if (plan.TryGetValue(k, out float scena)) { m.SetFloat("_Scena", scena); if (scena == 0f) { m.SetFloat("_Zwierzat", k == "atrium" ? 1f : 0f); m.SetFloat("_Moc", 1.2f);          // 1 = w atrium przelatują planety
                    if (m.GetTexture("_Niebo") != droga) throw new InvalidDataException("sufit " + n + " ma inny obraz: " + m.GetTexture("_Niebo")); } plan.Remove(k); }
            EditorUtility.SetDirty(m); Log("sufit " + n + ": obraz " + m.GetFloat("_Scena") + ", moc " + m.GetFloat("_Moc"));
        }
        if (plan.Count > 0) throw new InvalidDataException("brak sufitów LED: " + string.Join(", ", plan.Keys)); AssetDatabase.SaveAssets();
    }

    // Bryła budynku nie rzucała cienia, więc w promieniu cieni słońce świeciło przez dach na podłogi i ściany sklepów. Dach, stropy, ściany i elewacje
    // (od 8 m, bez płaskiego gruntu, szkła i rzeczy bardzo gęstych) rzucają cień; słońce wpada tylko przez szyby.
    static string CienBryly(float k)
    {
        int ile = 0; long tr = 0;
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!r.enabled || r.shadowCastingMode != ShadowCastingMode.Off || !r.sharedMaterials.All(Pelny)) continue; var f = r.GetComponent<MeshFilter>(); var b = r.bounds; if (!f || !f.sharedMesh || Mathf.Max(b.size.x, b.size.y, b.size.z) < 8f || b.max.y < .8f * k) continue;
            long t = 0; for (int i = 0; i < f.sharedMesh.subMeshCount; i++) t += f.sharedMesh.GetIndexCount(i) / 3; if (t > 15000) continue; r.shadowCastingMode = ShadowCastingMode.On; ile++; tr += t;
        }
        return ile + " części, " + tr / 1000 + " tys. trójkątów";
    }
    static bool Pelny(Material m) => m && m.shader && (m.shader.name == "Braxhorn/ChampionsPBR" || m.shader.name == "Braxhorn/CityStaticPBR") && !(m.HasProperty("_Transparent") && m.GetFloat("_Transparent") > 0f) && !(m.HasProperty("_AlphaClip") && m.GetFloat("_AlphaClip") > 0f) && !(m.HasProperty("_SkyGlass") && m.GetFloat("_SkyGlass") > 0f);

    // Rzecz, od której każdy promień w stronę słońca trafia w dach, strop albo ścianę, stoi cała w cieniu budynku: jej własny cień nic nie zmienia na ekranie.
    // Takie rzeczy nie muszą iść drugi i trzeci raz do mapy cieni. Sprawdzane promieniami dla każdej rzeczy z osobna; reszta (plac, okolice szyb, bryła budynku, Brax, ludzie) rzuca cień jak dotąd.
    static string CienieWnetrza(Vector3 doSlonca)
    {
        const int warstwa = 31;
        var wszystkie = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(r => r.enabled && r.shadowCastingMode == ShadowCastingMode.On).ToArray(); var tymczasowe = new List<GameObject>(); float Rozmiar(Bounds b) => Mathf.Max(b.size.x, b.size.y, b.size.z);
        bool tyl = Physics.queriesHitBackfaces; int ile = 0;
        try
        {
            foreach (var r in wszystkie)
            {
                var f = r.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh || Rozmiar(r.bounds) <= 4f || !r.sharedMaterials.All(Pelny) || r.GetComponentInParent<LODGroup>(true)) continue;
                var g = new GameObject("dach") { layer = warstwa }; g.transform.SetParent(r.transform, false); g.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; tymczasowe.Add(g);
            }
            Physics.queriesHitBackfaces = true; Physics.SyncTransforms();          // mała bryła = mniej rzeczy uznanych za zakryte, nigdy za dużo
            foreach (var r in wszystkie)
            {
                var b = r.bounds; if (Rozmiar(b) > 4f || r.GetComponentInParent<BraxGymPlayer>(true) || r.GetComponentInParent<BraxCialo>(true)) continue; bool zakryte = true;
                for (int i = 0; i < 9 && zakryte; i++) { var p = i == 8 ? b.center : b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f)); zakryte = Physics.Raycast(p, doSlonca, 200f, 1 << warstwa, QueryTriggerInteraction.Ignore); }
                if (zakryte) { r.shadowCastingMode = ShadowCastingMode.Off; ile++; }
            }
        }
        finally { Physics.queriesHitBackfaces = tyl; foreach (var g in tymczasowe) Object.DestroyImmediate(g); }
        return ile + " z " + wszystkie.Length + " (bryła budynku: " + tymczasowe.Count + ")";
    }

    static float L(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    static void Scena()
    {
        var scena = EditorSceneManager.OpenScene(Wejscie, OpenSceneMode.Single); var dane = File.ReadAllLines("Assets/Proba/Zlozone/Resources/proba-punkty.txt").Select(l => l.Trim().Split('|')).ToArray();
        float K = L(dane.First(f => f[0] == "K")[1]); var sr = dane.First(f => f[0] == "C"); float CX = L(sr[1]), CZ = L(sr[2]); Vector3 P(float x, float y, float z) => new Vector3(CX + x, y, CZ + z) * K;          // metry galerii -> świat (z na północ = front)
        var brak = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).SelectMany(r => r.sharedMaterials.Select(m => (r, m))).Where(q => q.m && (!q.m.shader || q.m.shader.name.StartsWith("Hidden/InternalError", StringComparison.Ordinal))).Select(q => q.m.name).Distinct().ToArray();
        if (brak.Length > 0) throw new InvalidDataException("materiały bez shadera: " + string.Join(", ", brak.Take(20)));

        Sufity();

        // słońce i niebo
        var slonce = new GameObject("Słońce").AddComponent<Light>(); slonce.type = LightType.Directional; slonce.color = new Color(1f, .955f, .88f); slonce.intensity = 2.1f; slonce.shadows = LightShadows.Soft; slonce.shadowStrength = 1f; slonce.transform.rotation = Quaternion.LookRotation(-new Vector3(-.45f, .78f, .42f)); RenderSettings.sun = slonce;
        RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.62f, .68f, .76f); RenderSettings.ambientEquatorColor = new Color(.56f, .55f, .53f); RenderSettings.ambientGroundColor = new Color(.40f, .38f, .35f); RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox; RenderSettings.fog = false;

        // kolory jak w materiałach (Neutral; ACES przesycał błękity i zjadał cienie), lekka poświata, subtelna winieta
        var prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, Kat + "/Obraz.asset"); T Dodaj<T>() where T : VolumeComponent { var c = prof.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, prof); return c; }
        Dodaj<Tonemapping>().mode.Override(TonemappingMode.Neutral); var bl = Dodaj<Bloom>(); bl.threshold.Override(1.15f); bl.intensity.Override(.28f); bl.scatter.Override(.6f); var ca = Dodaj<ColorAdjustments>(); ca.postExposure.Override(0f); ca.contrast.Override(0f); ca.saturation.Override(0f); var vi = Dodaj<Vignette>(); vi.intensity.Override(.16f); vi.smoothness.Override(.5f); EditorUtility.SetDirty(prof);
        var obraz = new GameObject("Obraz").AddComponent<Volume>(); obraz.isGlobal = true; obraz.sharedProfile = prof;

        // lampy: pod sufitem pasaży, w sklepach i w atrium
        var lampy = new List<Light>(); var moc = new List<float>(); var grupa = new GameObject("Lampy").transform; var bialy = new Color(1f, .95f, .88f); var chlodny = new Color(.80f, .90f, 1f);
        void Lampa(Vector3 m, float sila, float zasieg, Color kolor, float kat = 150f)
        {
            var g = new GameObject("lampa " + lampy.Count); g.transform.SetParent(grupa, false); g.transform.position = P(m.x, m.y, m.z); g.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward); var s = g.AddComponent<Light>(); s.type = LightType.Spot; s.spotAngle = kat; s.innerSpotAngle = kat * .45f; s.range = zasieg * K; s.intensity = sila; s.color = kolor; s.shadows = LightShadows.None; s.renderMode = LightRenderMode.ForcePixel; lampy.Add(s); moc.Add(sila);
        }
        for (float z = -45f; z <= 50f; z += 9.5f) foreach (float x in new[] { -9.8f, 9.8f }) { Lampa(new Vector3(x, 5.4f, z), 26f, 11f, bialy); Lampa(new Vector3(x, 10.7f, z), 24f, 11f, bialy); }          // pasaż środkowy, oba piętra
        foreach (float z in new[] { 34f, -19f }) for (float x = -42f; x <= 42f; x += 10.5f) if (Mathf.Abs(x) > 14f) { Lampa(new Vector3(x, 4.8f, z), 24f, 11f, bialy); Lampa(new Vector3(x, 10.7f, z), 24f, 11f, bialy); }          // pasaże w poprzek
        for (float z = -34f; z <= 44f; z += 13f) Lampa(new Vector3(0f, 17.5f, z), 95f, 24f, chlodny, 120f);                                       // atrium: poświata sufitu LED
        foreach (var f in dane.Where(q => q[0] == "S"))
        {
            float x0 = L(f[4]), x1 = L(f[5]), z0 = L(f[6]), z1 = L(f[7]), y = f[3] == "0" ? 4.35f : 10.4f; int nx = Mathf.Clamp(Mathf.RoundToInt((x1 - x0) / 11f), 1, 3), nz = Mathf.Clamp(Mathf.RoundToInt((z1 - z0) / 11f), 1, 3);
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) Lampa(new Vector3(Mathf.Lerp(x0, x1, (i + .5f) / nx), y, Mathf.Lerp(z0, z1, (j + .5f) / nz)), 21f, 10f, bialy);
        }
        foreach (int p in new[] { 0, 1 }) for (float x = 54f; x <= 80f; x += 13f) for (float z = -42f; z <= 44f; z += 14f) if (!dane.Any(f => f[0] == "S" && f[3] == p.ToString() && x > L(f[4]) && x < L(f[5]) && z > L(f[6]) && z < L(f[7]))) Lampa(new Vector3(x, p == 0 ? 4.6f : 10.6f, z), 24f, 11f, bialy);          // skrzydło wschodnie: market, sport, meble
        for (float x = -78f; x <= -52f; x += 13f) for (float z = 31f; z <= 49f; z += 9f) Lampa(new Vector3(x, 4.8f, z), 20f, 11f, chlodny);                                       // hol kina
        for (float x = -24f; x <= 24f; x += 12f) for (float z = -48f; z <= -30f; z += 9f) Lampa(new Vector3(x, 4.8f, z), 22f, 11f, bialy);                                       // strefa restauracyjna

        // sondy odbić: marmur i szkło odbijają prawdziwe wnętrze (rysowane raz na starcie)
        var sondy = new List<ReflectionProbe>(); var gs = new GameObject("Odbicia").transform;
        void Sonda(string n, Vector3 a, Vector3 b, Vector3 oko)
        {
            var g = new GameObject(n); g.transform.SetParent(gs, false); g.transform.position = P(oko.x, oko.y, oko.z); var s = g.AddComponent<ReflectionProbe>(); s.mode = ReflectionProbeMode.Realtime; s.refreshMode = ReflectionProbeRefreshMode.ViaScripting; s.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing; s.resolution = 128; s.hdr = true; s.boxProjection = true; s.blendDistance = 1.2f * K; s.nearClipPlane = .1f; s.farClipPlane = 160f * K; s.shadowDistance = 0f; s.cullingMask = ~(1 << 8); s.clearFlags = ReflectionProbeClearFlags.Skybox; s.size = (b - a) * K; s.center = ((a + b) * .5f - oko) * K; s.importance = 2; sondy.Add(s);
        }
        Sonda("atrium północ", new Vector3(-12, 0, 5), new Vector3(12, 20.5f, 55), new Vector3(0, 2.4f, 30)); Sonda("atrium południe", new Vector3(-12, 0, -45), new Vector3(12, 20.5f, 5), new Vector3(0, 2.4f, -19));
        foreach (int p in new[] { 0, 1 }) { float y0 = p == 0 ? 0f : 6f, y1 = p == 0 ? 5.2f : 11.2f, o = y0 + 2.2f; foreach (var (z0, z1) in new[] { (28f, 40f), (-25f, -13f) }) { Sonda("pasaż zachód " + p, new Vector3(-47, y0, z0), new Vector3(-12, y1, z1), new Vector3(-29, o, (z0 + z1) * .5f)); Sonda("pasaż wschód " + p, new Vector3(12, y0, z0), new Vector3(47, y1, z1), new Vector3(29, o, (z0 + z1) * .5f)); } Sonda("skrzydło wschodnie " + p, new Vector3(47, y0, -52), new Vector3(85, y1, 52), new Vector3(66, o, 0)); }
        Sonda("kino", new Vector3(-85, 0, 25), new Vector3(-47, 6, 55), new Vector3(-66, 2.2f, 40)); Sonda("restauracje", new Vector3(-30, 0, -55), new Vector3(30, 5.4f, -25), new Vector3(0, 2.2f, -40));

        var sw = new GameObject("Światło galerii").AddComponent<GaleriaSwiatlo>(); sw.lampy = lampy.ToArray(); sw.moc = moc.ToArray(); sw.sondy = sondy.ToArray(); sw.wnetrzeMin = P(-84.6f, -1f, -54.6f); sw.wnetrzeMax = P(84.6f, 21.5f, 54.6f); sw.obraz = obraz;

        sw.niska = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Kat + "/URP_Niska.asset"); sw.wysoka = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Kat + "/URP_Wysoka.asset"); if (!sw.niska || !sw.wysoka) throw new FileNotFoundException("ustawienia URP");

        // Brax, kamera i sterowanie przyszły ze sceną, dokładnie jak w grze; tu tylko kamera dostaje ustawienia URP
        var g0 = Object.FindAnyObjectByType<BraxGymPlayer>(); if (!g0 || !g0.view || !g0.clips) throw new InvalidDataException("brak Braxa ze sterowaniem"); var kd = g0.view.GetUniversalAdditionalCameraData(); kd.renderPostProcessing = true; kd.renderShadows = true; kd.antialiasing = AntialiasingMode.None; g0.view.allowHDR = true; g0.view.allowMSAA = true; EditorUtility.SetDirty(kd);
        foreach (var m in g0.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m && m.HasProperty("_AmbientIntensity")).Distinct()) { m.SetFloat("_AmbientIntensity", 1.15f); EditorUtility.SetDirty(m); }          // kamera patrzy na plecy: więcej światła rozproszonego
        g0.initialCameraYaw = 0f; g0.transform.rotation = Quaternion.Euler(0f, 180f, 0f); EditorUtility.SetDirty(g0);          // na starcie twarzą do galerii (stoi na północ od niej)
        var ludzie = scena.GetRootGameObjects().FirstOrDefault(g => g.name == "Ludzie"); if (ludzie) { var gl = ludzie.AddComponent<GaleriaLudzie>(); gl.gracz = g0.transform; gl.k = K; }
        Log("bryła budynku rzuca cień: " + CienBryly(K));
        try { Log("w cieniu budynku, bez własnego cienia: " + CienieWnetrza(-slonce.transform.forward)); } catch (Exception e) { Log("UWAGA cienie wnętrza zostają jak były: " + e.Message); }          // tylko przyspieszenie, nie może zatrzymać budowy
        if (!EditorSceneManager.SaveScene(scena, Wyjscie)) throw new IOException("scena niezapisana"); AssetDatabase.SaveAssets(); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Wyjscie, true) };
        Log("lampy " + lampy.Count + ", sondy " + sondy.Count + ", ludzie " + (ludzie ? ludzie.transform.childCount : 0) + ", obiekty " + Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
    }

    static void Apk()
    {
        string haslo = File.Exists("braxhorn.keystore.pass") ? File.ReadAllText("braxhorn.keystore.pass").Trim() : ""; int wersja = int.TryParse(Environment.GetEnvironmentVariable("GITHUB_RUN_NUMBER"), out int v) ? v : 1; PlayerSettings.Android.bundleVersionCode = wersja; PlayerSettings.bundleVersion = "0." + wersja;
        if (haslo.Length > 0 && File.Exists("braxhorn.keystore")) { PlayerSettings.Android.useCustomKeystore = true; PlayerSettings.Android.keystoreName = Path.GetFullPath("braxhorn.keystore"); PlayerSettings.Android.keystorePass = haslo; PlayerSettings.Android.keyaliasName = "braxhorn"; PlayerSettings.Android.keyaliasPass = haslo; }
        string cel = Path.GetFullPath("../build/Android/galeria-urp.apk"); Directory.CreateDirectory(Path.GetDirectoryName(cel));
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Wyjscie }, locationPathName = cel, target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android, options = BuildOptions.CompressWithLz4HC });
        PlayerSettings.Android.useCustomKeystore = false; PlayerSettings.Android.keystorePass = ""; PlayerSettings.Android.keyaliasPass = "";
        foreach (var k in r.steps) foreach (var m in k.messages) if (m.type == LogType.Error || m.type == LogType.Exception) Log("błąd budowy: " + m.content);
        if (r.summary.result != BuildResult.Succeeded || !File.Exists(cel)) throw new BuildFailedException("APK: " + r.summary.result + ", błędów " + r.summary.totalErrors); Log("APK " + (new FileInfo(cel).Length >> 20) + " MB");
        long pan = r.packedAssets.SelectMany(q => q.contents).Where(c => c.sourceAssetPath == Panorama).Sum(c => (long)c.packedSize); Log("panorama w APK " + (pan >> 10) + " KB"); if (pan < 8 << 20) throw new BuildFailedException("Drogi Mlecznej nie ma w APK");
        foreach (var p in r.packedAssets.SelectMany(q => q.contents).GroupBy(c => Path.GetExtension(c.sourceAssetPath)).Select(g => (g.Key, b: g.Sum(c => (long)c.packedSize))).OrderByDescending(q => q.b).Take(8)) Log("w APK " + p.Key + " " + (p.b >> 20) + " MB");
    }
}

// obrazy na telefon: ASTC i wczytywanie po kawałku (Mipmap Streaming), rozmiar bez zmian
sealed class BraxUrpObrazy : AssetPostprocessor
{
    public override uint GetVersion() => 5;
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/", StringComparison.Ordinal)) return; var t = (TextureImporter)assetImporter; string e = Path.GetExtension(assetPath).ToLowerInvariant(); if (e == ".hdr" || e == ".exr") { t.maxTextureSize = 2048; return; }
        bool droga = assetPath.EndsWith("/g1_sufit_galaktyka.jpg", StringComparison.Ordinal); if (droga) { t.sRGBTexture = true; t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Trilinear; t.maxTextureSize = 4096; }
        t.isReadable = false; t.mipmapEnabled = true; t.streamingMipmaps = !assetPath.Contains("/G1Sufit/"); if (t.npotScale == TextureImporterNPOTScale.None) t.npotScale = TextureImporterNPOTScale.ToLarger;
        var a = t.GetPlatformTextureSettings("Android"); if (droga) a.maxTextureSize = 4096; else if (!a.overridden) a.maxTextureSize = Mathf.Min(2048, t.maxTextureSize); a.name = "Android"; a.overridden = true; if (droga) a.format = TextureImporterFormat.ASTC_4x4; else if (!a.format.ToString().StartsWith("ASTC", StringComparison.Ordinal)) a.format = t.textureType == TextureImporterType.NormalMap ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6; a.compressionQuality = 50; t.SetPlatformTextureSettings(a);
    }
}
