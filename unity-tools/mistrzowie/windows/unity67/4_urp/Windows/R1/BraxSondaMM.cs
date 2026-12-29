#if BRAX_WINDOWS
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Odbicia we wnętrzu: lustro i chrom pokazują salę, a nie niebo (29.12.2026: lustro siłowni ATLANTY świeciło na biało). Liczone na nowo co minutę i tylko wtedy, gdy gracz jest blisko, po jednej ścianie na klatkę.</summary>
[RequireComponent(typeof(ReflectionProbe))]
public sealed class BraxSondaMM : MonoBehaviour
{
    public float blisko = 90f, co = 60f; ReflectionProbe s; float nast;
    void Awake() { QualitySettings.realtimeReflectionProbes = true; s = GetComponent<ReflectionProbe>(); s.mode = ReflectionProbeMode.Realtime; s.refreshMode = ReflectionProbeRefreshMode.ViaScripting; s.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces; }
    void Update() { if (Time.unscaledTime < nast) return; nast = Time.unscaledTime + 1f; var g = BraxChampionsGry.Gracz; if (!g || (g.transform.position - transform.position).sqrMagnitude > blisko * blisko) return; s.RenderProbe(); nast = Time.unscaledTime + co; }
}
#endif
