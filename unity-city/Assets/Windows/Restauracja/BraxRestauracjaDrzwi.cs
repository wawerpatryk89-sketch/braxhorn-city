#if BRAX_WINDOWS
using UnityEngine;

// Drzwi restauracji od ulicy: dwa szklane skrzydła rozsuwają się, gdy gracz podchodzi. Ogień na tarasie lekko drga.
[DisallowMultipleComponent]
public sealed class BraxRestauracjaDrzwi : MonoBehaviour
{
    public Transform lewe, prawe; public Vector3 otwarcieLewe, otwarciePrawe; public BoxCollider brylaL, brylaP; public Light[] ogien;
    Vector3 l0, p0, srodek; float stan; float[] moc;
    void Start()
    {
        if (!lewe || !prawe) { enabled = false; return; }
        l0 = lewe.localPosition; p0 = prawe.localPosition; srodek = (brylaL.bounds.center + brylaP.bounds.center) * .5f;
        moc = new float[ogien != null ? ogien.Length : 0]; for (int i = 0; i < moc.Length; i++) moc[i] = ogien[i].intensity;
    }
    void Update()
    {
        for (int i = 0; i < moc.Length; i++) if (ogien[i]) ogien[i].intensity = moc[i] * (.82f + .3f * Mathf.PerlinNoise(Time.time * 5.3f, i * 7.1f));
        var g = BraxChampionsGry.Gracz; if (!g) return;
        float k = Mathf.Max(.01f, transform.lossyScale.x); var d = g.transform.position - srodek; bool blisko = Mathf.Abs(d.y) < 3f * k && d.x * d.x + d.z * d.z < 11f * k * k; if (blisko && BraxGodzinyMM.Zamkniety("MARINA", g.transform.position)) { blisko = false; BraxGodzinyMM.Powiedz("MARINA"); } if (!blisko) blisko = BraxGodzinyMM.Ktos(srodek, 2.6f * k);
        float cel = blisko ? 1f : 0f; if (stan == cel) return;
        stan = Mathf.MoveTowards(stan, cel, Time.deltaTime * 1.5f); float s = Mathf.SmoothStep(0f, 1f, stan);
        lewe.localPosition = l0 + otwarcieLewe * s; prawe.localPosition = p0 + otwarciePrawe * s;
        brylaL.enabled = brylaP.enabled = stan < .05f;
    }
}
#endif
