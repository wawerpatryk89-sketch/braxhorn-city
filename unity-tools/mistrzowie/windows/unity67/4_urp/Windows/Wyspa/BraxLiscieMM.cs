#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;

// LIŚCIE USTĘPUJĄ CIAŁU (właściciel 28.12.2026, 18:08: „jak przez te liście przechodzisz, to przechodzi jak przez nic… liście muszą się odchylać”, 18:09: „powinien odchylać się ręką, chociaż jedną”).
// Karta dostaje osiem miejsc: gdzie jest gracz, gdzie był przed chwilą (gałązki wracają i jeszcze się bujają) i najbliższe zwierzęta. Resztę robi P_Wyspa_Roslina.hlsl.
// Do tego Brax podnosi przed siebie rękę od strony krzaka i odgarnia nią liście; ruch idzie na wierzchu jego własnego biegu.
[DefaultExecutionOrder(5450)]
public sealed class BraxLiscieMM : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Boot() { var g = new GameObject("BRAXHORN liście"); DontDestroyOnLoad(g); g.AddComponent<BraxLiscieMM>(); }
    static readonly int IdP = Shader.PropertyToID("_BraxPrz"), IdN = Shader.PropertyToID("_BraxPrzN"); readonly Vector4[] pr = new Vector4[8]; public static bool Reka = true, Uginanie = true; public static float SilaReki { get; private set; }
    struct Slad { public Vector3 p; public float od; } readonly List<Slad> slad = new List<Slad>(); readonly List<(float d, Vector3 p)> zw = new List<(float, Vector3)>(); float nastZw;

    void LateUpdate()
    {
        var g = BraxChampionsGry.Gracz; if (!g || !BraxRoslinyMM.Jest) { Shader.SetGlobalFloat(IdN, 0f); Odloz(); return; } var p = g.transform.position; float t = Time.time; int n = 0; var kam = Camera.main;
        if (Uginanie)
        {
            pr[n++] = new Vector4(p.x, p.y, p.z, 1f); if (slad.Count == 0 || (slad[slad.Count - 1].p - p).sqrMagnitude > .55f * .55f) { slad.Add(new Slad { p = p, od = t }); if (slad.Count > 24) slad.RemoveAt(0); }
            // miejsca sprzed chwili: gałązka wraca jak sprężyna, z dwoma słabnącymi wychyleniami
            for (int i = slad.Count - 1; i >= 0 && n < 5; i--) { float w = t - slad[i].od; if (w > 1.6f) break; if ((slad[i].p - p).sqrMagnitude < .5f) continue; float s = Mathf.Exp(-2.6f * w) * Mathf.Cos(w * 7.5f); if (Mathf.Abs(s) < .03f) continue; pr[n++] = new Vector4(slad[i].p.x, slad[i].p.y, slad[i].p.z, s); i -= 1; }
            if (t > nastZw && kam) { nastZw = t + .1f; zw.Clear(); var k = kam.transform.position; foreach (var z in Zwierze.Wszystkie) { if (!z || z.transform.position.y > p.y + 9f) continue; float d = (z.transform.position - k).sqrMagnitude; if (d < 26f * 26f && z.Szer * z.Skala > .12f) zw.Add((d, z.transform.position)); } zw.Sort((a, b) => a.d.CompareTo(b.d)); } for (int i = 0; i < zw.Count && n < 8; i++) pr[n++] = new Vector4(zw[i].p.x, zw[i].p.y, zw[i].p.z, .9f);
        }
        for (int i = n; i < 8; i++) pr[i] = Vector4.zero; Shader.SetGlobalVectorArray(IdP, pr); Shader.SetGlobalFloat(IdN, n); Odgarnij(g, p);
    }

    // ---------------- ręka ----------------
    Transform wz; readonly Transform[] ra = new Transform[2], ld = new Transform[2], dl = new Transform[2]; Vector3 byl; float v, sila, silaV, faza; int bok; float trzymaj;
    void Szukaj(Transform w) { wz = w; for (int b = 0; b < 2; b++) ra[b] = ld[b] = dl[b] = null; foreach (var q in w.GetComponentsInChildren<Transform>(true)) for (int b = 0; b < 2; b++) { string s = b == 0 ? "Left" : "Right"; if (!ra[b] && q.name.EndsWith(s + "Arm")) ra[b] = q; else if (!ld[b] && q.name.EndsWith(s + "ForeArm")) ld[b] = q; else if (!dl[b] && q.name.EndsWith(s + "Hand")) dl[b] = q; } }
    void Odloz() { sila = Mathf.MoveTowards(sila, 0f, Time.deltaTime * 3f); SilaReki = sila; }
    void Odgarnij(BraxGymPlayer g, Vector3 p)
    {
        float dt = Mathf.Max(Time.deltaTime, 1e-4f); v = Mathf.Lerp(v, new Vector2(p.x - byl.x, p.z - byl.z).magnitude / dt, 1f - Mathf.Exp(-dt * 8f)); byl = p; string a = g.RuchPC; bool wolno = Reka && v > .7f && v < 16f && !g.Swimming && !g.championsCar && !g.Martwy && !BraxWejscieMM.Trwa && !g.WAkcjiPC && (a == "Walk" || a == "Run");
        // krzak przed ciałem albo tuż obok: ręka idzie w jego stronę i zostaje uniesiona, dopóki są liście
        if (wolno && BraxKrokiMM.KrzakPrzed(p, g.visual ? g.visual.forward : g.transform.forward, out float strona)) { if (sila < .15f) { bok = strona < 0f ? 0 : 1; faza = 0f; } trzymaj = Time.time + .45f; } bool chce = wolno && Time.time < trzymaj; sila = Mathf.SmoothDamp(sila, chce ? 1f : 0f, ref silaV, chce ? .11f : .22f); SilaReki = sila; if (sila < .01f || !g.visual) return;
        if (wz != g.visual || !ra[bok]) Szukaj(g.visual); var A = ra[bok]; var B = ld[bok]; var C = dl[bok]; if (!A || !B || !C) return; faza += dt * Mathf.Lerp(1.1f, 1.9f, Mathf.InverseLerp(1f, 7f, v)); float f = Mathf.PingPong(faza, 1f); f = f * f * (3f - 2f * f);
        var przod = g.visual.forward; przod.y = 0f; przod.Normalize(); var wb = Vector3.Cross(Vector3.up, przod) * (bok == 0 ? -1f : 1f); float la = (B.position - A.position).magnitude, lb = (C.position - B.position).magnitude, dlg = la + lb;
        // dłoń: od środka przed twarzą, łukiem na zewnątrz
        var cel = A.position + przod * dlg * Mathf.Lerp(.80f, .62f, f) + wb * dlg * Mathf.Lerp(-.26f, .56f, f) + Vector3.up * dlg * Mathf.Lerp(.16f, .02f, f); var kie = cel - A.position; float d = Mathf.Clamp(kie.magnitude, dlg * .3f, dlg * .96f); kie.Normalize(); float ca = Mathf.Clamp((la * la + d * d - lb * lb) / (2f * la * d), -1f, 1f), sa = Mathf.Sqrt(1f - ca * ca); var hint = Vector3.ProjectOnPlane(-Vector3.up * .75f + wb * .75f - przod * .15f, kie).normalized; var E = A.position + kie * (la * ca) + hint * (la * sa); var T = A.position + kie * d;
        A.rotation = Quaternion.Slerp(A.rotation, Quaternion.FromToRotation(B.position - A.position, E - A.position) * A.rotation, sila); B.rotation = Quaternion.Slerp(B.rotation, Quaternion.FromToRotation(C.position - B.position, T - E) * B.rotation, sila);
    }
}
#endif
