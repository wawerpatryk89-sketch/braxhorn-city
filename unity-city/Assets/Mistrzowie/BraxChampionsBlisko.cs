using UnityEngine;

// MIASTO MISTRZÓW — RZECZY POKAZYWANE Z BLISKA (właściciel 8.12.2026 21:09: "butelki możesz zrobić tak, że się wczytują, akurat
// jak się jest blisko przy nich, tak żeby się pokazały, a tamtych nie widać").
//
// His bottles stand by the hundred on the bars of PULS (516 sets of 1 862 triangles) and on the region's other shelves. Every
// set is a copy of ONE model (its mesh and its materials are in memory once - no batch of all of them is built), and a group
// of them (one shelf's run) is drawn only while Brax (or, before he is found, the camera) is within `zasieg` metres of the
// group's box; farther away its renderers are switched off - the shelves you are not at cost nothing to draw. Hidden again
// only past zasieg + zapas (no blinking on the edge). Checked five times a second, each group on its own beat.
[DisallowMultipleComponent]
public sealed class BraxChampionsBlisko : MonoBehaviour
{
    public float zasieg = 12f, zapas = 2f;
    public Renderer[] rendery = new Renderer[0];
    Bounds obrys; bool maObrys, widac = true; float nast;
    static BraxGymPlayer gracz; static float szukaj;
    public static int Pokazane, Ukryte;

    void Awake()
    {
        if (rendery == null || rendery.Length == 0) rendery = GetComponentsInChildren<Renderer>(true);
        foreach (var r in rendery)
        {
            if (!r) continue;
            if (!maObrys) { obrys = r.bounds; maObrys = true; } else obrys.Encapsulate(r.bounds);
        }
        Pokaz(false);                                   // hidden until the first look finds Brax near
        nast = (GetInstanceID() & 15) * .0125f;         // the groups' looks spread over the 0.2 s
    }

    static Vector3? Gdzie()
    {
        if (!gracz && Time.unscaledTime >= szukaj) { szukaj = Time.unscaledTime + .5f; gracz = FindAnyObjectByType<BraxGymPlayer>(); }
        if (gracz) return gracz.transform.position;
        var k = Camera.main; return k ? k.transform.position : (Vector3?)null;
    }

    void Update()
    {
        float t = Time.unscaledTime; if (t < nast) return; nast = t + .2f;
        var p = Gdzie();
        if (p == null) { if (!widac) Pokaz(true); return; }             // nobody to measure from: drawn, as before
        float d2 = maObrys ? obrys.SqrDistance(p.Value) : (transform.position - p.Value).sqrMagnitude;
        if (!widac && d2 <= zasieg * zasieg) Pokaz(true);
        else if (widac && d2 > (zasieg + zapas) * (zasieg + zapas)) Pokaz(false);
    }

    void Pokaz(bool tak)
    {
        if (widac == tak) return;
        widac = tak; if (tak) Pokazane++; else Ukryte++;
        foreach (var r in rendery) if (r) r.enabled = tak;
    }
}
