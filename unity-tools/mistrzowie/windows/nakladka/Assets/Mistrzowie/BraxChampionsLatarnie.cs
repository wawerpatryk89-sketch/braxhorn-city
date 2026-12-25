using UnityEngine;

// MIASTO MISTRZÓW — DZIAŁAJĄCE LATARNIE (właściciel 8.12.2026 22:07: "Tak działające latarnie bo noc potem też zrobimy tak samo
// w lesie przy ścieżkach i tam gdzie ustawki").
//
// One group of lamps (a square of the city's streets, the forest, a stretch of the promenade). By day the lamps stand dark:
// their lights' objects are off and the luminaires show the plain opal diffuser (`dzien`). At night every light's object is on
// and the diffusers swap to the glowing LED (`noc`). Night is `Ciemnosc` once a night cycle sets it (0 day .. 1 night, lamps
// on from 0.5); until then it is read from the sun light (RenderSettings.sun): weaker than 0.3, or at the horizon or below.
// Each group looks twice a second; the answer is worked out once per frame for all of them.
// The lights are point lights in ForceVertex mode without shadows (CityStaticPBR lights them per pixel through Unity's four
// vertex-light slots - no extra pass); BraxChampionsWydajnosc keeps on only those near the camera.
[DisallowMultipleComponent]
public sealed class BraxChampionsLatarnie : MonoBehaviour
{
    public static float Ciemnosc = -1f;
    public GameObject[] swiatla = new GameObject[0];
    public Renderer[] klosze = new Renderer[0];
    public Material dzien, noc;
    public static int Grupy, Zapalone;

    int stan = -1; float nast;
    static int klatka = -1; static bool nocTeraz;

    public static bool JestNoc()
    {
        if (klatka == Time.frameCount) return nocTeraz;
        klatka = Time.frameCount;
        if (Ciemnosc >= 0f) nocTeraz = Ciemnosc >= .5f;
        else
        {
            var s = RenderSettings.sun;
            nocTeraz = s && s.isActiveAndEnabled && (s.intensity < .3f || s.transform.forward.y > -.06f);
        }
        return nocTeraz;
    }

    void OnEnable() { Grupy++; stan = -1; nast = 0f; BraxNocMM.Dodaj(this); }
    void OnDisable() { BraxNocMM.Usun(this); Grupy--; if (stan == 1) Zapalone--; stan = -1; }

    void Update()
    {
        float t = Time.unscaledTime;
        if (stan >= 0 && t < nast) return;
        nast = t + .5f + (GetInstanceID() & 7) * .01f;
        int teraz = JestNoc() ? 1 : 0;
        if (teraz == stan) return;
        if (stan == 1) Zapalone--;
        stan = teraz;
        if (stan == 1) Zapalone++;
        Ustaw(stan == 1);
    }

    public void Ustaw(bool swieci)
    {
        foreach (var s in swiatla) if (s && s.activeSelf != swieci) s.SetActive(swieci);
        Material z = swieci ? dzien : noc, na = swieci ? noc : dzien;
        if (!z || !na) return;
        foreach (var r in klosze)
        {
            if (!r) continue;
            var ms = r.sharedMaterials; bool zmiana = false;
            for (int i = 0; i < ms.Length; i++) if (ms[i] == z) { ms[i] = na; zmiana = true; }
            if (zmiana) r.sharedMaterials = ms;
        }
    }
}
