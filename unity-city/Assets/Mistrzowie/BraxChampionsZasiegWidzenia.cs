using UnityEngine;

// Tylko kamera gracza MM. Warstwy małych przedmiotów mają osobne zasięgi.
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class BraxChampionsZasiegWidzenia : MonoBehaviour
{
    // owner 10.11 19:51 ("daj panoramę w tle"): 18 km - the far coast, the mountain ridges and the sea to the horizon round
    // the region (BraxChampionsHorizon.ViewDistance); the city itself is all within its 1.93 km diagonal as before
    public float zasieg = 18000f;
    Camera kamera;
    bool zgloszone;

    // Zachowaj minimalne zasięgi projektu. Przy powiększeniu albo większym ekranie
    // zachowaj liczbę pikseli przy odcięciu jak przy kamerze 55° i obrazie 1080p.
    public static float SkalaDetalu(int wysokosc, float kat)
    {
        if (wysokosc <= 0 || !(kat > 0f && kat < 180f)) return 1f;
        double rad = System.Math.PI / 360.0;
        return Mathf.Max(1f, (float)(wysokosc / 1080.0 * System.Math.Tan(55 * rad) / System.Math.Tan(kat * rad)));
    }

    public static void TeksturyNaStart()
    {
        // Parametry bazowe projektu, również gdy Android uruchomi inny poziom jakości Unity.
        QualitySettings.streamingMipmapsActive = true;
        QualitySettings.streamingMipmapsMaxLevelReduction = 2;
        QualitySettings.streamingMipmapsMemoryBudget = SystemInfo.systemMemorySize >= 6000 ? 768 : 640;
        QualitySettings.maximumLODLevel = 0;
    }

    void Awake() { kamera = GetComponent<Camera>(); Zastosuj(); }
    void LateUpdate() => Zastosuj();
    void OnPreCull() => Zastosuj();

    public void Zastosuj()
    {
        if (!kamera) kamera = GetComponent<Camera>();
        if (!kamera || kamera.farClipPlane >= zasieg) return;
        if (!zgloszone)
        {
            zgloszone = true;
            Debug.Log("A1_VIEW_DISTANCE " + kamera.farClipPlane.ToString("F0") + " -> " + zasieg.ToString("F0"));
        }
        kamera.farClipPlane = zasieg;
    }
}
