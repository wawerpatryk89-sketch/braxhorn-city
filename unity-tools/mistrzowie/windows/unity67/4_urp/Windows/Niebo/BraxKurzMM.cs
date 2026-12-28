#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// KURZ I KAMYKI SPOD KÓŁ (właściciel 28.12.2026, 19:20, film: „co to z pod tych kół, z gry sprzed 30 lat”). Kłęby rodzą się przy oponie, rosną do dwóch–trzech metrów, zwalniają, unoszą się i odchodzą z wiatrem.
// Z ziemi lecą też prawdziwe grudki: małe bryłki, które odbijają się od drogi i zostają na chwilę. W deszczu i na mokrym kurzu nie ma.
[DefaultExecutionOrder(320)]
public sealed class BraxKurzMM : MonoBehaviour
{
    struct Klab { public Vector3 p, v; public float zy, dl, s0, s1, ob, obV, los, al; public Color32 b; } struct Gruda { public Vector3 p, v, os; public float zy, s, ob, y; public byte ile; }
    const int MaxK = 420, MaxG = 260; static BraxKurzMM j; readonly Klab[] k = new Klab[MaxK]; readonly Gruda[] g = new Gruda[MaxG]; int nk, ng; Mesh siatka, kamyk; Material mat, matG; readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(), u = new List<Vector3>(); readonly List<Color32> c = new List<Color32>(); readonly List<int> t = new List<int>(); readonly int[] kol = new int[MaxK]; readonly float[] odl = new float[MaxK]; readonly Matrix4x4[] mg = new Matrix4x4[MaxG]; MaterialPropertyBlock mp; bool byly;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Boot() { j = null; }
    static bool Daj()
    {
        if (j) return j.mat; var o = new GameObject("BRAXHORN kurz"); DontDestroyOnLoad(o); j = o.AddComponent<BraxKurzMM>(); var s = Resources.Load<Shader>("Niebo/Kurz"); if (s && s.isSupported) j.mat = new Material(s) { hideFlags = HideFlags.HideAndDontSave }; j.siatka = new Mesh { name = "kurz", indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave }; j.siatka.MarkDynamic(); j.mp = new MaterialPropertyBlock();
        var l = Shader.Find("Universal Render Pipeline/Lit"); if (l) { j.matG = new Material(l) { hideFlags = HideFlags.HideAndDontSave, enableInstancing = true }; j.matG.SetColor("_BaseColor", new Color(.30f, .22f, .15f)); j.matG.SetFloat("_Smoothness", .05f); } j.kamyk = Kamyk(); return j.mat;
    }
    static Mesh Kamyk() { var r = new System.Random(5); var p = new List<Vector3>(); for (int i = 0; i < 6; i++) { var d = i < 2 ? Vector3.up * (i * 2 - 1) : new Vector3(Mathf.Cos(i * 1.5708f), 0f, Mathf.Sin(i * 1.5708f)); p.Add(d * (.36f + .24f * (float)r.NextDouble()) + new Vector3((float)r.NextDouble() - .5f, (float)r.NextDouble() - .5f, (float)r.NextDouble() - .5f) * .22f); } var v = new List<Vector3>(); var t = new List<int>(); for (int i = 0; i < 4; i++) { int a = 2 + i, b = 2 + (i + 1) % 4; foreach (int q in new[] { 1, b, a, 0, a, b }) { t.Add(v.Count); v.Add(p[q]); } } var m = new Mesh { name = "grudka", hideFlags = HideFlags.HideAndDontSave }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m; }
    static float L() => Random.value; static float S() => Random.value * 2f - 1f;
    /// <summary>kłąb kurzu; ziemia: 0 ruda droga, 1 piasek</summary>
    public static void Kurz(Vector3 p, Vector3 v, float zycie, float od, float @do, float krycie, int ziemia)
    {
        if (!Daj()) return; var b = ziemia == 1 ? new Color(.80f, .71f, .57f) : new Color(.60f, .46f, .34f); b *= .90f + .16f * L(); j.k[j.nk] = new Klab { p = p, v = v, zy = zycie, dl = zycie, s0 = od, s1 = @do, ob = L() * 6.28f, obV = S() * .55f, los = L(), al = krycie, b = b }; j.nk = (j.nk + 1) % MaxK;
    }
    public static void Grudka(Vector3 p, Vector3 v, float s, float y) { if (!Daj()) return; j.g[j.ng] = new Gruda { p = p, v = v, zy = 2.6f + 2f * L(), s = s, os = Random.onUnitSphere, ob = L() * 360f, y = y }; j.ng = (j.ng + 1) % MaxG; }
    /// <summary>koło toczące się po ziemi; m = 0..1 szybkość, moc = poślizg i przyspieszenie</summary>
    public static void Kolo(Vector3 p, Vector3 kier, float szyb, float moc, bool tylne, int ziemia, float dt, ref float dlug)
    {
        float m = Mathf.InverseLerp(1.2f, 20f, szyb); dlug += Mathf.Lerp(3f, 24f, m) * (tylne ? 1f : .30f) * (.75f + .9f * moc) * dt; while (dlug > 1f) { dlug -= 1f; float q = L(); Kurz(p + new Vector3(S() * .16f, .10f + .10f * L(), S() * .16f) - kier * (.25f + szyb * dt * L()), kier * (szyb * Mathf.Lerp(.10f, .32f, L())) + Vector3.Cross(Vector3.up, kier) * (S() * (.35f + 1.1f * m)) + Vector3.up * Mathf.Lerp(.35f, 1.5f, L() * (.4f + .6f * m)), Mathf.Lerp(1.3f, 3.9f, m) * (.7f + .6f * q), Mathf.Lerp(.20f, .42f, m), Mathf.Lerp(.8f, 2.9f, m) * (.7f + .6f * L()), Mathf.Lerp(.16f, .46f, m) * (tylne ? 1f : .6f) * (.8f + .5f * moc), ziemia); }
        if (L() < Mathf.Lerp(1.5f, 34f, m) * (tylne ? 1f : .2f) * (.6f + moc) * dt) Grudka(p + new Vector3(S() * .12f, .05f, S() * .12f), -kier * (szyb * Mathf.Lerp(.05f, .30f, L())) + kier * szyb * .25f + new Vector3(S() * (.4f + 1.6f * m), Mathf.Lerp(1f, 4.6f, L()) * (.35f + .75f * m), S() * (.4f + 1.6f * m)), Mathf.Lerp(.010f, .038f, L() * L()), p.y);
    }
    void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, .05f); var kam = Camera.main; if (!kam) return; var o = kam.transform.position; var w4 = Shader.GetGlobalVector("_BraxWiatr"); var wia = new Vector3(w4.z, 0f, w4.w) * Mathf.Lerp(.35f, 3.6f, BraxPogodaMM.Wiatr); int ile = 0;
        for (int i = 0; i < MaxK; i++) { ref var q = ref k[i]; if (q.zy <= 0f) continue; q.zy -= dt; if (q.zy <= 0f) continue; float w = 1f - q.zy / q.dl; float op = Mathf.Exp(-dt * Mathf.Lerp(3.4f, 1.1f, w)); q.v = wia + (q.v - wia) * op; q.v.y = Mathf.Max(q.v.y, .10f); q.p += q.v * dt; q.ob += q.obV * dt * (1f - .6f * w); odl[ile] = -(q.p - o).sqrMagnitude; kol[ile++] = i; }
        if (ile > 0) { System.Array.Sort(odl, kol, 0, ile); v.Clear(); n.Clear(); u.Clear(); c.Clear(); t.Clear(); for (int z = 0; z < ile; z++) { ref var q = ref k[kol[z]]; float w = 1f - q.zy / q.dl, s = Mathf.Lerp(q.s0, q.s1, 1f - Mathf.Pow(1f - w, 2.2f)); var b = q.b; b.a = (byte)(255f * Mathf.Clamp01(q.al * Mathf.Clamp01(w * 14f) * Mathf.Pow(1f - w, 1.35f))); int x = v.Count; for (int i = 0; i < 4; i++) { v.Add(q.p); n.Add(new Vector3(s, q.ob, q.los)); c.Add(b); u.Add(new Vector3((i & 1) * 2 - 1, (i >> 1) * 2 - 1, w)); } t.Add(x); t.Add(x + 1); t.Add(x + 2); t.Add(x + 2); t.Add(x + 1); t.Add(x + 3); }
            siatka.Clear(); siatka.SetVertices(v); siatka.SetNormals(n); siatka.SetColors(c); siatka.SetUVs(0, u); siatka.SetTriangles(t, 0, false); siatka.bounds = new Bounds(o, Vector3.one * 600f); Graphics.DrawMesh(siatka, Matrix4x4.identity, mat, 0, null, 0, mp, ShadowCastingMode.Off, false); }
        int ig = 0; for (int i = 0; i < MaxG; i++) { ref var q = ref g[i]; if (q.zy <= 0f) continue; q.zy -= dt; if (q.ile < 200) { q.v.y -= 9.81f * 1.29f * dt; q.p += q.v * dt; q.ob += q.v.magnitude * 260f * dt; if (q.p.y < q.y + q.s * .3f && q.v.y < 0f) { q.p.y = q.y + q.s * .3f; q.v.y *= -.32f; q.v.x *= .55f; q.v.z *= .55f; q.ile++; if (q.ile > 3 || q.v.sqrMagnitude < .05f) q.ile = 255; } } mg[ig++] = Matrix4x4.TRS(q.p, Quaternion.AngleAxis(q.ob, q.os), Vector3.one * (q.s * Mathf.Clamp01(q.zy * 3f))); }
        if (ig > 0 && matG && kamyk) Graphics.DrawMeshInstanced(kamyk, 0, matG, mg, ig, mp, ShadowCastingMode.Off, true);
    }
}
#endif
