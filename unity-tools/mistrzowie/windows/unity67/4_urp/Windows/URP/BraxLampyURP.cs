// LAMPY NA URP. Stary shader miasta nie widział lamp punktowych, a URP liczy każdą uczciwie, więc wszystkie muszą mieć prawdziwe wartości.
// 1. Osiem lamp z modelu Sky Lounge ma moc 1176–4273 i zasięg 100 km (pomiar 24.12.2026): zostaje ich barwa i miejsce, moc i zasięg jak u reszty miasta.
// 2. Moc wszystkich lamp punktowych: stary system podnosił ją do 2,2 (przestrzeń gamma), URP bierze wprost, więc przeliczam, żeby żadna nie zgasła ani nie przepaliła.
// 3. Lampy „tylko dla postaci” (cullingMask) w URP Forward+ świecą na wszystko: dostają własną grupę oświetlenia (Rendering Layers), a z nimi obiekty z tych warstw.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class BraxLampyURP
{
    const float ZaMocna = 100f, ZaDaleko = 1000f, NowyZasieg = 11.65f;
    static readonly Dictionary<int, uint> grupy = new Dictionary<int, uint>(); static readonly List<Light> lampy = new List<Light>(); static readonly List<Renderer> siatki = new List<Renderer>(); static float nast;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Start()
    {
        grupy.Clear(); nast = 0f; SceneManager.sceneLoaded -= Scena; if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset)) return; SceneManager.sceneLoaded += Scena;
        RenderPipelineManager.beginContextRendering -= Klatka; RenderPipelineManager.beginContextRendering += Klatka;
    }

    static void Scena(Scene s, LoadSceneMode m)
    {
        int naprawione = 0, przeliczone = 0; var korzenie = s.GetRootGameObjects();
        foreach (var g in korzenie)
        {
            if (g.GetComponentInChildren<BraxStatekMost>(true)) continue; // statki i dzielnice wykonawcy mają lampy ustawione od razu dla URP; potęga 2,2 robiła z nich reflektory i biel na ścianach (27.12, 22:38)
            g.GetComponentsInChildren(true, lampy);
            foreach (var l in lampy)
            {
                if (l.cullingMask != ~0 && l.cullingMask != 0) l.GetUniversalAdditionalLightData().renderingLayers = Grupa(l.cullingMask);
                if (l.type == LightType.Directional) { if (l.cullingMask != ~0) l.intensity = Mathf.Pow(l.intensity, 2.2f); continue; }
                if (l.intensity >= ZaMocna || l.range >= ZaDaleko) { l.intensity = Mathf.Clamp(l.intensity / 2000f, .5f, 1.6f); l.range = NowyZasieg; naprawione++; }
                l.intensity = Mathf.Pow(l.intensity, 2.2f); przeliczone++;
            }
        }
        if (grupy.Count > 0) foreach (var g in korzenie) Przypisz(g);
        if (naprawione + przeliczone > 0) Debug.Log("BRAX_LAMPY " + s.name + ": lamp " + przeliczone + ", za mocnych poprawionych " + naprawione + ", grup postaci " + grupy.Count);
    }
    /// <summary>Latarnie świecą na miasto z siatki (BraxNocMM, bez granicy zasięgu), a ich prawdziwe lampy tylko na ludzi, auta i rzeczy na zwykłych materiałach: bez tego kostka byłaby oświetlona dwa razy.</summary>
    public const uint Ludzie = 1u << 6; public static void TylkoLudzie(Light l) => l.GetUniversalAdditionalLightData().renderingLayers = Ludzie;
    static uint Grupa(int maska) { if (!grupy.TryGetValue(maska, out uint b)) grupy[maska] = b = 1u << Mathf.Min(1 + grupy.Count, 5); return b; }
    static void Przypisz(GameObject g)
    {
        g.GetComponentsInChildren(true, siatki); foreach (var r in siatki) foreach (var p in grupy) if ((p.Key & 1 << r.gameObject.layer) != 0 && (r.renderingLayerMask & p.Value) == 0) r.renderingLayerMask |= p.Value;
    }
    // bohater powstaje już po wczytaniu miasta (albo zmienia ubranie), dlatego sprawdzam go co sekundę
    static void Klatka(ScriptableRenderContext k, List<Camera> c)
    {
        if (grupy.Count == 0 || Time.realtimeSinceStartup < nast) return; nast = Time.realtimeSinceStartup + 1f; var g = BraxChampionsGry.Gracz; if (g) Przypisz(g.gameObject);
    }
}
