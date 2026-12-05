using UnityEngine;

/// <summary>
/// HOW BRAX GETS IN AND OUT OF A CAR, measured from the owner's own Mixamo clips (5.12.2026, owner, APK 88: "animacja
/// wsiadania do samochodu jest tragiczna"; "wszystko ma być zrobione perfekcyjnie"). The clips are rebound to Brax as bone
/// rotations only (BraxChampionsCarClips), so the clip does not carry its own hips height or path: the car moves the root.
/// The build (BraxChampionsCarClips.Analiza) samples each clip on Brax's own rig and stores here, every 1/47 of the clip:
///   - biodra: the hips' height over the lower foot, as a fraction of the standing height (1 = standing, ~.5 = seated) - the
///     car keeps the feet on the ground while the legs are straight and lets the hips down onto the seat as the knees bend;
///   - obrot: the hips' turn about the vertical (degrees) against the root - the car sets the root once so that the clip's own
///     turn ends facing the seat, with no spin at the start or at the end.
/// Nothing here changes a clip or the look; without the data the car falls back to fixed fractions.
/// </summary>
[DisallowMultipleComponent]
public sealed class BraxPojazdRuch : MonoBehaviour
{
    public float[] wejscieBiodra = new float[0], wejscieObrot = new float[0];
    public float[] wyjscieBiodra = new float[0], wyjscieObrot = new float[0];

    /// <summary>The value at f (0..1 of the clip), linear between samples; brak when there is no data.</summary>
    public static float Probka(float[] a, float f, float brak)
    {
        if (a == null || a.Length == 0) return brak;
        if (a.Length == 1) return a[0];
        float x = Mathf.Clamp01(f) * (a.Length - 1);
        int i = Mathf.Min((int)x, a.Length - 2);
        return Mathf.Lerp(a[i], a[i + 1], x - i);
    }

    /// <summary>The same for an angle (degrees, the short way round).</summary>
    public static float Kat(float[] a, float f)
    {
        if (a == null || a.Length == 0) return 0f;
        if (a.Length == 1) return a[0];
        float x = Mathf.Clamp01(f) * (a.Length - 1);
        int i = Mathf.Min((int)x, a.Length - 2);
        return Mathf.LerpAngle(a[i], a[i + 1], x - i);
    }

    /// <summary>Where the hips go down (siadanie) or up (wstawanie) in the clip, from od on: a = the move begins, b = it is done.
    /// Fixed fractions when the clip shows no clear move (or there is no data).</summary>
    public static void Fazy(float[] biodra, float od, bool siadanie, out float a, out float b)
    {
        a = siadanie ? .35f : .2f; b = siadanie ? .8f : .7f;
        if (biodra == null || biodra.Length < 4) return;
        int n = biodra.Length, i0 = Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(od) * (n - 1)), 0, n - 1);
        float min = 1f, max = 0f;
        for (int i = i0; i < n; i++) { min = Mathf.Min(min, biodra[i]); max = Mathf.Max(max, biodra[i]); }
        float zakres = max - min;
        if (zakres < .12f) return;
        int ia = -1, ib = -1;
        for (int i = i0; i < n; i++)
        {
            float v = biodra[i];
            if (siadanie)
            {
                if (ia < 0 && v <= max - .12f * zakres) ia = i;
                if (ia >= 0 && v <= min + .08f * zakres) { ib = i; break; }
            }
            else
            {
                if (ia < 0 && v >= min + .12f * zakres) ia = i;
                if (ia >= 0 && v >= max - .08f * zakres) { ib = i; break; }
            }
        }
        if (ia < 0 || ib <= ia) return;
        a = ia / (float)(n - 1); b = ib / (float)(n - 1);
    }
}
