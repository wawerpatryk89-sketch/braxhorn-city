using UnityEngine;

// MIASTO MISTRZÓW — the beach fire's light (BraxChampionsOgnisko; owner 9.12.2026 "Ognisko z kłodami", "ogień wieczorem"):
// a wood fire never shines evenly - its brightness and reach wander with the flames (two slow and quick noises, 72-122 % of
// the light's strength, 93-105 % of its reach). Its object is on only at night (BraxChampionsLatarnie), so by day it costs
// nothing.
[RequireComponent(typeof(Light))]
public sealed class BraxChampionsOgniskoMigotanie : MonoBehaviour
{
    public float moc = 2.2f, zasieg = 11f;
    Light swiatlo; float faza;

    void OnEnable() { swiatlo = GetComponent<Light>(); faza = (GetInstanceID() & 255) * .37f; }

    void Update()
    {
        if (!swiatlo) return;
        float t = Time.time + faza;
        float n = Mathf.PerlinNoise(t * 3.1f, .37f) * .6f + Mathf.PerlinNoise(t * 9.7f, 1.91f) * .4f;
        swiatlo.intensity = moc * (.72f + .5f * n);
        swiatlo.range = zasieg * (.93f + .12f * n);
    }
}
