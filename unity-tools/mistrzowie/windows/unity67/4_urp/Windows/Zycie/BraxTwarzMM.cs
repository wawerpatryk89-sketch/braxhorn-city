#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;

// TWARZ NOWYCH POSTACI (Patryk, Michał …): te same kształty (ARKit) są osobno na głowie, zębach, języku, brwiach i rzęsach. Mowę liczy jak dotąd BraxMimikaOsiedla na głowie,
// tutaj ruch szczęki i warg trafia na wszystkie części, do tego mruganie i drobne ruchy oczu. Liczy się tylko z bliska.
[DefaultExecutionOrder(5400), DisallowMultipleComponent]
public sealed class BraxTwarzMM : MonoBehaviour
{
    public BraxMimikaOsiedla mowa; public Transform glowa, okoL, okoP; public Quaternion bazaL = Quaternion.identity, bazaP = Quaternion.identity; public Vector3 gora = Vector3.up, prawa = Vector3.right; [Range(0f, 1f)] public float szczeka = .45f, zasieg = 1f;
    static readonly string[] Nazwy = { "jawOpen", "mouthFunnel", "eyeBlinkLeft", "eyeBlinkRight", "eyeSquintLeft", "eyeSquintRight", "browInnerUp" };
    sealed class Czesc { public SkinnedMeshRenderer r; public int[] nr; public float[] waga; public float[] teraz; }
    readonly List<Czesc> czesci = new List<Czesc>(); readonly float[] w = new float[7]; float nast = 1f, mrug = -1f, okoZa, yaw, pitch, celY, celP, zdziw, celZ;

    void Awake()
    {
        foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var m = r.sharedMesh; if (!m || m.blendShapeCount == 0) continue; var c = new Czesc { r = r, nr = new int[Nazwy.Length], waga = new float[Nazwy.Length], teraz = new float[Nazwy.Length] }; bool jest = false;
            for (int i = 0; i < Nazwy.Length; i++) { int k = c.nr[i] = m.GetBlendShapeIndex(Nazwy[i]); c.teraz[i] = -1f; if (k < 0) continue; c.waga[i] = m.GetBlendShapeFrameWeight(k, m.GetBlendShapeFrameCount(k) - 1); jest = true; } if (jest) czesci.Add(c);
        }
        nast = Random.Range(.5f, 4f); okoZa = Random.Range(.2f, 2f);
    }
    void LateUpdate()
    {
        var k = Camera.main; if (!k || !glowa || (k.transform.position - glowa.position).sqrMagnitude > 18f * 18f) return; float dt = Time.deltaTime; if (dt <= 0f) return;
        // mruganie: człowiek co 2–6 s, zamknięcie szybkie, otwarcie wolniejsze
        nast -= dt; if (nast < 0f) { nast = Random.value < .15f ? .28f : Random.Range(2.1f, 6f); mrug = 0f; } float p = 0f; if (mrug >= 0f) { mrug += dt; p = mrug < .07f ? mrug / .07f : 1f - (mrug - .07f) / .13f; if (mrug > .2f) mrug = -1f; p = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p)); }
        // oczy przeskakują z punktu na punkt, nie pływają
        okoZa -= dt; if (okoZa < 0f) { okoZa = Random.Range(.35f, 2.8f); celY = Random.Range(-7f, 7f) * Random.value; celP = Random.Range(-3f, 3f) * Random.value; celZ = Random.value < .3f ? Random.Range(.1f, .35f) : 0f; } float s = 1f - Mathf.Exp(-dt * 38f); yaw = Mathf.Lerp(yaw, celY, s); pitch = Mathf.Lerp(pitch, celP, s); zdziw = Mathf.Lerp(zdziw, celZ, 1f - Mathf.Exp(-dt * 4f));
        var q = Quaternion.AngleAxis(yaw, glowa.TransformDirection(gora)) * Quaternion.AngleAxis(pitch, glowa.TransformDirection(prawa)); if (okoL) okoL.rotation = q * (glowa.rotation * bazaL); if (okoP) okoP.rotation = q * (glowa.rotation * bazaP);
        float j = 0f, f = 0f; if (mowa && mowa.twarz) { var m = mowa.twarz.sharedMesh; j = mowa.twarz.GetBlendShapeWeight(mowa.szczeka) / Mathf.Max(.001f, m.GetBlendShapeFrameWeight(mowa.szczeka, 0)); f = mowa.twarz.GetBlendShapeWeight(mowa.wargi) / Mathf.Max(.001f, m.GetBlendShapeFrameWeight(mowa.wargi, 0)); }
        w[0] = j * szczeka; w[1] = f * .6f; w[2] = w[3] = p; w[4] = w[5] = p * .25f; w[6] = zdziw * .5f + j * .12f;
        foreach (var c in czesci) { if (!c.r.isVisible) continue; for (int i = 0; i < w.Length; i++) if (c.nr[i] >= 0 && (i < 2 || Mathf.Abs(c.teraz[i] - w[i]) > .002f)) { c.teraz[i] = w[i]; c.r.SetBlendShapeWeight(c.nr[i], w[i] * c.waga[i]); } }
    }
}
#endif
