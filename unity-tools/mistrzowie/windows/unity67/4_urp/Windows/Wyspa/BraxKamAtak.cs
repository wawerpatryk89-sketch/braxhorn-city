#if BRAX_WINDOWS
using UnityEngine;

// KAMERA NA CZAS ATAKU KORO (właściciel 28.12.2026, 19:15: „żeby się działo, bardziej realistycznie”): staje z boku, nisko, tam gdzie nic nie zasłania, wolno krąży i trzyma w kadrze goryla i ciało. Ciosy trzęsą obrazem.
[DefaultExecutionOrder(6000)]
public sealed class BraxKamAtak : MonoBehaviour
{
    static BraxKamAtak j; public static bool Trwa => j && j.trwa; Transform kto; bool trwa; float strona = 1f, od, wstrzas, fov0; Vector3 v; Vector3 cel; float K = 1.2944f, wraca;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Czysto() { j = null; }
    public static void Zacznij(Transform goryl, float K) { if (!j) { var o = new GameObject("BRAXHORN kamera ataku"); DontDestroyOnLoad(o); j = o.AddComponent<BraxKamAtak>(); } if (j.trwa) return; j.kto = goryl; j.K = K; j.trwa = true; j.od = Time.time; j.v = Vector3.zero; j.wstrzas = 0f; j.cel = BraxZdrowieMM.Cialo_; j.strona = 0f; var c = BraxChampionsGry.Gracz ? BraxChampionsGry.Gracz.view : null; j.fov0 = c ? c.fieldOfView : 0f; }
    public static void Koniec() { if (j && j.trwa) { j.trwa = false; var c = BraxChampionsGry.Gracz ? BraxChampionsGry.Gracz.view : null; if (c && j.fov0 > 1f) c.fieldOfView = j.fov0; } } public static void Wstrzas(float ile) { if (j) j.wstrzas = Mathf.Min(1.4f, j.wstrzas + ile); }
    static readonly RaycastHit[] tr = new RaycastHit[12];
    float Wolne(Vector3 a, Vector3 b) { var d = b - a; float L = d.magnitude, w = L; if (L < .01f) return 0f; int n = Physics.SphereCastNonAlloc(a, .16f * K, d / L, tr, L, ~((1 << 8) | (1 << 29) | (1 << 2)), QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) if (!(tr[i].collider is CharacterController) && !tr[i].rigidbody && !(kto && tr[i].transform.IsChildOf(kto)) && tr[i].distance > 0f) w = Mathf.Min(w, tr[i].distance); return w; }
    void LateUpdate()
    {
        if (!trwa) return; var g = BraxChampionsGry.Gracz; if (!g || !g.view || !kto || !BraxZdrowieMM.Trzymany && !BraxZdrowieMM.Lezy || Time.time - od > 26f) { Koniec(); return; } float dt = Time.deltaTime, T = Time.time - od; var cam = g.view.transform; var cia = BraxZdrowieMM.Cialo_; var gor = kto.position + Vector3.up * 1.15f * K; float lot = BraxZdrowieMM.Lezy ? .72f : .52f;
        cel = Vector3.Lerp(cel, Vector3.Lerp(gor, cia, lot), 1f - Mathf.Exp(-dt * 7f)); var os = cia - gor; os.y = 0f; if (os.sqrMagnitude < .3f * K * K) os = kto.forward; os.Normalize(); float roz = Mathf.Clamp(Vector3.Distance(gor, cia) * .75f, 0f, 5f * K), dal = 4.3f * K + roz;
        Vector3 Miejsce(float s) { var bok = Quaternion.Euler(0f, s * (78f + 5f * Mathf.Sin(T * .5f)), 0f) * os; var p = cel + bok * dal; p.y = cel.y + .25f * K + roz * .12f; return p; }
        if (strona == 0f) { float a = Wolne(cel, Miejsce(1f)), b = Wolne(cel, Miejsce(-1f)); var teraz = cam.position - cel; float ku = Vector3.Dot(teraz, Miejsce(1f) - cel) > 0f ? .8f * K : -.8f * K; strona = a + ku >= b ? 1f : -1f; }
        var ce = Miejsce(strona); float w = Wolne(cel, ce); if (w < 2.2f * K) { float w2 = Wolne(cel, Miejsce(-strona)); if (w2 > w + 1.5f * K) { strona = -strona; ce = Miejsce(strona); w = w2; } } ce = cel + (ce - cel).normalized * Mathf.Max(1.2f * K, Mathf.Min((ce - cel).magnitude, w - .12f * K));
        if (Physics.Raycast(ce + Vector3.up * 1.5f * K, Vector3.down, out var h, 3f * K, ~((1 << 8) | (1 << 29) | (1 << 2)), QueryTriggerInteraction.Ignore) && ce.y < h.point.y + .45f * K) ce.y = h.point.y + .45f * K; var p1 = Vector3.SmoothDamp(cam.position, ce, ref v, T < 1f ? .22f : .34f, 60f, dt); wstrzas *= Mathf.Exp(-dt * 6.5f); float t2 = Time.unscaledTime * 31f;
        var tr0 = new Vector3(Mathf.PerlinNoise(t2, .3f) - .5f, Mathf.PerlinNoise(.7f, t2) - .5f, Mathf.PerlinNoise(t2, t2 * .3f) - .5f) * (wstrzas * .34f * K); cam.position = p1 + tr0; var ro = Quaternion.LookRotation(cel - p1); cam.rotation = Quaternion.Slerp(cam.rotation, ro, 1f - Mathf.Exp(-dt * (T < .6f ? 9f : 16f))) * Quaternion.Euler(tr0.y * 9f, tr0.x * 9f, tr0.z * 6f);
    }
}
#endif
