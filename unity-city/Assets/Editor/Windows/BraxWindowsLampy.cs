#if BRAX_WINDOWS
using System.Linq;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

// LAMPY Z MODELI W JEDNOSTKACH TEJ GRY. Osiem lamp z modelu 3D („Wnętrze Sky Lounge”, „Kaskada”, „Taras huśtawek”) weszło do miasta w kandelach (1176–4273) i z zasięgiem
// 100 km: w wydaniu 16 cała gra była biała (pomiar 24.12.2026: z nimi 89 % obrazu przepalone, bez nich 0 %). Lampy miasta mają moc ok. 1 i zasięg kilku metrów.
// Barwa i miejsce zostają, moc i zasięg są takie jak u reszty. Dotyczy tylko gry na Windows, przy pakowaniu; zapis miasta się nie zmienia.
public sealed class BraxWindowsLampy : IProcessSceneWithReport
{
    public const float ZaMocna = 100f, ZaDaleko = 1000f;
    public int callbackOrder => -90;
    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (report == null) return;
        foreach (var l in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Light>(true)))
        {
            if (l.type == LightType.Directional || l.intensity < ZaMocna && l.range < ZaDaleko) continue;
            float m = l.intensity, z = l.range; l.intensity = Mathf.Clamp(m / 2000f, .5f, 1.6f); l.range = 9f * BraxClaudeOsiedle.K;
            Debug.Log("BRAX_LAMPY " + scene.name + " | " + l.transform.root.name + " | " + l.name + ": moc " + m.ToString("F0") + " -> " + l.intensity.ToString("F2") + ", zasięg " + z.ToString("F0") + " -> " + l.range.ToString("F1"));
        }
    }
}
#endif
