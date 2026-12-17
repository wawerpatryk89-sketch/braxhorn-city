using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// Migawka terenu poza ścianami. Nie włącza ciągłego renderowania dla każdego okna.
// Na urządzeniach bez sond czasu rzeczywistego pozostaje odbicie środowiska Unity.
[DisallowMultipleComponent]
public sealed class BraxWawerSzyby : MonoBehaviour
{
    public MeshRenderer[] szyby;
    public float odciecie, opoznienie;
    ReflectionProbe sonda;
    bool gotowe;

    void OnEnable()
    {
        if (!gotowe && szyby != null && szyby.Length != 0 && QualitySettings.realtimeReflectionProbes &&
            !Application.isBatchMode)
            StartCoroutine(Pobierz());
    }

    void OnDisable() { StopAllCoroutines(); }

    IEnumerator Pobierz()
    {
        yield return new WaitForSeconds(opoznienie);
        if (!sonda)
        {
            sonda = gameObject.AddComponent<ReflectionProbe>();
            sonda.mode = ReflectionProbeMode.Realtime;
            sonda.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            sonda.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            sonda.resolution = 128;
            sonda.hdr = false;
            sonda.shadowDistance = 0f;
            sonda.nearClipPlane = odciecie;
            sonda.farClipPlane = 145f;
            sonda.clearFlags = ReflectionProbeClearFlags.Skybox;
            // Próbkę przekazujemy tylko tym szybom. Bez nadpisania odbić ulicy i wnętrz.
            sonda.size = Vector3.one * .02f;
            sonda.blendDistance = 0f;
            sonda.importance = 0;
        }
        int id = sonda.RenderProbe();
        if (id < 0) yield break;
        for (int n = 0; n < 120 && !sonda.IsFinishedRendering(id); ++n) yield return null;
        if (!sonda.IsFinishedRendering(id) || !sonda.texture) yield break;
        var blok = new MaterialPropertyBlock();
        foreach (var r in szyby)
        {
            if (!r) continue;
            r.GetPropertyBlock(blok);
            blok.SetTexture("_Okolica", sonda.texture);
            blok.SetVector("_Okolica_HDR", sonda.textureHDRDecodeValues);
            blok.SetFloat("_Gotowa", 1f);
            r.SetPropertyBlock(blok);
        }
        gotowe = true;
    }
}
