// Podczas gry: każda kamera dostaje obraz URP (HDR, AgX, poświata, wygładzanie TAA; 26.12 obraz drżał, bo renderer nie miał PostProcessData i cała obróbka nie działała), a starsze efekty (szyby, flagi, woda) dostają kierunek i kolor prawdziwego słońca.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class BraxSwiatloURP
{
    static readonly int IdPoz = Shader.PropertyToID("_WorldSpaceLightPos0"), IdKol = Shader.PropertyToID("_LightColor0"), IdOto = Shader.PropertyToID("_BraxOtoczenie"); static Light slonce; static float nast;

    /// <summary>moc słońca i nieba względem ustawień miasta (strojenie obrazu URP)</summary>
    public static float MocSlonca = 1f, MocNieba = 1f; /// <summary>ile światła nieba dochodzi do środka (1 = pod gołym niebem)</summary>
    public static float Wnetrze = 1f; /// <summary>0 = pod niebem, 1 = w środku budynku lub statku: zamiast błękitu nieba miękkie, ciepłe światło odbite od ścian</summary>
    public static float Srodek; static readonly Color SrG = new Color(.545f, .52f, .485f), SrB = new Color(.565f, .535f, .495f), SrD = new Color(.49f, .455f, .415f); static float ustSlonce = -1f, bazaSlonce; static Color ustG, bazaG, ustB, bazaB, ustD, bazaD;
    static Color Razy(Color c, float m) => new Color(c.r * m, c.g * m, c.b * m, c.a);
    // zegar miasta ustawia słońce i niebo co klatkę; ja mnożę dopiero to, co on ustawił, więc nic się nie nawarstwia także w pauzie
    static void PrzedObrazem()
    {
        var s = RenderSettings.sun; if (!s || !Application.isPlaying) return;
        if (s.intensity != ustSlonce) bazaSlonce = s.intensity; s.intensity = ustSlonce = bazaSlonce * MocSlonca;
        float m = Mathf.Pow(MocNieba * Wnetrze, 1f / 2.2f);
        if (RenderSettings.ambientSkyColor != ustG) bazaG = RenderSettings.ambientSkyColor; RenderSettings.ambientSkyColor = ustG = Color.Lerp(Razy(bazaG, m), SrG, Srodek);
        if (RenderSettings.ambientEquatorColor != ustB) bazaB = RenderSettings.ambientEquatorColor; RenderSettings.ambientEquatorColor = ustB = Color.Lerp(Razy(bazaB, m), SrB, Srodek);
        if (RenderSettings.ambientGroundColor != ustD) bazaD = RenderSettings.ambientGroundColor; RenderSettings.ambientGroundColor = ustD = Color.Lerp(Razy(bazaD, m), SrD, Srodek);
    }

    public const uint GrupaOdbic = 1u << 7;
    /// <summary>Światło odbite przyjmuje najwyżej 2048 materiałów, a miasto ma ich ok. 5600: biorę największe bryły (ulice, ściany, trawniki), a drobiazgi tylko je odbierają.</summary>
    public static string WybierzOdbicia(float najmniej, int materialow)
    {
        var pola = new Dictionary<Material, double>(); var rs = Object.FindObjectsByType<MeshRenderer>(); var ile = 0;
        foreach (var r in rs) { r.renderingLayerMask &= ~GrupaOdbic; var b = r.bounds.size; float d = Mathf.Max(b.x, Mathf.Max(b.y, b.z)); if (!r.enabled || d < najmniej || d > 5000f) continue; double p = b.x * b.y + b.y * b.z + b.x * b.z; foreach (var m in r.sharedMaterials) if (m && m.renderQueue < 2450 && m.FindPass("Meta") >= 0) { pola.TryGetValue(m, out double q); pola[m] = q + p; } }
        var lista = new List<KeyValuePair<Material, double>>(pola); lista.Sort((x, y) => y.Value.CompareTo(x.Value)); var wolno = new HashSet<Material>(); for (int i = 0; i < lista.Count && i < materialow; i++) wolno.Add(lista[i].Key);
        foreach (var r in rs) { var b = r.bounds.size; float d = Mathf.Max(b.x, Mathf.Max(b.y, b.z)); if (!r.enabled || d < najmniej || d > 5000f) continue; bool tak = true; foreach (var m in r.sharedMaterials) if (!m || !wolno.Contains(m)) { tak = false; break; } if (tak && r.sharedMaterials.Length > 0) { r.renderingLayerMask |= GrupaOdbic; ile++; } }
        if (slonce) { var u = slonce.GetUniversalAdditionalLightData(); u.renderingLayers = (uint)u.renderingLayers.value | GrupaOdbic; }
        return "brył " + ile + " z " + rs.Length + ", materiałów " + Mathf.Min(lista.Count, materialow) + " z " + lista.Count;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Start() { MocSlonca = MocNieba = Wnetrze = 1f; Srodek = 0f; ustSlonce = -1f; Application.onBeforeRender -= PrzedObrazem; Application.onBeforeRender += PrzedObrazem; if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset)) return; RenderPipelineManager.beginCameraRendering -= Kamera; RenderPipelineManager.beginCameraRendering += Kamera; }
#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod] static void Edytor() => Start();
#endif

    static void Kamera(ScriptableRenderContext k, Camera c)
    {
        if (!slonce || Time.realtimeSinceStartup > nast) { nast = Time.realtimeSinceStartup + 2f; slonce = RenderSettings.sun; if (!slonce) foreach (var l in Object.FindObjectsByType<Light>()) if (l.type == LightType.Directional && l.isActiveAndEnabled && (!slonce || l.intensity > slonce.intensity)) slonce = l; }
        if (slonce) { Vector3 d = -slonce.transform.forward; Shader.SetGlobalVector(IdPoz, new Vector4(d.x, d.y, d.z, 0f)); Shader.SetGlobalColor(IdKol, slonce.isActiveAndEnabled ? slonce.color.linear * slonce.intensity : Color.black); }
        Shader.SetGlobalColor(IdOto, RenderSettings.ambientSkyColor.linear); if (c.cameraType != CameraType.Game) return; var u = c.GetUniversalAdditionalCameraData(); if (!u || u.renderType != CameraRenderType.Base) return;
        bool ekran = !c.targetTexture; if (ekran && !c.allowHDR) c.allowHDR = true; if (u.renderPostProcessing != ekran) u.renderPostProcessing = ekran; if (ekran && u.antialiasing == AntialiasingMode.None) { u.antialiasing = AntialiasingMode.TemporalAntiAliasing; u.dithering = true; u.stopNaN = true; ref var t = ref u.taaSettings; t.quality = TemporalAAQuality.VeryHigh; t.contrastAdaptiveSharpening = .35f; }
    }
}
