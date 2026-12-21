using UnityEngine;

// Kopia na gałęzi R1. Ustal zasięg po ruchu gracza i po BraxClaudeKamera (kolejność 10000).
// Uproszczone modele pozostają widoczne aż po panoramę. Tylko zamknięta sala skraca widok.
[DefaultExecutionOrder(10100)]
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class BraxChampionsZasiegWidzenia : MonoBehaviour
{
    // owner 10.11 19:51 ("daj panoramę w tle"): 18 km - the far coast, the mountain ridges and the sea to the horizon round
    // the region (BraxChampionsHorizon.ViewDistance); the city itself is all within its 1.93 km diagonal as before
    public float zasieg = 18000f;
    internal BraxClaudeZasiegWnetrza salaR1;
    Camera kamera;
    bool zgloszone;

    void Awake()
    {
        kamera = GetComponent<Camera>();
        if (kamera && !kamera.targetTexture) kamera.farClipPlane = zasieg;
    }

    // LateUpdate: after BraxGrafika applies a mode (scene load, MENU change), before the frame is drawn.
    void LateUpdate()
    {
        if (!kamera || kamera.targetTexture) return;
        if (salaR1 && salaR1.isActiveAndEnabled && salaR1.Zawiera(kamera.transform.position))
        {
            float wSali = Mathf.Min(salaR1.zasieg, zasieg);
            if (kamera.farClipPlane != wSali) kamera.farClipPlane = wSali;
            return;
        }
        if (kamera.farClipPlane == zasieg) return;
        if (!zgloszone)
        {
            zgloszone = true;
            Debug.Log("BRAX_R1_PANORAMA zasięg na zewnątrz " + zasieg.ToString("F0"));
        }
        kamera.farClipPlane = zasieg;
    }
}
