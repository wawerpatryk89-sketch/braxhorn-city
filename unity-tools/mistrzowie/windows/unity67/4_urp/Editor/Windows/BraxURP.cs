// PRZEJŚCIE NA URP (decyzja właściciela 26.12.2026). Działa tylko w kopii „ProjektURP”, oryginał zostaje na starym systemie.
// 6. zakłada ustawienia URP na komputer (Forward+, cienie 4 kaskady, AO, odbicia, światło odbite, mgła, AgX) i podpina je do wszystkich poziomów jakości.
// 7. zamienia materiały Standard na URP Lit narzędziem Unity i zapisuje, co zostało do zrobienia.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class BraxURP
{
    const string M = "MIASTO MISTRZÓW/", Kat = "Assets/Windows/URP/Ustawienia", PlikP = Kat + "/BraxURP.asset", PlikR = Kat + "/BraxURP_Rysowanie.asset", PlikO = Kat + "/BraxURP_Obraz.asset";
    static bool Kopia => Path.GetFileName(Path.GetDirectoryName(Application.dataPath)).Contains("URP");

    [MenuItem(M + "6. URP: ustawienia", false, 6)]
    public static void Ustawienia()
    {
        if (!Kopia) { Debug.LogError("BRAX_URP to nie jest kopia ProjektURP, nic nie zmieniam"); return; }
        Directory.CreateDirectory(Kat); AssetDatabase.Refresh();
        var r = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(PlikR); if (!r) { r = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(r, PlikR); ResourceReloader.TryReloadAllNullIn(r, UniversalRenderPipelineAsset.packagePath); }
        // bez tego pliku URP po cichu wyłącza całą obróbkę obrazu: kolory, poświatę i wygładzanie
        r.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(UniversalRenderPipelineAsset.packagePath + "/Runtime/Data/PostProcessData.asset"); if (!r.postProcessData) Debug.LogError("BRAX_URP brak PostProcessData");
        r.renderingMode = RenderingMode.ForwardPlus; r.depthPrimingMode = DepthPrimingMode.Disabled; /* woda i lustra nie mają własnej głębi, z Auto znikały */ r.shadowTransparentReceive = true; EditorUtility.SetDirty(r);
        foreach (var n in new[] { "ScreenSpaceReflectionRendererFeature", "SurfaceCacheGIRendererFeature", "DecalRendererFeature", "ScreenSpaceAmbientOcclusion", "BraxWarstwaWody" }) Dodaj(r, n);

        var p = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PlikP); if (!p) { p = UniversalRenderPipelineAsset.Create(r); AssetDatabase.CreateAsset(p, PlikP); }
        var o = Obraz(); var s = new SerializedObject(p);
        void B(string n, bool v) { var q = s.FindProperty(n); if (q != null) q.boolValue = v; else Debug.LogWarning("BRAX_URP brak pola " + n); }
        void I(string n, int v) { var q = s.FindProperty(n); if (q != null) q.intValue = v; else Debug.LogWarning("BRAX_URP brak pola " + n); }
        void F(string n, float v) { var q = s.FindProperty(n); if (q != null) q.floatValue = v; else Debug.LogWarning("BRAX_URP brak pola " + n); }
        B("m_RequireDepthTexture", true); B("m_RequireOpaqueTexture", true); B("m_SupportsHDR", true); I("m_HDRColorBufferPrecision", 1); I("m_MSAA", 1); F("m_RenderScale", 1f);
        I("m_MainLightShadowmapResolution", 4096); B("m_MainLightShadowsSupported", true); I("m_AdditionalLightsRenderingMode", 1); I("m_AdditionalLightsPerObjectLimit", 8); B("m_AdditionalLightShadowsSupported", true); I("m_AdditionalLightsShadowmapResolution", 4096);
        B("m_ReflectionProbeBlending", true); B("m_ReflectionProbeBoxProjection", true); B("m_ReflectionProbeAtlas", true); F("m_ShadowDistance", 260f); I("m_ShadowCascadeCount", 4); s.FindProperty("m_Cascade4Split").vector3Value = new Vector3(.045f, .14f, .40f); F("m_CascadeBorder", .12f);
        B("m_SupportsLightLayers", true); Grupy(); B("m_SoftShadowsSupported", true); I("m_SoftShadowQuality", (int)SoftShadowQuality.High); B("m_UseSRPBatcher", true); I("m_ColorGradingMode", (int)ColorGradingMode.HighDynamicRange); I("m_ColorGradingLutSize", 32);
        Dlss(p, s);
        s.FindProperty("m_VolumeProfile").objectReferenceValue = o; s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(p);

        // miasto rysuje karta graficzna (GPU Resident Drawer): mniej pracy procesora, a do tego odrzuca to, czego nie widać
        I("m_GPUResidentDrawerMode", 1); B("m_GPUResidentDrawerEnableOcclusionCullingInCameras", true); s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(p); GraKarty();
        GraphicsSettings.defaultRenderPipeline = p; int stary = QualitySettings.GetQualityLevel(); for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = p; } QualitySettings.SetQualityLevel(stary, false);
        // zasięg lamp jak przed URP, żeby żadna nie zgasła ani nie przepaliła
        if (GraphicsSettings.TryGetRenderPipelineSettings<URPLightFalloffSettings>(out var spadek)) spadek.lightFalloffMode = LightFalloffMode.Quadratic; else Debug.LogWarning("BRAX_URP brak ustawień zasięgu lamp");
        AssetDatabase.SaveAssets(); if (RenderPipelineManager.currentPipeline is UniversalRenderPipeline rp) Debug.Log("BRAX_URP powiększacze: " + string.Join(", ", rp.availableUpscalerIds) + " | czynny " + rp.activeUpscalerName); Debug.Log("BRAX_URP ustawienia gotowe, funkcje: " + string.Join(", ", r.rendererFeatures.Where(x => x).Select(x => x.GetType().Name)));
    }

    // wymagania rysowania na karcie i światła odbitego: bez łączenia siatek przy starcie (mniej pamięci, szybsze wczytywanie), surowe bufory siatek, wszystkie odmiany shaderów
    static void GraKarty()
    {
        const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
        var m = typeof(PlayerSettings).GetMethod("SetStaticBatchingForPlatform", F); if (m != null) m.Invoke(null, new object[] { BuildTarget.StandaloneWindows64, false }); else Debug.LogWarning("BRAX_URP nie umiem wyłączyć łączenia siatek");
        var w = typeof(EditorGraphicsSettings).GetProperty("defaultMeshBufferTarget", F); try { if (w != null) w.SetValue(null, Enum.Parse(w.PropertyType, "Raw")); else Debug.LogWarning("BRAX_URP brak ustawienia buforów siatek"); } catch (Exception e) { Debug.LogWarning("BRAX_URP bufory siatek: " + e.Message); }
        var g = new SerializedObject(GraphicsSettings.GetGraphicsSettings()); var b = g.FindProperty("m_BrgStripping"); if (b != null) { b.intValue = 2; g.ApplyModifiedPropertiesWithoutUndo(); }
        var gm = typeof(PlayerSettings).GetMethod("GetStaticBatchingForPlatform", F); Debug.Log("BRAX_URP rysowanie na karcie: łączenie siatek " + (gm != null ? gm.Invoke(null, new object[] { BuildTarget.StandaloneWindows64 }) : "?") + ", bufory " + (w != null ? w.GetValue(null) : "?"));
    }
    // włączanie i wyłączanie jednej funkcji obrazu na żywo, do porównań
    public static string Cecha(string nazwa, bool wlacz)
    {
        var r = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(PlikR); var f = r ? r.rendererFeatures.FirstOrDefault(x => x && x.GetType().Name.StartsWith(nazwa, StringComparison.OrdinalIgnoreCase)) : null; if (!f) return "nie ma funkcji " + nazwa;
        f.SetActive(wlacz); EditorUtility.SetDirty(f); return f.GetType().Name + " " + wlacz;
    }

    // strojenie obrazu na żywo: jedna liczba naraz
    public static string Strojenie(string co, float v)
    {
        var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PlikO); var k = Skladnik<ColorAdjustments>(p); var b = Skladnik<Bloom>(p); var t = Skladnik<Tonemapping>(p); var a = Skladnik<ScreenSpaceAmbientOcclusionVolumeOverride>(p); var o = Skladnik<SurfaceCacheGIVolumeOverride>(p);
        switch (co)
        {
            case "ekspozycja": k.postExposure.Override(v); break; case "kontrast": k.contrast.Override(v); break; case "nasycenie": k.saturation.Override(v); break;
            case "poswiata": b.intensity.Override(v); break; case "prog": b.threshold.Override(v); break; case "limit": b.clamp.Override(v); break; case "ton": t.mode.Override((TonemappingMode)(int)v); break;
            case "ao": a.intensity = v; break; case "aopromien": a.radius = v; break; case "odbite": o.intensity.Override(v); break;
            case "slonce": BraxSwiatloURP.MocSlonca = v; break; case "niebo": BraxSwiatloURP.MocNieba = v; break; case "ostrosc": BraxWarstwaWody.Ostrosc = v; break; case "brzeg": BraxWarstwaWody.Brzeg = v > .5f; break; case "glebia": BraxWarstwaWody.Glebia = v > .5f; break; case "dlss": return DlssModel((int)v); case "dlsstryb": return DlssTryb((int)v); case "baza": BraxOkoMM.Baza = v; break; case "bazamiasta": BraxOkoMM.BazaMiasta = v; break; case "gora": BraxOkoMM.Gora = v; break; case "jasne": BraxOkoMM.Jasne = v; break; case "oko": return BraxOkoMM.Jest ? "srednia " + BraxOkoMM.Jest.Jasnosc.ToString("F2") + ", jasne miejsca " + BraxOkoMM.Jest.Swiatla.ToString("F2") + ", dodane " + BraxOkoMM.Jest.Ev.ToString("F2") + ", razem " + VolumeManager.instance.stack.GetComponent<ColorAdjustments>().postExposure.value.ToString("F2") : "nie dziala"; default: return "nie znam " + co;
        }
        EditorUtility.SetDirty(p); return co + " " + v;
    }
    // ile gra liczy sama, a ile dokłada karta: 0 = połowa boku (4K z 1080p), 1 = 58 %, 2 = 67 %, 4 = pełna rozdzielczość
    static string DlssTryb(int n)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(PlikP)) if (o is UpscalerOptions) { var so = new SerializedObject(o); var q = so.FindProperty("m_DLSSQualityMode"); if (q == null) continue; if (n >= 0) { q.intValue = n; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(o); } return "DLSS " + (q.enumValueIndex >= 0 ? q.enumNames[q.enumValueIndex] : q.intValue.ToString()); }
        return "nie ma ustawień DLSS";
    }
    // DLSS na żywo (29.12.2026, smugi za rogami): który model wygładzania pracuje w pełnej rozdzielczości; „obraz dlss -1” wypisuje możliwości
    static string DlssModel(int n)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(PlikP)) if (o is UpscalerOptions) { var so = new SerializedObject(o); var q = so.FindProperty("m_DLSSRenderPresetDLAA"); var j = so.FindProperty("m_DLSSQualityMode"); if (q == null) continue; string l = "tryb " + (j != null && j.enumValueIndex >= 0 ? j.enumNames[j.enumValueIndex] : "?") + ", modele " + string.Join("|", q.enumNames) + ", był " + q.enumValueIndex; if (n >= 0 && n < q.enumNames.Length) { q.enumValueIndex = n; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(o); l += ", jest " + q.enumNames[n]; } return l; }
        return "nie ma ustawień DLSS";
    }

    // DLSS 4 na karcie NVIDIA w trybie DLAA (pełna rozdzielczość, tylko najlepsze wygładzanie); bez karty RTX zostaje TAA Unity
    static void Dlss(UniversalRenderPipelineAsset p, SerializedObject s)
    {
        s.FindProperty("m_ScalingMode").intValue = 1; var l = s.FindProperty("m_UpscalerPriority"); l.ClearArray(); int n = 0;
        foreach (var x in new[] { ("nvidia.dlss4", "DLSS 4"), ("unity.auto", "Auto") }) { l.InsertArrayElementAtIndex(n); var e = l.GetArrayElementAtIndex(n++); e.FindPropertyRelative("upscalerId").stringValue = x.Item1; e.FindPropertyRelative("upscalerName").stringValue = x.Item2; }
        var typ = AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } }).FirstOrDefault(t => typeof(UpscalerOptions).IsAssignableFrom(t) && !t.IsAbstract && t.Name.IndexOf("DLSS", StringComparison.OrdinalIgnoreCase) >= 0);
        if (typ == null) { Debug.LogWarning("BRAX_URP brak ustawień DLSS"); return; }
        var lista = s.FindProperty("m_UpscalerOptions"); UpscalerOptions o = null; for (int i = 0; i < lista.arraySize; i++) if (lista.GetArrayElementAtIndex(i).objectReferenceValue is UpscalerOptions u && u.GetType() == typ) o = u;
        if (!o) { o = (UpscalerOptions)ScriptableObject.CreateInstance(typ); o.name = typ.Name; o.hideFlags = HideFlags.HideInHierarchy; AssetDatabase.AddObjectToAsset(o, p); lista.arraySize++; lista.GetArrayElementAtIndex(lista.arraySize - 1).objectReferenceValue = o; }
        var so = new SerializedObject(o); var q = so.GetIterator(); var b = new StringBuilder("BRAX_URP " + typ.Name + ": "); bool w = true;
        while (q.NextVisible(w)) { w = false; if (q.propertyType == SerializedPropertyType.Enum) { int k = Array.FindIndex(q.enumNames, z => z.IndexOf("DLAA", StringComparison.OrdinalIgnoreCase) >= 0); if (k >= 0) q.enumValueIndex = k; b.Append(q.name + "=" + (q.enumValueIndex >= 0 ? q.enumNames[q.enumValueIndex] : "?") + " [" + string.Join("|", q.enumNames) + "]; "); } else b.Append(q.name + " (" + q.propertyType + "); "); }
        so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(o); Debug.Log(b.ToString());
    }

    // osiem grup oświetlenia: 1 = całe miasto, dalsze dla lamp, które mają świecić tylko na postać albo podgląd
    internal static void Grupy()
    {
        var t = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]); var a = t.FindProperty("m_RenderingLayers"); if (a == null) { Debug.LogWarning("BRAX_URP brak grup oświetlenia"); return; }
        while (a.arraySize < 24) { a.arraySize++; a.GetArrayElementAtIndex(a.arraySize - 1).stringValue = "Grupa " + a.arraySize; } t.ApplyModifiedPropertiesWithoutUndo();
    }

    [MenuItem(M + "9. URP: raport światła", false, 9)]
    public static void Raport()
    {
        var b = new StringBuilder(); var k = Camera.main; Vector3 c = k ? k.transform.position : Vector3.zero; b.AppendLine("kamera " + (k ? k.name + " " + c.ToString("F1") + " HDR " + k.allowHDR + " pole " + k.fieldOfView : "brak"));
        var sl = RenderSettings.sun; if (sl) b.AppendLine("słońce " + sl.intensity.ToString("F3") + " " + sl.color + " kierunek " + sl.transform.forward.ToString("F2") + " cień " + sl.shadowStrength.ToString("F2") + " grupa " + (uint)sl.GetUniversalAdditionalLightData().renderingLayers.value);
        b.AppendLine("otoczenie " + RenderSettings.ambientMode + " góra " + RenderSettings.ambientSkyColor + " bok " + RenderSettings.ambientEquatorColor + " dół " + RenderSettings.ambientGroundColor + " moc " + RenderSettings.ambientIntensity + " odbicia " + RenderSettings.reflectionIntensity + " mgła " + RenderSettings.fog + " " + RenderSettings.fogMode + " " + RenderSettings.fogDensity + " " + RenderSettings.fogColor);
        foreach (var l in UnityEngine.Object.FindObjectsByType<Light>().Where(x => x.isActiveAndEnabled).OrderBy(x => x.type == LightType.Directional ? 0 : 1).ThenByDescending(x => x.intensity).Take(60)) b.AppendLine(l.type + " | " + l.name + " | moc " + l.intensity.ToString("F3") + " | zasięg " + l.range.ToString("F1") + " | " + l.color + " | maska " + l.cullingMask + " | grupa " + (uint)l.GetUniversalAdditionalLightData().renderingLayers.value + " | odległość " + Vector3.Distance(l.transform.position, c).ToString("F0"));
        var v = VolumeManager.instance.stack; b.AppendLine("obraz " + v.GetComponent<Tonemapping>().mode.value + " ekspozycja " + v.GetComponent<ColorAdjustments>().postExposure.value + " poświata " + v.GetComponent<Bloom>().intensity.value);
        string plik = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "pilot", "swiatlo.txt")); File.WriteAllText(plik, b.ToString()); Debug.Log("BRAX_URP raport światła: " + plik);
    }

    static void Dodaj(UniversalRendererData r, string nazwa)
    {
        if (r.rendererFeatures.Any(x => x && x.GetType().Name == nazwa)) return;
        var t = typeof(UniversalRendererData).Assembly.GetTypes().Concat(typeof(BraxWarstwaWody).Assembly.GetTypes()).FirstOrDefault(x => x.Name == nazwa && typeof(ScriptableRendererFeature).IsAssignableFrom(x)); if (t == null) { Debug.LogWarning("BRAX_URP nie ma funkcji " + nazwa); return; }
        var f = (ScriptableRendererFeature)ScriptableObject.CreateInstance(t); f.name = nazwa; AssetDatabase.AddObjectToAsset(f, r); AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f, out _, out long id);
        var s = new SerializedObject(r); var a = s.FindProperty("m_RendererFeatures"); var b = s.FindProperty("m_RendererFeatureMap"); a.arraySize++; a.GetArrayElementAtIndex(a.arraySize - 1).objectReferenceValue = f; b.arraySize++; b.GetArrayElementAtIndex(b.arraySize - 1).longValue = id; s.ApplyModifiedPropertiesWithoutUndo();
        try { ResourceReloader.TryReloadAllNullIn(f, UniversalRenderPipelineAsset.packagePath); } catch (Exception e) { Debug.LogWarning("BRAX_URP " + nazwa + ": " + e.Message); }
        // światło odbite wymaga jeszcze zmiany ustawień siatek, włączam je osobno po sprawdzeniu miasta
        if (nazwa == "SurfaceCacheGIRendererFeature") f.SetActive(false); EditorUtility.SetDirty(f); EditorUtility.SetDirty(r);
    }

    static T Skladnik<T>(VolumeProfile p) where T : VolumeComponent { if (!p.TryGet(out T c)) { c = p.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, p); } c.active = true; EditorUtility.SetDirty(c); return c; }
    // obraz: AgX jak w filmie, delikatna poświata, bez przesadzonych kolorów
    static VolumeProfile Obraz()
    {
        var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PlikO); if (!p) { p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, PlikO); }
        Skladnik<Tonemapping>(p).mode.Override(TonemappingMode.AgX);
        var b = Skladnik<Bloom>(p); b.threshold.Override(1.1f); b.clamp.Override(5f); b.intensity.Override(.18f); b.scatter.Override(.68f); b.highQualityFiltering.Override(true);
        var k = Skladnik<ColorAdjustments>(p); k.postExposure.Override(.6f); k.contrast.Override(19f); k.saturation.Override(6f);
        var w = Skladnik<Vignette>(p); w.intensity.Override(.16f); w.smoothness.Override(.5f);
        var a = Skladnik<ScreenSpaceAmbientOcclusionVolumeOverride>(p); a.active = true; a.SetAllOverridesTo(true); a.mode = ScreenSpaceAmbientOcclusionMode.GTAO; a.quality = ScreenSpaceAmbientOcclusionQuality.High; a.radius = 1.1f; a.intensity = .8f; a.directLightingStrength = .15f; a.falloffDistance = 160f; a.useComputeShader = true; a.temporalFilter = true;
        var od = Skladnik<SurfaceCacheGIVolumeOverride>(p); od.enabled.Override(true); od.intensity.Override(1f); od.lightTransportRenderingLayerMask.Override(BraxSwiatloURP.GrupaOdbic);
        var o = Skladnik<ScreenSpaceReflectionVolumeSettings>(p); o.minimumSmoothness.Override(.45f); o.smoothnessFadeStart.Override(.60f); o.temporalFiltering.Override(true); o.active = true;
        EditorUtility.SetDirty(p); return p;
    }

    [MenuItem(M + "7. URP: zamień materiały", false, 7)]
    public static void Materialy()
    {
        if (!Kopia) { Debug.LogError("BRAX_URP to nie jest kopia ProjektURP, nic nie zmieniam"); return; }
        if (!(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset)) { Debug.LogError("BRAX_URP najpierw 6. URP: ustawienia"); return; }
        var zegar = System.Diagnostics.Stopwatch.StartNew(); var narz = MaterialUpgrader.FetchAllUpgradersForPipeline(typeof(UniversalRenderPipelineAsset)); int zam = 0, bylo = 0; var zost = new Dictionary<string, int>(); var bledy = new List<string>();
        var sciezki = AssetDatabase.FindAssets("t:Material", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Where(x => x.EndsWith(".mat")).Distinct().ToArray();
        try
        {
            AssetDatabase.StartAssetEditing();
            for (int i = 0; i < sciezki.Length; i++)
            {
                if (i % 100 == 0 && EditorUtility.DisplayCancelableProgressBar("Materiały na URP", i + " z " + sciezki.Length, i / (float)sciezki.Length)) break;
                var m = AssetDatabase.LoadAssetAtPath<Material>(sciezki[i]); if (!m || !m.shader) { bledy.Add("bez shadera: " + sciezki[i]); continue; } bylo++; string n = m.shader.name;
                if (n == "Standard" || n == "Standard (Specular setup)" || n.StartsWith("Legacy Shaders/") || n.StartsWith("Particles/") || n.StartsWith("Mobile/"))
                {
                    var kol = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white; var tex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null; string blad = "";
                    if (MaterialUpgrader.Upgrade(m, narz, MaterialUpgrader.UpgradeFlags.None, ref blad)) { if (m.HasProperty("_BaseColor") && m.GetColor("_BaseColor") != kol) m.SetColor("_BaseColor", kol); if (tex && m.HasProperty("_BaseMap") && !m.GetTexture("_BaseMap")) m.SetTexture("_BaseMap", tex); EditorUtility.SetDirty(m); zam++; } else bledy.Add(n + ": " + blad + " " + sciezki[i]);
                }
                n = m.shader.name; if (m.shader.name == "Hidden/InternalErrorShader" || ShaderUtil.ShaderHasError(m.shader)) bledy.Add("shader z błędem " + n + ": " + sciezki[i]); zost[n] = zost.TryGetValue(n, out int k) ? k + 1 : 1;
                if (i % 500 == 499) { AssetDatabase.StopAssetEditing(); AssetDatabase.SaveAssets(); EditorUtility.UnloadUnusedAssetsImmediate(); AssetDatabase.StartAssetEditing(); }
            }
        }
        finally { AssetDatabase.StopAssetEditing(); EditorUtility.ClearProgressBar(); AssetDatabase.SaveAssets(); }
        var w = new StringBuilder("MATERIAŁY PO ZAMIANIE, " + DateTime.Now.ToString("dd.MM HH:mm") + ": sprawdzone " + bylo + ", zamienione " + zam + ", czas " + zegar.Elapsed.TotalSeconds.ToString("0") + " s\n"); foreach (var q in zost.OrderByDescending(x => x.Value)) w.AppendLine(q.Value + "\t" + q.Key); w.AppendLine("UWAGI: " + bledy.Count); foreach (var b in bledy.Take(300)) w.AppendLine(b);
        string cel = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "pilot")); Directory.CreateDirectory(cel); File.WriteAllText(Path.Combine(cel, "urp_materialy.txt"), w.ToString(), new UTF8Encoding(true)); Debug.Log("BRAX_URP materiały zamienione: " + zam + " z " + bylo + ", uwag " + bledy.Count);
    }
}
