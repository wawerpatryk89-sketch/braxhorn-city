using UnityEngine;

// MIASTO MISTRZÓW 5.12 — the yacht's salon on the phone (BraxChampionsJachtWnetrze builds it in each of the 15 yachts of the
// marina): its walls, floor and ceiling always stand (seen through the glass from the quay), its furniture and its five lamps
// only on the yachts within `zasieg` of the camera - checked twice a second, nothing done in between.
public sealed class BraxChampionsJachtSalon : MonoBehaviour
{
    public Renderer[] rzeczy = new Renderer[0];
    public Light[] lampy = new Light[0];
    public float zasieg = 70f;                  // world units (55 m x K)
    bool wlaczone = true; float nast;

    void Update()
    {
        if (Time.unscaledTime < nast) return;
        nast = Time.unscaledTime + .5f + Random.value * .05f;
        var kam = Camera.main;
        bool blisko = kam && (kam.transform.position - transform.position).sqrMagnitude < zasieg * zasieg;
        if (blisko == wlaczone) return;
        wlaczone = blisko;
        foreach (var r in rzeczy) if (r) r.enabled = blisko;
        foreach (var l in lampy) if (l) l.enabled = blisko;
    }
}
