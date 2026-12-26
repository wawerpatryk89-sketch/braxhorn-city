// Podczas gry: każda kamera dostaje obraz URP (AgX, poświata, wygładzanie), a starsze efekty (szyby, flagi, woda) dostają kierunek i kolor prawdziwego słońca.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class BraxSwiatloURP
{
    static readonly int IdPoz = Shader.PropertyToID("_WorldSpaceLightPos0"), IdKol = Shader.PropertyToID("_LightColor0"); static Light slonce; static float nast;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Start() { if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset)) return; RenderPipelineManager.beginCameraRendering -= Kamera; RenderPipelineManager.beginCameraRendering += Kamera; }
#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod] static void Edytor() => Start();
#endif

    static void Kamera(ScriptableRenderContext k, Camera c)
    {
        if (!slonce || Time.realtimeSinceStartup > nast) { nast = Time.realtimeSinceStartup + 2f; slonce = RenderSettings.sun; if (!slonce) foreach (var l in Object.FindObjectsByType<Light>()) if (l.type == LightType.Directional && l.isActiveAndEnabled && (!slonce || l.intensity > slonce.intensity)) slonce = l; }
        if (slonce) { Vector3 d = -slonce.transform.forward; Shader.SetGlobalVector(IdPoz, new Vector4(d.x, d.y, d.z, 0f)); Shader.SetGlobalColor(IdKol, slonce.isActiveAndEnabled ? slonce.color.linear * slonce.intensity : Color.black); }
        if (c.cameraType != CameraType.Game) return; var u = c.GetUniversalAdditionalCameraData(); if (!u || u.renderType != CameraRenderType.Base) return;
        bool ekran = !c.targetTexture; if (ekran && !c.allowHDR) c.allowHDR = true; if (u.renderPostProcessing != ekran) u.renderPostProcessing = ekran; if (ekran && u.antialiasing == AntialiasingMode.None) { u.antialiasing = AntialiasingMode.TemporalAntiAliasing; u.dithering = true; }
    }
}
