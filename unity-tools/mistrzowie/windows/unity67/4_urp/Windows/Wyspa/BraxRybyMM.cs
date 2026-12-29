#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>RYBY NA WYSPIE (właściciel 29.12.2026, 01:49 i 02:05: „żeby rybki były tak jak w mieście”, „ryby będą tylko pływać”). Ławice w morzu, lagunie, jeziorach i rzece, tylko w pobliżu kamery. Płyną spokojnie między dnem a taflą, skręcają przed brzegiem,
/// a przed pływającym człowiekiem i łodzią odpływają. Nikogo nie gonią.</summary>
public sealed class BraxRybyMM : MonoBehaviour
{
    const float K = 1.2944444f, Widok = 46f; const int Lawic = 12; public static int Teraz { get; private set; }
    sealed class Lawica { public BraxRybyDane.Gatunek g; public Vector3 p; public float kat, cel, dno, tafla, warstwa, faza, strach, nast, v; public bool jest; public Vector3[] szyk; public Matrix4x4[] m; public MaterialPropertyBlock blok; }
    static readonly int Faza = Shader.PropertyToID("_FazaRuchu"); readonly List<Lawica> l = new List<Lawica>(); BraxRybyDane d; readonly System.Random los = new System.Random(77); float nastepna; Vector3 bylo;
    float R() => (float)los.NextDouble();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Start0() { var g = new GameObject("BRAXHORN ryby wyspy"); DontDestroyOnLoad(g); g.AddComponent<BraxRybyMM>(); }
    /// <summary>woda w tym miejscu: tafla i prawdziwe dno terenu, najmniej tyle głębokości</summary>
    static bool Woda(float x, float z, float yOk, float min, out float tafla, out float dno)
    {
        dno = 0f; if (!BraxWyspaGra.Woda(new Vector3(x, yOk, z), out tafla) || float.IsInfinity(tafla)) return false; if (!Physics.Raycast(new Vector3(x, tafla + .15f, z), Vector3.down, out var h, 60f, ~(1 << 8), QueryTriggerInteraction.Ignore)) return false; dno = h.point.y; return tafla - dno >= min;
    }
    Lawica Nowa(BraxRybyDane.Gatunek g)
    {
        int n = Mathf.Max(2, g.ile + los.Next(-2, 4)); var w = new Lawica { g = g, szyk = new Vector3[n], m = new Matrix4x4[n], blok = new MaterialPropertyBlock(), faza = R() * 20f, warstwa = .2f + R() * .55f }; var f = new float[n];
        for (int i = 0; i < n; i++) { var q = Random.insideUnitCircle; w.szyk[i] = new Vector3(q.x * g.rozstaw, (R() - .5f) * g.rozstaw * .45f, q.y * g.rozstaw * 1.5f) * K; f[i] = R() * 6.28f; } w.blok.SetFloatArray(Faza, f); return w;
    }
    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, .1f); if (dt <= 0f || !BraxWyspaGra.NaWyspie) { Teraz = 0; return; } if (!d) { d = Resources.Load<BraxRybyDane>("Wyspa/ryby"); if (!d || d.gatunki.Length == 0) { enabled = false; return; } }
        var k = Camera.main; if (!k) return; var kp = k.transform.position; if ((kp - bylo).sqrMagnitude > 60f * 60f) foreach (var x in l) x.jest = false; bylo = kp;
        if (l.Count == 0) for (int i = 0; i < Lawic; i++) l.Add(Nowa(d.gatunki[i % d.gatunki.Length]));
        if (Time.time > nastepna) { nastepna = Time.time + .12f; foreach (var x in l) if (!x.jest) { Wpusc(x, kp); break; } }
        var g = BraxChampionsGry.Gracz; Vector3 czl = g ? g.transform.position : new Vector3(0f, 9999f, 0f); bool wWodzie = g && (g.Swimming || g.vessel); int ile = 0;
        foreach (var x in l)
        {
            if (!x.jest) continue; var od = x.p - kp; od.y = 0f; if (od.sqrMagnitude > Widok * Widok) { x.jest = false; continue; }
            var uc = x.p - czl; uc.y = 0f; if (wWodzie && uc.sqrMagnitude < 25f) { x.strach = 1.6f; x.cel = Mathf.Atan2(uc.x, uc.z) * Mathf.Rad2Deg; } x.strach = Mathf.Max(0f, x.strach - dt);
            if (Time.time > x.nast)
            {
                x.nast = Time.time + (x.strach > 0f ? .15f : .45f + R() * .3f); if (x.strach <= 0f && R() < .25f) x.cel += (R() - .5f) * 70f; bool ok = false; foreach (float s in Skret) { float a = (x.cel + s) * Mathf.Deg2Rad; var q = x.p + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (x.g.rozstaw * 1.4f + 1.6f) * K; if (!Woda(q.x, q.z, x.p.y, .75f, out float ta, out float dn) || Mathf.Abs(ta - x.tafla) > .6f) continue; x.cel += s; x.dno = dn; x.tafla = ta; ok = true; break; }
                if (!ok) { x.jest = false; continue; }
            }
            x.kat = Mathf.MoveTowardsAngle(x.kat, x.cel, dt * (x.strach > 0f ? 190f : 38f)); x.v = Mathf.MoveTowards(x.v, x.g.predkosc * K * (x.strach > 0f ? 3.4f : 1f), dt * (x.strach > 0f ? 5f : .7f)); var ob = Quaternion.Euler(0f, x.kat, 0f); x.p += ob * Vector3.forward * (x.v * dt);
            float y = Mathf.Lerp(x.dno + (.18f + x.g.pol) * K, x.tafla - (.22f + x.g.pol) * K, x.warstwa); x.p.y = Mathf.MoveTowards(x.p.y, y, dt * .5f); float t = Time.time + x.faza, gr = Mathf.Clamp01((x.tafla - x.dno) / (1.6f * K));
            for (int i = 0; i < x.szyk.Length; i++) { var s = x.szyk[i]; s.y *= gr; s += new Vector3(Mathf.Sin(t * .8f + i * 1.7f) * .12f, Mathf.Sin(t * 1.1f + i) * .04f, Mathf.Sin(t * .5f + i * 2.3f) * .18f); x.m[i] = Matrix4x4.TRS(x.p + ob * s, ob * Quaternion.Euler(0f, Mathf.Sin(t * .9f + i) * 9f, 0f), Vector3.one * (.82f + .36f * Mathf.Repeat(i * .618f, 1f))); }
            for (int s = 0; s < x.g.siatka.subMeshCount && s < x.g.mat.Length; s++) if (x.g.mat[s]) Graphics.DrawMeshInstanced(x.g.siatka, s, x.g.mat[s], x.m, x.m.Length, x.blok, ShadowCastingMode.Off, false, 0, null, LightProbeUsage.Off); ile += x.szyk.Length;
        }
        Teraz = ile;
    }
    static readonly float[] Skret = { 0f, 35f, -35f, 75f, -75f, 120f, -120f, 180f };
    void Wpusc(Lawica x, Vector3 kp)
    {
        for (int pr = 0; pr < 5; pr++)
        {
            float a = R() * 6.2832f, r = 5f + R() * (Widok - 9f), px = kp.x + Mathf.Sin(a) * r, pz = kp.z + Mathf.Cos(a) * r; if (!Woda(px, pz, kp.y, .95f, out float ta, out float dn)) continue; bool slodka = ta > -2.3f; if (slodka != x.g.slodka) { var pas = System.Array.FindAll(d.gatunki, q => q.slodka == slodka); if (pas.Length == 0) return; int nr = l.IndexOf(x); var no = Nowa(pas[los.Next(pas.Length)]); l[nr] = no; x = no; }
            x.p = new Vector3(px, Mathf.Lerp(dn, ta, .4f), pz); x.tafla = ta; x.dno = dn; x.kat = x.cel = R() * 360f; x.v = x.g.predkosc * K; x.strach = 0f; x.nast = 0f; x.jest = true; return;
        }
    }
}
#endif
