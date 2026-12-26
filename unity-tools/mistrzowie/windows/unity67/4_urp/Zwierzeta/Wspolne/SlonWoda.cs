// Slon tryska woda z traby (wlasciciel, 26.12.2026, 16:06). Ruch to jego animacja „Reaguje”: trabe trzyma w gorze od 0,7 do 2,5 s, wiec wtedy leci woda, dokladnie z konca traby (kosc Traba09).
// Krople rysuje ten sam silnik, co deszcz, myjnie i chlapanie (BraxMokrzyMM). Kto stoi w strumieniu, jest mokry.
using UnityEngine;

public sealed class SlonWoda : MonoBehaviour
{
    Transform k8, k9; float od = -9f; bool mokro; AudioSource au; Zwierze z;
    static Transform Znajdz(Transform t, string n) { if (t.name == n) return t; foreach (Transform c in t) { var w = Znajdz(c, n); if (w) return w; } return null; }
    void Awake()
    {
        z = GetComponent<Zwierze>(); k8 = Znajdz(transform, "Traba08"); k9 = Znajdz(transform, "Traba09"); if (!k8 || !k9) { enabled = false; return; }
        au = gameObject.AddComponent<AudioSource>(); au.clip = Resources.Load<AudioClip>("Arena/Dzwiek/slon_woda"); au.playOnAwake = false; au.spatialBlend = 1f; au.minDistance = 3f; au.maxDistance = 45f; au.dopplerLevel = 0f; au.volume = .8f;
    }
    public void Trysnij() { od = Time.time; mokro = false; if (au && au.clip) au.PlayDelayed(.7f); }
    void LateUpdate()
    {
        float t = Time.time - od, dt = Time.deltaTime; if (t < .75f || t > 2.35f || dt <= 0f || z.Stan != "Reaguje") return;
        float s = z.Skala, moc = Mathf.Clamp01((t - .75f) * 5f) * Mathf.Clamp01((2.35f - t) * 4f) * (.85f + .15f * Mathf.Sin(Time.time * 23f)); var os = (k9.position - k8.position).normalized; var kier = (os + Vector3.up * .55f).normalized; var p = k9.position + os * .06f * s;
#if BRAX_WINDOWS
        for (int i = Mathf.RoundToInt(420f * moc * dt + Random.value); i > 0; i--) BraxMokrzyMM.Struga(p + Random.insideUnitSphere * .03f * s, (kier * Random.Range(5.6f, 7.8f) * moc + Random.insideUnitSphere * .7f) * s, Random.Range(.9f, 1.35f), Random.Range(.008f, .019f) * s, 0);
        if (Random.value < 55f * dt) BraxMokrzyMM.Struga(p, (kier * Random.Range(3f, 5f) + Random.insideUnitSphere * .8f) * s, Random.Range(.5f, .9f), Random.Range(.16f, .34f) * s, 2);
        if (!mokro && Natura.GraczPieszo) { var d = Natura.Gracz - p; d.y = 0f; var f = kier; f.y = 0f; if (d.magnitude < 7.5f * s && Vector3.Angle(d, f) < 16f) { mokro = true; BraxMokrzyMM.Oblej(); } }
#endif
    }
}
